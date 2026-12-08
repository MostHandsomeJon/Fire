using System;
using System.Collections.Generic;

namespace FireflyLite.Hardware.Models
{
    /// <summary>
    /// 设备信息
    /// <para>
    /// 描述某次查询或报告得到的设备信息；不是持续更新的实时状态。
    /// 本类为可变 DTO，不执行字段校验，也不保证线程安全。
    /// </para>
    /// </summary>
    public class DeviceInfo
    {
        /// <summary>
        /// 设备标识；具体来源由实现方提供，不应仅凭此字段推断物理设备身份。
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
        /// 制造商；未取得信息时可为空，不应猜测品牌。
        /// </summary>
        public string Manufacturer { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string Model { get; set; }

        /// <summary>
        /// 厂商报告的固件版本；未知时可为空，不代表 SDK 版本。
        /// </summary>
        public string FirmwareVersion { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// 生成信息时报告的连接状态，不保证查询结束后仍然有效。
        /// 默认 false 也可能表示属性尚未赋值，本类型不能区分未知与未连接。
        /// </summary>
        public bool IsConnected { get; set; }

        /// <summary>
        /// 最后一次报告连接的 UTC 时间；未赋值时为 DateTime 默认值。
        /// 本 DTO 不负责验证 DateTime.Kind，也不代表连接当前仍然有效。
        /// </summary>
        public DateTime LastConnectedTimeUtc { get; set; }

        /// <summary>
        /// 扩展属性
        /// <para>设备特定的额外信息；可为空，值类型由提供方决定。</para>
        /// <para>字典可变；调用方不得假设可并发修改或可以直接序列化到工程文件。</para>
        /// </summary>
        public Dictionary<string, object> ExtendedProperties { get; set; }
    }
}
