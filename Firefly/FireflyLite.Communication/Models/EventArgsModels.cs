using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Communication.Models
{
    /// <summary>
    /// 消息接收事件参数
    /// <para>
    /// 当通道接收到消息时触发的事件参数。
    /// </para>
    /// </summary>
    public class MessageReceivedEventArgs : EventArgs
    {
        /// <summary>
        /// 消息类型
        /// <para>消息的类型信息，用于类型检查和转换</para>
        /// </summary>
        public Type MessageType { get; set; }

        /// <summary>
        /// 消息对象
        /// <para>解码后的消息对象，使用时需要转换为正确的类型</para>
        /// </summary>
        public object Message { get; set; }

        /// <summary>
        /// 接收时间
        /// <para>UTC时间，便于日志分析和时序分析</para>
        /// </summary>
        public DateTime ReceivedAtUtc { get; set; }
    }

    /// <summary>
    /// 消息发送事件参数
    /// <para>
    /// 当通道发送消息时触发的事件参数。
    /// </para>
    /// </summary>
    public class MessageSentEventArgs : EventArgs
    {
        /// <summary>
        /// 消息类型
        /// <para>消息的类型信息</para>
        /// </summary>
        public Type MessageType { get; set; }

        /// <summary>
        /// 消息对象
        /// <para>发送的消息对象</para>
        /// </summary>
        public object Message { get; set; }

        /// <summary>
        /// 发送时间
        /// <para>UTC时间</para>
        /// </summary>
        public DateTime SentAtUtc { get; set; }

        /// <summary>
        /// 发送的字节数
        /// <para>用于统计流量和性能监控</para>
        /// </summary>
        public int BytesSent { get; set; }
    }

    /// <summary>
    /// 通道错误事件参数
    /// <para>
    /// 当通道发生错误时触发的事件参数。
    /// </para>
    /// </summary>
    public class ChannelErrorEventArgs : EventArgs
    {
        /// <summary>
        /// 错误类型
        /// <para>标识错误的类别，便于分类处理</para>
        /// </summary>
        public ChannelErrorType ErrorType { get; set; }

        /// <summary>
        /// 异常对象
        /// <para>包含异常的详细信息（堆栈跟踪、内部异常等）</para>
        /// </summary>
        public Exception Exception { get; set; }

        /// <summary>
        /// 错误消息
        /// <para>简短的错误描述，适合日志记录</para>
        /// </summary>
        public string ErrorMessage { get; set; }

        /// <summary>
        /// 发生时间
        /// <para>UTC时间，便于日志分析和问题排查</para>
        /// </summary>
        public DateTime ErrorTimeUtc { get; set; }
    }

    /// <summary>
    /// 通道错误类型
    /// <para>
    /// 定义通道可能发生的错误类型，便于分类处理。
    /// </para>
    /// </summary>
    public enum ChannelErrorType
    {
        /// <summary>
        /// 激活失败
        /// <para>通道激活失败（如传输层连接失败）</para>
        /// </summary>
        ActivationFailed,

        /// <summary>
        /// 写入失败
        /// <para>消息写入失败（如编码失败、发送失败）</para>
        /// </summary>
        WriteFailed,

        /// <summary>
        /// 读取失败
        /// <para>消息读取失败（如解码失败、接收失败）</para>
        /// </summary>
        ReadFailed,

        /// <summary>
        /// 编码失败
        /// <para>消息编码失败</para>
        /// </summary>
        EncodeFailed,

        /// <summary>
        /// 解码失败
        /// <para>消息解码失败</para>
        /// </summary>
        DecodeFailed,

        /// <summary>
        /// 超时
        /// <para>操作超时（读写超时、请求-响应超时）</para>
        /// </summary>
        Timeout,

        /// <summary>
        /// 传输层错误
        /// <para>传输层发生的错误</para>
        /// </summary>
        TransportError,

        /// <summary>
        /// 未知错误
        /// <para>未分类的其他错误</para>
        /// </summary>
        Unknown
    }

    /// <summary>
    /// 传输错误事件参数
    /// <para>
    /// 当传输层发生错误时触发的事件参数。
    /// </para>
    /// </summary>
    public class TransportErrorEventArgs : EventArgs
    {
        /// <summary>错误产生时的连接身份。null 表示旧第三方契约；Empty 表示尚未建立连接的操作错误。</summary>
        public Guid? SourceConnectionId { get; }
        public TransportErrorEventArgs() { }
        public TransportErrorEventArgs(Guid sourceConnectionId) { SourceConnectionId = sourceConnectionId; }

        // 每位观察者获得自己的元数据，避免先订阅的诊断代码改写后续会话收到的错误。
        internal TransportErrorEventArgs Snapshot() => new TransportErrorEventArgs(SourceConnectionId, this);
        private TransportErrorEventArgs(Guid? source, TransportErrorEventArgs original)
        {
            SourceConnectionId = source; ErrorType = original.ErrorType; Exception = original.Exception;
            ErrorMessage = original.ErrorMessage; ErrorTimeUtc = original.ErrorTimeUtc;
        }
        /// <summary>
        /// 错误类型
        /// <para>标识错误的类别，便于分类处理</para>
        /// </summary>
        public TransportErrorType ErrorType { get; set; }

        /// <summary>
        /// 异常对象
        /// <para>包含异常的详细信息（堆栈跟踪、内部异常等）</para>
        /// </summary>
        public Exception Exception { get; set; }

        /// <summary>
        /// 错误消息
        /// <para>简短的错误描述，适合日志记录</para>
        /// </summary>
        public string ErrorMessage { get; set; }

        /// <summary>
        /// 发生时间
        /// <para>UTC时间，便于日志分析和问题排查</para>
        /// </summary>
        public DateTime ErrorTimeUtc { get; set; }
    }

    /// <summary>
    /// 传输层错误类型
    /// <para>
    /// 定义传输层可能发生的错误类型，便于分类处理。
    /// </para>
    /// </summary>
    public enum TransportErrorType
    {
        /// <summary>
        /// 连接失败
        /// <para>无法建立连接（如端口被占用、网络不可达等）</para>
        /// </summary>
        ConnectionFailed,

        /// <summary>
        /// 发送失败
        /// <para>数据发送失败（如连接断开、缓冲区满等）</para>
        /// </summary>
        SendFailed,

        /// <summary>
        /// 接收失败
        /// <para>数据接收失败（如连接断开、超时等）</para>
        /// </summary>
        ReceiveFailed,

        /// <summary>
        /// 超时
        /// <para>操作超时（连接、发送、接收超时）</para>
        /// </summary>
        Timeout,

        /// <summary>
        /// 断开连接
        /// <para>连接意外断开（如远程设备关闭、网络中断等）</para>
        /// </summary>
        Disconnected,

        /// <summary>
        /// 未知错误
        /// <para>未分类的其他错误</para>
        /// </summary>
        Unknown
    }

    /// <summary>
    /// 连接状态变化事件参数
    /// <para>
    /// 当传输层连接状态变化时触发的事件参数。
    /// </para>
    /// </summary>
    public class ConnectionStateChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 旧状态
        /// <para>状态变化前的连接状态</para>
        /// </summary>
        public ConnectionState OldState { get; set; }

        /// <summary>
        /// 新状态
        /// <para>状态变化后的连接状态</para>
        /// </summary>
        public ConnectionState NewState { get; set; }

        /// <summary>
        /// 变化时间
        /// <para>UTC时间，便于日志分析</para>
        /// </summary>
        public DateTime ChangedAtUtc { get; set; }
    }

    /// <summary>
    /// 连接状态
    /// <para>
    /// 定义传输层的连接状态机。
    /// </para>
    /// <para>
    /// 状态转换：
    /// Disconnected -> Connecting -> Connected
    /// Connected -> Disconnecting -> Disconnected
    /// 任何状态 -> Error -> Disconnected
    /// </para>
    /// </summary>
    public enum ConnectionState
    {
        /// <summary>
        /// 未连接
        /// <para>初始状态或断开后的状态</para>
        /// </summary>
        Disconnected,

        /// <summary>
        /// 连接中
        /// <para>正在尝试建立连接</para>
        /// </summary>
        Connecting,

        /// <summary>
        /// 已连接
        /// <para>连接建立成功，可以进行数据传输</para>
        /// </summary>
        Connected,

        /// <summary>
        /// 断开中
        /// <para>正在关闭连接</para>
        /// </summary>
        Disconnecting,

        /// <summary>
        /// 错误
        /// <para>发生错误，连接不可用</para>
        /// </summary>
        Error
    }
}

