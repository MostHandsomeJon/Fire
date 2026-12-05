using System;
using System.Threading.Tasks;

namespace FireflyLite.Communication.Channels
{
    /// <summary>
    /// 通道处理器接口
    /// <para>
    /// 用于管道模式的消息处理，类似Netty的ChannelHandler。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 处理器链式调用，每个处理器处理特定类型的消息
    /// - 支持消息拦截、转换、增强
    /// - 异步处理，避免阻塞
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 日志记录
    /// - 心跳检测
    /// - 消息加密/解密
    /// - 消息压缩/解压
    /// - 业务逻辑处理
    /// </para>
    /// </summary>
    public interface IChannelHandler
    {
        /// <summary>
        /// 处理器名称
        /// <para>用于标识和查找处理器</para>
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 处理接收到的消息
        /// <para>
        /// 当通道接收到消息时，按处理器链顺序调用此方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="context">通道上下文</param>
        /// <param name="message">消息</param>
        /// <returns>处理任务</returns>
        Task HandleReceivedAsync<T>(IChannelHandlerContext context, T message);

        /// <summary>
        /// 处理发送的消息
        /// <para>
        /// 当通道发送消息时，按处理器链逆序调用此方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="context">通道上下文</param>
        /// <param name="message">消息</param>
        /// <returns>处理任务</returns>
        Task HandleSentAsync<T>(IChannelHandlerContext context, T message);

        /// <summary>
        /// 处理异常
        /// <para>
        /// 当处理过程中发生异常时调用。
        /// </para>
        /// </summary>
        /// <param name="context">通道上下文</param>
        /// <param name="exception">异常</param>
        /// <returns>处理任务</returns>
        Task HandleExceptionAsync(IChannelHandlerContext context, Exception exception);

        /// <summary>
        /// 处理器激活
        /// <para>
        /// 当处理器被添加到管道并激活时调用。
        /// </para>
        /// </summary>
        /// <param name="context">通道上下文</param>
        /// <returns>激活任务</returns>
        Task HandlerActivatedAsync(IChannelHandlerContext context);

        /// <summary>
        /// 处理器停用
        /// <para>
        /// 当处理器从管道移除或管道关闭时调用。
        /// </para>
        /// </summary>
        /// <param name="context">通道上下文</param>
        /// <returns>停用任务</returns>
        Task HandlerDeactivatedAsync(IChannelHandlerContext context);
    }
}
