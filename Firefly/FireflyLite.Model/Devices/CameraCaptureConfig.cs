using System.Collections.Generic;

namespace FireflyLite.Model.Devices
{
    /// <summary>
    /// 采集参数的公共部分。具体字段按品牌分开，不能混用。
    /// </summary>
    public abstract class CameraCaptureConfig
    {
        /// <summary>
        /// 采集参数资源 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 相机牌子。必须和设备文件的 Brand 一致。
        /// </summary>
        public string Brand { get; set; }
    }

    /// <summary>
    /// 带当前值和可选项的参数。Current 必须是 Options 的英文 Key。
    /// </summary>
    public sealed class NamedOption
    {
        /// <summary>
        /// 当前选中的英文 Key。
        /// </summary>
        public string Current { get; set; }

        /// <summary>
        /// 英文 Key 到界面中文的对照。
        /// </summary>
        public Dictionary<string, string> Options { get; set; }
    }

    /// <summary>
    /// Kwm 采集参数。曝光时间单位是微秒。
    /// </summary>
    public sealed class KwmCaptureConfig : CameraCaptureConfig
    {
        /// <summary>
        /// 拍照前是否把参数写进相机。
        /// </summary>
        public bool ApplyParametersBeforeCapture { get; set; }

        /// <summary>
        /// 引擎模式。
        /// </summary>
        public NamedOption EngineMode { get; set; }

        /// <summary>
        /// 显示深度下限，单位毫米。
        /// </summary>
        public double DepthMinMm { get; set; }

        /// <summary>
        /// 显示深度上限，单位毫米。
        /// </summary>
        public double DepthMaxMm { get; set; }

        /// <summary>
        /// 增益。
        /// </summary>
        public double Gain { get; set; }

        /// <summary>
        /// 曝光时间，单位微秒。
        /// </summary>
        public int ExposureTimeUs { get; set; }

        /// <summary>
        /// 投影亮度。
        /// </summary>
        public int LedCurrent { get; set; }

        /// <summary>
        /// 是否显示过曝区域。
        /// </summary>
        public bool ShowOverexposure { get; set; }

        /// <summary>
        /// 置信度阈值。
        /// </summary>
        public double Confidence { get; set; }

        /// <summary>
        /// 平滑等级。
        /// </summary>
        public int SmoothLevel { get; set; }

        /// <summary>
        /// 曝光模式，以及重复曝光、高动态的参数。
        /// </summary>
        public KwmExposureMode ExposureMode { get; set; }
    }

    /// <summary>
    /// Kwm 曝光模式。
    /// </summary>
    public sealed class KwmExposureMode
    {
        /// <summary>
        /// 当前模式的英文 Key。
        /// </summary>
        public string Current { get; set; }

        /// <summary>
        /// 英文 Key 到界面中文的对照。
        /// </summary>
        public Dictionary<string, string> Options { get; set; }

        /// <summary>
        /// 重复曝光。只有 Current 为 Repeat 时使用。
        /// </summary>
        public KwmRepeatExposure Repeat { get; set; }

        /// <summary>
        /// 高动态。只有 Current 为 Hdr 时使用。
        /// </summary>
        public KwmHdrExposure Hdr { get; set; }
    }

    /// <summary>
    /// Kwm 重复曝光次数。
    /// </summary>
    public sealed class KwmRepeatExposure
    {
        /// <summary>
        /// 次数，范围 0 到 10。
        /// </summary>
        public int Count { get; set; }
    }

    /// <summary>
    /// Kwm 高动态参数。
    /// </summary>
    public sealed class KwmHdrExposure
    {
        /// <summary>
        /// 有效组数。只用 Items 的前 Count 组。
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// 每一组的曝光时间和投影亮度。
        /// </summary>
        public List<KwmHdrItem> Items { get; set; }
    }

    /// <summary>
    /// Kwm 高动态的一组参数。
    /// </summary>
    public sealed class KwmHdrItem
    {
        /// <summary>
        /// 曝光时间，单位微秒。
        /// </summary>
        public int ExposureTimeUs { get; set; }

        /// <summary>
        /// 投影亮度。
        /// </summary>
        public int LedCurrent { get; set; }
    }

    /// <summary>
    /// 如本采集参数。曝光时间单位是毫秒。单目和双目可以共用。
    /// </summary>
    public sealed class RvbCaptureConfig : CameraCaptureConfig
    {
        /// <summary>
        /// 拍摄参数。
        /// </summary>
        public RvbCaptureParameters CaptureParameters { get; set; }

        /// <summary>
        /// HDR 参数。
        /// </summary>
        public RvbHdr Hdr { get; set; }
    }

    /// <summary>
    /// 如本拍摄参数。
    /// </summary>
    public sealed class RvbCaptureParameters
    {
        /// <summary>
        /// 拍摄模式。
        /// </summary>
        public NamedOption CaptureMode { get; set; }

        /// <summary>
        /// 投影颜色。当前只支持 Blue。
        /// </summary>
        public string ProjectionColor { get; set; }

        /// <summary>
        /// 2D 曝光时间，单位毫秒。
        /// </summary>
        public double Exposure2dMs { get; set; }

        /// <summary>
        /// 2D 增益。
        /// </summary>
        public double Gain2d { get; set; }

        /// <summary>
        /// 2D Gamma。
        /// </summary>
        public double Gamma2d { get; set; }

        /// <summary>
        /// 2D 是否使用光机。
        /// </summary>
        public bool UseProjectorFor2d { get; set; }

        /// <summary>
        /// 3D 采集时是否拍摄 2D 图。
        /// </summary>
        public bool Capture2dDuring3d { get; set; }

        /// <summary>
        /// 3D 曝光时间，单位毫秒。
        /// </summary>
        public double Exposure3dMs { get; set; }

        /// <summary>
        /// 3D 增益。
        /// </summary>
        public double Gain3d { get; set; }

        /// <summary>
        /// 扫描次数。
        /// </summary>
        public int ScanCount { get; set; }

        /// <summary>
        /// 光强对比度阈值。
        /// </summary>
        public double ContrastThreshold { get; set; }

        /// <summary>
        /// 投影亮度。
        /// </summary>
        public int ProjectionBrightness { get; set; }

        /// <summary>
        /// 带宽，单位百分比。
        /// </summary>
        public double BandwidthPercent { get; set; }
    }

    /// <summary>
    /// 如本 HDR 参数。
    /// </summary>
    public sealed class RvbHdr
    {
        /// <summary>
        /// 额外曝光次数。
        /// </summary>
        public int ExtraExposureCount { get; set; }

        /// <summary>
        /// 固定三组，对应界面上的 [1]、[2]、[3]。
        /// </summary>
        public List<RvbHdrItem> Items { get; set; }
    }

    /// <summary>
    /// 如本 HDR 的一组参数。曝光时间单位是毫秒。
    /// </summary>
    public sealed class RvbHdrItem
    {
        /// <summary>
        /// 曝光时间，单位毫秒。
        /// </summary>
        public double ExposureTimeMs { get; set; }

        /// <summary>
        /// 增益。
        /// </summary>
        public double Gain { get; set; }

        /// <summary>
        /// 扫描次数。
        /// </summary>
        public int ScanCount { get; set; }

        /// <summary>
        /// 投影亮度。
        /// </summary>
        public int ProjectionBrightness { get; set; }
    }
}
