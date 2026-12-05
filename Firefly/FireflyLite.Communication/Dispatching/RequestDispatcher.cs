using System;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Core;

namespace FireflyLite.Communication.Dispatching
{
    /// <summary>
    /// 请求调度器 - 用于管理半双工连接上的请求发送和响应匹配
    /// 一个物理半双工连接使用一个调度器。请求发送事件必须同步完成发送提交；
    /// 超时后的残帧隔离和完整帧解析属于传输/协议接线层。
    /// </summary>
    public sealed class RequestDispatcher : IRequestDispatcher, IRequestFailureSink
    {
        /// <summary>
        /// 同步锁，用于保护状态转换和队列操作
        /// </summary>
        private readonly object _gate = new object();
        // 单一合并唤醒：队列为空时休眠，不使用固定 10ms 轮询。
        private readonly SemaphoreSlim _workAvailable = new SemaphoreSlim(0, 1);
        /// <summary>
        /// 高优先级请求队列（优先级 < 5）
        /// </summary>
        private readonly ConcurrentQueue<PendingRequest> _high = new ConcurrentQueue<PendingRequest>();
        /// <summary>
        /// 普通优先级请求队列（优先级 >= 5）
        /// </summary>
        private readonly ConcurrentQueue<PendingRequest> _normal = new ConcurrentQueue<PendingRequest>();
        /// <summary>
        /// 待处理请求字典，键为 RequestId，用于快速查找和去重
        /// </summary>
        private readonly ConcurrentDictionary<string, PendingRequest> _pending =
            new ConcurrentDictionary<string, PendingRequest>();
        /// <summary>
        /// 用于停止工作线程的取消令牌源
        /// </summary>
        private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();
        private readonly Task _shutdownSignal;
        /// <summary>
        /// 后台工作线程，负责从队列中取出请求并处理
        /// </summary>
        private readonly Task _worker;
        /// <summary>
        /// 当前正在发送/等待响应的请求
        /// </summary>
        private PendingRequest _active;
        /// <summary>
        /// 是否正在停止调度器
        /// </summary>
        private bool _stopping;
        /// <summary>
        /// 调度器是否启用
        /// </summary>
        private bool _enabled = true;
        /// <summary>
        /// 停止任务，用于异步停止调度器
        /// </summary>
        private Task _stopTask;
        private readonly ShutdownTracker _shutdownProgress = new ShutdownTracker();
        internal bool IsInCallback => ReferenceEquals(_callbackOwner, this);
        public ShutdownStatus GetShutdownStatus() => _shutdownProgress.GetStatus();
        public Task StopAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            ShutdownWait.WaitAsync(StopAsync, timeout, token, GetShutdownStatus);

        /// <summary>
        /// 回调所有者（线程静态）
        /// <para>用于检测回调是否在调度器内进行，避免死锁</para>
        /// </summary>
        [ThreadStatic] private static RequestDispatcher _callbackOwner;

        /// <summary>
        /// 通知锁
        /// <para>用于保护通知队列的并发访问</para>
        /// </summary>
        private readonly object _notificationGate = new object();

        /// <summary>
        /// 通知队列
        /// <para>用于排队发送完成通知</para>
        /// </summary>
        private readonly Queue<CommunicationResponse> _notifications = new Queue<CommunicationResponse>();

        /// <summary>
        /// 是否正在发送通知
        /// </summary>
        private bool _deliveringNotifications;

        /// <summary>
        /// 通知尾部任务
        /// <para>用于异步发送通知</para>
        /// </summary>
        private Task _notificationTail = Task.CompletedTask;

        /// <summary>
        /// 丢弃的通知计数
        /// </summary>
        private int _droppedNotifications;

        /// <summary>
        /// 获取丢弃的完成通知数量
        /// </summary>
        public int DroppedCompletionNotifications => Volatile.Read(ref _droppedNotifications);

        /// <summary>
        /// 已接受的请求计数
        /// </summary>
        private long _acceptedCount;

        /// <summary>
        /// 已完成的请求计数
        /// </summary>
        private long _completedCount;

        /// <summary>
        /// 队列满拒绝计数
        /// </summary>
        private long _queueFullCount;

        /// <summary>
        /// 队列高水位
        /// </summary>
        private int _highWatermark;

        /// <summary>
        /// 总持续时间（毫秒）
        /// </summary>
        private double _totalDurationMs;

        /// <summary>
        /// 最大持续时间（毫秒）
        /// </summary>
        private double _maxDurationMs;

        /// <summary>
        /// 完成原因计数数组
        /// </summary>
        private readonly long[] _completionCounts = new long[Enum.GetValues(typeof(RequestCompletionReason)).Length];
        private readonly long[] _durationBuckets = new long[DurationBuckets.UpperBounds.Length];

        /// <summary>不依赖观察事件是否丢弃；所有统计值在同一锁内取快照。</summary>
        public DispatcherDiagnostics GetDiagnostics()
        {
            // 使用锁保护，确保统计值的原子性读取
            lock (_gate)
                // 返回诊断快照，包含所有统计值
                return new DispatcherDiagnostics(_acceptedCount, _completedCount, _queueFullCount,
                    _high.Count + _normal.Count + (_active == null ? 0 : 1), MaxPendingRequests,
                    _highWatermark, DroppedCompletionNotifications, _totalDurationMs, _maxDurationMs, _completionCounts, _durationBuckets);
        }

        /// <summary>
        /// 调度器唯一标识符
        /// </summary>
        public string DispatcherId { get; }
        /// <summary>包含活动请求及尚未出队节点的容量上限；取消节点出队前仍占容量。</summary>
        public int MaxPendingRequests { get; }
        /// <summary>默认单请求 1MiB、持有载荷总量 16MiB；预算只计算本调度器拥有的请求副本。</summary>
        public int MaxRequestPayloadBytes { get; }
        public long MaxPendingPayloadBytes { get; }
        private long _retainedPayloadBytes;
        /// <summary>取消结果已返回但物理节点/驱动尚未退出时仍不是排空状态。</summary>
        public bool IsDrained { get { lock (_gate) return _active == null && _high.IsEmpty && _normal.IsEmpty; } }
        public long RetainedPayloadBytes { get { lock (_gate) return _retainedPayloadBytes; } }
        private long _payloadBudgetRejections;
        public long PayloadBudgetRejections { get { lock (_gate) return _payloadBudgetRejections; } }

        /// <summary>
        /// 当前待处理的请求数量
        /// </summary>
        public int PendingRequestCount => _pending.Count;

        /// <summary>
        /// 调度器是否启用（必须未在停止状态）
        /// </summary>
        public bool IsEnabled
        {
            get
            {
                lock (_gate)
                {
                    return _enabled && !_stopping;
                }
            }
            set
            {
                lock (_gate)
                {
                    // 如果调度器正在停止，不允许修改启用状态
                    if (_stopping)
                    {
                        throw new ObjectDisposedException(nameof(RequestDispatcher));
                    }
                    _enabled = value;
                }
            }
        }

        /// <summary>
        /// 请求发送事件 - 工作线程取出请求时触发，订阅者需同步完成实际发送
        /// </summary>
        public event EventHandler<RequestSendEventArgs> RequestSending;

        /// <summary>
        /// 请求完成事件 - 请求成功、失败、超时或取消时触发
        /// </summary>
        public event EventHandler<RequestCompletedEventArgs> RequestCompleted;
        // 内部会话清理屏障必须先于调用方Task完成及下一请求发送。
        internal event EventHandler<RequestCompletedEventArgs> RequestFinalizing;

        /// <summary>
        /// 构造函数 - 创建请求调度器并启动后台工作线程
        /// </summary>
        /// <param name="dispatcherId">调度器唯一标识符</param>
        public RequestDispatcher(string dispatcherId, int maxPendingRequests = 1024)
            : this(dispatcherId, maxPendingRequests, 1024 * 1024, 16L * 1024 * 1024) { }

        public RequestDispatcher(string dispatcherId, int maxPendingRequests, int maxRequestPayloadBytes, long maxPendingPayloadBytes)
        {
            if (maxRequestPayloadBytes < 1 || maxPendingPayloadBytes < maxRequestPayloadBytes)
                throw new ArgumentOutOfRangeException(nameof(maxPendingPayloadBytes), "字节预算必须容纳至少一个最大请求");
            MaxRequestPayloadBytes = maxRequestPayloadBytes;
            MaxPendingPayloadBytes = maxPendingPayloadBytes;
            // 1. 验证调度器ID非空
            if (string.IsNullOrWhiteSpace(dispatcherId))
            {
                throw new ArgumentException("调度器ID不能为空", nameof(dispatcherId));
            }
            DispatcherId = dispatcherId;

            // 2. 验证最大待处理请求数
            if (maxPendingRequests < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPendingRequests));
            }
            MaxPendingRequests = maxPendingRequests;
            // Share one stop registration for the dispatcher lifetime, not one per request.
            _shutdownSignal = Task.Delay(Timeout.Infinite, _shutdown.Token);

            // 3. 启动后台工作线程，处理请求队列
            _worker = Task.Run(() => ProcessQueueAsync(_shutdown.Token));
        }

        /// <summary>
        /// 分发请求到调度器并等待响应
        /// </summary>
        /// <param name="request">通信请求对象</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>通信响应对象</returns>
        public async Task<CommunicationResponse> DispatchAsync(CommunicationRequest request,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // 1. 参数验证
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (string.IsNullOrWhiteSpace(request.RequestId))
            {
                throw new ArgumentException("RequestId不能为空", nameof(request));
            }
            if (request.Payload == null || request.Payload.Length == 0)
            {
                throw new ArgumentException("Payload不能为空", nameof(request));
            }
            if (request.Timeout <= TimeSpan.Zero || request.Timeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(request), "Timeout必须为有效的正时间");
            }
            if (request.ResponseMatcher == null)
            {
                throw new ArgumentException("必须提供协议响应匹配器", nameof(request));
            }
            cancellationToken.ThrowIfCancellationRequested();

            // 2. 固定请求元数据；载荷暂存引用，进入锁并通过容量检查后才复制。
            var snapshot = new CommunicationRequest
            {
                RequestId = request.RequestId, TargetAddress = request.TargetAddress,
                Payload = request.Payload, Timeout = request.Timeout,
                Priority = request.Priority, ResponseMatcher = request.ResponseMatcher,
                ResponseErrorMatcher = request.ResponseErrorMatcher
            };
            var pending = new PendingRequest(snapshot);

            // 3. 记录入队时间
            pending.QueuedTimeUtc = DateTime.UtcNow;

            // 4. 加锁将请求加入待处理字典和对应优先级队列
            lock (_gate)
            {
                // 4.1 检查调度器状态
                if (_stopping)
                {
                    throw new ObjectDisposedException(nameof(RequestDispatcher));
                }
                if (!_enabled)
                {
                    throw new InvalidOperationException("调度器未启用");
                }

                // 4.2 检查 RequestId 是否重复
                //     将取消后尚未出队的节点也计算在内，防止取消/重提绕过容量保护
                if (_high.Count + _normal.Count + (_active == null ? 0 : 1) >= MaxPendingRequests)
                {
                    _queueFullCount++;
                    throw new RequestQueueFullException(MaxPendingRequests);
                }
                // 容量检查、复制和入队受同一把锁保护；满队列提交不再先分配载荷副本。
                if (snapshot.Payload.Length > MaxRequestPayloadBytes ||
                    snapshot.Payload.Length > MaxPendingPayloadBytes - _retainedPayloadBytes)
                {
                    _payloadBudgetRejections++;
                    throw new PayloadBudgetExceededException(snapshot.Payload.Length, Math.Min(MaxRequestPayloadBytes, MaxPendingPayloadBytes - _retainedPayloadBytes));
                }
                if (_pending.ContainsKey(snapshot.RequestId)) throw new InvalidOperationException("请求ID重复");
                snapshot.Payload = (byte[])snapshot.Payload.Clone();
                if (!_pending.TryAdd(snapshot.RequestId, pending))
                {
                    throw new InvalidOperationException($"请求ID重复：{snapshot.RequestId}");
                }

                // 取消节点仍留在物理队列时继续占用字节预算；必须等出队/活动工作退出后释放。
                _retainedPayloadBytes += snapshot.Payload.Length;
                pending.PayloadAccounted = true;

                // 4.3 根据优先级加入对应队列（优先级 < 5 为高优先级）
                if (snapshot.Priority < 5)
                {
                    _high.Enqueue(pending);
                }
                else
                {
                    _normal.Enqueue(pending);
                }

                // 4.4 更新统计信息
                _acceptedCount++;
                _highWatermark = Math.Max(_highWatermark, _high.Count + _normal.Count + (_active == null ? 0 : 1));
                if (_workAvailable.CurrentCount == 0) _workAvailable.Release();
            }

            // 5. 排队取消会同步撤销发送资格；发送已获许可后，仅取消调用方等待
            using (var queueDeadline = new CancellationTokenSource(snapshot.Timeout))
            using (queueDeadline.Token.Register(() => ExpireQueued(pending)))
            using (cancellationToken.Register(() => CancelPending(pending)))
            {
                // 5.1 如果取消令牌不可取消，直接等待完成
                if (!cancellationToken.CanBeCanceled)
                {
                    return await pending.Completion.Task.ConfigureAwait(false);
                }

                // 5.2 使用 TaskCompletionSource 监听调用方取消
                var callerCancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (cancellationToken.Register(() => callerCancelled.TrySetResult(true)))
                {
                    // 5.3 等待请求完成或调用方取消，先完成的优先
                    var first = await Task.WhenAny(pending.Completion.Task, callerCancelled.Task).ConfigureAwait(false);
                    if (first == callerCancelled.Task || cancellationToken.IsCancellationRequested)
                    {
                        // 取消回调按后进先出执行，不能依赖另一个注册回调已撤销排队资格。
                        CancelPending(pending);
                        bool mayHaveBeenSent, outcomeKnown;
                        lock (_gate)
                        {
                            mayHaveBeenSent = pending.SendTimeUtc.HasValue || pending.State == RequestState.Sending || pending.State == RequestState.Waiting;
                            outcomeKnown = pending.State == RequestState.Succeeded || pending.State == RequestState.ProtocolFailed;
                        }
                        throw new RequestCanceledException(mayHaveBeenSent, outcomeKnown, cancellationToken);
                    }
                    return await pending.Completion.Task.ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// 收到响应时的回调 - 匹配响应并完成对应请求
        /// </summary>
        /// <param name="response">响应数据</param>
        /// <param name="requestId">请求ID（可选，用于更精确匹配）</param>
        public void OnResponseReceived(byte[] response, string requestId = null)
        {
            // 响应数据为空时直接返回
            if (response == null)
            {
                return;
            }

            // 获取当前活跃请求并验证状态
            PendingRequest active;
            lock (_gate)
            {
                active = _active;
                // 如果没有活跃请求，或状态不是发送中/等待中，或 RequestId 不匹配，则忽略
                if (active == null || (active.State != RequestState.Sending && active.State != RequestState.Waiting) ||
                    (requestId != null && requestId != active.Request.RequestId))
                {
                    return;
                }
            }

            // 使用协议匹配器验证响应
            bool matches;
            Exception protocolError;
            var previousOwner = _callbackOwner;
            _callbackOwner = this;
            try
            {
                // 先检查错误匹配器，再检查正常匹配器
                protocolError = active.Request.ResponseErrorMatcher?.Invoke((byte[])response.Clone());
                matches = protocolError == null && active.Request.ResponseMatcher((byte[])response.Clone());
            }
            catch (Exception ex)
            {
                OnRequestError(active.Request.RequestId, RequestCompletionReason.DecodeError, ex);
                return;
            }
            finally
            {
                _callbackOwner = previousOwner;
            }

            // 如果协议错误匹配器返回异常，标记为协议失败
            if (protocolError != null)
            {
                if (Transition(active, RequestState.ProtocolFailed, RequestState.Sending, RequestState.Waiting))
                {
                    Complete(active, Result(active, RequestCompletionReason.ProtocolError, response, protocolError));
                }
                return;
            }

            // 如果响应不匹配，直接返回（继续等待）
            if (!matches)
            {
                return;
            }

            // 响应匹配成功，标记为成功并完成请求
            if (Transition(active, RequestState.Succeeded, RequestState.Sending, RequestState.Waiting))
            {
                Complete(active, Result(active, RequestCompletionReason.Success, response));
            }
        }

        /// <summary>
        /// 发送错误时的回调 - 标记请求为发送失败
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="error">发送错误</param>
        public void OnSendError(string requestId, Exception error)
        {
            // 调用通用错误处理方法，标记为发送失败
            OnRequestError(requestId, RequestCompletionReason.SendError, error);
        }

        public void OnRequestError(string requestId, RequestCompletionReason reason, Exception error)
        {
            // 1. 验证完成原因的有效性
            if (reason != RequestCompletionReason.SendError && reason != RequestCompletionReason.ReceiveError &&
                reason != RequestCompletionReason.DecodeError && reason != RequestCompletionReason.ConnectionLost)
            {
                throw new ArgumentOutOfRangeException(nameof(reason));
            }

            // 2. 参数验证
            if (string.IsNullOrEmpty(requestId) || error == null)
            {
                return;
            }

            // 3. 获取当前活跃请求并验证 RequestId
            PendingRequest active;
            lock (_gate)
            {
                active = _active;
            }
            if (active == null || active.Request.RequestId != requestId)
            {
                return;
            }

            // 4. 状态转换到发送失败并完成请求
            if (Transition(active, RequestState.SendFailed, RequestState.Sending, RequestState.Waiting))
            {
                Complete(active, Result(active, reason, null, error));
            }
        }

        /// <summary>
        /// 取消指定请求 - 仅能取消排队中的请求
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <returns>是否成功取消</returns>
        public bool CancelRequest(string requestId)
        {
            // 1. 参数验证
            if (string.IsNullOrEmpty(requestId))
            {
                return false;
            }

            // 2. 从待处理字典中查找请求
            PendingRequest pending;
            lock (_gate)
            {
                if (!_pending.TryGetValue(requestId, out pending))
                {
                    return false;
                }
            }

            // 3. 调用内部取消方法
            return CancelPending(pending);
        }

        /// <summary>
        /// 内部取消请求方法 - 仅能取消排队中的请求
        /// </summary>
        /// <param name="pending">待取消的请求</param>
        /// <returns>是否成功取消</returns>
        private bool CancelPending(PendingRequest pending)
        {
            lock (_gate)
            {
                PendingRequest registered;

                // 1. 只能取消排队状态的请求，且必须是注册的同一个实例
                if (pending.State != RequestState.Queued ||
                    !_pending.TryGetValue(pending.Request.RequestId, out registered) ||
                    !ReferenceEquals(registered, pending))
                {
                    // 状态不符合或不是同一个实例，取消失败
                    return false;
                }

                // 2. 标记为已取消
                pending.State = RequestState.Cancelled;

                // 3. 从字典中移除，防止新请求用相同 ID 被拒绝
                RemoveIdentity(pending);
            }

            // 4. 完成请求并标记为取消
            Complete(pending, Result(pending, RequestCompletionReason.Cancelled));
            return true;
        }

        /// <summary>
        /// 过期排队中的请求
        /// <para>将排队中的请求标记为超时并完成</para>
        /// </summary>
        /// <param name="pending">待过期的请求</param>
        private void ExpireQueued(PendingRequest pending)
        {
            lock (_gate)
            {
                // 1. 检查状态是否为排队中
                if (pending.State != RequestState.Queued)
                {
                    return;
                }

                // 2. 标记为超时
                pending.State = RequestState.TimedOut;

                // 3. 从字典中移除
                RemoveIdentity(pending);
            }

            // 4. 完成请求并标记为超时
            Complete(pending, Result(pending, RequestCompletionReason.Timeout));
        }

        /// <summary>
        /// 清除所有待处理请求
        /// </summary>
        public void ClearPendingRequests()
        {
            // 遍历所有待处理请求并取消
            foreach (var item in _pending) CancelPending(item.Value);
        }

        /// <summary>
        /// 处理请求队列的后台工作方法
        /// 从高优先级和普通优先级队列中按策略取出请求并处理
        /// </summary>
        /// <param name="token">取消令牌</param>
        private async Task ProcessQueueAsync(CancellationToken token)
        {
            // 连续处理高优先级请求的计数器，防止普通优先级请求饥饿
            int consecutiveHigh = 0;
            try
            {
                // 循环处理直到取消令牌被请求
                while (!token.IsCancellationRequested)
                {
                    PendingRequest item = null;
                    bool selectedHigh = false;
                    bool started = false;

                    // 优先级调度策略：连续处理5个高优先级后，强制处理一个普通优先级
                    // 出队与活动请求登记必须原子完成，否则容量检查会漏算交接中的节点。
                    lock (_gate)
                    {
                        if (consecutiveHigh >= 5 && _normal.TryDequeue(out item))
                        {
                            selectedHigh = false;
                        }
                        else if (_high.TryDequeue(out item))
                        {
                            selectedHigh = true;
                        }
                        else if (_normal.TryDequeue(out item))
                        {
                            selectedHigh = false;
                        }
                        if (item != null)
                        {
                            started = BeginSend(item);
                        }
                    }
                    if (item == null)
                    {
                        // 入队与停止均可唤醒，不为每次请求增加固定轮询延迟。
                        await _workAvailable.WaitAsync(token).ConfigureAwait(false);
                        continue;
                    }

                    // 被取消的队列节点可能仍在队列中；身份移除不能误删复用ID的新实例
                    if (!started)
                    {
                        lock (_gate) ReleasePayload(item);
                        // 开始发送失败（可能请求已被取消或调度器正在停止），跳过此请求
                        continue;
                    }

                    // 更新连续高优先级计数器
                    if (selectedHigh)
                    {
                        consecutiveHigh++;
                    }
                    else
                    {
                        consecutiveHigh = 0;
                    }

                    // 处理请求（发送并等待响应）
                    await ProcessRequestAsync(item, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // 正常的取消操作，不处理
            }
            catch (Exception ex)
            {
                // 记录异常，防止工作线程意外退出
                System.Diagnostics.Debug.WriteLine($"调度工作任务异常: {ex}");
            }
            finally
            {
                // 清理所有待处理请求，标记为调度器关闭
                foreach (var entry in _pending)
                {
                    var item = entry.Value;
                    if (Transition(item, RequestState.Cancelled, RequestState.Queued, RequestState.Sending, RequestState.Waiting))
                    {
                        Complete(item, Result(item, RequestCompletionReason.DispatcherClosed));
                    }
                    lock (_gate)
                    {
                        RemoveIdentity(item);
                    }
                }
                lock (_gate)
                {
                    if (_active != null) ReleasePayload(_active);
                    _active = null;
                    PendingRequest abandoned;
                    while (_high.TryDequeue(out abandoned)) ReleasePayload(abandoned);
                    while (_normal.TryDequeue(out abandoned)) ReleasePayload(abandoned);
                }
            }
        }

        /// <summary>
        /// 开始发送请求 - 将请求状态从排队中转为发送中，并设为活跃请求
        /// </summary>
        /// <param name="item">待发送的请求</param>
        /// <returns>是否成功开始发送</returns>
        private bool BeginSend(PendingRequest item)
        {
            lock (_gate)
            {
                // 1. 如果调度器正在停止或请求状态不是排队中，则不能开始发送
                if (_stopping || item.State != RequestState.Queued)
                {
                    return false;
                }

                // 2. 状态转换：排队中 -> 发送中
                item.State = RequestState.Sending;

                // 3. 设为活跃请求
                _active = item;
                return true;
            }
        }

        /// <summary>
        /// 处理单个请求 - 触发发送事件并等待响应或超时
        /// <para>
        /// 超时计算：从请求入队开始计算总超时时间
        /// - 如果发送处理器阻塞，总超时时间仍然有效
        /// - 如果发送处理器很快，响应等待时间 = 总超时 - 发送耗时
        /// </para>
        /// </summary>
        /// <param name="item">待处理的请求</param>
        /// <param name="token">取消令牌</param>
        private async Task ProcessRequestAsync(PendingRequest item, CancellationToken token)
        {
            try
            {
                // 已在队列中过期的请求绝不能再产生实际写入。
                if (item.Elapsed.Elapsed >= item.Request.Timeout)
                {
                    if (Transition(item, RequestState.TimedOut, RequestState.Sending))
                    {
                        Complete(item, Result(item, RequestCompletionReason.Timeout));
                    }
                    return;
                }
                try
                {
                    // 获取发送事件处理器
                    var handler = RequestSending;
                    if (handler == null)
                    {
                        throw new InvalidOperationException("未绑定实际发送处理器");
                    }

                    // 记录实际发送时间
                    var sendTime = DateTime.UtcNow;
                    lock (_gate)
                    {
                        item.SendTimeUtc = sendTime;
                    }

                    // 触发发送事件，订阅者需同步完成实际发送
                    // 约束：发送处理器必须是有界的同步写入，不能在事件处理器内等待从站响应
                    // 不能使用 async void 事件处理器，否则会导致调度器提前进入等待阶段
                    // 注意：发送处理器应保证在合理时间内返回，否则会影响总超时时间
                    var previousOwner = _callbackOwner;
                    _callbackOwner = this;
                    try
                    {
                        handler(this, new RequestSendEventArgs
                        {
                            RequestId = item.Request.RequestId, Request = item.Request,
                            RequestType = item.Request.Payload.GetType(), SendTimeUtc = sendTime,
                            RemainingTimeProvider = () => Remaining(item)
                        });
                    }
                    finally
                    {
                        _callbackOwner = previousOwner;
                    }
                }
                catch (Exception ex)
                {
                    // 发送失败，标记为发送失败并完成请求
                    if (Transition(item, RequestState.SendFailed, RequestState.Sending, RequestState.Waiting))
                    {
                        Complete(item, Result(item, RequestCompletionReason.SendError, null, ex));
                    }
                    return;
                }

                // 发送成功，状态转换：发送中 -> 等待响应
                Transition(item, RequestState.Waiting, RequestState.Sending);

                // 计算剩余响应等待时间（总超时 - 从入队到现在的耗时）
                var remainingTimeout = (int)Math.Ceiling(Remaining(item).TotalMilliseconds);

                // 等待响应、超时或调度器停止
                using (var timeout = new CancellationTokenSource())
                {
                    // 超时任务（使用剩余时间）
                    var timeoutTask = Task.Delay(remainingTimeout, timeout.Token);
                    // 调度器停止任务（无限等待，受 token 控制）
                    var stopTask = _shutdownSignal;

                    // 等待三个任务中任意一个完成
                    var first = await Task.WhenAny(item.Completion.Task, timeoutTask, stopTask).ConfigureAwait(false);
                    timeout.Cancel();

                    // 如果超时任务先完成，标记为超时
                    if (first == timeoutTask && Transition(item, RequestState.TimedOut, RequestState.Waiting, RequestState.Sending))
                    {
                        Complete(item, Result(item, RequestCompletionReason.Timeout));
                    }
                    // 如果调度器停止任务先完成，标记为调度器关闭
                    else if (first == stopTask && Transition(item, RequestState.Cancelled, RequestState.Waiting, RequestState.Sending))
                    {
                        Complete(item, Result(item, RequestCompletionReason.DispatcherClosed));
                    }
                }
            }
            finally
            {
                // 清理：清除活跃请求标记并从字典中移除
                // 无论请求成功、失败、超时还是异常，都需要清理资源
                lock (_gate)
                {
                    // 只有当前活跃请求是 item 时才清除，避免竞态条件
                    if (ReferenceEquals(_active, item))
                    {
                        _active = null;
                    }
                    RemoveIdentity(item);
                    ReleasePayload(item);
                }
            }
        }

        /// <summary>
        /// 状态转换 - 仅当当前状态在允许的范围内时才转换
        /// </summary>
        /// <param name="item">待转换状态的请求</param>
        /// <param name="next">目标状态</param>
        /// <param name="allowed">允许的当前状态列表</param>
        /// <returns>是否成功转换</returns>
        private bool Transition(PendingRequest item, RequestState next, params RequestState[] allowed)
        {
            lock (_gate)
            {
                // 1. 检查当前状态是否在允许的范围内
                foreach (var state in allowed)
                {
                    if (item.State == state)
                    {
                        // 1.1 状态转换
                        item.State = next;
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// 从待处理字典中移除请求身份
        /// 使用 KeyValuePair 匹配以确保移除的是同一个实例
        /// </summary>
        /// <param name="item">待移除的请求</param>
        // 调用方持有 _gate；只退还一次，且不清空外部观察者可能保留的 Request 对象。
        private void ReleasePayload(PendingRequest item)
        {
            if (!item.PayloadAccounted) return;
            item.PayloadAccounted = false;
            _retainedPayloadBytes -= item.PayloadBytes;
        }

        private void RemoveIdentity(PendingRequest item)
        {
            ((ICollection<KeyValuePair<string, PendingRequest>>)_pending).Remove(
                new KeyValuePair<string, PendingRequest>(item.Request.RequestId, item));
        }

        /// <summary>
        /// 构建响应结果对象
        /// </summary>
        /// <param name="item">完成的请求</param>
        /// <param name="reason">完成原因</param>
        /// <param name="data">响应数据</param>
        /// <param name="error">错误信息</param>
        /// <returns>通信响应对象</returns>
        private static CommunicationResponse Result(PendingRequest item, RequestCompletionReason reason,
            byte[] data = null, Exception error = null)
        {
            // 构建并返回通信响应对象
            return new CommunicationResponse
            {
                RequestId = item.Request.RequestId,
                IsSuccess = reason == RequestCompletionReason.Success,
                Data = data == null ? null : (byte[])data.Clone(),
                Error = error,
                CompletionReason = reason,
                QueuedTimeUtc = item.QueuedTimeUtc,
                SendTimeUtc = item.SendTimeUtc,
                CompletedTimeUtc = DateTime.UtcNow
            };
        }

        /// <summary>
        /// 完成请求 - 设置完成结果并触发完成事件
        /// <para>
        /// 在完成 TaskCompletionSource 后立即从字典删除，避免 RequestId 复用的小窗口竞争
        /// </para>
        /// </summary>
        /// <param name="item">待完成的请求</param>
        /// <param name="response">响应结果</param>
        private void Complete(PendingRequest item, CommunicationResponse response)
        {
            // 1. 尝试设置完成开始标志，如果已经设置过则忽略（防止重复完成）
            if (Interlocked.CompareExchange(ref item.CompletionStarted, 1, 0) != 0)
            {
                return;
            }

            // 2. 先触发最终化事件（内部会话清理屏障）
            NotifyCompletion(RequestFinalizing, response);

            lock (_gate)
            {
                // 3. 从字典中移除请求身份
                RemoveIdentity(item);

                // 4. 更新统计信息
                _completedCount++;
                _completionCounts[(int)response.CompletionReason]++;

                // 5. 计算并更新耗时统计
                var elapsedMs = item.Elapsed.Elapsed.TotalMilliseconds;
                _totalDurationMs += elapsedMs;
                _maxDurationMs = Math.Max(_maxDurationMs, elapsedMs);
                DurationBuckets.Record(_durationBuckets, elapsedMs);
            }

            // 6. 排队完成通知
            QueueCompletionNotification(response);

            // 7. 设置任务完成结果
            item.Completion.TrySetResult(response);
        }

        /// <summary>
        /// 排队完成通知
        /// <para>将完成通知放入队列，通过后台任务异步发送</para>
        /// </summary>
        /// <param name="response">响应结果</param>
        private void QueueCompletionNotification(CommunicationResponse response)
        {
            lock (_notificationGate)
            {
                // 1. 检查通知队列容量
                if (_notifications.Count >= MaxPendingRequests)
                {
                    // 1.1 队列已满，增加丢弃计数
                    Interlocked.Increment(ref _droppedNotifications);
                    return; // 权威结果通过 DispatchAsync 返回，从不丢弃
                }

                // 2. 克隆响应并加入通知队列
                _notifications.Enqueue(new CommunicationResponse
                {
                    RequestId = response.RequestId,
                    IsSuccess = response.IsSuccess,
                    Data = response.Data == null ? null : (byte[])response.Data.Clone(),
                    Error = response.Error,
                    CompletionReason = response.CompletionReason,
                    QueuedTimeUtc = response.QueuedTimeUtc,
                    SendTimeUtc = response.SendTimeUtc,
                    CompletedTimeUtc = response.CompletedTimeUtc
                });

                // 3. 如果正在发送通知，直接返回
                if (_deliveringNotifications)
                {
                    return;
                }

                // 4. 标记为正在发送通知
                _deliveringNotifications = true;

                // 5. 启动通知投递任务
                _notificationTail = Task.Run(() =>
                {
                    while (true)
                    {
                        CommunicationResponse next;
                        lock (_notificationGate)
                        {
                            // 5.1 如果队列为空，重置标志并退出
                            if (_notifications.Count == 0)
                            {
                                _deliveringNotifications = false;
                                return;
                            }

                            // 5.2 取出下一个通知
                            next = _notifications.Dequeue();
                        }

                        // 5.3 发送通知
                        NotifyCompletion(RequestCompleted, next);
                    }
                });
            }
        }

        /// <summary>
        /// 通知完成事件
        /// <para>调用订阅者的完成事件处理器</para>
        /// </summary>
        /// <param name="handlers">事件处理器列表</param>
        /// <param name="response">响应结果</param>
        private void NotifyCompletion(EventHandler<RequestCompletedEventArgs> handlers, CommunicationResponse response)
        {
            // 1. 如果没有事件处理器，直接返回
            if (handlers == null)
            {
                return;
            }

            // 2. 遍历所有事件处理器
            foreach (EventHandler<RequestCompletedEventArgs> handler in handlers.GetInvocationList())
            {
                // 2.1 保存当前回调所有者（用于检测递归调用）
                var previousOwner = _callbackOwner;
                _callbackOwner = this;

                try
                {
                    // 2.2 调用事件处理器（克隆响应数据）
                    handler(this, new RequestCompletedEventArgs
                    {
                        RequestId = response.RequestId,
                        IsSuccess = response.IsSuccess,
                        Response = response.Data == null ? null : (byte[])response.Data.Clone(),
                        Error = response.Error,
                        CompletionReason = response.CompletionReason,
                        QueuedTimeUtc = response.QueuedTimeUtc,
                        SendTimeUtc = response.SendTimeUtc,
                        CompletedTimeUtc = response.CompletedTimeUtc
                    });
                }
                catch (Exception ex)
                {
                    // 2.3 记录异常（不影响其他处理器）
                    System.Diagnostics.Debug.WriteLine($"完成事件异常: {ex}");
                }
                finally
                {
                    // 2.4 恢复回调所有者
                    _callbackOwner = previousOwner;
                }
            }
        }

        /// <summary>
        /// 异步停止调度器 - 取消工作线程并清理资源
        /// </summary>
        /// <returns>停止任务</returns>
        public Task StopAsync()
        {
            TaskCompletionSource<bool> completion;
            lock (_gate)
            {
                // 1. 如果已经停止过，直接返回已存在的停止任务
                if (_stopTask != null)
                {
                    return _stopTask;
                }

                // 2. 标记为停止状态
                _stopping = true;

                // 3. 禁用调度器
                _enabled = false;

                // 4. 创建完成信号源
                completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _stopTask = completion.Task;
                _shutdownProgress.Start();
                _shutdownProgress.Attach(_stopTask);
            }

            // 5. 异步执行停止逻辑（不能在锁内触发，避免与会话接收锁倒置）
            _ = StopAndCompleteAsync(completion);
            return completion.Task;
        }

        /// <summary>
        /// 停止并完成
        /// <para>取消工作线程，等待核心停止逻辑完成，然后设置完成信号</para>
        /// </summary>
        /// <param name="completion">完成信号源</param>
        private async Task StopAndCompleteAsync(TaskCompletionSource<bool> completion)
        {
            try
            {
                // 1. 取消工作线程
                _shutdown.Cancel();

                // 2. 等待核心停止逻辑完成
                await StopCoreAsync().ConfigureAwait(false);

                // 3. 设置完成信号
                completion.TrySetResult(true);
            }
            catch (Exception ex)
            {
                // 4. 设置异常
                completion.TrySetException(ex);
            }
        }

        /// <summary>
        /// 核心停止逻辑 - 等待工作线程完成并释放资源
        /// </summary>
        private async Task StopCoreAsync()
        {
            try
            {
                // 1. 等待工作线程完成所有待处理请求的清理
                _shutdownProgress.Report("WaitingForDispatcherWorker", _worker.IsCompleted ? 0 : 1);
                await _worker.ConfigureAwait(false);

                // 2. 获取通知投递任务
                Task notifications;
                lock (_notificationGate) { notifications = _notificationTail; }

                // 3. 等待通知投递任务完成
                _shutdownProgress.Report("WaitingForCompletionObservers", notifications.IsCompleted ? 0 : 1);
                await notifications.ConfigureAwait(false);
            }
            finally
            {
                // 4. 释放取消令牌源
                _shutdownProgress.Report("ReleasingDispatcherResources");
                _shutdown.Dispose();
                _workAvailable.Dispose();
            }
        }

        /// <summary>
        /// 释放资源 - 同步停止调度器
        /// </summary>
        public void Dispose()
        {
            // 1. 获取停止任务
            var stopped = StopAsync();

            // 2. 如果不在回调上下文中，等待停止完成
            // 同步回调内关闭只发起停止，不能等待正在执行自身回调的工作任务
            if (!ReferenceEquals(_callbackOwner, this))
            {
                stopped.GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// 计算剩余超时时间
        /// <para>从请求总超时时间中减去已用时间，确保不为负数</para>
        /// </summary>
        /// <param name="item">待处理的请求</param>
        /// <returns>剩余超时时间</returns>
        private static TimeSpan Remaining(PendingRequest item)
        {
            var remaining = item.Request.Timeout - item.Elapsed.Elapsed;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        /// <summary>
        /// 待处理请求内部类 - 封装请求状态和完成信号
        /// </summary>
        private sealed class PendingRequest
        {
            public int CompletionStarted;
            public bool PayloadAccounted;
            public readonly int PayloadBytes;
            public readonly Stopwatch Elapsed = Stopwatch.StartNew();
            /// <summary>
            /// 通信请求对象
            /// </summary>
            public readonly CommunicationRequest Request;

            /// <summary>
            /// 任务完成源，用于异步等待请求完成
            /// </summary>
            public readonly TaskCompletionSource<CommunicationResponse> Completion =
                new TaskCompletionSource<CommunicationResponse>(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>
            /// 请求创建时间（UTC）
            /// </summary>
            public readonly DateTime CreatedAtUtc = DateTime.UtcNow;

            /// <summary>
            /// 入队时间（UTC）- 请求加入调度器队列的时间
            /// </summary>
            public DateTime QueuedTimeUtc;

            /// <summary>
            /// 请求状态
            /// </summary>
            public RequestState State = RequestState.Queued;

            /// <summary>
            /// 实际发送时间（UTC）- 在 RequestSending 事件触发前记录
            /// </summary>
            public DateTime? SendTimeUtc;

            /// <summary>
            /// 构造函数
            /// </summary>
            /// <param name="request">通信请求对象</param>
            public PendingRequest(CommunicationRequest request)
            {
                // 保存通信请求对象
                Request = request;
                PayloadBytes = request.Payload.Length;
            }
        }
    }
}
