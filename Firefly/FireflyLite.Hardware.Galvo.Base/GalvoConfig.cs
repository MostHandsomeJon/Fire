namespace FireflyLite.Hardware.Galvo.Base
{
    /// <summary>
    /// 振镜配置
    /// </summary>
    public class GalvoConfig
    {
        /// <summary>
        /// 工作路径
        /// </summary>
        public string WorkPath { get; set; }

        /// <summary>
        /// 校正文件路径
        /// </summary>
        public string CorrectionFilePath { get; set; }

        /// <summary>
        /// 板卡序列号
        /// </summary>
        public int SerialNumber { get; set; }
    }
}
