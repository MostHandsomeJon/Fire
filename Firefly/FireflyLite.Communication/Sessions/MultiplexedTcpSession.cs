using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Channels;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;

namespace FireflyLite.Communication.Sessions
{
    /// <summary>
    /// Modbus TCP 并发会话
    /// <para>
    /// 不用于 RTU。每连接内事务号不复用；耗尽前应排空并显式重连。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 未知且从未提交的事务可作为主动消息交付
    /// - 已使用事务的迟到/重复响应只丢弃
    /// - 不与 CommunicationSession/其他会话共享 Transport
    /// - 使用事务号空间隔离并发请求
    /// </para>
    /// <para>
    /// 注意事项：
    /// - 事务号 0 保留用于主动消息
    /// - 事务空间耗尽（65535）时需要排空并重连
    /// - 不支持 RTU 协议
    /// </para>
    /// </summary>
    public sealed class MultiplexedTcpSession : IDisposable, ICommunicationSessionDiagnostics, ITransactionSpaceSession
    {
        /// <summary>
        /// 获取诊断信息
        /// </summary>
        /// <returns>会话诊断信息</returns>
        public SessionDiagnostics GetDiagnostics()
        {
            lock (_gate)
            {
                // 返回会话诊断快照
                return new SessionDiagnostics(GetStatus(), pending: _pending.Count, capacity: _capacity,
                    droppedPush: _frames.DroppedPushNotifications, stale: DiscardedStaleResponses,
                    requests: new DispatcherDiagnostics(_accepted, _completed, _rejected, _pending.Count, _capacity,
                        _highWatermark, 0, _totalDurationMs, _maxDurationMs, _completionCounts, _durationBuckets).Requests);
            }
        }

        /// <summary>
        /// 同步锁
        /// </summary>
        private readonly object _gate = new object();

        /// <summary>
        /// 待处理请求字典
        /// <para>按事务号索引的待处理请求</para>
        /// </summary>
        private readonly Dictionary<ushort, Pending> _pending = new Dictionary<ushort, Pending>();
        /// <summary>
        /// 接受的请求数量
        /// </summary>
        private long _accepted;

        /// <summary>
        /// 完成的请求数量
        /// </summary>
        private long _completed;

        /// <summary>
        /// 拒绝的请求数量
        /// </summary>
        private long _rejected;

        /// <summary>
        /// 高水位标记
        /// <para>记录待处理请求数量的最大值</para>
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
        /// 按完成原因分类的完成计数
        /// </summary>
        private readonly long[] _completionCounts = new long[Enum.GetValues(typeof(RequestCompletionReason)).Length];

        /// <summary>
        /// 按持续时间分桶的计数
        /// </summary>
        private readonly long[] _durationBuckets = new long[DurationBuckets.UpperBounds.Length];

        /// <summary>
        /// 事务号使用位图
        /// <para>标记哪些事务号已被使用</para>
        /// </summary>
        private readonly bool[] _used = new bool[65536];
        private int _usedTransactionCount;
        private bool _rotationPaused;
        public TransactionSpaceSnapshot GetTransactionSpace()
        {
            lock (_gate) return new TransactionSpaceSnapshot(65535, _usedTransactionCount, _epoch,
                _rotationPaused, _pending.Count == 0 && _frames.ActiveSendCount == 0, _capacity);
        }
        public void PauseAdmissionForRotation()
        {
            lock (_gate)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(MultiplexedTcpSession));
                _rotationPaused = true;
            }
        }

        /// <summary>当前连接尚未使用的事务号数量；仅为观察快照，不是容量预留。</summary>
        public int RemainingTransactionIds { get { lock (_gate) return 65535 - _usedTransactionCount; } }

        /// <summary>剩余事务号不超过最大并发数时建议宿主暂停准入、排空并重连。不会重放或自动重连。</summary>
        public bool IsTransactionSpaceLow { get { lock (_gate) return 65535 - _usedTransactionCount <= _capacity; } }

        /// <summary>
        /// 底层帧会话，仅由并发会话管理。
        /// </summary>
        private readonly FramedMessageSession _frames;

        /// <summary>
        /// 生命周期信号量
        /// </summary>
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 最大并发请求数
        /// </summary>
        private readonly int _capacity;

        /// <summary>
        /// 连接状态和释放状态
        /// </summary>
        private bool _connecting, _disposed;
        /// <summary>
        /// 会话状态转换
        /// <para>记录生命周期改变时的过渡状态</para>
        /// </summary>
        private SessionState _transition;

        /// <summary>
        /// 获取会话状态
        /// </summary>
        /// <returns>会话状态</returns>
        public SessionStatus GetStatus()
        {
            lock (_gate)
            {
                // 1. 获取帧会话状态
                var status = _frames.GetStatus();

                // 2. 确定会话状态
                var state = _disposed ? (status.State == SessionState.Closed || status.State == SessionState.Faulted ? status.State : SessionState.Closing)
                    : _connecting ? _transition : status.State;

                // 3. 返回会话状态快照
                if (_rotationPaused && state == SessionState.Ready) state = SessionState.Draining;
                return new SessionStatus(state, status.IsTransportConnected, status.ConnectionEpoch,
                    status.RequiresReconnect, false, status.LastError);
            }
        }

        /// <summary>
        /// 获取关闭状态
        /// </summary>
        /// <returns>关闭状态</returns>
        public ShutdownStatus GetShutdownStatus() => _frames.GetShutdownStatus();

        /// <summary>
        /// 释放资源异步（带超时）
        /// </summary>
        /// <param name="timeout">超时时间</param>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task DisposeAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            ShutdownWait.WaitAsync(DisposeAsync, timeout, token, GetShutdownStatus);

        /// <summary>
        /// 丢弃的过期响应计数
        /// </summary>
        private long _staleFrames;

        /// <summary>
        /// 连接代龄
        /// </summary>
        private int _epoch;
        /// <summary>
        /// 只读帧诊断
        /// <para>
        /// 连接、发送和释放必须经由并发会话，不能绕过事务代龄管理。
        /// </para>
        /// </summary>
        public FrameDiagnostics Frames { get; }

        /// <summary>
        /// 帧诊断
        /// <para>
        /// 不暴露底层帧会话生命周期或原始发送入口的诊断视图。
        /// </para>
        /// </summary>
        public sealed class FrameDiagnostics
        {
            /// <summary>
            /// 帧会话实例
            /// </summary>
            private readonly FramedMessageSession _session;

            /// <summary>
            /// 构造函数
            /// </summary>
            /// <param name="session">帧会话实例</param>
            internal FrameDiagnostics(FramedMessageSession session)
            {
                _session = session;
            }

            /// <summary>
            /// 是否已连接
            /// </summary>
            public bool IsConnected => _session.IsConnected;

            /// <summary>
            /// 是否需要重连
            /// </summary>
            public bool RequiresReconnect => _session.RequiresReconnect;

            /// <summary>
            /// 丢弃的推送通知数量
            /// </summary>
            public int DroppedPushNotifications => _session.DroppedPushNotifications;
        }

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected
        {
            get { return _frames.IsConnected; }
        }

        /// <summary>
        /// 是否需要重连
        /// </summary>
        public bool RequiresReconnect
        {
            get { return _frames.RequiresReconnect; }
        }

        /// <summary>
        /// 待处理请求数量
        /// </summary>
        public int PendingRequestCount
        {
            get
            {
                lock (_gate)
                {
                    return _pending.Count;
                }
            }
        }

        /// <summary>
        /// 丢弃的过期响应数量
        /// </summary>
        public long DiscardedStaleResponses
        {
            get { return Interlocked.Read(ref _staleFrames); }
        }

        /// <summary>
        /// 帧接收事件
        /// </summary>
        public event EventHandler<byte[]> FrameReceived
        {
            add { _frames.FrameReceived += value; }
            remove { _frames.FrameReceived -= value; }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="transport">传输层</param>
        /// <param name="maxConcurrentRequests">最大并发请求数</param>
        /// <param name="options">帧会话选项</param>
        /// <param name="pipeline">帧管线</param>
        public MultiplexedTcpSession(ITransport transport, int maxConcurrentRequests = 32,
            FramedSessionOptions options = null, FramePipeline pipeline = null)
        {
            // 1. 验证最大并发请求数
            if (maxConcurrentRequests < 1 || maxConcurrentRequests > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(maxConcurrentRequests));
            }

            // 2. 设置最大并发请求数
            _capacity = maxConcurrentRequests;

            // 3. 创建会话选项快照
            var settings = (options ?? new FramedSessionOptions()).Snapshot();

            // 4. 要求帧不被修改（并发会话需要保持事务号不变）
            settings.RequireUnmodifiedFrames = true;

            // 5. 创建底层帧会话
            _frames = new FramedMessageSession(transport, Extract, settings, pipeline);
            Frames = new FrameDiagnostics(_frames);

            // 6. 设置响应路由器
            _frames.ResponseRouter = Route;

            // 7. 绑定连接故障事件
            _frames.ConnectionFaulted += (error, epoch) => FailAll(error, epoch);
        }

        /// <summary>
        /// 从缓冲区提取帧
        /// </summary>
        /// <param name="buffer">接收缓冲区</param>
        /// <param name="frame">提取的帧</param>
        /// <returns>是否成功提取帧</returns>
        private static bool Extract(List<byte> buffer, out byte[] frame)
        {
            // 使用 Modbus TCP 协议提取响应帧
            return ModbusTcpRequests.TryExtractResponseFrame(buffer, null, out frame);
        }
        /// <summary>
        /// 连接异步
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public async Task ConnectAsync(CancellationToken token = default(CancellationToken))
        {
            // 1. 等待生命周期信号量
            await _lifecycle.WaitAsync(token).ConfigureAwait(false);

            try
            {
                lock (_gate)
                {
                    // 2. 检查对象是否已释放
                    if (_disposed)
                    {
                        throw new ObjectDisposedException(nameof(MultiplexedTcpSession));
                    }

                    // 3. 设置连接状态
                    _connecting = true;
                    _transition = SessionState.Connecting;
                }

                // 4. 失效所有待处理请求
                FailAll(new IOException("并发会话连接正在重建"));

                // 5. 重连帧会话
                await _frames.ReconnectAsync(token).ConfigureAwait(false);

                // 6. 获取连接代龄
                var epoch = _frames.ConnectionEpoch;

                lock (_gate)
                {
                    // 7. 清空事务号使用位图
                    Array.Clear(_used, 0, _used.Length);
                    _usedTransactionCount = 0;
                    _rotationPaused = false;

                    // 8. 更新连接代龄
                    _epoch = epoch;
                }
            }
            finally
            {
                lock (_gate)
                {
                    // 9. 清除连接状态
                    _connecting = false;
                }

                // 10. 释放生命周期信号量
                _lifecycle.Release();
            }
        }
        /// <summary>
        /// 断开连接
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        /// <summary>
        /// 断开连接异步
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public async Task DisconnectAsync(CancellationToken token = default(CancellationToken))
        {
            // 1. 等待生命周期信号量
            await _lifecycle.WaitAsync(token).ConfigureAwait(false);

            try
            {
                lock (_gate)
                {
                    // 2. 检查对象是否已释放
                    if (_disposed)
                    {
                        throw new ObjectDisposedException(nameof(MultiplexedTcpSession));
                    }

                    // 3. 标记正在连接
                    _connecting = true;

                    // 4. 设置过渡状态
                    _transition = SessionState.Disconnecting;
                }

                // 5. 失效所有待处理请求
                FailAll(new IOException("并发会话正在断开"));

                // 6. 断开帧会话
                await _frames.DisconnectAsync(token).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    // 7. 清除正在连接标记
                    _connecting = false;
                }

                // 8. 释放生命周期信号量
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 重建连接并同步事务号空间
        /// <para>
        /// 不重放任何请求。
        /// </para>
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task ReconnectAsync(CancellationToken token = default(CancellationToken)) => ConnectAsync(token);

        public async Task<CommunicationResponse> SendAsync(CommunicationRequest request, CancellationToken token = default(CancellationToken))
        {
            // 步骤1：验证请求参数
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (string.IsNullOrWhiteSpace(request.RequestId) || request.ResponseMatcher == null)
            {
                throw new ArgumentException("必须提供请求ID和匹配器", nameof(request));
            }
            if (request.Timeout.TotalMilliseconds < 1 || request.Timeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(request.Timeout));
            }

            // 步骤2：复制请求以复用编码帧头验证，并复制外部可变输入
            var copy = ModbusTcpRequests.Create(request.Payload, request.RequestId, request.Timeout, request.Priority);
            copy.ResponseMatcher = request.ResponseMatcher;
            copy.ResponseErrorMatcher = request.ResponseErrorMatcher;

            // 步骤3：从事务ID帧头提取事务号
            var id = (ushort)((copy.Payload[0] << 8) | copy.Payload[1]);

            // 步骤4：验证事务号不为0（事务号0保留用于主动消息）
            if (id == 0)
            {
                throw new ArgumentException("并发会话保留事务号0用于主动消息", nameof(request));
            }

            // 步骤5：检查取消令牌
            token.ThrowIfCancellationRequested();

            // 步骤6：创建待处理请求对象
            var pending = new Pending(copy);

            // 步骤7：获取当前连接状态
            var connected = _frames.IsConnected;

            // 步骤8：在锁内检查状态并注册请求
            lock (_gate)
            {
                // 8.1：检查对象是否已释放
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(MultiplexedTcpSession));
                }

                // 8.2：检查是否正在连接或未连接
                if (_rotationPaused || _connecting || !connected)
                {
                    throw new SessionUnavailableException(GetStatus());
                }

                // 8.3：检查是否超过最大并发请求数
                if (_pending.Count >= _capacity)
                {
                    _rejected++;
                    throw new RequestQueueFullException(_capacity);
                }

                // 8.4：检查事务号是否已被使用
                if (_used[id])
                {
                    throw new InvalidOperationException("当前连接已使用此事务号，请重新编码；事务空间耗尽时排空并重连");
                }

                // 8.5：检查请求ID是否重复
                foreach (var active in _pending.Values)
                {
                    if (active.Request.RequestId == copy.RequestId)
                    {
                        throw new InvalidOperationException("请求ID重复");
                    }
                }

                // 8.6：标记事务号为已使用
                _used[id] = true;
                _usedTransactionCount++;

                // 8.7：将请求添加到待处理字典
                _pending.Add(id, pending);
                pending.ConnectionEpoch = _epoch;
                pending.Watch.Restart();
                _accepted++;
                _highWatermark = Math.Max(_highWatermark, _pending.Count);
            }

            // 步骤9：设置超时和取消令牌
            using (var deadline = new CancellationTokenSource(copy.Timeout))
            using (deadline.Token.Register(() => Complete(id, pending, RequestCompletionReason.Timeout)))
            using (token.Register(() => Complete(id, pending, RequestCompletionReason.Cancelled)))
            {
                try
                {
                    // 步骤10：如果请求尚未完成，则发送
                    bool beginSend;
                    lock (_gate)
                    {
                        Pending registered;
                        beginSend = _pending.TryGetValue(id, out registered) && ReferenceEquals(registered, pending)
                            && !token.IsCancellationRequested;
                    }
                    if (beginSend)
                    {
                        // 10.2：创建链接的取消令牌
                        using (var sendToken = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token))
                        {
                            // 10.3：计算剩余超时时间
                            var remaining = copy.Timeout - pending.Watch.Elapsed;

                            // 10.4：如果已超时，则完成请求
                            if (remaining.TotalMilliseconds < 1)
                            {
                                Complete(id, pending, RequestCompletionReason.Timeout);
                            }
                            else
                            {
                                // 10.5：发送帧数据
                                await _frames.SendInEpochAsync(copy.Payload, remaining, sendToken.Token, pending.ConnectionEpoch,
                                    () => MarkFrameAdmitted(id, pending, sendToken.Token)).ConfigureAwait(false);
                            }
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // 步骤11：处理操作取消异常
                    Complete(id, pending, token.IsCancellationRequested ? RequestCompletionReason.Cancelled : RequestCompletionReason.Timeout);
                }
                catch (TimeoutException ex)
                {
                    // 步骤12：处理超时异常
                    Complete(id, pending, RequestCompletionReason.Timeout, error: ex);
                }
                catch (Exception ex)
                {
                    // 只有尚未取得帧许可的预算拒绝可证明未发送；管线转发后抛同类异常不能降为本地拒绝。
                    bool localBudgetRejection;
                    lock (_gate) localBudgetRejection = !pending.SentAtUtc.HasValue && ex is PayloadBudgetExceededException;
                    Complete(id, pending, localBudgetRejection ? RequestCompletionReason.AdmissionRejected :
                        ex is ConnectionEpochExpiredException ? RequestCompletionReason.ConnectionLost : RequestCompletionReason.SendError, error: ex);
                }

                // 步骤14：等待请求完成
                var result = await pending.Completion.Task.ConfigureAwait(false);

                // 步骤15：再次检查取消令牌
                if (token.IsCancellationRequested)
                    throw new RequestCanceledException(result.MayHaveBeenSent, result.HasValidatedResponse, token);

                // 步骤16：返回结果
                return result;
            }
        }

        private void MarkFrameAdmitted(ushort id, Pending pending, CancellationToken token)
        {
            lock (_gate)
            {
                token.ThrowIfCancellationRequested();
                Pending current;
                if (_connecting || pending.ConnectionEpoch != _epoch || !_pending.TryGetValue(id, out current) || !ReferenceEquals(current, pending))
                    throw new OperationCanceledException("请求在帧准入前已经结束，禁止开始管线发送");
                pending.SentAtUtc = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// 响应路由器
        /// <para>
        /// 将接收到的帧路由到对应的待处理请求，或交付给主动消息处理器。
        /// </para>
        /// </summary>
        /// <param name="frame">接收到的帧</param>
        /// <param name="epoch">连接代龄</param>
        /// <returns>
        /// true 表示已处理（交付给待处理请求或丢弃），
        /// false 表示未处理（交付给主动消息处理器）
        /// </returns>
        private bool Route(byte[] frame, int epoch)
        {
            // 步骤1：从事务ID帧头提取事务号
            var id = (ushort)((frame[0] << 8) | frame[1]);
            Pending pending;

            // 步骤2：在锁内检查状态并查找待处理请求
            lock (_gate)
            {
                // 2.1：检查是否正在连接或代龄不匹配（表示响应来自旧连接）
                if (_connecting || epoch != _epoch)
                {
                    // 2.2：增加过期响应计数
                    Interlocked.Increment(ref _staleFrames);

                    // 2.3：返回true表示已处理（丢弃）
                    return true;
                }

                // 2.4：尝试从待处理字典中查找请求
                if (!_pending.TryGetValue(id, out pending))
                {
                    // 2.5：如果事务号未被使用，可能是主动消息
                    if (!_used[id])
                    {
                        // 2.6：返回false表示未处理（交付给主动消息处理器）
                        return false;
                    }

                    // 2.7：事务号已被使用但请求已完成，这是重复响应
                    Interlocked.Increment(ref _staleFrames);

                    // 2.8：返回true表示已处理（丢弃）
                    return true;
                }
            }

            // 步骤3：尝试匹配响应
            try
            {
                // 3.1：检查错误匹配器
                var error = pending.Request.ResponseErrorMatcher?.Invoke((byte[])frame.Clone());
                if (error != null)
                {
                    // 3.2：如果匹配到错误，标记为协议错误
                    Complete(id, pending, RequestCompletionReason.ProtocolError, frame, error);
                }
                else if (pending.Request.ResponseMatcher((byte[])frame.Clone()))
                {
                    // 3.3：如果匹配成功，标记为成功
                    Complete(id, pending, RequestCompletionReason.Success, frame);
                }
            }
            catch (Exception ex)
            {
                // 步骤4：处理匹配过程中的异常
                Complete(id, pending, RequestCompletionReason.DecodeError, error: ex);
            }

            // 步骤5：返回true表示已处理
            return true;
        }

        /// <summary>
        /// 完成请求
        /// <para>
        /// 从待处理字典中移除请求，并设置完成结果。
        /// </para>
        /// </summary>
        /// <param name="id">事务号</param>
        /// <param name="pending">待处理请求</param>
        /// <param name="reason">完成原因</param>
        /// <param name="data">响应数据</param>
        /// <param name="error">错误信息</param>
        private void Complete(ushort id, Pending pending, RequestCompletionReason reason, byte[] data = null, Exception error = null)
        {
            lock (_gate)
            {
                // 1. 检查请求是否仍在待处理字典中
                Pending registered;
                if (!_pending.TryGetValue(id, out registered) || !ReferenceEquals(registered, pending))
                {
                    return;
                }

                // 2. 从待处理字典中移除请求
                _pending.Remove(id);
                _completed++;
                _completionCounts[(int)reason]++;
                var elapsedMs = pending.Watch.Elapsed.TotalMilliseconds;
                _totalDurationMs += elapsedMs;
                _maxDurationMs = Math.Max(_maxDurationMs, elapsedMs);
                DurationBuckets.Record(_durationBuckets, elapsedMs);
            }

            // 3. 设置请求完成结果
            pending.Completion.TrySetResult(new CommunicationResponse
            {
                RequestId = pending.Request.RequestId,
                IsSuccess = reason == RequestCompletionReason.Success,
                CompletionReason = reason,
                Data = data == null ? null : (byte[])data.Clone(),
                Error = error,
                QueuedTimeUtc = pending.QueuedAtUtc,
                SendTimeUtc = pending.SentAtUtc,
                CompletedTimeUtc = DateTime.UtcNow
            });
        }
        /// <summary>
        /// 失效所有待处理请求
        /// <para>
        /// 将所有待处理请求标记为失败，通常在连接故障或释放时调用。
        /// </para>
        /// </summary>
        /// <param name="error">错误信息</param>
        private void FailAll(Exception error, int? failedEpoch = null)
        {
            // 1. 复制备份待处理请求快照（避免在锁内调用 Complete）
            KeyValuePair<ushort, Pending>[] snapshot;
            bool ownerDisposed;
            lock (_gate)
            {
                // 底层 socket/流断线也可能抛 ObjectDisposedException，不能据异常类型猜测会话已释放。
                // 只有所有者真实进入释放状态才报告 DispatcherClosed，其余链路故障仍是 ConnectionLost。
                ownerDisposed = _disposed;
                snapshot = new KeyValuePair<ushort, Pending>[_pending.Count];
                ((ICollection<KeyValuePair<ushort, Pending>>)_pending).CopyTo(snapshot, 0);
            }

            // 2. 遍历所有待处理请求，标记为失败
            foreach (var item in snapshot)
            {
                // 连接故障只终结该代请求；显式断开/释放没有代龄限制，仍清理全部请求。
                if (failedEpoch.HasValue && item.Value.ConnectionEpoch != failedEpoch.Value) continue;
                Complete(item.Key, item.Value, ownerDisposed ? RequestCompletionReason.DispatcherClosed
                    : RequestCompletionReason.ConnectionLost, error: error);
            }
        }
        /// <summary>
        /// 释放资源
        /// <para>
        /// 失效所有待处理请求并释放帧会话。
        /// </para>
        /// </summary>
        public void Dispose()
        {
            lock (_gate)
            {
                // 1. 检查是否已释放
                if (_disposed)
                {
                    return;
                }

                // 2. 标记为已释放
                _disposed = true;
            }

            // 3. 失效所有待处理请求
            FailAll(new ObjectDisposedException(nameof(MultiplexedTcpSession)));

            // 4. 释放帧会话
            _frames.Dispose();
        }

        /// <summary>
        /// 释放资源异步
        /// </summary>
        /// <returns>异步任务</returns>
        public Task DisposeAsync()
        {
            lock (_gate)
            {
                // 1. 标记为已释放
                _disposed = true;
            }

            // 2. 失效所有待处理请求
            FailAll(new ObjectDisposedException(nameof(MultiplexedTcpSession)));

            // 3. 释放帧会话
            return _frames.DisposeAsync();
        }
        /// <summary>
        /// 待处理请求
        /// <para>
        /// 跟踪正在等待响应的Modbus TCP请求。
        /// </para>
        /// </summary>
        private sealed class Pending
        {
            public int ConnectionEpoch;
            /// <summary>
            /// 通信请求
            /// </summary>
            public readonly CommunicationRequest Request;

            /// <summary>
            /// 请求入队时间（UTC）
            /// </summary>
            public readonly DateTime QueuedAtUtc = DateTime.UtcNow;

            /// <summary>
            /// 请求计时器
            /// <para>用于跟踪请求的等待时间</para>
            /// </summary>
            public readonly Stopwatch Watch = Stopwatch.StartNew();

            /// <summary>
            /// 请求发送时间（UTC）
            /// </summary>
            public DateTime? SentAtUtc;

            /// <summary>
            /// 请求完成信号
            /// <para>用于在收到响应或超时时通知等待者</para>
            /// </summary>
            public readonly TaskCompletionSource<CommunicationResponse> Completion =
                new TaskCompletionSource<CommunicationResponse>(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>
            /// 构造函数
            /// </summary>
            /// <param name="request">通信请求</param>
            public Pending(CommunicationRequest request)
            {
                Request = request;
            }
        }
    }
}
