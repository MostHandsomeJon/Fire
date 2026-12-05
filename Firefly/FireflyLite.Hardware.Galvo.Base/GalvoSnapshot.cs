using System;

namespace FireflyLite.Hardware.Galvo.Base
{
    /// <summary>
    /// 振镜运行时快照
    /// </summary>
    public class GalvoSnapshot
    {
        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool Connected { get; set; }

        /// <summary>
        /// 是否正在标刻
        /// </summary>
        public bool IsMarking { get; set; }

        /// <summary>
        /// 板卡序列号
        /// </summary>
        public int SerialNumber { get; set; }

        /// <summary>
        /// 已加载的模板文件路径
        /// </summary>
        public string LoadedTemplatePath { get; set; }

        /// <summary>
        /// 最后一次SDK错误码
        /// </summary>
        public int LastErrorCode { get; set; }

        /// <summary>
        /// 读取时间（UTC）
        /// </summary>
        public DateTime ReadAtUtc { get; set; }
    }
}
