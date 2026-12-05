using System;
using System.Collections.Generic;

namespace FireflyLite.Hardware.Models
{
    /// <summary>
    /// 设备信息
    /// <para>
    /// 设备的详细信息。
    /// </para>
    /// </summary>
    public class DeviceInfo
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public string DeviceId { get; set; }

        /// <summary>
        /// 设备名称
        /// </summary>
        public string DeviceName { get; set; }

        /// <summary>
        /// 设备类型
        /// </summary>
        public string DeviceType { get; set; }

        /// <summary>
        /// 制造商
        /// </summary>
        public string Manufacturer { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string Model { get; set; }

        /// <summary>
        /// 固件版本
        /// </summary>
        public string FirmwareVersion { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// 连接状态
        /// </summary>
        public bool IsConnected { get; set; }

        /// <summary>
        /// 最后连接时间
        /// </summary>
        public DateTime LastConnectedTimeUtc { get; set; }

        /// <summary>
        /// 扩展属性
        /// <para>设备特定的额外信息</para>
        /// </summary>
        public Dictionary<string, object> ExtendedProperties { get; set; }
    }
}
