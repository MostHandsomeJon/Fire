using System.Collections.Generic;

namespace FireflyLite.Model.Devices
{
    /// <summary>
    /// 一次离线装配的结果。里面是已经读好的配置对象，不表示设备已经连接。
    /// </summary>
    public sealed class DeviceAssembly
    {
        /// <summary>
        /// 创建一份空结果。
        /// </summary>
        public DeviceAssembly()
        {
            Cameras = new List<CameraAssembly>();
            Galvos = new List<GalvoAssembly>();
            Issues = new List<AssemblyIssue>();
        }

        /// <summary>
        /// 本次读取的 DeviceConfig.json 完整路径。界面用来标明数据来源。
        /// </summary>
        public string ConfigFilePath { get; set; }

        /// <summary>
        /// Config 目录的完整路径。
        /// </summary>
        public string ConfigRoot { get; set; }

        /// <summary>
        /// DeviceConfig.json 里写的点云输出目录，例如 Output\Ply。
        /// </summary>
        public string PlyPath { get; set; }

        /// <summary>
        /// DeviceConfig.json 里写的网格输出目录，例如 Output\Stl。
        /// </summary>
        public string StlPath { get; set; }

        /// <summary>
        /// 点云输出目录的完整路径。
        /// </summary>
        public string PlyFullPath { get; set; }

        /// <summary>
        /// 网格输出目录的完整路径。
        /// </summary>
        public string StlFullPath { get; set; }

        /// <summary>
        /// 已装配的相机。
        /// </summary>
        public List<CameraAssembly> Cameras { get; private set; }

        /// <summary>
        /// 已装配的振镜。
        /// </summary>
        public List<GalvoAssembly> Galvos { get; private set; }

        /// <summary>
        /// 装配检查发现的问题。没有问题才算通过。
        /// </summary>
        public List<AssemblyIssue> Issues { get; private set; }

        /// <summary>
        /// 是否没有任何装配问题。
        /// </summary>
        public bool IsValid
        {
            get { return Issues.Count == 0; }
        }
    }

    /// <summary>
    /// 一台相机装配完成后的内存对象。
    /// </summary>
    public sealed class CameraAssembly
    {
        /// <summary>
        /// 设备 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// DeviceConfig.json 里这台相机的原始装配项，包括设备文件路径以及各资源的 Key 和相对路径。
        /// 界面用它显示“装配了什么、路径写的是什么”，即使资源文件读失败，这里依然有值。
        /// </summary>
        public CameraAssemblyConfig Reference
        {
            get;
            set;
        }

        /// <summary>
        /// 设备文件内容。文件读失败时为空。
        /// </summary>
        public CameraDeviceFile Device { get; set; }

        /// <summary>
        /// 采集参数。品牌不同的文件用不同的具体类型。
        /// </summary>
        public CameraCaptureConfig Capture { get; set; }

        /// <summary>
        /// 内参。
        /// </summary>
        public CameraIntrinsicConfig Intrinsic { get; set; }

        /// <summary>
        /// 外参。这台相机没有装配外参时为空。
        /// </summary>
        public CameraExtrinsicConfig Extrinsic { get; set; }
    }

    /// <summary>
    /// 一台振镜装配完成后的内存对象。
    /// </summary>
    public sealed class GalvoAssembly
    {
        /// <summary>
        /// 设备 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// DeviceConfig.json 里这台振镜的原始装配项，包括设备文件路径和校正文件相对路径。
        /// 校正文件路径解析失败时，这里依然保留原始写法。
        /// </summary>
        public GalvoAssemblyConfig Reference
        {
            get;
            set;
        }

        /// <summary>
        /// 设备文件内容。
        /// </summary>
        public GalvoDeviceFile Device { get; set; }

        /// <summary>
        /// 校正文件的完整路径。
        /// </summary>
        public string CorrectionFullPath { get; set; }
    }

    /// <summary>
    /// 装配问题所属的资源类型。界面据此知道问题出在设备的哪一块。
    /// </summary>
    public enum AssemblyResourceType
    {
        /// <summary>
        /// DeviceConfig.json 本身，如输出目录、没有设备可归属的问题。
        /// </summary>
        DeviceConfig,

        /// <summary>
        /// 设备文件，以及设备自带的文件（如振镜的网口配置文件）。
        /// </summary>
        Device,

        /// <summary>
        /// 采集参数。
        /// </summary>
        Capture,

        /// <summary>
        /// 内参。
        /// </summary>
        Intrinsic,

        /// <summary>
        /// 外参。
        /// </summary>
        Extrinsic,

        /// <summary>
        /// 振镜校正文件。
        /// </summary>
        Correction
    }

    /// <summary>
    /// 一条装配问题。只说明离线配置哪里对不上，不判断标定在真实设备上是否有效。
    /// </summary>
    public sealed class AssemblyIssue
    {
        /// <summary>
        /// 记录一条问题。
        /// </summary>
        /// <param name="deviceKey">问题所属设备的 Key。问题不属于某台设备（如输出目录）或设备 Key 本身为空时为 null。</param>
        /// <param name="resourceType">问题出在哪一类资源上。</param>
        /// <param name="filePath">相关文件。还没定位到文件时可以为空。</param>
        /// <param name="fieldName">相关字段。</param>
        /// <param name="message">说明。</param>
        public AssemblyIssue(string deviceKey, AssemblyResourceType resourceType, string filePath, string fieldName, string message)
        {
            DeviceKey = deviceKey;
            ResourceType = resourceType;
            FilePath = filePath;
            FieldName = fieldName;
            Message = message;
        }

        /// <summary>
        /// 问题所属设备的 Key。不属于某台设备时为 null。
        /// </summary>
        public string DeviceKey
        {
            get;
            private set;
        }

        /// <summary>
        /// 问题出在哪一类资源上。
        /// </summary>
        public AssemblyResourceType ResourceType
        {
            get;
            private set;
        }

        /// <summary>
        /// 相关文件路径。
        /// </summary>
        public string FilePath { get; private set; }

        /// <summary>
        /// 相关字段。
        /// </summary>
        public string FieldName { get; private set; }

        /// <summary>
        /// 说明。
        /// </summary>
        public string Message { get; private set; }
    }
}
