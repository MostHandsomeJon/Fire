namespace FireflyLite.Model.Devices
{
    /// <summary>
    /// 振镜设备文件。只描述这台振镜本身。校正文件不写在这里。
    /// </summary>
    public sealed class GalvoDeviceFile
    {
        /// <summary>
        /// 设备 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 显示名称。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// IP 地址。
        /// </summary>
        public string IpAddress { get; set; }

        /// <summary>
        /// 端口。
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 板卡序列号。
        /// </summary>
        public int SN { get; set; }

        /// <summary>
        /// 网口配置文件。相对于程序目录，不是 Config 里的标定资源。
        /// </summary>
        public string EtherNetConfigFilePath { get; set; }

        /// <summary>
        /// 激光器类型（如 Fiber、CO2）。Current 为英文 Key。
        /// </summary>
        public NamedOption LaserType { get; set; }

        /// <summary>
        /// 振镜协议（如 XY2_100_16）。Current 为英文 Key。
        /// </summary>
        public NamedOption GalvoProtocol { get; set; }

        /// <summary>
        /// 是否纳入当前系统配置。不表示已经连上。
        /// </summary>
        public bool Enabled { get; set; }
    }
}
