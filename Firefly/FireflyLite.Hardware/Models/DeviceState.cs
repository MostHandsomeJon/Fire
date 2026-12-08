namespace FireflyLite.Hardware.Models
{
    /// <summary>
    /// 设备状态枚举
    /// <para>
    /// 表示设备报告的运行状态。枚举自身不执行转换验证，也不提供实时性或可靠性保证。
    /// </para>
    /// <para>
    /// 原有设计中的典型状态转换（仅说明意图，不是本枚举强制执行的规则）：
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
        /// <para>报告连接已经建立，不表示其他准备条件已满足。</para>
        /// </summary>
        Connected,

        /// <summary>
        /// 空闲
        /// <para>报告设备处于空闲状态；仅用于状态描述，不构成安全许可。</para>
        /// </summary>
        Idle,

        /// <summary>
        /// 忙碌
        /// <para>报告设备正在处理任务；本枚举不执行并发限制。</para>
        /// </summary>
        Busy,

        /// <summary>
        /// 错误
        /// <para>报告设备发生错误；仅凭该状态无法确定故障原因或物理状态。</para>
        /// </summary>
        Error,

        /// <summary>
        /// 关闭中
        /// <para>报告正在关闭；不表示关闭已经完成。</para>
        /// </summary>
        Closing
    }
}
