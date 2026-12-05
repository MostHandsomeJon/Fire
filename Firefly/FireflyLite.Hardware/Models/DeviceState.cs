namespace FireflyLite.Hardware.Models
{
    /// <summary>
    /// 设备状态枚举
    /// <para>
    /// 定义设备的运行状态。
    /// </para>
    /// <para>
    /// 状态转换：
    /// Disconnected -> Connecting -> Connected -> Idle
    /// Idle <-> Busy
    /// 任何状态 -> Error -> Disconnected
    /// 任何状态 -> Disconnected
    /// </para>
    /// </summary>
    public enum DeviceState
    {
        /// <summary>
        /// 未连接
        /// <para>设备未连接或已断开</para>
        /// </summary>
        Disconnected,

        /// <summary>
        /// 连接中
        /// <para>正在尝试建立连接</para>
        /// </summary>
        Connecting,

        /// <summary>
        /// 已连接
        /// <para>连接建立成功，可以正常通信</para>
        /// </summary>
        Connected,

        /// <summary>
        /// 空闲
        /// <para>设备已连接且处于空闲状态，可以接收指令</para>
        /// </summary>
        Idle,

        /// <summary>
        /// 忙碌
        /// <para>设备正在执行任务，暂不接收新指令</para>
        /// </summary>
        Busy,

        /// <summary>
        /// 错误
        /// <para>设备发生错误，不可用</para>
        /// </summary>
        Error,

        /// <summary>
        /// 关闭中
        /// <para>正在关闭设备</para>
        /// </summary>
        Closing
    }
}
