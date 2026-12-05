using System;

namespace FireflyLite.Communication.Sessions
{
    /// <summary>会话实际采用的协议拆帧能力，与串口/TCP 等传输介质无关；未知包装器不冒认标准协议。</summary>
    public enum SessionProtocolKind { Custom, ModbusRtu, ModbusTcp }

    /// <summary>
    /// 通信会话配置选项
    /// <para>
    /// 创建会话时复制并验证；之后修改原配置不会改变运行中会话。
    /// </para>
    /// </summary>
    public sealed class CommunicationSessionOptions
    {
        /// <summary>
        /// 最大接收缓冲区大小（字节）
        /// </summary>
        public int MaxReceiveBufferBytes { get; set; } = 4096;

        /// <summary>
        /// 帧组装超时时间
        /// </summary>
        public TimeSpan FrameAssemblyTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>
        /// 超时静默期
        /// </summary>
        public TimeSpan TimeoutQuietPeriod { get; set; } = TimeSpan.FromMilliseconds(100);

        /// <summary>
        /// 无事务关联协议在已发送请求结果不确定后，默认阻止后续请求直到显式确认协议恢复。
        /// 静默等待或重新打开串口不能证明旧响应不会再到达。
        /// 仅当自定义协议具备独立、不可混淆的响应关联机制时才应关闭。
        /// </summary>
        public bool RequireExplicitResynchronization { get; set; } = true;

        /// <summary>
        /// 是否保持传输层打开
        /// </summary>
        public bool LeaveTransportOpen { get; set; }

        /// <summary>
        /// 是否保持调度器打开
        /// </summary>
        public bool LeaveDispatcherOpen { get; set; }

        /// <summary>
        /// 解码错误或接收数据丢失后是否要求重连
        /// </summary>
        public bool RequireReconnectAfterDecodeError { get; set; }

        /// <summary>
        /// 日志队列容量
        /// </summary>
        public int LogQueueCapacity { get; set; } = 256;

        /// <summary>
        /// 创建 Modbus TCP 配置
        /// </summary>
        public static CommunicationSessionOptions ForModbusTcp() => new CommunicationSessionOptions
        {
            TimeoutQuietPeriod = TimeSpan.Zero,
            RequireExplicitResynchronization = false,
            RequireReconnectAfterDecodeError = true
        };

        /// <summary>
        /// 创建配置快照（验证并克隆）
        /// </summary>
        internal CommunicationSessionOptions Snapshot()
        {
            // 1. 验证最大接收缓冲区大小
            if (MaxReceiveBufferBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(MaxReceiveBufferBytes));
            }

            // 2. 验证日志队列容量
            if (LogQueueCapacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(LogQueueCapacity));
            }

            // 3. 验证帧组装超时时间
            if (FrameAssemblyTimeout.TotalMilliseconds < 1 || FrameAssemblyTimeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(FrameAssemblyTimeout));
            }

            // 4. 验证超时静默期
            if (TimeoutQuietPeriod < TimeSpan.Zero || TimeoutQuietPeriod.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(TimeoutQuietPeriod));
            }

            // 5. 创建配置快照（使用 MemberwiseClone 浅拷贝）
            return (CommunicationSessionOptions)MemberwiseClone();
        }
    }
}
