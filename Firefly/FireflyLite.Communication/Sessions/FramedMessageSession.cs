using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Channels;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Sessions
{
    /// <summary>
    /// 帧会话选项
    /// <para>配置帧会话的各种参数</para>
    /// </summary>
    public sealed class FramedSessionOptions
    {
        /// <summary>
        /// 最大缓冲区字节数
        /// </summary>
        public int MaxBufferBytes { get; set; } = 65536;
        /// <summary>同时持有的主动发送数量，含管线等待和尚未退出的驱动写入。</summary>
        public int MaxPendingSends { get; set; } = 128;
        /// <summary>发送保留字节硬上限；按输入双份加输出/驱动最大双份预留，扩帧无需超额后再申请。</summary>
        public long MaxPendingSendBytes { get; set; } = 16L * 1024 * 1024;

        /// <summary>
        /// 输入队列容量
        /// </summary>
        public int InputQueueCapacity { get; set; } = 128;

        /// <summary>
        /// 推送队列容量
        /// </summary>
        public int PushQueueCapacity { get; set; } = 128;

        /// <summary>
        /// 帧组装超时
        /// </summary>
        public TimeSpan FrameAssemblyTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>
        /// 是否保持传输层打开
        /// </summary>
        public bool LeaveTransportOpen { get; set; }

        /// <summary>
        /// 是否要求帧不被修改
        /// </summary>
        public bool RequireUnmodifiedFrames { get; set; }

        /// <summary>
        /// 创建选项快照
        /// </summary>
        internal FramedSessionOptions Snapshot()
        {
            // 1. 验证缓冲区、队列容量和超时时间
            if (MaxBufferBytes < 1 || InputQueueCapacity < 1 || PushQueueCapacity < 1 || MaxPendingSends < 1 || MaxPendingSendBytes < 1 ||
                FrameAssemblyTimeout.TotalMilliseconds < 1 || FrameAssemblyTimeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(FramedSessionOptions));
            }

            // 2. 创建选项快照（使用 MemberwiseClone 浅拷贝）
            return (FramedSessionOptions)MemberwiseClone();
        }
    }

    /// <summary>与请求调度独立的主动消息会话。完整帧经管线处理，用户推送回调由独立有界队列交付。</summary>
    public sealed class FramedMessageSession : IDisposable, ICommunicationSessionDiagnostics
    {
        public SessionDiagnostics GetDiagnostics() =>
            new SessionDiagnostics(GetStatus(), droppedPush: DroppedPushNotifications);

        /// <summary>
        /// 帧提取器委托
        /// <para>
        /// 从接收缓冲区中提取完整的协议帧。
        /// </para>
        /// </summary>
        /// <param name="buffer">接收缓冲区（会修改）</param>
        /// <param name="frame">提取出的完整帧</param>
        /// <returns>成功提取返回 true，否则返回 false</returns>
        public delegate bool FrameExtractor(List<byte> buffer, out byte[] frame);

        /// <summary>
        /// 同步锁
        /// <para>用于保护所有共享状态的线程安全</para>
        /// </summary>
        // 保留已绑定身份：驱动断开时 CurrentId 会清空，但当前连接的首个故障仍须生效。
        private Guid _sourceConnectionId;
        private readonly object _gate = new object();

        /// <summary>
        /// 生命周期信号量
        /// <para>用于序列化连接和断开操作</para>
        /// </summary>
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 传输层
        /// </summary>
        private readonly ITransport _transport;

        /// <summary>
        /// 帧提取器
        /// </summary>
        private readonly FrameExtractor _extract;

        /// <summary>
        /// 会话选项
        /// </summary>
        private readonly FramedSessionOptions _options;

        /// <summary>
        /// 接收缓冲区
        /// </summary>
        private readonly List<byte> _buffer = new List<byte>();

        /// <summary>
        /// 输入队列和推送队列
        /// </summary>
        private readonly BlockingCollection<Work> _input, _push;

        /// <summary>
        /// 停止令牌源
        /// </summary>
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();

        /// <summary>
        /// 连接停止令牌源
        /// <para>用于取消属于特定连接的发送操作</para>
        /// </summary>
        private CancellationTokenSource _connectionStop = new CancellationTokenSource();

        /// <summary>
        /// 输入和推送工作线程
        /// </summary>
        private readonly Task _inputWorker, _pushWorker;

        /// <summary>
        /// 部分帧计时器
        /// </summary>
        private Timer _timer;

        /// <summary>
        /// 部分帧计时器
        /// </summary>
        private Stopwatch _partial;

        /// <summary>
        /// 连接代龄和丢弃计数
        /// </summary>
        private int _epoch, _droppedPush;
        private int _activeSendCount;
        // 请求结果已取消不等于驱动退出；事务轮换须等待真实发送管线也排空。
        private long _reservedSendBytes, _sendBudgetRejections;
        public long ReservedSendBytes { get { lock (_gate) return _reservedSendBytes; } }
        public long SendBudgetRejections { get { lock (_gate) return _sendBudgetRejections; } }
        internal int ActiveSendCount => Volatile.Read(ref _activeSendCount);

        /// <summary>
        /// 接受状态、无效状态和释放状态
        /// </summary>
        private bool _accepting, _invalid, _disposed;

        /// <summary>
        /// 释放任务
        /// </summary>
        private Task _disposeTask;

        /// <summary>
        /// 最后一次错误
        /// </summary>
        private Exception _lastError;

        /// <summary>
        /// 回调所有者（线程静态）
        /// <para>用于检测回调是否在会话内进行</para>
        /// </summary>
        [ThreadStatic] private static FramedMessageSession _callbackOwner;

        /// <summary>
        /// 响应路由器
        /// <para>
        /// 用于判断响应帧是否应路由到接收队列，或交由上层处理。
        /// </para>
        /// </summary>
        internal Func<byte[], int, bool> ResponseRouter { get; set; }

        /// <summary>
        /// 连接代次
        /// <para>每次重连后递增，用于区分不同连接的生命周期</para>
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>_epoch 在重连时被修改（连接循环）</item>
        /// <item>int 类型虽然是原子的，但 lock 保证内存可见性</item>
        /// <item>没有 lock 可能读到过期的值（缓存一致性问题）</item>
        /// </list>
        /// <para>用途：</para>
        /// <list type="bullet">
        /// <item>用于判断响应帧是否属于当前连接（如果响应的 epoch 小于当前 epoch，说明是旧连接的迟响应）</item>
        /// <item>防止旧连接的响应被误认为是新连接的响应</item>
        /// <item>与 ResponseRouter 配合使用，实现响应帧的正确路由</item>
        /// </list>
        /// </remarks>
        internal int ConnectionEpoch { get { lock (_gate) return _epoch; } }

        /// <summary>
        /// 连接故障事件
        /// <para>
        /// 当连接发生故障时触发，通知订阅者连接已失效。
        /// </para>
        /// </summary>
        internal event Action<Exception, int> ConnectionFaulted;
        public FramePipeline Pipeline { get; }
        private readonly ShutdownTracker _shutdownProgress = new ShutdownTracker();
        private bool _lifecycleChanging;
        private SessionState _transition;
        public ShutdownStatus GetShutdownStatus()
        {
            var status = _shutdownProgress.GetStatus();
            if (status.Stage == "WaitingForFrameWorkers")
                _shutdownProgress.Report(status.Stage, (_inputWorker.IsCompleted ? 0 : 1) + (_pushWorker.IsCompleted ? 0 : 1));
            return _shutdownProgress.GetStatus();
        }
        public Task DisposeAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            ShutdownWait.WaitAsync(DisposeAsync, timeout, token, GetShutdownStatus);
        public SessionStatus GetStatus()
        {
            lock (_gate)
            {
                bool connected = _transport.IsConnected;
                var shutdown = _shutdownProgress.GetStatus();
                var state = _disposed ? (shutdown.IsCompleted ? SessionState.Closed : shutdown.Error != null ? SessionState.Faulted : SessionState.Closing)
                    : _lifecycleChanging ? _transition : _invalid ? SessionState.ReconnectRequired
                    : _accepting && connected ? SessionState.Ready : SessionState.Disconnected;
                return new SessionStatus(state, connected, _epoch, _invalid, false, shutdown.Error ?? _lastError?.Message);
            }
        }

        /// <summary>
        /// 是否需要重连
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>_invalid 在连接故障时被设置为 true</item>
        /// <item>bool 类型虽然是原子的，但 lock 保证内存可见性</item>
        /// <item>没有 lock 可能读到过期的值</item>
        /// </list>
        /// <para>用途：</para>
        /// <list type="bullet">
        /// <item>上层可以通过此属性判断是否需要触发重连逻辑</item>
        /// <item>返回 true 表示连接已失效，需要重新建立连接</item>
        /// <item>重连成功后 _invalid 会被重置为 false</item>
        /// </list>
        /// </remarks>
        public bool RequiresReconnect { get { lock (_gate) return _invalid; } }

        /// <summary>
        /// 是否已连接
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>需要同时读取 _disposed、_accepting、_invalid、_transport.IsConnected 四个状态</item>
        /// <item>如果没有锁，可能在读取过程中某个状态被修改，导致不一致的判断</item>
        /// <item>例如：读到 _accepting = true 但紧接着 _invalid 被设置为 true，返回结果不准确</item>
        /// </list>
        /// <para>连接条件：</para>
        /// <list type="bullet">
        /// <item>!_disposed - 对象未释放</item>
        /// <item>_accepting - 正在接受连接（TCP 连接已建立）</item>
        /// <item>!_invalid - 连接未失效（未发生故障）</item>
        /// <item>_transport.IsConnected - 底层传输层已连接</item>
        /// </list>
        /// <para>注意：</para>
        /// <list type="bullet">
        /// <item>这是一个瞬间状态，返回后可能立即变为 false</item>
        /// <item>不应依赖此值做长期决策，应该订阅 ConnectionFaulted 事件</item>
        /// </list>
        /// </remarks>
        public bool IsConnected { get { lock (_gate) return !_disposed && _accepting && !_invalid && _transport.IsConnected; } }

        /// <summary>
        /// 最后一次错误
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>_lastError 在异常捕获时被修改</item>
        /// <item>读取 Exception 引用需要保证引用的稳定性</item>
        /// <item>没有 lock 可能读到 null 或部分构造的异常对象</item>
        /// </list>
        /// <para>注意：</para>
        /// <list type="bullet">
        /// <item>返回的是 Exception 引用，不是副本</item>
        /// <item>调用方不应修改返回的异常对象</item>
        /// <item>如果没有错误，返回 null</item>
        /// </list>
        /// </remarks>
        public Exception LastError { get { lock (_gate) return _lastError; } }

        /// <summary>
        /// 丢弃的推送通知数量
        /// </summary>
        public int DroppedPushNotifications => Volatile.Read(ref _droppedPush);
        public event EventHandler<byte[]> FrameReceived;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="transport">传输层</param>
        /// <param name="extractor">帧提取器</param>
        /// <param name="options">会话选项</param>
        /// <param name="pipeline">帧管线</param>
        public FramedMessageSession(ITransport transport, FrameExtractor extractor, FramedSessionOptions options = null,
            FramePipeline pipeline = null)
        {
            // 1. 参数验证：传输层不能为空
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));

            // 2. 参数验证：帧提取器不能为空
            _extract = extractor ?? throw new ArgumentNullException(nameof(extractor));

            // 3. 设置会话选项（创建快照避免修改）
            _options = (options ?? new FramedSessionOptions()).Snapshot();

            // 4. 设置帧管线（默认创建新管线）
            Pipeline = pipeline ?? new FramePipeline();

            // 5. 初始化输入队列
            _input = new BlockingCollection<Work>(_options.InputQueueCapacity);

            // 6. 初始化推送队列
            _push = new BlockingCollection<Work>(_options.PushQueueCapacity);

            // 7. 绑定传输层数据接收事件
            // 内置传输优先走带来源身份的事件；旧自定义驱动须自行保证重连前排空旧回调。
            if (_transport is IConnectionScopedTransport scoped) scoped.ConnectionDataReceived += OnConnectionData;
            else _transport.DataReceived += OnData;

            // 8. 绑定传输层错误事件
            _sourceConnectionId = (_transport as IConnectionScopedTransport)?.ConnectionId ?? Guid.Empty;
            _transport.ErrorOccurred += OnError;

            // 9. 启动输入处理工作线程
            _inputWorker = Task.Run(ProcessInputAsync);

            // 10. 启动推送交付工作线程
            _pushWorker = Task.Run(DeliverPush);
        }

        /// <summary>
        /// 连接异步
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task ConnectAsync(CancellationToken token = default(CancellationToken)) => ConnectCoreAsync(false, token);

        /// <summary>
        /// 重连异步
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task ReconnectAsync(CancellationToken token = default(CancellationToken)) => ConnectCoreAsync(true, token);

        /// <summary>
        /// 连接核心逻辑
        /// <para>
        /// 建立传输层连接，启动帧管线，初始化连接状态。
        /// </para>
        /// </summary>
        /// <param name="force">是否强制重连</param>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        private async Task ConnectCoreAsync(bool force, CancellationToken token)
        {
            // 1. 等待生命周期信号量（序列化连接和断开操作）
            await _lifecycle.WaitAsync(token).ConfigureAwait(false);

            try
            {
                lock (_gate)
                {
                    // 2. 检查对象是否已释放
                    if (_disposed)
                    {
                        throw new ObjectDisposedException(nameof(FramedMessageSession));
                    }

                    // 3. 如果不是强制重连且已连接，直接返回
                    if (!force && _accepting && !_invalid && _transport.IsConnected)
                    {
                        return;
                    }
                    _lifecycleChanging = true; _transition = SessionState.Connecting;
                }

                // 4. 失效当前连接
                Fail(new IOException("连接会话正在重建"));

                // 5. 断开传输层
                await _transport.DisconnectAsync(token).ConfigureAwait(false);

                // 6. 启动帧管线
                await Pipeline.StartAsync(token).ConfigureAwait(false);

                lock (_gate)
                {
                    // 7. 递增连接代龄
                    _epoch++;

                    // 8. 创建新的连接停止令牌源
                    _connectionStop = new CancellationTokenSource();

                    // 9. 重置无效状态和错误
                    _invalid = false;
                    _lastError = null;

                    // 10. 设置为接受状态
                    _accepting = true;
                }

                // 11. 连接传输层
                try
                {
                    await _transport.ConnectAsync(token).ConfigureAwait(false);
                    lock (_gate) _sourceConnectionId = (_transport as IConnectionScopedTransport)?.ConnectionId ?? Guid.Empty;
                }
                catch (Exception ex) { Fail(ex); throw; }
            }
            finally
            {
                // 12. 释放生命周期信号量
                lock (_gate) _lifecycleChanging = false;
                _lifecycle.Release();
            }
        }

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
                    if (_disposed) throw new ObjectDisposedException(nameof(FramedMessageSession));
                    _lifecycleChanging = true; _transition = SessionState.Disconnecting;
                }
                // 2. 失效当前连接
                Fail(new IOException("会话主动断开"));

                // 3. 断开传输层
                await _transport.DisconnectAsync(token).ConfigureAwait(false);
            }
            finally
            {
                // 4. 释放生命周期信号量
                lock (_gate) _lifecycleChanging = false;
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 发送帧异步
        /// <para>
        /// 通过帧管线处理出站帧，并发送到传输层。
        /// </para>
        /// </summary>
        /// <param name="frame">要发送的帧</param>
        /// <param name="timeout">超时时间</param>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task SendAsync(byte[] frame, TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            SendCoreAsync(frame, timeout, token, null, null);

        // 请求所有者在准入时捕获连接代龄，不能在这里重新绑定到重连后的连接。
        internal Task SendInEpochAsync(byte[] frame, TimeSpan timeout, CancellationToken token, int expectedEpoch, Action onAdmitted) =>
            SendCoreAsync(frame, timeout, token, expectedEpoch, onAdmitted);

        private async Task SendCoreAsync(byte[] frame, TimeSpan timeout, CancellationToken token, int? expectedEpoch, Action onAdmitted)
        {
            // 1. 验证帧不为空
            if (frame == null || frame.Length == 0)
            {
                throw new ArgumentException("帧不能为空", nameof(frame));
            }

            if (frame.Length > _options.MaxBufferBytes) throw new PayloadBudgetExceededException(frame.Length, _options.MaxBufferBytes);

            // 2. 验证超时参数
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout));
            }

            long reservation = 2L * frame.Length + 2L * _options.MaxBufferBytes;
            int epoch;
            CancellationToken connectionToken;
            lock (_gate)
            {
                // 3. 检查对象是否已释放
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(FramedMessageSession));
                }

                if (expectedEpoch.HasValue && expectedEpoch.Value != _epoch)
                    throw new ConnectionEpochExpiredException(expectedEpoch.Value, _epoch);

                // 4. 检查连接状态
                if (!_accepting || _invalid || _lifecycleChanging || !_transport.IsConnected)
                {
                    throw new SessionUnavailableException(GetStatus());
                }

                // 5. 获取当前连接代龄和连接停止令牌
                epoch = _epoch;
                connectionToken = _connectionStop.Token;
                // 在任何会话/管线副本产生之前准入；自定义处理器内部额外分配不属于本预算。
                if (_activeSendCount >= _options.MaxPendingSends || reservation > _options.MaxPendingSendBytes - _reservedSendBytes)
                {
                    _sendBudgetRejections++;
                    throw new PayloadBudgetExceededException(reservation, _options.MaxPendingSendBytes - _reservedSendBytes);
                }
                _reservedSendBytes += reservation;
                Interlocked.Increment(ref _activeSendCount);
            }

            try
            {
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token, _stop.Token, connectionToken))
                {
                    // 6. 设置超时
                    deadline.CancelAfter(timeout);
                    var watch = Stopwatch.StartNew();
                    try
                    {
                        // 准入交接也处于取消/超时归因范围内，不能把内部期限伪装成调用方取消。
                        deadline.Token.ThrowIfCancellationRequested();
                        // 在额度准入成功后、进入任何自定义管线之前交付许可；回调不在帧状态锁内运行。
                        // 本地预算拒绝从未触发许可，管线转发后再抛异常则继续按可能已发送处理。
                        onAdmitted?.Invoke();
                        var original = (byte[])frame.Clone();
                        // 7. 通过帧管线处理出站帧
                        await Pipeline.ProcessAsync(frame, FrameDirection.Outbound, async (bytes, ct) =>
                        {
                            // 7.1 检查取消令牌
                            ct.ThrowIfCancellationRequested();

                            lock (_gate)
                            {
                                // 7.2 检查连接代龄和状态
                                if (epoch != _epoch || !_accepting || _invalid)
                                {
                                    throw new IOException("发送所属连接已失效");
                                }
                            }

                            // 7.3 验证帧不为空
                            if (bytes.Length == 0)
                            {
                                throw new InvalidOperationException("发送管线不能输出空帧");
                            }

                            if (bytes.Length > _options.MaxBufferBytes)
                                throw new PayloadBudgetExceededException(bytes.Length, _options.MaxBufferBytes);

                            // 7.4 如果要求帧不被修改，验证帧未被修改
                            if (_options.RequireUnmodifiedFrames && !bytes.SequenceEqual(original))
                            {
                                throw new InvalidOperationException("关联协议管线不能改写报文或事务号");
                            }

                            // 7.5 计算剩余超时时间
                            var remaining = timeout - watch.Elapsed;
                            if (remaining.TotalMilliseconds < 1)
                            {
                                throw new TimeoutException("帧发送预算已耗尽");
                            }

                            // 7.6 发送数据到传输层
                            var timed = _transport as ITimedTransport;
                            if (timed != null)
                            {
                                await timed.SendAsync(bytes, remaining, ct).ConfigureAwait(false);
                            }
                            else
                            {
                                await _transport.SendAsync(bytes, ct).ConfigureAwait(false);
                            }

                            // 7.7 非抢占式驱动可能在预算后返回；这不是未发送的证明
                            ct.ThrowIfCancellationRequested();
                        }, deadline.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (connectionToken.IsCancellationRequested && !token.IsCancellationRequested && !_stop.IsCancellationRequested)
                    {
                        // 8. 连接已失效，禁止在新连接上继续旧发送
                        throw new IOException("发送所属连接已失效，禁止在新连接上继续旧发送");
                    }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested && !_stop.IsCancellationRequested)
                    {
                        // 9. 超时
                        throw new TimeoutException("帧发送超时，发送结果可能未知");
                    }
                }
            }
            finally
            {
                // 取消通知不能证明驱动已退出；只有真实 await 链结束才释放容量。
                lock (_gate) { _reservedSendBytes -= reservation; Interlocked.Decrement(ref _activeSendCount); }
            }
        }

        /// <summary>
        /// 数据接收事件处理器
        /// <para>
        /// 从传输层接收数据，提取完整帧，并添加到输入队列。
        /// </para>
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="bytes">接收到的数据</param>
        private void OnConnectionData(object sender, ConnectionDataReceivedEventArgs e) => ReceiveFromConnection(sender, e.Data, e.ConnectionId);

        private void OnData(object sender, byte[] bytes) => ReceiveFromConnection(sender, bytes, null);

        private void ReceiveFromConnection(object sender, byte[] bytes, Guid? sourceConnection)
        {
            // 1. 验证数据
            if (bytes == null || bytes.Length == 0)
            {
                return;
            }

            Exception error = null;
            int epoch;

            lock (_gate)
            {
                // 先核对原始连接身份，再标注会话代龄；否则迟到回调可能错误归属于新连接。
                if (sourceConnection.HasValue &&
                    sourceConnection.Value != ((IConnectionScopedTransport)_transport).ConnectionId) return;

                // 2. 获取当前连接代龄
                epoch = _epoch;

                // 3. 检查是否已释放或连接无效
                if (_disposed || !_accepting || _invalid)
                {
                    return;
                }

                try
                {
                    // 4. 检查缓冲区容量
                    if (bytes.Length > _options.MaxBufferBytes - _buffer.Count)
                    {
                        throw new IOException("主动消息接收缓冲溢出");
                    }

                    // 5. 将数据添加到缓冲区
                    _buffer.AddRange(bytes);

                    // 6. 循环提取完整帧
                    while (_buffer.Count > 0)
                    {
                        var before = _buffer.Count;
                        byte[] frame;

                        // 6.1 尝试提取帧
                        if (!_extract(_buffer, out frame))
                        {
                            break;
                        }

                        // 6.2 验证帧有效性
                        if (frame == null || frame.Length == 0 || _buffer.Count >= before)
                        {
                            throw new IOException("拆帧器未消费有效帧");
                        }

                        // 6.3 将帧添加到输入队列
                        if (!_input.TryAdd(new Work(epoch, (byte[])frame.Clone())))
                        {
                            throw new IOException("入站帧管线队列已满");
                        }

                        // 6.4 剩余半帧属于下一帧，重新计时
                        ResetPartial();
                    }

                    // 7. 如果缓冲区为空，重置部分帧计时器
                    if (_buffer.Count == 0)
                    {
                        ResetPartial();
                    }
                    // 8. 如果有剩余数据且未启动计时器，启动部分帧计时器
                    else if (_partial == null)
                    {
                        StartPartial(epoch);
                    }
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            }

            // 9. 如果发生错误，标记连接失败
            if (error != null)
            {
                Fail(error, epoch);
            }
        }

        /// <summary>
        /// 启动部分帧计时器
        /// <para>
        /// 启动一个计时器，用于检测帧组装超时。
        /// </para>
        /// </summary>
        /// <param name="epoch">连接代龄</param>
        private void StartPartial(int epoch)
        {
            // 1. 启动部分帧计时器（用于检测帧组装超时）
            var watch = _partial = Stopwatch.StartNew();

            // 2. 创建部分帧超时计时器
            _timer = new Timer(_ =>
            {
                try
                {
                    lock (_gate)
                    {
                        // 2.1 检查是否已释放、代龄是否匹配、计时器是否匹配
                        if (_disposed || _epoch != epoch || !ReferenceEquals(_partial, watch))
                        {
                            return;
                        }

                        // 2.2 计算剩余等待时间
                        var remaining = _options.FrameAssemblyTimeout - watch.Elapsed;

                        // 2.3 如果还有剩余时间，重置计时器
                        if (remaining > TimeSpan.Zero)
                        {
                            _timer.Change((int)Math.Ceiling(remaining.TotalMilliseconds), Timeout.Infinite);
                            return;
                        }
                    }

                    // 2.4 超时，标记连接失败
                    Fail(new IOException("主动消息半帧期限已到"), epoch, watch);
                }
                catch (Exception ex) { Debug.WriteLine(ex); }
            }, null, (int)Math.Ceiling(_options.FrameAssemblyTimeout.TotalMilliseconds), Timeout.Infinite);
        }
        /// <summary>
        /// 重置部分帧计时器
        /// <para>
        /// 停止并释放部分帧超时计时器。
        /// </para>
        /// </summary>
        private void ResetPartial()
        {
            // 1. 释放部分帧计时器
            _timer?.Dispose();

            // 2. 清空计时器引用
            _timer = null;

            // 3. 清空部分帧计时器引用
            _partial = null;
        }
        /// <summary>
        /// 错误事件处理器
        /// <para>
        /// 从传输层接收错误事件，并标记连接失败。
        /// </para>
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="error">传输层错误信息</param>
        // 只能使用产生错误时的身份；不得把延迟通知归属到交付时的新连接。
        private bool OwnsError(TransportErrorEventArgs error)
        {
            if (!error.SourceConnectionId.HasValue) return true; // 兼容第三方旧驱动，其回调排空仍由实现者保证。
            var source = error.SourceConnectionId.Value;
            var current = (_transport as IConnectionScopedTransport)?.ConnectionId ?? Guid.Empty;
            return source != Guid.Empty && source == _sourceConnectionId && (current == Guid.Empty || source == current);
        }

        private void OnError(object sender, TransportErrorEventArgs error)
        {
            int epoch;
            lock (_gate)
            {
                if (_lifecycleChanging || !OwnsError(error)) return;
                epoch = _epoch;
            }
            // 归属检查和失效之间也可能发生重连，代龄检查防止跨连接生效。
            Fail(error.Exception ?? new IOException(error.ErrorMessage), epoch);
        }
        /// <summary>
        /// 失效连接
        /// <para>
        /// 标记连接为无效状态，取消所有挂起的操作，并触发连接故障事件。
        /// </para>
        /// </summary>
        /// <param name="error">错误信息</param>
        /// <param name="epoch">连接代龄（可选，用于验证）</param>
        /// <param name="partial">部分帧计时器（可选，用于验证）</param>
        private void Fail(Exception error, int? epoch = null, Stopwatch partial = null)
        {
            CancellationTokenSource connection;
            int failedEpoch;
            lock (_gate)
            {
                // 1. 检查代龄和部分帧计时器是否匹配
                if (epoch.HasValue && epoch != _epoch || partial != null && !ReferenceEquals(partial, _partial))
                {
                    return;
                }

                // 故障属于修改之前的代龄。通知可能阻塞至重连后，不能在交付时查询当前代龄。
                failedEpoch = _epoch;
                // 2. 设置为不接受状态
                _accepting = false;

                // 3. 标记为无效状态
                _invalid = true;

                // 4. 保存错误信息
                _lastError = error;

                // 5. 递增连接代龄
                _epoch++;

                // 6. 清空接收缓冲区
                _buffer.Clear();

                // 7. 重置部分帧计时器
                ResetPartial();

                // 8. 获取连接停止令牌源
                connection = _connectionStop;
            }

            try
            {
                // 9. 取消连接停止令牌
                connection.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 9.1 忽略对象已释放异常
            }
            catch (AggregateException ex)
            {
                // 9.2 记录聚合异常
                Debug.WriteLine(ex);
            }

            // 10. 释放连接停止令牌源
            connection.Dispose();

            // 11. 触发连接故障事件
            var handlers = ConnectionFaulted;
            if (handlers != null)
            {
                foreach (Action<Exception, int> handler in handlers.GetInvocationList())
                {
                    try { handler(error, failedEpoch); }
                    catch (Exception ex) { Debug.WriteLine(ex); }
                }
            }
        }

        /// <summary>
        /// 处理输入队列
        /// <para>
        /// 从输入队列中取出帧数据，通过帧管线处理，并根据响应路由器决定投递目标。
        /// </para>
        /// </summary>
        /// <returns>异步任务</returns>
        private async Task ProcessInputAsync()
        {
            try
            {
                // 1. 循环处理输入队列中的工作项
                foreach (var work in _input.GetConsumingEnumerable(_stop.Token))
                {
                    CancellationToken connectionToken;
                    lock (_gate)
                    {
                        // 1.1 检查代龄和接受状态
                        if (work.Epoch != _epoch || !_accepting)
                        {
                            continue;
                        }
                        connectionToken = _connectionStop.Token;
                    }

                    try
                    {
                        // 2. 通过帧管线处理入站帧
                        await Pipeline.ProcessAsync(work.Bytes, FrameDirection.Inbound, (frame, token) =>
                        {
                            lock (_gate)
                            {
                                // 2.1 检查代龄和接受状态
                                if (work.Epoch != _epoch || !_accepting)
                                {
                                    return Task.CompletedTask;
                                }
                            }

                            // 2.2 如果要求帧不被修改，验证帧未被修改
                            if (_options.RequireUnmodifiedFrames && !frame.SequenceEqual(work.Bytes))
                            {
                                throw new InvalidOperationException("关联协议管线不能改写响应或事务号");
                            }

                            // 2.3 检查响应路由器，如果不应路由到接收队列则添加到推送队列
                            if (ResponseRouter?.Invoke(frame, work.Epoch) != true && !_push.TryAdd(new Work(work.Epoch, (byte[])frame.Clone())))
                            {
                                // 2.4 推送队列已满，增加丢弃计数
                                Interlocked.Increment(ref _droppedPush);
                            }

                            return Task.CompletedTask;
                        }, connectionToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (_stop.IsCancellationRequested)
                    {
                        // 3. 停止令牌已取消，退出循环
                        return;
                    }
                    catch (OperationCanceledException) when (connectionToken.IsCancellationRequested)
                    {
                        // Cancellation can resume this worker inline inside Fail/Cancel.
                        // Yield before the blocking queue enumerator advances, otherwise
                        // reconnect cannot finish until another frame is queued.
                        await Task.Yield();
                    }
                    catch (Exception ex)
                    {
                        // 4. 处理失败，标记连接失败
                        Fail(ex, work.Epoch);
                    }
                }
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                // 5. 停止令牌已取消，正常退出
            }
        }

        /// <summary>
        /// 投递推送帧
        /// <para>
        /// 从推送队列中取出帧数据，并调用所有注册的帧接收事件处理器。
        /// </para>
        /// <para>
        /// 处理逻辑：
        /// - 检查代龄和接受状态，确保只处理当前连接的帧
        /// - 克隆帧数据，避免外部修改
        /// - 检测递归调用，防止堆栈溢出
        /// - 捕获单个处理器的异常，不影响其他处理器
        /// </para>
        /// </summary>
        private void DeliverPush()
        {
            try
            {
                // 1. 循环处理推送队列中的工作项
                foreach (var work in _push.GetConsumingEnumerable(_stop.Token))
                {
                    lock (_gate)
                    {
                        // 1.1 检查代龄和接受状态
                        if (work.Epoch != _epoch || !_accepting)
                        {
                            continue;
                        }
                    }

                    // 2. 获取帧接收事件处理器
                    var handlers = FrameReceived;
                    if (handlers == null)
                    {
                        continue;
                    }

                    // 3. 遍历所有事件处理器
                    foreach (EventHandler<byte[]> handler in handlers.GetInvocationList())
                    {
                        lock (_gate)
                        {
                            if (_disposed || work.Epoch != _epoch || !_accepting) break;
                        }
                        // 3.1 保存当前回调所有者（用于检测递归调用）
                        var previous = _callbackOwner;
                        _callbackOwner = this;

                        try
                        {
                            // 3.2 调用事件处理器（克隆帧数据）
                            handler(this, (byte[])work.Bytes.Clone());
                        }
                        catch (Exception ex)
                        {
                            // 3.3 记录异常（不影响其他处理器）
                            Debug.WriteLine(ex);
                        }
                        finally
                        {
                            // 3.4 恢复回调所有者
                            _callbackOwner = previous;
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                // 4. 停止令牌已取消，正常退出
            }
        }

        /// <summary>
        /// 释放资源异步
        /// <para>
        /// 标记对象为已释放，并启动资源清理任务。
        /// </para>
        /// </summary>
        /// <returns>异步任务</returns>
        public Task DisposeAsync()
        {
            lock (_gate)
            {
                // 1. 如果释放任务已存在，直接返回
                if (_disposeTask != null)
                {
                    return _disposeTask;
                }

                // 2. 标记为已释放
                _disposed = true;

                // 3. 设置为不接受状态
                _accepting = false;

                // 4. 重置部分帧计时器
                ResetPartial();

                // 5. 创建并返回释放任务
                _shutdownProgress.Start();
                _disposeTask = Task.Run(DisposeCoreAsync);
                _shutdownProgress.Attach(_disposeTask);
                return _disposeTask;
            }
        }
        /// <summary>
        /// 释放核心逻辑
        /// <para>
        /// 取消所有操作，等待工作线程完成，停止帧管线，并释放资源。
        /// </para>
        /// </summary>
        /// <returns>异步任务</returns>
        private async Task DisposeCoreAsync()
        {
            try
            {
                // 1. 取消停止令牌
                _stop.Cancel();
            }
            catch (AggregateException ex)
            {
                // 1.1 记录聚合异常
                Debug.WriteLine(ex);
            }

            // 2. 等待生命周期信号量
            _shutdownProgress.Report("WaitingForFrameLifecycle", 1);
            await _lifecycle.WaitAsync().ConfigureAwait(false);

            try
            {
                // 3. 失效当前连接
                Fail(new ObjectDisposedException(nameof(FramedMessageSession)));

                // 4. 取消订阅传输层事件
                if (_transport is IConnectionScopedTransport scoped) scoped.ConnectionDataReceived -= OnConnectionData;
                else _transport.DataReceived -= OnData;
                _transport.ErrorOccurred -= OnError;

                // 5. 等待工作线程完成
                _shutdownProgress.Report("WaitingForFrameWorkers", 2);
                await Task.WhenAll(_inputWorker, _pushWorker).ConfigureAwait(false);

                try
                {
                    // 6. 停止帧管线
                    _shutdownProgress.Report("StoppingFramePipeline", 1);
                    await Pipeline.StopAsync().ConfigureAwait(false);
                }
                finally
                {
                    try
                    {
                        // 6.1 如果不保持传输层打开，释放传输层
                        _shutdownProgress.Report("ReleasingTransport", 1);
                        if (!_options.LeaveTransportOpen)
                        {
                            _transport.Dispose();
                        }
                    }
                    finally
                    {
                        // 6.2 释放队列和停止令牌源
                        _shutdownProgress.Report("ReleasingFrameResources");
                        _input.Dispose();
                        _push.Dispose();
                        _stop.Dispose();
                    }
                }
            }
            finally
            {
                // 7. 释放生命周期信号量
                _lifecycle.Release();
            }
        }
        /// <summary>
        /// 释放资源
        /// <para>
        /// 同步释放资源。如果不在回调上下文中，等待释放完成。
        /// </para>
        /// </summary>
        public void Dispose()
        {
            // 1. 获取释放任务
            var task = DisposeAsync();

            // 2. 如果不在回调上下文中，等待释放完成
            if (!ReferenceEquals(_callbackOwner, this))
            {
                task.GetAwaiter().GetResult();
            }
        }
        /// <summary>
        /// 工作项
        /// <para>
        /// 用于在队列中传递帧数据和连接代龄。
        /// </para>
        /// </summary>
        private sealed class Work
        {
            /// <summary>
            /// 连接代龄
            /// <para>用于识别帧属于哪个连接周期</para>
            /// </summary>
            public readonly int Epoch;

            /// <summary>
            /// 帧数据
            /// </summary>
            public readonly byte[] Bytes;

            /// <summary>
            /// 构造函数
            /// </summary>
            /// <param name="epoch">连接代龄</param>
            /// <param name="bytes">帧数据</param>
            public Work(int epoch, byte[] bytes)
            {
                // 1. 保存连接代龄
                Epoch = epoch;

                // 2. 保存帧数据
                Bytes = bytes;
            }
        }
    }
}
