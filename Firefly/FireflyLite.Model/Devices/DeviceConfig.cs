using System.Collections.Generic;

namespace FireflyLite.Model.Devices
{
    /// <summary>
    /// DeviceConfig.json。只记录资源怎么装配，不写设备连接细节。
    /// </summary>
    public sealed class DeviceConfig
    {
        /// <summary>
        /// 点云输出目录。相对于程序目录，不相对于 Config。
        /// </summary>
        public string PlyPath { get; set; }

        /// <summary>
        /// 网格输出目录。相对于程序目录，不相对于 Config。
        /// </summary>
        public string StlPath { get; set; }

        /// <summary>
        /// 相机装配列表。
        /// </summary>
        public List<CameraAssemblyConfig> Camera { get; set; }

        /// <summary>
        /// 振镜装配列表。
        /// </summary>
        public List<GalvoAssemblyConfig> Galvo { get; set; }
    }

    /// <summary>
    /// 一台相机在 DeviceConfig.json 里的装配项。
    /// </summary>
    public sealed class CameraAssemblyConfig
    {
        /// <summary>
        /// 设备 Key。必须等于设备文件里的 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 设备文件路径，相对于 Config。
        /// </summary>
        public string ConfigPath { get; set; }

        /// <summary>
        /// 采集参数。品牌必须和设备一致。
        /// </summary>
        public ResourceReference Capture { get; set; }

        /// <summary>
        /// 内参。品牌和单双目必须和设备一致。
        /// </summary>
        public ResourceReference Intrinsic { get; set; }

        /// <summary>
        /// 外参。格式统一，可以指向任意一份外参资源；不写表示这台相机没有外参。
        /// </summary>
        public ResourceReference Extrinsic { get; set; }
    }

    /// <summary>
    /// 一台振镜在 DeviceConfig.json 里的装配项。
    /// </summary>
    public sealed class GalvoAssemblyConfig
    {
        /// <summary>
        /// 设备 Key。必须等于设备文件里的 Key，也不能和相机 Key 重复。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 设备文件路径，相对于 Config。
        /// </summary>
        public string ConfigPath { get; set; }

        /// <summary>
        /// 校正文件路径，相对于 Config。COR 是二进制，没有业务 Key。
        /// </summary>
        public string CorrectionPath { get; set; }
    }

    /// <summary>
    /// 一份带 Key 的资源引用。Key 必须等于目标文件里的 Key。
    /// </summary>
    public sealed class ResourceReference
    {
        /// <summary>
        /// 资源 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 资源路径，相对于 Config。
        /// </summary>
        public string Path { get; set; }
    }
}
