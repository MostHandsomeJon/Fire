using System;
using System.Threading.Tasks;

namespace FireflyLite.Communication.Channels
{
    /// <summary>
    /// 通道上下文接口
    /// <para>
    /// 提供处理器运行时的上下文信息，用于处理器之间的通信和协作。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 封装通道、管道、处理器等运行时信息
    /// - 提供消息传递机制，实现处理器链
    /// - 支持附加属性，用于自定义数据传递
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 处理器间传递消息
    /// - 访问通道和管道信息
    /// - 存储处理器特定的状态
    /// </para>
    /// </summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public interface IChannelHandlerContext
    {
        /// <summary>
        /// 通道
        /// <para>当前上下文所属的通道</para>
        /// </summary>
        Core.IChannel Channel { get; }

        /// <summary>
        /// 当前处理器
        /// <para>当前正在执行的处理器</para>
        /// </summary>
        IChannelHandler Handler { get; }

        /// <summary>
        /// 管道
        /// <para>当前上下文所属的管道</para>
        /// </summary>
        IChannelPipeline Pipeline { get; }

        /// <summary>
        /// 传递给下一个处理器
        /// <para>
        /// 将接收到的消息传递给处理器链中的下一个处理器。
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">消息</param>
        /// <returns>传递任务</returns>
        Task FireReceivedAsync<T>(T message);

        /// <summary>
        /// 传递发送事件给下一个处理器
        /// <para>
        /// 将发送的消息传递给处理器链中的上一个处理器。
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">消息</param>
        /// <returns>传递任务</returns>
        Task FireSentAsync<T>(T message);

        /// <summary>
        /// 触发异常处理
        /// <para>
        /// 将异常传递给处理器链中的异常处理器。
        /// </para>
        /// </summary>
        /// <param name="exception">异常</param>
        /// <returns>处理任务</returns>
        Task FireExceptionAsync(Exception exception);

        /// <summary>
        /// 关闭通道
        /// <para>
        /// 关闭当前通道，释放资源。
        /// </para>
        /// </summary>
        /// <returns>关闭任务</returns>
        Task CloseAsync();
    }
}
