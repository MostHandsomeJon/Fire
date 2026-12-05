namespace FireflyLite.Communication.Channels
{
    /// <summary>
    /// 通道管道接口
    /// <para>
    /// 管理处理器链，实现类似Netty的ChannelPipeline功能。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 双向链表结构，支持灵活的处理器添加/移除
    /// - 消息按顺序通过处理器链
    /// - 支持处理器的动态管理
    /// </para>
    /// <para>
    /// 处理器链顺序：
    /// - 接收消息：Head -> Handler1 -> Handler2 -> ... -> Tail
    /// - 发送消息：Tail -> Handler2 -> Handler1 -> ... -> Head
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 消息编解码
    /// - 日志记录
    /// - 心跳检测
    /// - 安全验证
    /// - 业务逻辑处理
    /// </para>
    /// </summary>
    // Reserved design contract; no default pipeline execution implementation is shipped.
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public interface IChannelPipeline
    {
        /// <summary>
        /// 通道
        /// <para>当前管道所属的通道</para>
        /// </summary>
        Core.IChannel Channel { get; }

        /// <summary>
        /// 处理器数量
        /// <para>管道中当前处理器的总数</para>
        /// </summary>
        int HandlerCount { get; }

        /// <summary>
        /// 添加处理器到管道末尾
        /// <para>
        /// 处理器将被添加到链的末尾，在最后处理接收消息，最先处理发送消息。
        /// </para>
        /// </summary>
        /// <param name="handler">处理器</param>
        void AddLast(IChannelHandler handler);

        /// <summary>
        /// 添加处理器到管道开头
        /// <para>
        /// 处理器将被添加到链的开头，最先处理接收消息，最后处理发送消息。
        /// </para>
        /// </summary>
        /// <param name="handler">处理器</param>
        void AddFirst(IChannelHandler handler);

        /// <summary>
        /// 在指定处理器之前添加
        /// <para>
        /// 新处理器将被插入到基准处理器之前。
        /// </para>
        /// </summary>
        /// <param name="baseHandler">基准处理器</param>
        /// <param name="handler">新处理器</param>
        void AddBefore(IChannelHandler baseHandler, IChannelHandler handler);

        /// <summary>
        /// 在指定处理器之后添加
        /// <para>
        /// 新处理器将被插入到基准处理器之后。
        /// </para>
        /// </summary>
        /// <param name="baseHandler">基准处理器</param>
        /// <param name="handler">新处理器</param>
        void AddAfter(IChannelHandler baseHandler, IChannelHandler handler);

        /// <summary>
        /// 移除处理器
        /// </summary>
        /// <param name="handler">处理器</param>
        /// <returns>是否成功移除</returns>
        bool Remove(IChannelHandler handler);

        /// <summary>
        /// 根据名称移除处理器
        /// </summary>
        /// <param name="name">处理器名称</param>
        /// <returns>是否成功移除</returns>
        bool Remove(string name);

        /// <summary>
        /// 替换处理器
        /// </summary>
        /// <param name="oldHandler">旧处理器</param>
        /// <param name="newHandler">新处理器</param>
        /// <returns>是否成功替换</returns>
        bool Replace(IChannelHandler oldHandler, IChannelHandler newHandler);

        /// <summary>
        /// 根据名称获取处理器
        /// </summary>
        /// <param name="name">处理器名称</param>
        /// <returns>处理器</returns>
        IChannelHandler GetHandler(string name);

        /// <summary>
        /// 获取指定类型的处理器
        /// </summary>
        /// <typeparam name="T">处理器类型</typeparam>
        /// <returns>处理器</returns>
        T GetHandler<T>() where T : IChannelHandler;

        /// <summary>
        /// 清空所有处理器
        /// </summary>
        void Clear();
    }
}
