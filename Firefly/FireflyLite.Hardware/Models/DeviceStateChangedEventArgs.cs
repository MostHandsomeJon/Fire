using System;

namespace FireflyLite.Hardware.Models
{
    /// <summary>
    /// 设备状态变化事件参数
    /// <para>
    /// 当设备状态变化时触发的事件参数。
    /// </para>
    /// </summary>
    public class DeviceStateChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 设备键名
        /// </summary>
        public string DeviceKey { get; set; }

        /// <summary>
        /// 设备类型（字符串形式，如 "Galvo"、"Camera"、"Motion"）
        /// </summary>
        public string DeviceType { get; set; }

        /// <summary>
        /// 旧状态
        /// </summary>
        public DeviceState OldState { get; set; }

        /// <summary>
        /// 新状态
        /// </summary>
        public DeviceState NewState { get; set; }

        /// <summary>
        /// 状态变化时间
        /// </summary>
        public DateTime ChangedAtUtc { get; set; }

        /// <summary>
        /// 错误信息（如果有）
        /// </summary>
        public string ErrorMessage { get; set; }
    }
}
