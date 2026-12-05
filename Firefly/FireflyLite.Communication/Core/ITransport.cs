using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 传输层接口
    /// <para>
    /// 抽象底层通信方式（串口、TCP、UDP等），提供统一的传输接口。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 传输层与协议层解耦，同一传输方式可用于不同协议
    /// - 支持同步和异步操作，适应不同业务场景
    /// - 完善的错误处理机制，确保通信错误不会导致程序崩溃
    /// - 提供丰富的事件通知，便于监控和日志记录
    /// </para>
    /// <para>
    /// 错误处理策略：
    /// - 所有方法都不会因异常而终止程序
    /// - 错误通过 ErrorOccurred 事件通知调用者
    /// - 连接状态变化通过 ConnectionStateChanged 事件通知
    /// - 支持取消令牌，允许优雅取消操作
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 工业设备通信（串口、以太网）
    /// - 网络通信（TCP客户端/服务器）
    /// - 设备模拟和测试
    /// </para>
    /// </summary>
    public interface ITransport : IDisposable
    {
        /// <summary>
        /// 传输层唯一标识
        /// <para>用于在日志和调试中标识不同的传输实例</para>
        /// </summary>
        string TransportId { get; }

        /// <summary>
        /// 是否已连接
        /// <para>指示传输层当前是否处于连接状态</para>
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 本地地址
        /// <para>本地绑定的地址（如串口名称、本地IP和端口）</para>
        /// </summary>
        string LocalAddress { get; }

        /// <summary>
        /// 远程地址
        /// <para>远程连接的地址（如远程IP和端口）</para>
        /// </summary>
        string RemoteAddress { get; }

        /// <summary>
        /// 数据接收事件
        /// <para>
        /// 当接收到数据时触发。
        /// </para>
        /// <para>
        /// 注意：
        /// - 事件处理程序不应抛出未捕获的异常
        /// - 建议使用 try-catch 捕获处理逻辑中的异常
        /// - 处理时间应尽可能短，避免阻塞接收线程
        /// </para>
        /// </summary>
        event EventHandler<byte[]> DataReceived;

        /// <summary>
        /// 错误发生事件
        /// <para>
        /// 当传输层发生错误时触发，所有错误都会通过此事件通知。
        /// </para>
        /// <para>
        /// 注意：
        /// - 必须订阅此事件以获取错误信息
        /// - 事件参数包含详细的错误类型和异常信息
        /// - 建议记录日志并根据错误类型采取相应措施
        /// </para>
        /// </summary>
        event EventHandler<TransportErrorEventArgs> ErrorOccurred;

        /// <summary>
        /// 连接状态变化事件
        /// <para>
        /// 当连接状态发生变化时触发（如连接、断开、错误等）。
        /// </para>
        /// <para>
        /// 用途：
        /// - 监控连接状态
        /// - 触发重连逻辑
        /// - 更新UI状态
        /// </para>
        /// </summary>
        event EventHandler<ConnectionStateChangedEventArgs> ConnectionStateChanged;

        /// <summary>
        /// 连接（异步）
        /// <para>
        /// 建立与远程设备的连接。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 连接失败通过异常或失败的 Task 返回
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 连接状态通过 ConnectionStateChanged 事件通知
        /// </para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌，用于取消连接操作</param>
        /// <returns>连接任务</returns>
        Task ConnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 连接（同步）
        /// <para>
        /// 同步版本的连接方法，适用于需要等待连接完成的场景。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 连接失败通过异常返回
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 超时不保证底层驱动已停止；实现应说明其取消能力
        /// </para>
        /// </summary>
        /// <param name="timeout">超时时间，超过此时间未连接成功则放弃</param>
        void Connect(TimeSpan timeout);

        /// <summary>
        /// 断开连接（异步）
        /// <para>
        /// 断开与远程设备的连接，释放资源。
        /// </para>
        /// <para>
        /// 注意：
        /// - 断开操作是幂等的，多次调用不会出错
        /// - 断开后 IsConnected 属性应返回 false
        /// </para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>断开任务</returns>
        Task DisconnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 断开连接（同步）
        /// <para>
        /// 同步版本的断开方法。
        /// </para>
        /// </summary>
        void Disconnect();

        /// <summary>
        /// 发送数据（异步）
        /// <para>
        /// 向远程设备发送数据。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 发送失败通过异常或失败的 Task 返回
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 建议检查任务结果以确认发送是否成功
        /// </para>
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>发送任务</returns>
        Task SendAsync(byte[] data, CancellationToken cancellationToken = default);

        /// <summary>
        /// 发送数据（同步）
        /// <para>
        /// 同步版本的发送方法。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 发送失败通过异常返回
        /// - 错误通过 ErrorOccurred 事件通知
        /// - 超时不代表数据未发送，不应据此自动重发
        /// </para>
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">超时时间</param>
        void Send(byte[] data, TimeSpan timeout);

        /// <summary>
        /// 接收数据（异步）
        /// <para>
        /// 从远程设备接收数据。
        /// </para>
        /// <para>
        /// 注意：
        /// - 此方法会阻塞直到接收到数据或超时
        /// - 建议使用 DataReceived 事件替代此方法进行异步接收
        /// </para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>接收到的数据</returns>
        Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 接收数据（同步）
        /// <para>
        /// 同步版本的接收方法。
        /// </para>
        /// </summary>
        /// <param name="timeout">超时时间</param>
        /// <returns>接收到的数据</returns>
        byte[] Receive(TimeSpan timeout);
    }
}
