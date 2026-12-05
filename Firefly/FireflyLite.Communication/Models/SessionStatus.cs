using System;

namespace FireflyLite.Communication.Models
{
    /// <summary>统一观测入口。null 表示该会话未提供此指标，不能解释为零。
    /// 各组件在自己的锁内采样，不承诺跨组件原子快照；累计值不随重连清零。</summary>
    public sealed class SessionDiagnostics
    {
        public SessionStatus Status { get; }
        public DateTime ObservedAtUtc { get; } = DateTime.UtcNow;
        public DispatcherDiagnostics Dispatcher { get; }
        /// <summary>纯帧会话或无诊断能力的第三方调度器为 null。</summary>
        public RequestStatistics Requests { get; }
        public long? PendingRequests { get; }
        public int? RequestCapacity { get; }
        public long? DroppedPushNotifications { get; }
        public long? DiscardedStaleResponses { get; }
        internal SessionDiagnostics(SessionStatus status, DispatcherDiagnostics dispatcher = null,
            long? pending = null, int? capacity = null, long? droppedPush = null, long? stale = null,
            RequestStatistics requests = null)
        {
            Status = status; Dispatcher = dispatcher; PendingRequests = pending;
            RequestCapacity = capacity; DroppedPushNotifications = droppedPush; DiscardedStaleResponses = stale;
            Requests = requests ?? dispatcher?.Requests;
        }
    }

    public interface ICommunicationSessionDiagnostics : ICommunicationSessionState
    {
        SessionDiagnostics GetDiagnostics();
    }

    public enum SessionState { Disconnected, Connecting, Ready, Disconnecting, RecoveryRequired, ReconnectRequired, Closing, Closed, Faulted, Draining }

    /// <summary>通信准入快照，不代表设备就绪，也不预留队列容量；提交时仍须重新校验。</summary>
    public sealed class SessionStatus
    {
        public SessionState State { get; }
        public bool IsTransportConnected { get; }
        public bool CanSubmitRequest => State == SessionState.Ready;
        public bool RequiresReconnect { get; }
        public bool RequiresResynchronization { get; }
        public int ConnectionEpoch { get; }
        public string LastError { get; }
        public DateTime ObservedAtUtc { get; } = DateTime.UtcNow;
        public SessionStatus(SessionState state, bool connected, int epoch, bool reconnect = false,
            bool resynchronization = false, string lastError = null)
        {
            if (!Enum.IsDefined(typeof(SessionState), state)) throw new ArgumentOutOfRangeException(nameof(state));
            State = state; IsTransportConnected = connected; ConnectionEpoch = epoch;
            RequiresReconnect = reconnect; RequiresResynchronization = resynchronization; LastError = lastError;
        }
    }

    public interface ICommunicationSessionState { SessionStatus GetStatus(); }

    /// <summary>本地会话不具备准入条件，不表示目标从站离线。</summary>
    public sealed class SessionUnavailableException : InvalidOperationException
    {
        public SessionStatus Status { get; }
        public SessionUnavailableException(SessionStatus status) : base("会话当前不可提交请求：" +
            (status ?? throw new ArgumentNullException(nameof(status))).State) { Status = status; }
    }

    /// <summary>驱动取得写入锁后发现传输已断开，尚未开始本次写入；不证明上层管线从未转发过数据。</summary>
    public sealed class TransportUnavailableException : InvalidOperationException
    {
        public string TransportId { get; }
        public TransportUnavailableException(string transportId) : base("传输当前未连接，尚未开始本次驱动写入")
        { TransportId = transportId ?? throw new ArgumentNullException(nameof(transportId)); }
    }

    /// <summary>关闭超时只结束调用方等待；后台清理继续，不证明资源已经安全释放。</summary>
    public sealed class ShutdownStatus
    {
        public string Stage { get; }
        public int PendingOperations { get; }
        public DateTime? StartedAtUtc { get; }
        public bool IsCompleted { get; }
        public string Error { get; }
        internal ShutdownStatus(string stage, int pending, DateTime? started, bool completed, string error)
        { Stage = stage; PendingOperations = pending; StartedAtUtc = started; IsCompleted = completed; Error = error; }
    }

    public sealed class CommunicationShutdownTimeoutException : TimeoutException
    {
        public ShutdownStatus Shutdown { get; }
        internal CommunicationShutdownTimeoutException(ShutdownStatus status)
            : base("通信关闭等待超期，后台清理仍在继续；阶段=" + status.Stage + ", 未完成操作=" + status.PendingOperations)
        { Shutdown = status; }
    }
}
