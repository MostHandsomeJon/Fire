using System;

namespace FireflyLite.Hardware.Galvo.Base.Events
{
    /// <summary>
    /// 振镜标刻完成事件参数
    /// <para>
    /// 当振镜标刻完成时触发的事件参数。
    /// </para>
    /// </summary>
    public class GalvoMarkCompletedEventArgs : EventArgs
    {
        /// <summary>
        /// 设备键名
        /// </summary>
        public string DeviceKey { get; set; }

        /// <summary>
        /// 标刻开始时间
        /// </summary>
        public DateTime StartTimeUtc { get; set; }

        /// <summary>
        /// 标刻结束时间
        /// </summary>
        public DateTime EndTimeUtc { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage { get; set; }
    }
}
