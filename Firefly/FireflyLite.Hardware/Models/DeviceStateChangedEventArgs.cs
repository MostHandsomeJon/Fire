using System;

namespace FireflyLite.Hardware.Models
{
    /// <summary>
    /// 设备状态变化事件参数
    /// <para>
    /// 描述一次状态变化通知；数据由发布方赋值。
    /// 属性可变，不保证通知顺序、实时性或线程安全。
    /// </para>
    /// </summary>
    public class DeviceStateChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 发布方填写的设备登记键；未必等同于设备序列号。
        /// </summary>
        public string DeviceKey { get; set; }

        /// <summary>
        /// 设备类型（字符串形式，如 "Galvo"、"Camera"、"Motion"）
        /// </summary>
        public string DeviceType { get; set; }

        /// <summary>
        /// 发布方报告的变化前状态；默认枚举值不代表已经确认过实际状态。
        /// </summary>
        public DeviceState OldState { get; set; }

        /// <summary>
        /// 发布方报告的变化后状态；不能单独作为当前实时状态的证明。
        /// </summary>
        public DeviceState NewState { get; set; }

        /// <summary>
        /// 发布方填写的 UTC 时间；本类型不验证 Kind 或时间先后关系。
        /// </summary>
        public DateTime ChangedAtUtc { get; set; }

        /// <summary>
        /// 可选诊断信息；为空不代表已经确认不存在故障。
        /// </summary>
        public string ErrorMessage { get; set; }
    }
}
