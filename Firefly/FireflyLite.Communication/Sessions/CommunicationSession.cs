using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Dispatching;
using FireflyLite.Communication.Logging;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;
using FireflyLite.Communication.Policies;
using FireflyLite.Communication.Transports;

namespace FireflyLite.Communication.Sessions
{
    /// <summary>
    /// 通信会话
    /// <para>
    /// 将 RequestDispatcher、SerialPortTransport 和 ModbusRtuProtocol 连接起来，
    /// 实现完整的请求-响应通信链路。
    /// </para>
    /// <para>
    /// 职责：
    /// - 绑定 RequestSending 事件到 Transport.Send()
    /// - 绑定 Transport.DataReceived 事件到接收缓冲处理
    /// - 使用 ModbusRtuProtocol.TryExtractResponseFrame 提取完整帧
    /// - 将完整帧传递给 RequestDispatcher.OnResponseReceived()
    /// - 处理发送错误并通知调度器
    /// - 接收缓冲容量限制和帧等待期限管理
    /// </para>
    /// </summary>
    public class CommunicationSession : IDisposable, ICommunicationSessionDiagnostics, ITransactionSpaceSession
    {
        public SessionDiagnostics GetDiagnostics()
        {
            // 1. 获取调度器诊断信息
            var dispatcher = (_dispatcher as RequestDispatcher)?.GetDiagnostics();

            // 2. 返回会话诊断快照
            return new SessionDiagnostics(GetStatus(), dispatcher, dispatcher?.InFlightRequests, dispatcher?.CapacityLimit);
        }

        /// <summary>
        /// 响应帧提取器委托
        /// <para>
        /// 提取器必须消费完整帧对应的缓冲字节；不足一帧时返回false。
        /// </para>
        /// <para>
        /// 用于从接收缓冲区中提取完整的协议帧。
        /// </para>
        /// </summary>
        /// <param name="buffer">接收缓冲区（会修改）</param>
        /// <param name="request">对应的请求帧</param>
        /// <param name="frame">提取出的完整帧</param>
        /// <returns>成功提取返回 true，否则返回 false</returns>
        public delegate bool ResponseFrameExtractor(List<byte> buffer, byte[] request, out byte[] frame);

        /// <summary>
        /// 帧提取器
        /// <para>用于从接收缓冲区中提取完整的协议帧</para>
        /// </summary>
        private readonly ResponseFrameExtractor _extractFrame;

        /// <summary>
        /// 会话选项
        /// <para>配置会话的各种参数和行为</para>
        /// </summary>
        private readonly CommunicationSessionOptions _options;

        /// <summary>
        /// 静默期计时器
        /// <para>用于跟踪超时后的静默期持续时间</para>
        /// </summary>
        private readonly Stopwatch _quietWatch = new Stopwatch();

        /// <summary>
        /// 帧组装计时器
        /// <para>用于跟踪帧组装的等待时间</para>
        /// </summary>
        private Stopwatch _frameWatch;

        /// <summary>
        /// 帧超时计时器
        /// <para>用于检测帧组装超时</para>
        /// </summary>
        private Timer _frameTimer;

        /// <summary>
        /// 发送计时器
        /// <para>用于跟踪请求发送后的等待时间</para>
        /// </summary>
        private Stopwatch _sendWatch;

        /// <summary>
        /// 是否需要重连
        /// <para>标记连接是否失效，需要重新建立连接</para>
        /// </summary>
        private bool _requiresReconnect;

        /// <summary>
        /// 是否需要重新同步
        /// <para>标记协议是否失去同步，需要重新同步</para>
        /// </summary>
        private bool _requiresResynchronization;

        /// <summary>
        /// 是否因重新同步而断开
        /// <para>标记是否因为重新同步而主动断开连接</para>
        /// </summary>
        private bool _disconnectedForResynchronization;
        /// <summary>
        /// 是否需要重新同步
        /// <para>未知结果后协议响应关联失效；重连不能自动清除此状态</para>
        /// </summary>
        public bool RequiresResynchronization { get { lock (_bufferLock) return _requiresResynchronization; } }

        /// <summary>
        /// 是否需要重连
        /// </summary>
        public bool RequiresReconnect { get { lock (_bufferLock) return _requiresReconnect; } }
        /// <summary>
        /// 传输层（串口、TCP等）
        /// </summary>
        private readonly ITransport _transport;

        /// <summary>
        /// 请求调度器
        /// </summary>
        private readonly IRequestDispatcher _dispatcher;

        /// <summary>
        /// 通信日志记录器
        /// </summary>
        private readonly SafeLogger _logger;
        public int DroppedLogEntries => _logger.DroppedCount;

        /// <summary>
        /// 接收缓冲区，用于缓存接收到的字节数据
        /// </summary>
        private readonly List<byte> _receiveBuffer = new List<byte>();

        /// <summary>
        /// 缓冲区同步锁，保护接收缓冲区的并发访问
        /// </summary>
        // 保留已绑定身份：驱动断开时 CurrentId 会清空，但当前连接的首个故障仍须生效。
        private Guid _sourceConnectionId;
        private readonly object _bufferLock = new object();

        /// <summary>
        /// 生命周期信号量
        /// <para>用于序列化连接、断开和释放操作</para>
        /// </summary>
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 写入信号量
        /// <para>用于序列化发送操作，确保同一时间只有一个发送操作</para>
        /// </summary>
        private readonly SemaphoreSlim _writes = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 驱动回调所有者（线程静态）
        /// <para>用于检测回调是否在会话内进行，防止递归调用</para>
        /// </summary>
        [ThreadStatic] private static CommunicationSession _driverCallbackOwner;

        /// <summary>
        /// 生命周期是否正在改变
        /// <para>标记连接或断开操作是否正在进行</para>
        /// </summary>
        private bool _lifecycleChanging;

        /// <summary>
        /// 连接代龄
        /// <para>每次重连后递增，用于区分不同连接的生命周期</para>
        /// </summary>
        private int _connectionEpoch;

        /// <summary>
        /// 已使用的 TCP 事务号集合
        /// <para>用于跟踪当前连接周期内已使用的事务号，避免重复</para>
        /// </summary>
        private bool _rotationPaused;
        /// <summary>串行 TCP 可表示事务号 0，因此容量为 65536；并发 TCP 的 0 保留给推送。</summary>
        public TransactionSpaceSnapshot GetTransactionSpace()
        {
            lock (_bufferLock)
            {
                if (_extractFrame != (ResponseFrameExtractor)ModbusTcpRequests.TryExtractResponseFrame || !(_dispatcher is RequestDispatcher))
                    throw new NotSupportedException("事务空间协调仅支持标准 TCP 拆帧和内置调度器，不能用于 RTU");
                var dispatcher = (RequestDispatcher)_dispatcher;
                return new TransactionSpaceSnapshot(65536, _usedTcpTransactions.Count, _connectionEpoch,
                    _rotationPaused, dispatcher.IsDrained, dispatcher.MaxPendingRequests);
            }
        }
        public void PauseAdmissionForRotation()
        {
            lock (_bufferLock)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(CommunicationSession));
                GetTransactionSpace(); // 在暂停前验证能力，绝不把 RTU 隔离当成可自动恢复的事务轮换。
                _rotationPaused = true;
            }
        }

        private readonly HashSet<ushort> _usedTcpTransactions = new HashSet<ushort>();

        /// <summary>
        /// 会话状态转换
        /// <para>记录生命周期改变时的过渡状态</para>
        /// </summary>
        private SessionState _transition;

        /// <summary>
        /// 是否显式断开连接
        /// <para>标记是否由用户主动调用断开连接</para>
        /// </summary>
        private bool _explicitlyDisconnected;

        /// <summary>
        /// 最后一次错误消息
        /// <para>记录最近一次通信错误的描述</para>
        /// </summary>
        private string _lastError;

        /// <summary>
        /// 释放任务
        /// <para>异步释放资源的任务</para>
        /// </summary>
        private Task _disposeTask;

        /// <summary>
        /// 关闭进度跟踪器
        /// <para>跟踪资源释放的进度和状态</para>
        /// </summary>
        private readonly ShutdownTracker _shutdownProgress = new ShutdownTracker();

        /// <summary>
        /// 获取关闭状态
        /// </summary>
        /// <returns>关闭状态</returns>
        public ShutdownStatus GetShutdownStatus() => _shutdownProgress.GetStatus();

        /// <summary>
        /// 释放资源异步（带超时）
        /// </summary>
        /// <param name="timeout">超时时间</param>
        /// <param name="token">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task DisposeAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            ShutdownWait.WaitAsync(DisposeAsync, timeout, token, GetShutdownStatus);

        /// <summary>
        /// 获取会话状态
        /// <para>
        /// 返回会话的当前状态快照，包括连接状态、代龄、错误信息等。
        /// </para>
        /// </summary>
        /// <returns>会话状态</returns>
        public SessionStatus GetStatus()
        {
            lock (_bufferLock)
            {
                // 1. 获取关闭进度状态
                var shutdown = _shutdownProgress.GetStatus();

                // 2. 检查传输层连接状态
                bool connected = _transport.IsConnected;

                // 3. 确定会话状态
                var state = _disposed ? (shutdown.IsCompleted ? SessionState.Closed : shutdown.Error != null ? SessionState.Faulted : SessionState.Closing)
                    : _lifecycleChanging ? _transition : _requiresResynchronization ? SessionState.RecoveryRequired
                    : _requiresReconnect ? SessionState.ReconnectRequired : _explicitlyDisconnected || !connected ? SessionState.Disconnected : SessionState.Ready;

                // 4. 返回会话状态快照
                if (_rotationPaused && state == SessionState.Ready) state = SessionState.Draining;
                return new SessionStatus(state, connected, _connectionEpoch, _requiresReconnect, _requiresResynchronization, shutdown.Error ?? _lastError);
            }
        }
        /// <summary>
        /// 检查是否使用指定的依赖项
        /// <para>
        /// 验证会话是否使用指定的传输层和调度器实例。
        /// </para>
        /// </summary>
        /// <param name="transport">传输层</param>
        /// <param name="dispatcher">请求调度器</param>
        /// <returns>如果使用指定的依赖项则返回 true，否则返回 false</returns>
        internal bool UsesDependencies(ITransport transport, IRequestDispatcher dispatcher)
        {
            // 1. 验证传输层是否为同一个实例
            // 2. 验证调度器是否为同一个实例
            return ReferenceEquals(_transport, transport) && ReferenceEquals(_dispatcher, dispatcher);
        }

        /// <summary>
        /// 是否已释放资源
        /// </summary>
        private volatile bool _disposed;

        /// <summary>
        /// 释放开始标记
        /// <para>用于防止重复释放</para>
        /// </summary>
        private int _disposeStarted;

        /// <summary>
        /// 当前活动请求的帧（用于响应匹配）
        /// <para>保存在发送请求时的原始帧，用于在接收响应时进行协议验证</para>
        /// </summary>
        private byte[] _activeRequestFrame;

        /// <summary>
        /// 当前活动请求标识和实际发送时间，用于错误归因及通信耗时日志。
        /// </summary>
        private string _activeRequestId;
        private DateTime? _activeRequestSentAtUtc;

        /// <summary>
        /// 缓冲区最大容量（字节）
        /// <para>超过此容量时自动清空缓冲区，防止内存泄漏</para>
        /// </summary>
        private int MaxBufferSize => _options.MaxReceiveBufferBytes;

        /// <summary>
        /// 缓冲区上次有效数据的时间戳
        /// <para>用于帧等待期限判断</para>
        /// </summary>

        /// <summary>
        /// 帧等待期限（毫秒）
        /// <para>超过此时间未提取到完整帧时，自动清空缓冲区</para>
        /// </summary>
        private double FrameWaitTimeout => _options.FrameAssemblyTimeout.TotalMilliseconds;

        /// <summary>
        /// 超时后的静默期（毫秒）
        /// <para>超时后暂停发送，等待总线上的残留数据被完全接收</para>
        /// </summary>
        private double TimeoutSilentPeriod => _options.TimeoutQuietPeriod.TotalMilliseconds;

        /// <summary>
        /// 是否处于静默期
        /// <para>静默期内不允许发送新请求</para>
        /// </summary>
        private bool _inSilentPeriod;

        /// <summary>
        /// 静默期开始时间
        /// </summary>

        /// <summary>
        /// 构造函数 - 初始化通信会话并绑定事件
        /// </summary>
        /// <param name="transport">传输层（串口、TCP等）</param>
        /// <param name="dispatcher">请求调度器</param>
        /// <param name="logger">通信日志记录器（可选）</param>
        public SessionProtocolKind ProtocolKind { get; }

        public CommunicationSession(ITransport transport, IRequestDispatcher dispatcher, ICommunicationLogger logger = null,
            ResponseFrameExtractor frameExtractor = null, CommunicationSessionOptions options = null)
        {
            // 1. 参数验证：传输层不能为空
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));

            // 2. 参数验证：调度器不能为空
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

            // 3. 设置帧提取器（默认使用 Modbus RTU 协议）
            _extractFrame = frameExtractor ?? ModbusRtuProtocol.TryExtractResponseFrame;
            // 只认实际标准拆帧器，不从传输类型或恢复策略反推协议；RTU 允许经过 TCP 隧道。
            ProtocolKind = _extractFrame == (ResponseFrameExtractor)ModbusRtuProtocol.TryExtractResponseFrame
                ? SessionProtocolKind.ModbusRtu
                : _extractFrame == (ResponseFrameExtractor)ModbusTcpRequests.TryExtractResponseFrame
                    ? SessionProtocolKind.ModbusTcp : SessionProtocolKind.Custom;

            // 4. 设置会话选项（创建快照避免修改）
            _options = (options ?? new CommunicationSessionOptions()).Snapshot();

            // 5. 初始化安全日志记录器
            _logger = new SafeLogger(logger ?? new ConsoleCommunicationLogger(), _options.LogQueueCapacity);

            // 6. 绑定事件：将调度器的发送事件绑定到传输层
            _dispatcher.RequestSending += OnRequestSending;

            // 7. 绑定事件：将传输层的数据接收事件绑定到会话
            // 内置传输优先走带来源身份的事件；旧自定义驱动须自行保证重连前排空旧回调。
            if (_transport is IConnectionScopedTransport scoped) scoped.ConnectionDataReceived += OnConnectionData;
            else _transport.DataReceived += OnDataReceived;

            // 8. 绑定事件：将传输层的错误事件绑定到会话
            _sourceConnectionId = (_transport as IConnectionScopedTransport)?.ConnectionId ?? Guid.Empty;
            _transport.ErrorOccurred += OnErrorOccurred;

            // 9. 绑定事件：监听请求完成事件，用于超时后的重新同步
            var concrete = _dispatcher as RequestDispatcher;
            if (concrete != null)
            {
                concrete.RequestFinalizing += OnRequestCompleted;
            }
            else
            {
                _dispatcher.RequestCompleted += OnRequestCompleted;
            }
        }

        /// <summary>
        /// 请求发送事件处理
        /// <para>
        /// 将请求发送事件绑定到传输层的同步发送方法。
        /// </para>
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="e">请求发送事件参数</param>
        private void OnRequestSending(object sender, RequestSendEventArgs e)
        {
            // 1. 如果已释放资源，直接返回
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(CommunicationSession));
            }

            // 2. 检查是否处于静默期
            while (true)
            {
                // 2.1 检查剩余超时时间
                if (e.RemainingTimeout <= TimeSpan.Zero)
                {
                    throw new TimeoutException("等待线路静默超时，未发送请求");
                }

                int remaining;
                lock (_bufferLock)
                {
                    // 2.2 检查会话状态
                    if (_lifecycleChanging || _explicitlyDisconnected) throw new SessionUnavailableException(GetStatus());
                    if (_requiresResynchronization)
                        throw new SessionUnavailableException(GetStatus());
                    if (_requiresReconnect)
                    {
                        throw new SessionUnavailableException(GetStatus());
                    }

                    // 2.3 计算静默期剩余时间
                    remaining = _inSilentPeriod ? (int)Math.Ceiling(TimeoutSilentPeriod -
                        _quietWatch.Elapsed.TotalMilliseconds) : 0;

                    // 2.4 如果静默期已结束，退出循环
                    if (remaining <= 0)
                    {
                        _inSilentPeriod = false;
                        break;
                    }
                }

                // 2.5 等待期间释放缓冲锁，让迟到数据被丢弃并延长静默窗口
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(CommunicationSession));
                }
                Thread.Sleep(Math.Min(remaining, 20));
            }

            bool ownsWrite = false;
            try
            {
                // 3. 验证请求类型
                var request = e.Request as CommunicationRequest;
                if (request == null)
                {
                    throw new ArgumentException("发送事件必须携带CommunicationRequest");
                }

                // 4. 等待写入信号量
                var writeBudget = e.RemainingTimeout;
                if (writeBudget.TotalMilliseconds < 1 || !_writes.Wait((int)Math.Ceiling(writeBudget.TotalMilliseconds)))
                    throw new TimeoutException("等待会话发送资格超时，未开始驱动写入");
                ownsWrite = true;

                // 5. 记录发送时间
                var sentAtUtc = DateTime.UtcNow;

                lock (_bufferLock)
                {
                    // 5.1 检查会话状态
                    if (_disposed || _lifecycleChanging || _explicitlyDisconnected || _requiresResynchronization || _requiresReconnect)
                        throw new SessionUnavailableException(GetStatus());

                    // 5.2 如果是 TCP 协议，验证事务ID唯一性
                    if (_extractFrame == (ResponseFrameExtractor)ModbusTcpRequests.TryExtractResponseFrame)
                    {
                        ModbusTcpRequests.Create(request.Payload, request.RequestId, request.Timeout);
                        var transaction = (ushort)((request.Payload[0] << 8) | request.Payload[1]);
                        if (!_usedTcpTransactions.Add(transaction))
                            throw new InvalidOperationException("当前 TCP 连接已使用此事务号；请使用新事务号，耗尽时排空并断开重连");
                    }

                    // 5.3 新请求开始前丢弃上一轮残留字节，避免迟到响应污染新请求
                    if (_receiveBuffer.Count > 0)
                    {
                        _logger.LogBufferOperation("CLEAR", _receiveBuffer.Count, "新请求发送前清理残留数据");
                        _receiveBuffer.Clear();
                    }

                    // 5.4 重置帧组装计时器
                    ResetFrameAssembly();

                    // 5.5 保存活动请求信息
                    _activeRequestFrame = (byte[])request.Payload.Clone();
                    _activeRequestId = request.RequestId;
                    _activeRequestSentAtUtc = sentAtUtc;
                    _sendWatch = Stopwatch.StartNew();
                }

                // 6. 记录请求发送日志
                var tcp = _extractFrame == (ResponseFrameExtractor)ModbusTcpRequests.TryExtractResponseFrame;
                var functionCode = request.Payload.Length > (tcp ? 7 : 1) ? request.Payload[tcp ? 7 : 1] : (byte)0;
                var slaveAddress = request.Payload.Length > (tcp ? 6 : 0) ? request.Payload[tcp ? 6 : 0] : (byte)0;
            // 自定义帧布局未知，旧日志接口的地址/功能字段以 0 表示未提供，不猜测前两个字节的业务含义。
            if (ProtocolKind == SessionProtocolKind.Custom) { functionCode = 0; slaveAddress = 0; }
                _logger.LogRequestSent(e.RequestId, slaveAddress, functionCode, request.Payload, sentAtUtc);

                // 7. 使用调度器的超时时间发送
                // 约束：传输层的 Send 方法必须是同步的，不能在事件处理器内等待响应
                var remaining = e.RemainingTimeout;
                if (remaining.TotalMilliseconds < 1)
                {
                    throw new TimeoutException("请求发送前已到期");
                }

                // 7.1 设置回调所有者（防止递归调用）
                var previous = _driverCallbackOwner;
                _driverCallbackOwner = this;

                try
                {
                    // 7.2 同步发送数据到传输层
                    _transport.Send(request.Payload, remaining);
                }
                finally
                {
                    // 7.3 恢复回调所有者
                    _driverCallbackOwner = previous;
                }
            }
            catch (Exception ex)
            {
                // 8. 发送失败，通知调度器标记请求为发送失败
                var request = e.Request as CommunicationRequest;
                if (request != null)
                {
                    _dispatcher.OnSendError(request.RequestId, ex);
                }
            }
            finally
            {
                // 9. 释放写入信号量
                if (ownsWrite) _writes.Release();
            }
        }

        /// <summary>
        /// 数据接收事件处理
        /// <para>
        /// 将接收到的字节添加到缓冲区，尝试提取完整帧。
        /// 实现缓冲区容量限制和帧等待期限管理。
        /// </para>
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="data">接收到的字节数据</param>
        private void OnConnectionData(object sender, ConnectionDataReceivedEventArgs e) => ReceiveFromConnection(sender, e.Data, e.ConnectionId);

        private void OnDataReceived(object sender, byte[] data) => ReceiveFromConnection(sender, data, null);

        private void ReceiveFromConnection(object sender, byte[] data, Guid? sourceConnection)
        {
            // 1. 参数验证和资源检查
            if (_disposed || data == null || data.Length == 0)
            {
                return;
            }

            lock (_bufferLock)
            {
                // 先核对原始连接身份，再标注会话代龄；否则迟到回调可能错误归属于新连接。
                if (sourceConnection.HasValue && (_lifecycleChanging ||
                    sourceConnection.Value != ((IConnectionScopedTransport)_transport).ConnectionId)) return;

                // 2. 没有正在等待响应的请求时，收到的数据只能是迟到响应或线路噪声
                // 不缓存这些字节，否则可能在下一条相同功能码请求中被错误匹配
                if (_activeRequestFrame == null || _requiresReconnect || _requiresResynchronization || _lifecycleChanging)
                {
                    if (_inSilentPeriod)
                    {
                        _quietWatch.Restart();
                    }
                    _logger.LogBufferOperation("DISCARD", data.Length, "无活动请求的迟到或非请求数据");
                    return;
                }

                // 3. 不能把超期半帧的后半段重新解释为新帧；TCP等字节流此时需要重建
                if (_receiveBuffer.Count > 0 && _frameWatch != null &&
                    _frameWatch.Elapsed.TotalMilliseconds > FrameWaitTimeout)
                {
                    _logger.LogBufferOperation("CLEAR", _receiveBuffer.Count, "帧等待超时");
                    FailRequest(_activeRequestId, RequestCompletionReason.DecodeError,
                        new CommunicationException("响应组帧超时，数据流已失去同步"));
                    return;
                }

                // 4. 检查缓冲区容量限制
                if (data.Length > MaxBufferSize - _receiveBuffer.Count)
                {
                    _logger.LogBufferOperation("CLEAR", _receiveBuffer.Count, "超过容量限制");
                    System.Diagnostics.Debug.WriteLine($"接收缓冲区超过容量限制（{MaxBufferSize}字节），自动清空");
                    FailRequest(_activeRequestId, RequestCompletionReason.ReceiveError,
                        new CommunicationException("接收数据超过会话容量限制"));
                    return;
                }

                // 5. 将接收到的数据添加到缓冲区
                // 由于网络/串口可能分包到达，需要累积数据
                _receiveBuffer.AddRange(data);

                // 6. 启动帧组装计时器
                if (_frameWatch == null)
                {
                    StartFrameAssembly();
                }

                // 7. 尝试提取完整帧
                // 循环处理，因为一次接收可能包含多个完整帧
                byte[] frame;
                while (_activeRequestFrame != null)
                {
                    var before = _receiveBuffer.Count;
                    try
                    {
                        // 7.1 调用帧提取器尝试提取完整帧
                        if (!_extractFrame(_receiveBuffer, _activeRequestFrame, out frame))
                        {
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        // 7.2 拆帧失败，标记请求失败
                        FailRequest(_activeRequestId, RequestCompletionReason.DecodeError, new CommunicationException("响应拆帧失败", ex));
                        break;
                    }

                    // 7.3 验证提取结果
                    if (frame == null || frame.Length == 0 || _receiveBuffer.Count >= before)
                    {
                        FailRequest(_activeRequestId, RequestCompletionReason.DecodeError,
                            new CommunicationException("拆帧器必须返回非空帧并消费缓冲数据"));
                        break;
                    }

                    // 8. 记录响应接收日志
                    var receivedAtUtc = DateTime.UtcNow;
                    var durationMs = _sendWatch?.ElapsedMilliseconds ?? 0L;
                    _logger.LogResponseReceived(_activeRequestId ?? "unknown", frame, receivedAtUtc, durationMs);

                    // 9. 将完整帧传递给调度器
                    // 调度器会使用协议匹配器验证响应并完成请求
                    _dispatcher.OnResponseReceived(frame);
                }

                // 10. 如果缓冲区已清空，重置帧组装计时器
                if (_receiveBuffer.Count == 0)
                {
                    ResetFrameAssembly();
                }
            }
        }

        /// <summary>
        /// 重置帧组装计时器
        /// <para>
        /// 停止帧超时计时器并清空计时器引用。
        /// </para>
        /// </summary>
        private void ResetFrameAssembly()
        {
            // 1. 释放帧计时器
            _frameTimer?.Dispose();

            // 2. 清空帧计时器引用
            _frameTimer = null;

            // 3. 清空帧计时器引用
            _frameWatch = null;
        }

        /// <summary>
        /// 启动帧组装计时器
        /// <para>
        /// 启动一个计时器，用于检测帧组装超时。
        /// </para>
        /// </summary>
        private void StartFrameAssembly()
        {
            // 1. 启动帧计时器（用于检测帧等待超时）
            var generation = _frameWatch = Stopwatch.StartNew();

            // 2. 创建帧超时计时器
            _frameTimer = new Timer(_ =>
            {
                try
                {
                    lock (_bufferLock)
                    {
                        // 2.1 检查是否已释放、代际是否匹配、是否有活动请求、缓冲区是否为空
                        if (_disposed || !ReferenceEquals(_frameWatch, generation) ||
                            _activeRequestFrame == null || _receiveBuffer.Count == 0) return;

                        // 2.2 计算剩余等待时间
                        var remaining = FrameWaitTimeout - generation.Elapsed.TotalMilliseconds;

                        // 2.3 如果还有剩余时间，重置计时器
                        if (remaining > 0)
                        {
                            _frameTimer.Change((int)Math.Ceiling(remaining), Timeout.Infinite);
                            return;
                        }

                        // 2.4 超时，标记请求失败
                        FailRequest(_activeRequestId, RequestCompletionReason.DecodeError,
                            new CommunicationException("响应组帧超时，数据流已失去同步"));
                    }
                }
                catch (Exception ex) { Debug.WriteLine(ex); } // 自定义调度器异常不能逃逸计时器线程。
            }, null, (int)Math.Ceiling(FrameWaitTimeout), Timeout.Infinite);
        }

        /// <summary>
        /// 错误事件处理
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="e">传输层错误事件参数</param>
        // 只能使用产生错误时的身份；不得把延迟通知归属到交付时的新连接。
        private bool OwnsError(TransportErrorEventArgs error)
        {
            if (!error.SourceConnectionId.HasValue) return true; // 兼容第三方旧驱动，其回调排空仍由实现者保证。
            var source = error.SourceConnectionId.Value;
            var current = (_transport as IConnectionScopedTransport)?.ConnectionId ?? Guid.Empty;
            return source != Guid.Empty && source == _sourceConnectionId && (current == Guid.Empty || source == current);
        }

        private void OnErrorOccurred(object sender, TransportErrorEventArgs e)
        {
            string requestId;
            lock (_bufferLock)
            {
                if (_disposed || _lifecycleChanging || !OwnsError(e)) return;
                requestId = _activeRequestId;
                // 归属检查与请求终结同锁执行；日志观察者即使阻塞到重连后，也不能再误伤新请求。
                if (!string.IsNullOrEmpty(requestId))
                {
                    var error = e.Exception ?? new CommunicationException(e.ErrorMessage ?? "传输层错误");
                    var reason = e.ErrorType == TransportErrorType.Disconnected ? RequestCompletionReason.ConnectionLost :
                        e.ErrorType == TransportErrorType.ReceiveFailed ? RequestCompletionReason.ReceiveError : RequestCompletionReason.SendError;
                    FailRequest(requestId, reason, error);
                }
            }
            _logger.LogCommunicationError(requestId ?? "unknown", e.ErrorType.ToString(), e.ErrorMessage, e.Exception);
            System.Diagnostics.Debug.WriteLine($"传输层错误: {e.ErrorMessage} - {e.Exception?.Message}");
        }

        /// <summary>
        /// 失效请求
        /// <para>
        /// 标记请求为失败状态，并根据错误类型决定是否需要重连。
        /// </para>
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="reason">完成原因</param>
        /// <param name="error">错误信息</param>
        private void FailRequest(string requestId, RequestCompletionReason reason, Exception error)
        {
            // 1. 记录错误消息
            lock (_bufferLock) _lastError = error?.Message;

            // 2. 失效门属于会话自身，不能依赖第三方调度器是否支持细分错误原因
            if (_options.RequireReconnectAfterDecodeError &&
                (reason == RequestCompletionReason.DecodeError || reason == RequestCompletionReason.ReceiveError))
            {
                lock (_bufferLock)
                {
                    // 2.1 如果是活动请求且错误类型需要重连，标记需要重连
                    if (requestId != null && string.Equals(requestId, _activeRequestId, StringComparison.Ordinal))
                        _requiresReconnect = true;
                }
            }

            // 3. 通知调度器请求失败
            var sink = _dispatcher as IRequestFailureSink;
            if (sink != null)
            {
                sink.OnRequestError(requestId, reason, error);
            }
            else
            {
                _dispatcher.OnSendError(requestId, error);
            }
        }

        /// <summary>
        /// 请求完成事件处理
        /// <para>
        /// 用于超时后的重新同步：如果请求超时，清空接收缓冲区并进入静默期。
        /// </para>
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="e">请求完成事件参数</param>
        private void OnRequestCompleted(object sender, RequestCompletedEventArgs e)
        {
            lock (_bufferLock)
            {
                // 1. 检查是否为当前活动请求
                if (e.SendTimeUtc.HasValue && string.Equals(_activeRequestId, e.RequestId, StringComparison.Ordinal))
                {
                    // 2. 如果配置了显式重新同步且请求失败，标记需要重新同步
                    if (_options.RequireExplicitResynchronization &&
                        e.CompletionReason != RequestCompletionReason.Success &&
                        e.CompletionReason != RequestCompletionReason.ProtocolError)
                    {
                        _lastError = e.Error?.Message ?? e.CompletionReason.ToString();
                        _requiresResynchronization = true;
                        _disconnectedForResynchronization = false;
                    }

                    // 3. 清空接收缓冲区和活动请求信息
                    _receiveBuffer.Clear();
                    _activeRequestFrame = null;
                    _activeRequestId = null;
                    _activeRequestSentAtUtc = null;
                    _sendWatch = null;
                    ResetFrameAssembly();

                    // 4. 如果是解码错误或接收错误且配置了重连，标记需要重连
                    if ((e.CompletionReason == RequestCompletionReason.DecodeError ||
                         e.CompletionReason == RequestCompletionReason.ReceiveError) && _options.RequireReconnectAfterDecodeError)
                    {
                        _requiresReconnect = true;
                    }

                    // 5. 如果请求失败且配置了静默期，进入静默期
                    if (e.CompletionReason != RequestCompletionReason.Success &&
                        e.CompletionReason != RequestCompletionReason.ProtocolError && TimeoutSilentPeriod > 0)
                    {
                        _inSilentPeriod = true;
                        _quietWatch.Restart();
                    }
                }
            }

            // 6. 记录请求完成日志
            _logger.LogRequestCompleted(e.RequestId, e.CompletionReason.ToString(), e.Error?.Message);
        }

        /// <summary>
        /// 连接（异步）
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        public async Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            // 1. 防止在驱动发送回调中重入会话生命周期
            if (ReferenceEquals(_driverCallbackOwner, this)) throw new InvalidOperationException("驱动发送回调中不能重入会话生命周期");

            // 2. 等待生命周期信号量
            await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);

            bool ownsWrite = false;
            try
            {
                lock (_bufferLock)
                {
                    // 3. 检查对象是否已释放
                    if (_disposed) throw new ObjectDisposedException(nameof(CommunicationSession));

                    // 4. 检查是否有活动请求
                    if (_activeRequestId != null) throw new InvalidOperationException("活动请求期间不能连接；请先完成请求或显式断开");

                    // 5. 标记生命周期正在改变
                    _lifecycleChanging = true;
                    _transition = SessionState.Connecting;
                }

                try
                {
                    // 6. 等待写入信号量
                    await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);
                    ownsWrite = true;

                    // 7. 如果需要重连，先断开连接
                    if (RequiresReconnect)
                    {
                        await _transport.DisconnectAsync(cancellationToken).ConfigureAwait(false);
                        ClearReceiveBufferAfterDisconnect();
                        lock (_bufferLock)
                        {
                            // 7.1 增加连接代际
                            _connectionEpoch++;
                            // 7.2 清空已使用的TCP事务ID
                            _usedTcpTransactions.Clear();
                        }
                    }

                    // 8. 连接传输层；无操作 Connect 不能解除事务轮换暂停，必须实际建立新连接。
                    bool wasConnected = _transport.IsConnected && !_explicitlyDisconnected && !RequiresReconnect;
                    await _transport.ConnectAsync(cancellationToken).ConfigureAwait(false);

                    lock (_bufferLock)
                    {
                        // 8.1 检查对象是否已释放
                        if (_disposed) throw new ObjectDisposedException(nameof(CommunicationSession));

                        _sourceConnectionId = (_transport as IConnectionScopedTransport)?.ConnectionId ?? Guid.Empty;
                        // 8.2 清除重连标记
                        _requiresReconnect = false;
                        _explicitlyDisconnected = false;
                        if (!wasConnected) _rotationPaused = false;
                        _lastError = null;
                    }
                }
                catch (Exception ex)
                {
                    // 9. 连接失败，标记需要重连
                    lock (_bufferLock) { _requiresReconnect = true; _lastError = ex.Message; }
                    throw;
                }
            }
            finally
            {
                // 10. 清除生命周期改变标记
                lock (_bufferLock) { _lifecycleChanging = false; }

                // 11. 释放写入信号量
                if (ownsWrite) _writes.Release();

                // 12. 释放生命周期信号量
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 断开连接（异步）
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            // 1. 防止在驱动发送回调中重入会话生命周期
            if (ReferenceEquals(_driverCallbackOwner, this)) throw new InvalidOperationException("驱动发送回调中不能重入会话生命周期");

            // 2. 等待生命周期信号量
            await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);

            bool ownsWrite = false;
            try
            {
                lock (_bufferLock)
                {
                    // 3. 检查对象是否已释放
                    if (_disposed) throw new ObjectDisposedException(nameof(CommunicationSession));

                    // 4. 标记生命周期正在改变
                    _lifecycleChanging = true;
                    _transition = SessionState.Disconnecting;
                }

                try
                {
                    // 5. 等待写入信号量
                    await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);
                    ownsWrite = true;

                    // 6. 断开传输层连接
                    await _transport.DisconnectAsync(cancellationToken).ConfigureAwait(false);

                    // 7. 清空接收缓冲区
                    ClearReceiveBufferAfterDisconnect();

                    lock (_bufferLock)
                    {
                        // 7.1 增加连接代际
                        _connectionEpoch++;
                        // 7.2 清空已使用的TCP事务ID
                        _usedTcpTransactions.Clear();
                        // 7.3 标记为显式断开
                        _explicitlyDisconnected = true;

                        // 7.4 如果之前因重新同步而断开，记录状态
                        if (_requiresResynchronization) _disconnectedForResynchronization = true;
                    }
                }
                catch (Exception ex)
                {
                    // 8. 断开失败，标记需要重连
                    lock (_bufferLock) { _requiresReconnect = true; _lastError = ex.Message; }
                    throw;
                }
            }
            finally
            {
                // 9. 清除生命周期改变标记
                lock (_bufferLock) { _lifecycleChanging = false; }

                // 10. 释放写入信号量
                if (ownsWrite) _writes.Release();

                // 11. 释放生命周期信号量
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 应用层在成功断开后、确认设备旧请求已结束且通道旧数据已排除，再显式解除协议隔离。
        /// 本方法不执行设备复位、不等待固定时间、不证明总线安全；调用方必须有设备级恢复依据。
        /// 应在设备恢复/最大响应存活期验证完成后调用，不能放入通用自动重试。
        /// </summary>
        public void ConfirmProtocolResynchronized()
        {
            // 1. 检查对象是否已释放
            if (_disposed) throw new ObjectDisposedException(nameof(CommunicationSession));

            lock (_bufferLock)
            {
                // 2. 检查连接状态
                if (_lifecycleChanging) throw new InvalidOperationException("连接状态改变期间不能确认协议恢复");

                // 3. 如果不需要重新同步，直接返回
                if (!_requiresResynchronization) return;

                // 4. 验证：必须先成功断开会话并完成设备级协议恢复
                if (!_disconnectedForResynchronization || _activeRequestId != null)
                    throw new InvalidOperationException("须先成功断开会话并完成设备级协议恢复，不能仅清缓冲或等待静默");

                // 5. 清空接收缓冲区
                _receiveBuffer.Clear();

                // 6. 重置帧组装计时器
                ResetFrameAssembly();

                // 7. 退出静默期
                _inSilentPeriod = false;

                // 8. 清除重新同步标记
                _requiresResynchronization = false;
                _disconnectedForResynchronization = false;
                _lastError = null;
            }
        }

        /// <summary>
        /// 发送请求（异步）
        /// <para>
        /// 将请求添加到调度器队列，等待响应或超时。
        /// </para>
        /// </summary>
        /// <param name="request">通信请求对象</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>通信响应对象</returns>
        public Task<CommunicationResponse> SendAsync(CommunicationRequest request, CancellationToken cancellationToken = default) =>
            SendCoreAsync(request, cancellationToken, null);

        // 组合客户端在实际准入锁内再次校验自身代龄。检查只能读客户端状态，不能执行协议钩子或 I/O。
        internal Task<CommunicationResponse> SendCheckedAsync(CommunicationRequest request, CancellationToken token, Action admissionCheck) =>
            SendCoreAsync(request, token, admissionCheck);

        private async Task<CommunicationResponse> SendCoreAsync(CommunicationRequest request, CancellationToken cancellationToken, Action admissionCheck)
        {
            int epoch;
            lock (_bufferLock)
            {
                admissionCheck?.Invoke();
                // 1. 检查对象是否已释放
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(CommunicationSession));
                }

                // 2. 检查会话状态
                if (_rotationPaused || _lifecycleChanging || _explicitlyDisconnected)
                {
                    throw new SessionUnavailableException(GetStatus());
                }

                // 3. 获取当前连接代龄
                epoch = _connectionEpoch;
            }

            // 4. 再次检查对象是否已释放
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(CommunicationSession));
            }

            // 5. 检查是否需要重新同步
            if (RequiresResynchronization)
            {
                throw new SessionUnavailableException(GetStatus());
            }

            // 6. 检查是否需要重连
            if (RequiresReconnect)
            {
                throw new SessionUnavailableException(GetStatus());
            }

            // 7. 预取消从未提交，不能污染协议状态
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                Task<CommunicationResponse> pending;
                lock (_bufferLock)
                {
                    admissionCheck?.Invoke();
                    // 8. 检查会话状态和代龄
                    if (_disposed || _rotationPaused || _lifecycleChanging || epoch != _connectionEpoch)
                    {
                        throw new SessionUnavailableException(GetStatus());
                    }

                    // 9. 将请求分发给调度器
                    pending = _dispatcher.DispatchAsync(request, cancellationToken);
                }

                // 10. 等待响应
                var response = await pending.ConfigureAwait(false);

                // 11. 返回路径同样建立屏障，不能仅依赖第三方调度器是否及时发布完成事件
                if (_options.RequireExplicitResynchronization && response.SendTimeUtc.HasValue &&
                    response.CompletionReason != RequestCompletionReason.Success &&
                    response.CompletionReason != RequestCompletionReason.ProtocolError)
                {
                    lock (_bufferLock)
                    {
                        // 11.1 检查代龄是否匹配
                        if (epoch == _connectionEpoch)
                        {
                            // 11.2 标记需要重新同步
                            _requiresResynchronization = true;
                            _disconnectedForResynchronization = false;
                        }
                    }
                }

                // 12. 返回响应
                return response;
            }
            catch (OperationCanceledException ex)
            {
                // 13. 调度器对已获得发送许可的请求只取消调用方等待，实际驱动/响应排空仍可能进行
                // 取消与发送许可存在竞争；无法证明从未上线路时保守隔离，必须先于调用方观察到取消
                var cancellation = ex as RequestCanceledException;
                if (_options.RequireExplicitResynchronization && (cancellation == null || cancellation.MayHaveBeenSent && !cancellation.OutcomeKnown))
                {
                    lock (_bufferLock)
                    {
                        // 13.1 检查代龄是否匹配
                        if (epoch == _connectionEpoch)
                        {
                            // 13.2 记录错误消息
                            _lastError = ex.Message;

                            // 13.3 标记需要重新同步
                            _requiresResynchronization = true;
                            _disconnectedForResynchronization = false;
                        }
                    }
                }

                // 14. 重新抛出取消异常
                throw;
            }
        }

        /// <summary>
        /// 显式安全重试入口。默认不重放；工厂每次创建新的请求/协议关联号。
        /// </summary>
        public Task<CommunicationResponse> SendWithRetryAsync(Func<int, CommunicationRequest> requestFactory,
            IRetryPolicy policy, RequestRetryOptions options = null,
            CancellationToken cancellationToken = default(CancellationToken)) =>
            new RequestRetryExecutor(SendAsync, policy).ExecuteAsync(requestFactory, options, cancellationToken);

        /// <summary>
        /// 清空接收缓冲区
        /// <para>
        /// 用于超时或取消后清理残留数据，防止迟到响应误配。
        /// </para>
        /// </summary>
        public void ClearReceiveBuffer()
        {
            // 1. 检查对象是否已释放
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(CommunicationSession));
            }

            lock (_bufferLock)
            {
                // 2. 检查是否有活动请求
                if (_activeRequestId != null)
                    throw new InvalidOperationException("活动请求期间不能手动清空接收上下文");

                // 3. 清空接收缓冲区
                _receiveBuffer.Clear();

                // 4. 清空当前活动请求帧
                _activeRequestFrame = null;
                _activeRequestId = null;
                _activeRequestSentAtUtc = null;

                // 5. 重置帧组装计时器
                ResetFrameAssembly();

                // 6. 退出静默期
                _inSilentPeriod = false;
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public Task DisposeAsync()
        {
            lock (_bufferLock)
            {
                // 1. 如果已经启动了释放任务，直接返回
                if (_disposeTask != null) return _disposeTask;

                // 2. 标记为已释放
                _disposed = true;

                // 3. 标记生命周期正在改变
                _lifecycleChanging = true;

                // 4. 增加连接代际
                _connectionEpoch++;

                // 5. 开始关闭进度跟踪
                _shutdownProgress.Start();

                // 6. 启动核心释放任务
                _disposeTask = Task.Run(DisposeCoreAsync);

                // 7. 附加关闭进度跟踪
                _shutdownProgress.Attach(_disposeTask);

                // 8. 返回释放任务
                return _disposeTask;
            }
        }

        /// <summary>
        /// 释放资源
        /// <para>
        /// 同步释放资源。如果不在驱动回调上下文中，等待释放完成。
        /// </para>
        /// </summary>
        public void Dispose()
        {
            // 1. 获取释放任务
            var task = DisposeAsync();

            // 2. 获取调度器实例
            var concrete = _dispatcher as RequestDispatcher;

            // 3. 如果不在驱动回调上下文中，等待释放完成
            if (!ReferenceEquals(_driverCallbackOwner, this) && !(concrete != null && concrete.IsInCallback))
            {
                task.GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// 释放核心逻辑（异步）
        /// <para>
        /// 等待会话生命周期和驱动写入完成，然后执行核心释放逻辑。
        /// </para>
        /// </summary>
        /// <returns>异步任务</returns>
        private async Task DisposeCoreAsync()
        {
            // 1. 报告等待会话生命周期
            _shutdownProgress.Report("WaitingForSessionLifecycle", 1);

            // 2. 等待生命周期信号量
            await _lifecycle.WaitAsync().ConfigureAwait(false);

            try
            {
                // 3. 报告等待驱动写入完成
                _shutdownProgress.Report("WaitingForDriverWrite", _writes.CurrentCount == 0 ? 1 : 0);

                // 4. 等待写入信号量
                await _writes.WaitAsync().ConfigureAwait(false);

                // 5. 只排空已开始的写入；停止调度器时不得持有其工作线程也可能等待的写入资格
                _writes.Release();

                // 6. 执行核心释放逻辑
                DisposeCore();
            }
            finally
            {
                // 7. 释放生命周期信号量
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 释放核心逻辑
        /// <para>
        /// 执行实际的资源释放操作，包括失效请求、解绑事件、释放调度器和传输层。
        /// </para>
        /// </summary>
        private void DisposeCore()
        {
            // 1. 防止重复释放
            if (Interlocked.Exchange(ref _disposeStarted, 1) != 0)
            {
                return;
            }

            // 2. 标记为已释放
            _disposed = true;

            // 3. 获取当前活动请求ID
            string active;
            lock (_bufferLock) { active = _activeRequestId; }

            // 4. 如果有活动请求，标记为连接丢失
            if (active != null)
            {
                FailRequest(active, RequestCompletionReason.ConnectionLost,
                new CommunicationException("会话已释放"));
            }

            // 5. 清空调度器中的待处理请求
            _dispatcher.ClearPendingRequests();

            // 6. 解绑事件
            _dispatcher.RequestSending -= OnRequestSending;
            var concrete = _dispatcher as RequestDispatcher;
            if (concrete != null)
            {
                concrete.RequestFinalizing -= OnRequestCompleted;
            }
            else
            {
                _dispatcher.RequestCompleted -= OnRequestCompleted;
            }
            if (_transport is IConnectionScopedTransport scoped) scoped.ConnectionDataReceived -= OnConnectionData;
                else _transport.DataReceived -= OnDataReceived;
            _transport.ErrorOccurred -= OnErrorOccurred;

            // 7. 停止调度器并释放资源
            try
            {
                if (!_options.LeaveDispatcherOpen)
                {
                    _shutdownProgress.Report("StoppingDispatcher", 1);
                    _dispatcher.Dispose();
                }
            }
            finally
            {
                try
                {
                    // 8. 释放传输层资源
                    if (!_options.LeaveTransportOpen)
                    {
                        _shutdownProgress.Report("ReleasingTransport", 1);
                        _transport.Dispose();
                    }
                }
                finally
                {
                    // 9. 关闭日志记录器
                    _shutdownProgress.Report("ClosingLogger");
                    _logger.Dispose();
                }
            }

            // 10. 清空缓冲区
            lock (_bufferLock)
            {
                _receiveBuffer.Clear();
                _activeRequestFrame = null;
                _activeRequestId = null;
                _activeRequestSentAtUtc = null;
                ResetFrameAssembly();
            }
        }

        /// <summary>
        /// 清空断开连接后的接收缓冲区
        /// <para>
        /// 断开连接后清空缓冲区和活动请求信息，并失效待处理请求。
        /// </para>
        /// </summary>
        private void ClearReceiveBufferAfterDisconnect()
        {
            string active;
            lock (_bufferLock) { active = _activeRequestId; }
            if (active != null)
            {
                FailRequest(active, RequestCompletionReason.ConnectionLost,
                new CommunicationException("会话主动断开连接"));
            }
            _dispatcher.ClearPendingRequests();
            lock (_bufferLock)
            {
                _receiveBuffer.Clear(); _activeRequestFrame = null; _activeRequestId = null;
                ResetFrameAssembly(); _sendWatch = null; _inSilentPeriod = false;
            }
        }

        // Logging is observational: a failed sink must not change the communication result.
        /// <summary>
        /// 安全日志记录器
        /// <para>
        /// 将日志操作放入队列异步执行，避免日志失败影响通信结果。
        /// </para>
        /// </summary>
        private sealed class SafeLogger : ICommunicationLogger, IDisposable
        {
            /// <summary>
            /// 内部日志记录器
            /// </summary>
            private readonly ICommunicationLogger _inner;

            /// <summary>
            /// 日志操作队列
            /// </summary>
            private readonly ConcurrentQueue<Action> _queue = new ConcurrentQueue<Action>();

            /// <summary>
            /// 队列信号量
            /// <para>用于通知消费线程有新的日志操作</para>
            /// </summary>
            private readonly SemaphoreSlim _signal = new SemaphoreSlim(0);

            /// <summary>
            /// 同步锁
            /// </summary>
            private readonly object _gate = new object();

            /// <summary>
            /// 队列容量
            /// </summary>
            private readonly int _capacity;

            /// <summary>
            /// 是否已关闭
            /// </summary>
            private bool _closed;

            /// <summary>
            /// 丢弃的日志数量
            /// </summary>
            private int _dropped;

            /// <summary>
            /// 获取丢弃的日志数量
            /// </summary>
            public int DroppedCount => Volatile.Read(ref _dropped);

            /// <summary>
            /// 构造函数
            /// </summary>
            /// <param name="inner">内部日志记录器</param>
            /// <param name="capacity">队列容量</param>
            public SafeLogger(ICommunicationLogger inner, int capacity)
            {
                // 1. 保存内部日志记录器
                _inner = inner;

                // 2. 保存队列容量
                _capacity = capacity;

                // 3. 启动消费线程，异步处理日志操作
                _ = Task.Run(ConsumeAsync);
            }

            /// <summary>
            /// 写入日志操作到队列
            /// </summary>
            /// <param name="action">日志操作</param>
            private void Write(Action action)
            {
                lock (_gate)
                {
                    // 1. 检查是否已关闭或队列已满
                    if (_closed || _queue.Count >= _capacity)
                    {
                        // 1.1 增加丢弃计数
                        Interlocked.Increment(ref _dropped);
                        return;
                    }

                    // 2. 将日志操作加入队列
                    _queue.Enqueue(action);

                    // 3. 通知消费线程有新的日志操作
                    _signal.Release();
                }
            }

            /// <summary>
            /// 消费日志操作
            /// </summary>
            /// <returns>异步任务</returns>
            private async Task ConsumeAsync()
            {
                while (true)
                {
                    // 1. 等待队列信号
                    await _signal.WaitAsync().ConfigureAwait(false);

                    // 2. 尝试从队列中取出日志操作
                    Action action;
                    if (_queue.TryDequeue(out action))
                    {
                        // 2.1 执行日志操作
                        try { action(); } catch (Exception ex) { Debug.WriteLine(ex); }
                    }

                    lock (_gate)
                    {
                        // 3. 检查是否已关闭且队列为空
                        if (_closed && _queue.IsEmpty)
                        {
                            // 3.1 退出消费循环
                            return;
                        }
                    }
                }
            }

            /// <summary>
            /// 释放资源
            /// </summary>
            public void Dispose()
            {
                lock (_gate)
                {
                    // 1. 检查是否已关闭
                    if (_closed)
                    {
                        return;
                    }

                    // 2. 标记为已关闭
                    _closed = true;

                    // 3. 通知消费线程退出
                    _signal.Release();
                }
            }

            /// <summary>
            /// 记录请求发送
            /// </summary>
            public void LogRequestSent(string id, byte addr, byte fc, byte[] data, DateTime time)
            {
                // 1. 克隆数据（避免外部修改）
                var snapshot = (byte[])data.Clone();

                // 2. 将日志操作加入队列
                Write(() => _inner.LogRequestSent(id, addr, fc, snapshot, time));
            }

            /// <summary>
            /// 记录响应接收
            /// </summary>
            public void LogResponseReceived(string id, byte[] data, DateTime time, long ms)
            {
                // 1. 克隆数据（避免外部修改）
                var snapshot = (byte[])data.Clone();

                // 2. 将日志操作加入队列
                Write(() => _inner.LogResponseReceived(id, snapshot, time, ms));
            }

            /// <summary>
            /// 记录请求完成
            /// </summary>
            public void LogRequestCompleted(string id, string reason, string error = null) =>
                // 将日志操作加入队列
                Write(() => _inner.LogRequestCompleted(id, reason, error));

            /// <summary>
            /// 记录通信错误
            /// </summary>
            public void LogCommunicationError(string id, string type, string message, Exception ex = null) =>
                // 将日志操作加入队列
                Write(() => _inner.LogCommunicationError(id, type, message, ex));

            /// <summary>
            /// 记录缓冲区操作
            /// </summary>
            public void LogBufferOperation(string op, int size, string reason) =>
                // 将日志操作加入队列
                Write(() => _inner.LogBufferOperation(op, size, reason));
        }
    }
}
