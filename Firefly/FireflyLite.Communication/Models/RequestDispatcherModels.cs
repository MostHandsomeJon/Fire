using System;

namespace FireflyLite.Communication.Models
{
    /// <summary>旧请求在进入帧发送前遇到连接代龄变化；这是未发送的连接失效，不是驱动写入错误。</summary>
    public sealed class ConnectionEpochExpiredException : System.IO.IOException
    {
        public int ExpectedEpoch { get; }
        public int ActualEpoch { get; }
        public ConnectionEpochExpiredException(int expectedEpoch, int actualEpoch)
            : base("请求所属连接已失效，禁止将旧请求提交到新连接")
        {
            if (expectedEpoch == actualEpoch) throw new ArgumentException("连接代龄必须已经改变");
            ExpectedEpoch = expectedEpoch; ActualEpoch = actualEpoch;
        }
    }

    /// <summary>取消的发送确定性。false 表示调度器已原子撤销排队请求，驱动不会再收到它。</summary>
    public sealed class RequestCanceledException : OperationCanceledException
    {
        public bool MayHaveBeenSent { get; }
        /// <summary>取消到达时已接收并验证终态响应；不应再触发未知结果恢复。</summary>
        public bool OutcomeKnown { get; }
        public RequestCanceledException(bool mayHaveBeenSent, System.Threading.CancellationToken token)
            : this(mayHaveBeenSent, false, token) { }
        public RequestCanceledException(bool mayHaveBeenSent, bool outcomeKnown, System.Threading.CancellationToken token)
            : base(mayHaveBeenSent ? "请求已获发送许可，取消不撤销设备操作" : "排队请求已取消，尚未发送", token)
        { MayHaveBeenSent = mayHaveBeenSent; OutcomeKnown = outcomeKnown; }
    }

    /// <summary>
    /// 请求状态
    /// </summary>
    /// <summary>本地准入拒绝：请求未发送，不应计入设备离线或自动无限重试。</summary>
    public sealed class PayloadBudgetExceededException : InvalidOperationException
    {
        public long RequestedBytes { get; }
        public long AvailableBytes { get; }
        public PayloadBudgetExceededException(long requestedBytes, long availableBytes)
            : base("请求载荷超出单请求或待处理字节预算")
        { RequestedBytes = requestedBytes; AvailableBytes = availableBytes; }
    }

    public enum RequestState
    {
        /// <summary>
        /// 已入队
        /// </summary>
        Queued,

        /// <summary>
        /// 发送中
        /// </summary>
        Sending,

        /// <summary>
        /// 等待响应
        /// </summary>
        Waiting,

        /// <summary>
        /// 成功完成
        /// </summary>
        Succeeded,

        /// <summary>
        /// 超时
        /// </summary>
        TimedOut,

        /// <summary>
        /// 已取消
        /// </summary>
        Cancelled,

        /// <summary>
        /// 发送失败
        /// </summary>
        SendFailed,

        /// <summary>协议异常响应。</summary>
        ProtocolFailed
    }

    /// <summary>
    /// 通信请求
    /// <para>
    /// 封装通信请求的所有必要信息。
    /// </para>
    /// </summary>
    public class CommunicationRequest
    {
        /// <summary>
        /// 请求ID
        /// <para>软件内部请求标识，用于日志追踪和响应匹配</para>
        /// <para>注意：对于 Modbus RTU，这不代表协议中存在相同的请求 ID</para>
        /// </summary>
        public string RequestId { get; set; }

        /// <summary>
        /// 目标地址
        /// <para>目标从站地址或通信端点（如 Modbus 从站地址）</para>
        /// </summary>
        public string TargetAddress { get; set; }

        /// <summary>
        /// 请求载荷
        /// <para>已完成协议编码的请求数据</para>
        /// </summary>
        public byte[] Payload { get; set; }

        /// <summary>
        /// 超时时间
        /// <para>请求执行超时时间</para>
        /// </summary>
        public TimeSpan Timeout { get; set; }

        /// <summary>
        /// 请求优先级
        /// <para>数值越小优先级越高，防止周期轮询长期占用队列</para>
        /// </summary>
        public int Priority { get; set; }

        /// <summary>
        /// 响应匹配器
        /// <para>协议响应匹配逻辑，用于验证响应是否匹配请求</para>
        /// </summary>
        public Func<byte[], bool> ResponseMatcher { get; set; }

        /// <summary>识别协议异常帧；返回异常表示请求以协议错误结束。</summary>
        public Func<byte[], Exception> ResponseErrorMatcher { get; set; }
    }

    /// <summary>
    /// 通信响应
    /// <para>
    /// 封装通信响应的所有信息。
    /// </para>
    /// </summary>
    public class CommunicationResponse
    {
        /// <summary>
        /// 请求ID
        /// <para>对应的请求ID</para>
        /// </summary>
        public string RequestId { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 响应数据
        /// </summary>
        public byte[] Data { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public Exception Error { get; set; }

        /// <summary>
        /// 完成原因
        /// </summary>
        public RequestCompletionReason CompletionReason { get; set; }

        /// <summary>保守的发送证据：调度器已进入发送阶段，不代表字节写完或设备执行。
        /// 超时、断连和发送异常均不得据此自动重放命令。</summary>
        public bool MayHaveBeenSent => SendTimeUtc.HasValue;

        /// <summary>仅确认收到匹配且验证通过的响应（包括协议异常响应）；不代表业务动作完成。</summary>
        public bool HasValidatedResponse =>
            (CompletionReason == RequestCompletionReason.Success && IsSuccess && Data != null)
            || (CompletionReason == RequestCompletionReason.ProtocolError && Data != null);

        /// <summary>
        /// 入队时间（UTC）
        /// <para>请求加入调度器队列的时间</para>
        /// </summary>
        public DateTime QueuedTimeUtc { get; set; }

        /// <summary>
        /// 发送时间（UTC）
        /// <para>调度器进入发送阶段的时间；不是驱动写入完成或设备执行的证明。</para>
        /// </summary>
        public DateTime? SendTimeUtc { get; set; }

        /// <summary>
        /// 完成时间（UTC）
        /// </summary>
        public DateTime CompletedTimeUtc { get; set; }

        /// <summary>
        /// 总耗时（毫秒）
        /// <para>从入队到完成的总耗时</para>
        /// </summary>
        public long DurationMs => (long)(CompletedTimeUtc - QueuedTimeUtc).TotalMilliseconds;

        /// <summary>
        /// 排队耗时（毫秒）
        /// <para>从入队到开始发送的耗时，未发送时为 null</para>
        /// </summary>
        public long? QueueDurationMs => SendTimeUtc.HasValue
            ? (long?)(SendTimeUtc.Value - QueuedTimeUtc).TotalMilliseconds : null;

        /// <summary>
        /// 通信耗时（毫秒）
        /// <para>从开始发送到完成的耗时，未发送时为 null</para>
        /// </summary>
        public long? CommunicationDurationMs => SendTimeUtc.HasValue
            ? (long?)(CompletedTimeUtc - SendTimeUtc.Value).TotalMilliseconds : null;
    }

    /// <summary>
    /// 请求发送事件参数
    /// </summary>
    public class RequestSendEventArgs : EventArgs
    {
        internal Func<TimeSpan> RemainingTimeProvider { get; set; }
        /// <summary>请求总期限的剩余时间；包含此前排队和发送回调等待耗时。</summary>
        public TimeSpan RemainingTimeout => RemainingTimeProvider != null ? RemainingTimeProvider() :
            (Request as CommunicationRequest)?.Timeout ?? TimeSpan.Zero;
        /// <summary>
        /// 请求ID
        /// </summary>
        public string RequestId { get; set; }

        /// <summary>
        /// 请求对象
        /// </summary>
        public object Request { get; set; }

        /// <summary>
        /// 请求类型
        /// </summary>
        public Type RequestType { get; set; }

        /// <summary>
        /// 发送时间
        /// </summary>
        public DateTime SendTimeUtc { get; set; }
    }

    /// <summary>
    /// 请求完成事件参数
    /// </summary>
    public class RequestCompletedEventArgs : EventArgs
    {
        /// <summary>
        /// 请求ID
        /// </summary>
        public string RequestId { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 响应数据
        /// </summary>
        public byte[] Response { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public Exception Error { get; set; }

        /// <summary>
        /// 完成原因
        /// </summary>
        public RequestCompletionReason CompletionReason { get; set; }

        /// <summary>
        /// 入队时间
        /// </summary>
        public DateTime QueuedTimeUtc { get; set; }

        /// <summary>
        /// 发送时间（未进入发送回调时为 null）
        /// </summary>
        public DateTime? SendTimeUtc { get; set; }

        /// <summary>
        /// 完成时间
        /// </summary>
        public DateTime CompletedTimeUtc { get; set; }

        /// <summary>
        /// 耗时（毫秒）
        /// </summary>
        public long? DurationMs => SendTimeUtc.HasValue
            ? (long?)(CompletedTimeUtc - SendTimeUtc.Value).TotalMilliseconds : null;
    }

    /// <summary>
    /// 请求完成原因
    /// </summary>
    public enum RequestCompletionReason
    {
        /// <summary>
        /// 成功收到响应
        /// </summary>
        Success,

        /// <summary>
        /// 超时
        /// </summary>
        Timeout,

        /// <summary>
        /// 取消
        /// </summary>
        Cancelled,

        /// <summary>
        /// 发送错误
        /// </summary>
        SendError,

        /// <summary>收到完整且校验通过的协议异常响应。</summary>
        ProtocolError,

        /// <summary>
        /// 调度器已关闭
        /// </summary>
        DispatcherClosed,

        /// <summary>接收链路或接收缓冲失败。</summary>
        ReceiveError,
        /// <summary>响应拆帧器或响应匹配器执行失败。</summary>
        DecodeError,
        /// <summary>连接中断，当前请求结果无法确认。</summary>
        ConnectionLost,
        /// <summary>本地帧资源准入拒绝，未进入发送管线；不表示设备离线，也不自动重试。</summary>
        AdmissionRejected
    }
}
