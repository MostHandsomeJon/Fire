using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Dispatching
{
    /// <summary>可选扩展：按故障来源结束活动请求，不影响已有调度器实现。</summary>
    public interface IRequestFailureSink
    {
        void OnRequestError(string requestId, RequestCompletionReason reason, Exception error);
    }
    /// <summary>
    /// 请求调度器接口
    /// <para>
    /// 负责请求的发送队列管理、超时控制、取消操作和响应匹配。
    /// </para>
    /// <para>
    /// 职责：
    /// - 维护请求队列，确保请求按顺序发送（串行调度）
    /// - 管理请求超时，超时后取消并清理
    /// - 匹配响应到对应的请求，避免响应误匹配
    /// - 支持请求取消，允许主动取消等待中的请求
    /// - 支持请求优先级，防止轮询占用队列
    /// </para>
    /// <para>
    /// 设计原则：
    /// - 不负责具体的协议编码解码（由 IProtocol 负责）
    /// - 不负责具体的物理通信（由 ITransport 负责）
    /// - 不负责从站信息管理（由 Rs485MultiSlaveManager 负责）
    /// - 只负责请求的调度和响应的匹配
    /// </para>
    /// <para>
    /// 可靠性要求：
    /// - 同一物理总线使用共享调度器（队列隔离）
    /// - 当前请求完成或终止后才能处理下一个（请求串行）
    /// - 校验响应合法性，拒绝错误帧（响应匹配）
    /// - 超时后正确结束等待、解除订阅（超时取消）
    /// - 停止时取消待处理请求，等待任务退出（生命周期）
    /// </para>
    /// <para>
    /// 使用场景：
    /// - RS485 半双工总线请求串行化
    /// - TCP 请求-响应匹配
    /// - 自动轮询与主动控制的统一调度
    /// </para>
    /// </summary>
    public interface IRequestDispatcher : IDisposable
    {
        /// <summary>
        /// 调度器ID
        /// <para>用于标识不同的调度器实例</para>
        /// </summary>
        string DispatcherId { get; }

        /// <summary>
        /// 是否启用
        /// <para>调度器是否处于启用状态</para>
        /// </summary>
        bool IsEnabled { get; set; }

        /// <summary>
        /// 请求发送事件
        /// <para>
        /// 当请求准备发送时触发，由订阅者负责实际的编码和发送。
        /// </para>
        /// </summary>
        event EventHandler<RequestSendEventArgs> RequestSending;

        /// <summary>
        /// 请求完成事件
        /// <para>
        /// 当请求完成（成功、超时或取消）时触发。
        /// </para>
        /// </summary>
        event EventHandler<RequestCompletedEventArgs> RequestCompleted;

        /// <summary>
        /// 调度请求（异步）
        /// <para>
        /// 将请求加入发送队列，等待响应。
        /// </para>
        /// </summary>
        /// <param name="request">通信请求对象</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>通信响应任务</returns>
        Task<CommunicationResponse> DispatchAsync(
            CommunicationRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 处理接收到的响应
        /// <para>
        /// 当接收到响应数据时调用，调度器会尝试匹配到对应的请求。
        /// </para>
        /// </summary>
        /// <param name="response">响应数据</param>
        /// <param name="requestId">请求ID（用于匹配）</param>
        void OnResponseReceived(byte[] response, string requestId = null);

        /// <summary>
        /// 处理发送错误
        /// <para>
        /// 当发送过程中发生错误时调用。
        /// </para>
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="error">错误信息</param>
        void OnSendError(string requestId, Exception error);

        /// <summary>
        /// 取消指定请求
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <returns>是否成功取消</returns>
        bool CancelRequest(string requestId);

        /// <summary>
        /// 获取当前等待中的请求数量
        /// </summary>
        int PendingRequestCount { get; }

        /// <summary>
        /// 清空所有等待中的请求
        /// <para>
        /// 取消所有等待中的请求，用于断线或关闭连接时清理。
        /// </para>
        /// </summary>
        void ClearPendingRequests();

        /// <summary>停止接收新请求，结束队列和活动请求，等待调度任务真正退出。</summary>
        Task StopAsync();
    }
}
