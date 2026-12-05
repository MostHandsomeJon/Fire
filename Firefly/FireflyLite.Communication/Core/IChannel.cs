using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 通道接口
    /// <remarks>设计预留，当前没有默认执行实现。正式使用入口为ITransport、CommunicationSession和IRequestDispatcher。</remarks>
    /// <para>
    /// 封装传输层和协议，提供高级通信接口。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 通道是通信的高级抽象，隐藏底层传输和协议细节
    /// - 支持请求-响应模式，简化业务开发
    /// - 提供完善的错误处理机制，确保错误不会导致程序崩溃
    /// - 支持同步和异步操作，适应不同场景
    /// </para>
    /// <para>
    /// 错误处理策略：
    /// - 所有操作失败都不会抛出异常
    /// - 错误通过 ErrorOccurred 事件通知
    /// - 消息发送/接收失败通过对应事件通知
    /// - 支持取消令牌，允许优雅取消操作
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 与设备进行双向通信
    /// - 实现请求-响应协议
    /// - 监听设备主动发送的消息
    /// </para>
    /// </summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public interface IChannel : IDisposable
    {
        /// <summary>
        /// 通道唯一标识
        /// <para>用于在日志和调试中标识不同的通道实例</para>
        /// </summary>
        string ChannelId { get; }

        /// <summary>
        /// 通道名称
        /// <para>便于人类识别的通道名称（如"Galvo-Channel-1"）</para>
        /// </summary>
        string ChannelName { get; }

        /// <summary>
        /// 是否已激活
        /// <para>指示通道是否处于激活状态（已连接并可通信）</para>
        /// </summary>
        bool IsActive { get; }

        /// <summary>
        /// 传输层
        /// <para>底层的传输实现（TCP、串口等）</para>
        /// </summary>
        ITransport Transport { get; }

        /// <summary>
        /// 协议
        /// <para>使用的通信协议（二进制、文本等）</para>
        /// </summary>
        IProtocol Protocol { get; }

        /// <summary>
        /// 消息接收事件
        /// <para>
        /// 当接收到并解码成功消息时触发。
        /// </para>
        /// <para>
        /// 注意：
        /// - 事件处理程序不应抛出未捕获的异常
        /// - 建议使用 try-catch 捕获处理逻辑中的异常
        /// - 处理时间应尽可能短，避免阻塞接收线程
        /// </para>
        /// </summary>
        event EventHandler<MessageReceivedEventArgs> MessageReceived;

        /// <summary>
        /// 消息发送事件
        /// <para>
        /// 当消息成功发送并编码时触发。
        /// </para>
        /// <para>
        /// 用途：
        /// - 记录发送日志
        /// - 统计发送量
        /// - 性能监控
        /// </para>
        /// </summary>
        event EventHandler<MessageSentEventArgs> MessageSent;

        /// <summary>
        /// 通道错误事件
        /// <para>
        /// 当通道发生错误时触发，所有错误都会通过此事件通知。
        /// </para>
        /// <para>
        /// 注意：
        /// - 必须订阅此事件以获取错误信息
        /// - 事件参数包含详细的错误类型和异常信息
        /// - 建议记录日志并根据错误类型采取相应措施
        /// </para>
        /// </summary>
        event EventHandler<ChannelErrorEventArgs> ErrorOccurred;

        /// <summary>
        /// 激活通道（异步）
        /// <para>
        /// 激活通道，建立底层传输连接。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 激活失败不会抛出异常
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 建议检查通道的 IsActive 属性确认激活状态
        /// </para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>激活任务</returns>
        Task ActivateAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 激活通道（同步）
        /// <para>
        /// 同步版本的激活方法。
        /// </para>
        /// </summary>
        /// <param name="timeout">超时时间</param>
        void Activate(TimeSpan timeout);

        /// <summary>
        /// 关闭通道（异步）
        /// <para>
        /// 关闭通道，断开底层传输连接，释放资源。
        /// </para>
        /// <para>
        /// 注意：
        /// - 关闭操作是幂等的，多次调用不会出错
        /// - 关闭后 IsActive 属性应返回 false
        /// </para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>关闭任务</returns>
        Task CloseAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 关闭通道（同步）
        /// <para>
        /// 同步版本的关闭方法。
        /// </para>
        /// </summary>
        void Close();

        /// <summary>
        /// 写入消息（异步）
        /// <para>
        /// 编码并发送消息到远程设备。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 发送失败不会抛出异常
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 建议检查任务结果以确认发送是否成功
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要发送的消息</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>写入任务</returns>
        Task WriteAsync<T>(T message, CancellationToken cancellationToken = default);

        /// <summary>
        /// 写入消息（同步）
        /// <para>
        /// 同步版本的写入方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要发送的消息</param>
        /// <param name="timeout">超时时间</param>
        void Write<T>(T message, TimeSpan timeout);

        /// <summary>
        /// 读取消息（异步）
        /// <para>
        /// 从远程设备接收并解码消息。
        /// </para>
        /// <para>
        /// 注意：
        /// - 此方法会阻塞直到接收到消息或超时
        /// - 建议使用 MessageReceived 事件替代此方法进行异步接收
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>消息</returns>
        Task<T> ReadAsync<T>(CancellationToken cancellationToken = default);

        /// <summary>
        /// 读取消息（同步）
        /// <para>
        /// 同步版本的读取方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="timeout">超时时间</param>
        /// <returns>消息</returns>
        T Read<T>(TimeSpan timeout);

        /// <summary>
        /// 请求-响应模式（异步）
        /// <para>
        /// 发送请求并等待响应，简化请求-响应协议的实现。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 请求发送失败或响应接收失败不会抛出异常
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 超时时返回默认值，错误通过事件通知
        /// </para>
        /// </summary>
        /// <typeparam name="TRequest">请求类型</typeparam>
        /// <typeparam name="TResponse">响应类型</typeparam>
        /// <param name="request">请求消息</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>响应消息</returns>
        Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// 请求-响应模式（同步）
        /// <para>
        /// 同步版本的请求-响应方法。
        /// </para>
        /// </summary>
        /// <typeparam name="TRequest">请求类型</typeparam>
        /// <typeparam name="TResponse">响应类型</typeparam>
        /// <param name="request">请求消息</param>
        /// <param name="timeout">超时时间</param>
        /// <returns>响应消息</returns>
        TResponse Request<TRequest, TResponse>(TRequest request, TimeSpan timeout);
    }
}
