namespace FireflyLite.Model.Devices
{
    /// <summary>
    /// 相机设备文件。只描述这台相机怎么连接。
    /// </summary>
    public sealed class CameraDeviceFile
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
        /// 相机牌子，例如 KWM、RVBUST。
        /// </summary>
        public string Brand { get; set; }

        /// <summary>
        /// 单目 Mono 或双目 Stereo。
        /// </summary>
        public string CameraType { get; set; }

        /// <summary>
        /// IP 地址。还没配置时可以为空。
        /// </summary>
        public string IpAddress { get; set; }

        /// <summary>
        /// 端口。不使用时为空。
        /// </summary>
        public int? Port { get; set; }

        /// <summary>
        /// 连接超时，单位毫秒。
        /// </summary>
        public int ConnectTimeoutMs { get; set; }

        /// <summary>
        /// 接收超时，单位毫秒。
        /// </summary>
        public int ReceiveTimeoutMs { get; set; }

        /// <summary>
        /// 是否纳入当前系统配置。不表示已经连上。
        /// </summary>
        public bool Enabled { get; set; }
    }
}
