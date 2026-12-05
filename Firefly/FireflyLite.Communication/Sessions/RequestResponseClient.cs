using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Dispatching;
using FireflyLite.Communication.Logging;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;

namespace FireflyLite.Communication.Sessions
{
    /// <summary>仅公开资源与所有权配置，不提供关闭未知结果隔离的开关。</summary>
    public sealed class RequestResponseClientOptions
    {
        public int RequestCapacity { get; set; } = 256;
        public int MaxRequestPayloadBytes { get; set; } = 1024 * 1024;
        public long MaxPendingPayloadBytes { get; set; } = 16L * 1024 * 1024;
        public int MaxReceiveBufferBytes { get; set; } = 4096;
        public TimeSpan FrameAssemblyTimeout { get; set; } = TimeSpan.FromSeconds(5);
        public int LogQueueCapacity { get; set; } = 256;
        public bool LeaveTransportOpen { get; set; }
        internal RequestResponseClientOptions Snapshot(int frameLimit)
        {
            if (RequestCapacity < 1 || MaxRequestPayloadBytes < frameLimit || MaxPendingPayloadBytes < frameLimit ||
                MaxReceiveBufferBytes < frameLimit || LogQueueCapacity < 1 ||
                FrameAssemblyTimeout.TotalMilliseconds < 1 || FrameAssemblyTimeout.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(RequestResponseClientOptions), "资源配置必须容纳协议单帧上限，容量及期限必须为正");
            return (RequestResponseClientOptions)MemberwiseClone();
        }
    }

    /// <summary>业务解码与线上的校验终态分别保留；Value 无效时不悄悄返回数值零。</summary>
    public sealed class ProtocolReply<T>
    {
        private readonly CommunicationResponse _wire;
        private readonly T _value;
        public bool IsSuccess => _wire.IsSuccess && DecodeError == null;
        public bool HasValue => IsSuccess;
        public T Value => HasValue ? _value : throw new InvalidOperationException("请求或业务解码未成功，请先检查应答状态", Error);
        public Exception DecodeError { get; }
        public Exception Error => DecodeError ?? _wire.Error;
        public CommunicationResponse WireResponse => ProtocolExchangeEvidence.Copy(_wire);
        internal ProtocolReply(CommunicationResponse wire, T value, Exception decodeError)
        { _wire = ProtocolExchangeEvidence.Copy(wire); _value = value; DecodeError = decodeError; }
        public bool TryGetValue(out T value) { value = HasValue ? _value : default(T); return HasValue; }
    }

    /// <summary>最终交付超时/取消时保留已确认的线应答，弱关联仅在当前进程及原异常生命周期内有效。</summary>
    public static class ProtocolExchangeEvidence
    {
        private static readonly ConditionalWeakTable<Exception, CommunicationResponse> Evidence = new ConditionalWeakTable<Exception, CommunicationResponse>();
        private static readonly object Gate = new object();
        public static CommunicationResponse GetResponse(Exception error)
        {
            if (error == null) return null;
            lock (Gate) { CommunicationResponse value; return Evidence.TryGetValue(error, out value) ? Copy(value) : null; }
        }
        internal static void Preserve(Exception error, CommunicationResponse wire)
        { lock (Gate) { Evidence.Remove(error); Evidence.Add(error, Copy(wire)); } }
        internal static CommunicationResponse Copy(CommunicationResponse wire) => new CommunicationResponse
        {
            RequestId = wire.RequestId, IsSuccess = wire.IsSuccess, CompletionReason = wire.CompletionReason,
            Data = wire.Data == null ? null : (byte[])wire.Data.Clone(), Error = wire.Error,
            QueuedTimeUtc = wire.QueuedTimeUtc, SendTimeUtc = wire.SendTimeUtc, CompletedTimeUtc = wire.CompletedTimeUtc
        };
    }

    /// <summary>
    /// 通用的单在途请求客户端。协议回调只解释数据；现有会话负责准入、期限、来源及未知结果隔离。
    /// 独占一个协议实例和一个 Transport，不暴露底层可写会话，不自动重试、重连或确认设备恢复。
    /// </summary>
    public sealed class RequestResponseClient<TRequest, TResponse> : IDisposable, ICommunicationSessionDiagnostics, ITransactionSpaceSession
    {
        private readonly object _gate = new object();
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);
        private readonly RequestResponseProtocolBase<TRequest, TResponse> _protocol;
        private readonly RequestDispatcher _dispatcher;
        private readonly CommunicationSession _session;
        private readonly int _capacity;
        private long _localAdmissionRejections;
        private readonly ShutdownTracker _shutdown = new ShutdownTracker();
        private readonly TaskCompletionSource<bool> _drained = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _generation, _activeWork;
        private bool _initialized, _changing, _disposed, _admissionPaused;
        private SessionState _transition;
        private Task _disposeTask;
        public string ProtocolName => _protocol.Name;
        public Version ProtocolVersion => _protocol.Version;
        public long LocalAdmissionRejections { get { ProtocolCallbackScope.Check(); lock (_gate) return _localAdmissionRejections; } }
        public int ProtocolOperationsInProgress { get { ProtocolCallbackScope.Check(); lock (_gate) return _activeWork; } }
        public bool IsDrained
        {
            get
            {
                ProtocolCallbackScope.Check();
                bool dispatcherDrained = _dispatcher.IsDrained;
                lock (_gate) return _activeWork == 0 && dispatcherDrained;
            }
        }

        public RequestResponseClient(ITransport transport, RequestResponseProtocolBase<TRequest, TResponse> protocol,
            RequestResponseClientOptions options = null, ICommunicationLogger logger = null)
        {
            if (transport == null) throw new ArgumentNullException(nameof(transport));
            // 不接管仍然打开的旧连接。宿主先关闭/排空旧所有者，再交付给新客户端建立新的来源身份。
            if (transport.IsConnected) throw new ArgumentException("创建协议客户端时 Transport 必须尚未连接，禁止接管旧的活动连接", nameof(transport));
            _protocol = protocol ?? throw new ArgumentNullException(nameof(protocol));
            var settings = (options ?? new RequestResponseClientOptions()).Snapshot(protocol.MaxFrameBytes);
            _capacity = settings.RequestCapacity;
            ProtocolCallbackScope.Check(); protocol.Bind();
            try
            {
                _dispatcher = new RequestDispatcher(Guid.NewGuid().ToString("N"), settings.RequestCapacity,
                    settings.MaxRequestPayloadBytes, settings.MaxPendingPayloadBytes);
                bool tcp = protocol is ModbusTcpRequestResponseProtocol;
                bool rtu = protocol is ModbusRtuRequestResponseProtocol;
                // 只有封闭的内置适配器选择标准拆帧入口，保留 TCP 事务号不复用；自定义名称不能冒认能力。
                CommunicationSession.ResponseFrameExtractor extractor = protocol.TryExtract;
                if (tcp) extractor = ModbusTcpRequests.TryExtractResponseFrame;
                else if (rtu) extractor = ModbusRtuProtocol.TryExtractResponseFrame;
                _session = new CommunicationSession(transport, _dispatcher, logger, extractor, new CommunicationSessionOptions
                {
                    MaxReceiveBufferBytes = settings.MaxReceiveBufferBytes, FrameAssemblyTimeout = settings.FrameAssemblyTimeout,
                    LogQueueCapacity = settings.LogQueueCapacity, LeaveTransportOpen = settings.LeaveTransportOpen,
                    RequireExplicitResynchronization = !tcp, RequireReconnectAfterDecodeError = true,
                    TimeoutQuietPeriod = tcp ? TimeSpan.Zero : TimeSpan.FromMilliseconds(100)
                });
            }
            catch { _dispatcher?.Dispose(); protocol.UndoFailedBinding(); throw; }
        }

        public async Task<ProtocolReply<TResponse>> SendAsync(TRequest request, TimeSpan timeout,
            CancellationToken token = default(CancellationToken), int priority = 0)
        {
            ProtocolCallbackScope.Check();
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(timeout));
            token.ThrowIfCancellationRequested();
            var watch = Stopwatch.StartNew();
            var initial = _session.GetStatus();
            int generation;
            lock (_gate)
            {
                CheckReady(initial);
                // 编码前也限制条数，避免大量被拒请求先各自产生协议帧副本。回调/解码未退出继续占用名额。
                if (_activeWork >= _capacity) { _localAdmissionRejections++; throw new RequestQueueFullException(_capacity); }
                generation = _generation; _activeWork++;
            }
            CommunicationResponse wire = null;
            try
            {
                token.ThrowIfCancellationRequested();
                if (watch.Elapsed >= timeout) throw new TimeoutException("协议准入超过总期限，未提交请求");
                var encoded = _protocol.Encode(request);
                token.ThrowIfCancellationRequested();
                var remaining = timeout - watch.Elapsed;
                if (remaining.TotalMilliseconds < 1) throw new TimeoutException("协议组包超过总期限，未提交请求");
                // 不持客户端锁等待接收锁。会话在其准入锁内检查客户端代龄，既防串代，又不阻塞关闭状态查询。
                var outbound = new CommunicationRequest
                    {
                        RequestId = Guid.NewGuid().ToString("N"), Payload = encoded, Timeout = remaining, Priority = priority,
                        ResponseMatcher = response => _protocol.Matches(encoded, response),
                        ResponseErrorMatcher = response => _protocol.GetResponseError(encoded, response)
                    };
                var pending = _session.SendCheckedAsync(outbound, token, () =>
                    {
                        // 等待接收锁也消耗调用期限；在真实准入处扣除，不能重新获得完整排队时间。
                        if (token.IsCancellationRequested) throw new RequestCanceledException(false, token);
                        var admissionRemaining = timeout - watch.Elapsed;
                        if (admissionRemaining.TotalMilliseconds < 1) throw new TimeoutException("协议准入超过总期限，未提交请求");
                        outbound.Timeout = admissionRemaining;
                        lock (_gate)
                        {
                            CheckReady(initial);
                            if (generation != _generation) throw new SessionUnavailableException(MergeStatus(initial));
                        }
                    });
                wire = await pending.ConfigureAwait(false);
                TResponse value = default(TResponse); Exception decodeError = null;
                if (wire.IsSuccess)
                {
                    try { value = _protocol.Decode(wire.Data); }
                    catch (Exception error) { decodeError = error; }
                }
                // 回调不可抢占；返回后才能检查最终交付期限。线应答保留，解码错误不伪装成设备未响应。
                if (token.IsCancellationRequested) throw new RequestCanceledException(wire.MayHaveBeenSent, wire.HasValidatedResponse, token);
                if (wire.IsSuccess && watch.Elapsed >= timeout) throw new TimeoutException("协议解码/交付超过总期限，已确认的应答仍予保留", decodeError);
                return new ProtocolReply<TResponse>(wire, value, decodeError);
            }
            catch (Exception error) { if (wire != null) ProtocolExchangeEvidence.Preserve(error, wire); throw; }
            finally { ExitWork(); }
        }

        private void CheckReady(SessionStatus source)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(RequestResponseClient<TRequest, TResponse>));
            if (!_initialized || _changing || _admissionPaused || !source.CanSubmitRequest) throw new SessionUnavailableException(MergeStatus(source));
        }
        private void ExitWork()
        {
            lock (_gate)
            {
                _activeWork--;
                if (_disposed && _activeWork == 0) _drained.TrySetResult(true);
            }
        }
        public Task ConnectAsync(CancellationToken token = default(CancellationToken)) => ChangeConnectionAsync(true, token);
        public Task DisconnectAsync(CancellationToken token = default(CancellationToken)) => ChangeConnectionAsync(false, token);
        private async Task ChangeConnectionAsync(bool connect, CancellationToken token)
        {
            ProtocolCallbackScope.Check();
            await _lifecycle.WaitAsync(token).ConfigureAwait(false);
            bool entered = false;
            try
            {
                bool dispatcherDrained = !connect || _dispatcher.IsDrained;
                lock (_gate)
                {
                    if (_disposed) throw new ObjectDisposedException(nameof(RequestResponseClient<TRequest, TResponse>));
                    if (connect && (_activeWork != 0 || !dispatcherDrained))
                        throw new InvalidOperationException("连接前须排空协议操作；如需终止旧操作请先显式断开");
                    _activeWork++; entered = true; _changing = true; _generation++;
                    _transition = connect ? SessionState.Connecting : SessionState.Disconnecting;
                }
                if (connect)
                {
                    var previous = _session.GetStatus();
                    // 驱动意外断开但故障通知尚未交付时，也显式建立新会话代龄，不能沿用旧 TCP 事务空间。
                    if (_initialized && !previous.IsTransportConnected) await _session.DisconnectAsync(token).ConfigureAwait(false);
                    await _session.ConnectAsync(token).ConfigureAwait(false);
                    bool reset = !_initialized || previous.ConnectionEpoch != _session.GetStatus().ConnectionEpoch;
                    lock (_gate) { if (_disposed) throw new ObjectDisposedException(nameof(RequestResponseClient<TRequest, TResponse>)); }
                    try { if (reset) _protocol.Reset(); }
                    catch { lock (_gate) _initialized = false; throw; }
                    var connected = _session.GetStatus();
                    lock (_gate) { _initialized = true; _admissionPaused = _admissionPaused && !connected.CanSubmitRequest; }
                }
                else
                {
                    await _session.DisconnectAsync(token).ConfigureAwait(false);
                    lock (_gate) _initialized = false;
                }
            }
            finally
            {
                if (entered) { lock (_gate) _changing = false; ExitWork(); }
                _lifecycle.Release();
            }
        }
        public void ConfirmProtocolResynchronized()
        {
            ProtocolCallbackScope.Check();
            if (!_lifecycle.Wait(0)) throw new InvalidOperationException("连接改变期间不能确认恢复");
            try
            {
                lock (_gate) { if (_disposed) throw new ObjectDisposedException(nameof(RequestResponseClient<TRequest, TResponse>)); }
                _session.ConfirmProtocolResynchronized();
            }
            finally { _lifecycle.Release(); }
        }
        public SessionStatus GetStatus()
        {
            ProtocolCallbackScope.Check();
            return MergeStatus(_session.GetStatus());
        }
        private SessionStatus MergeStatus(SessionStatus source)
        {
            lock (_gate)
            {
                var state = _disposed ? (_disposeTask != null && _disposeTask.IsFaulted ? SessionState.Faulted :
                    _disposeTask != null && _disposeTask.Status == TaskStatus.RanToCompletion ? SessionState.Closed : SessionState.Closing)
                    : _changing ? _transition : !_initialized ? SessionState.Disconnected : _admissionPaused ? SessionState.Draining : source.State;
                return new SessionStatus(state, source.IsTransportConnected, source.ConnectionEpoch, source.RequiresReconnect,
                    source.RequiresResynchronization, source.LastError);
            }
        }
        public SessionDiagnostics GetDiagnostics()
        {
            ProtocolCallbackScope.Check();
            var source = _session.GetDiagnostics();
            return new SessionDiagnostics(GetStatus(), source.Dispatcher, source.PendingRequests, source.RequestCapacity,
                requests: source.Requests);
        }
        public TransactionSpaceSnapshot GetTransactionSpace()
        {
            ProtocolCallbackScope.Check();
            var source = _session.GetTransactionSpace();
            lock (_gate) return new TransactionSpaceSnapshot(source, source.IsDrained && _activeWork == 0);
        }
        public void PauseAdmissionForRotation()
        {
            ProtocolCallbackScope.Check();
            _session.GetTransactionSpace(); // 不支持的协议在改变本地准入门之前拒绝。
            lock (_gate)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(RequestResponseClient<TRequest, TResponse>));
                _admissionPaused = true;
            }
            _session.PauseAdmissionForRotation();
        }
        public ShutdownStatus GetShutdownStatus()
        {
            ProtocolCallbackScope.Check();
            lock (_gate) { if (_disposed && _activeWork != 0) _shutdown.Report("WaitingForProtocolOperations", _activeWork); }
            return _shutdown.GetStatus();
        }
        public Task DisposeAsync()
        {
            ProtocolCallbackScope.Check();
            lock (_gate)
            {
                if (_disposeTask != null) return _disposeTask;
                _disposed = true; _generation++; _shutdown.Start();
                if (_activeWork == 0) _drained.TrySetResult(true);
                _disposeTask = Task.Run(async () =>
                {
                    _shutdown.Report("StoppingSession");
                    await _session.DisposeAsync().ConfigureAwait(false);
                    _shutdown.Report("WaitingForProtocolOperations");
                    await _drained.Task.ConfigureAwait(false);
                });
                _shutdown.Attach(_disposeTask); return _disposeTask;
            }
        }
        public Task DisposeAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken))
        {
            ProtocolCallbackScope.Check();
            return ShutdownWait.WaitAsync(DisposeAsync, timeout, token, GetShutdownStatus);
        }
        public void Dispose() { var ignored = DisposeAsync(); }
    }
}
