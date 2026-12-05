using System;

namespace FireflyLite.Hardware.Galvo.Base.Events
{
    /// <summary>
    /// 振镜标刻停止事件参数
    /// <para>
    /// 当振镜标刻停止时触发的事件参数。
    /// </para>
    /// </summary>
    public class GalvoMarkStoppedEventArgs : EventArgs
    {
        /// <summary>
        /// 设备键名
        /// </summary>
        public string DeviceKey { get; set; }

        /// <summary>
        /// 停止原因
        /// </summary>
        public string StopReason { get; set; }

        /// <summary>
        /// 停止时间
        /// </summary>
        public DateTime StoppedAtUtc { get; set; }
    }
}
