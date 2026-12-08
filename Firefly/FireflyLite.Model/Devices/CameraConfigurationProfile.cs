using System;

namespace FireflyLite.Model.Devices
{
    /// <summary>配置中声明的成像单元组织方式，不代表实际传感器数量已验证。</summary>
    public enum CameraImagingLayout
    {
        /// <summary>未填写或当前配置格式未识别。</summary>
        Unknown,
        /// <summary>单目配置。</summary>
        Mono,
        /// <summary>双目配置。</summary>
        Stereo
    }

    /// <summary>现有采集参数 JSON 的格式族，不是硬件支持清单。</summary>
    public enum CameraCaptureSchema
    {
        /// <summary>无已知的配置格式映射。</summary>
        Unknown,
        /// <summary>现有 KWM 配置格式。</summary>
        Kwm,
        /// <summary>现有 RVBUST 配置格式。</summary>
        Rvb
    }

    /// <summary>采集配置中曝光字段的存储单位；不包含设备允许的数值范围。</summary>
    public enum CameraExposureUnit
    {
        /// <summary>未知单位。</summary>
        Unknown,
        /// <summary>微秒。</summary>
        Microseconds,
        /// <summary>毫秒。</summary>
        Milliseconds
    }

    /// <summary>
    /// 相机配置格式的只读描述，用于离线资源展示和后续编辑界面选择。
    /// 仅描述现有软件能够识别的配置结构，不表示厂家 SDK 或真实设备已验证。
    /// </summary>
    public sealed class CameraConfigurationProfile
    {
        /// <summary>配置中原始品牌字符串，不修改大小写或空格。</summary>
        public string Brand { get; }
        /// <summary>配置中原始相机类型字符串。</summary>
        public string CameraType { get; }
        /// <summary>软件识别出的成像组织方式。</summary>
        public CameraImagingLayout ImagingLayout { get; }
        /// <summary>已识别的采集配置格式。</summary>
        public CameraCaptureSchema CaptureSchema { get; }
        /// <summary>该配置格式的曝光字段单位。</summary>
        public CameraExposureUnit ExposureUnit { get; }
        /// <summary>内参格式要求的成像单元数量；未知时为空。</summary>
        public int? ExpectedIntrinsicUnitCount { get; }
        /// <summary>配置格式中是否声明 HDR 参数组；未知格式返回 null。</summary>
        public bool? HasHdrFields { get; }
        /// <summary>配置格式中是否声明独立 2D/3D 采集参数字段；未知格式返回 null。</summary>
        public bool? HasSeparate2d3dFields { get; }

        /// <summary>创建只读配置格式描述；不持有原始可变配置对象。</summary>
        private CameraConfigurationProfile(string brand, string cameraType)
        {
            Brand = brand;
            CameraType = cameraType;

            // 1、与现有 ResourceValidator 的精确字符串匹配规则保持一致。
            // 未知类型仍保留原始值，不把其他成像方式强行映射为单目。
            ImagingLayout = cameraType == "Mono" ? CameraImagingLayout.Mono :
                cameraType == "Stereo" ? CameraImagingLayout.Stereo : CameraImagingLayout.Unknown;
            ExpectedIntrinsicUnitCount = ImagingLayout == CameraImagingLayout.Mono ? (int?)1 :
                ImagingLayout == CameraImagingLayout.Stereo ? (int?)2 : null;

            // 2、仅描述现有 ResourceLoader 已实现的品牌配置格式。
            // 这些字段属于软件配置结构，不能据此推断某个型号的硬件能力。
            if (brand == "KWM")
            {
                CaptureSchema = CameraCaptureSchema.Kwm;
                ExposureUnit = CameraExposureUnit.Microseconds;
                HasHdrFields = true;
                HasSeparate2d3dFields = false;
            }
            else if (brand == "RVBUST")
            {
                CaptureSchema = CameraCaptureSchema.Rvb;
                ExposureUnit = CameraExposureUnit.Milliseconds;
                HasHdrFields = true;
                HasSeparate2d3dFields = true;
            }
            else
            {
                CaptureSchema = CameraCaptureSchema.Unknown;
                ExposureUnit = CameraExposureUnit.Unknown;
                HasHdrFields = null;
                HasSeparate2d3dFields = null;
            }
        }

        /// <summary>从设备文件生成配置格式描述，不访问设备或执行采集。</summary>
        /// <param name="device">已读取的相机配置对象；不能为 null。</param>
        /// <returns>独立的只读配置描述。</returns>
        /// <exception cref="ArgumentNullException">设备配置为空。</exception>
        public static CameraConfigurationProfile FromDevice(CameraDeviceFile device)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            return FromDeclaration(device.Brand, device.CameraType);
        }

        /// <summary>从配置声明生成格式描述；允许空值，以便展示未填写或未知的配置。</summary>
        /// <param name="brand">配置声明的品牌。</param>
        /// <param name="cameraType">配置声明的相机类型。</param>
        /// <returns>只读描述，不修改输入值。</returns>
        public static CameraConfigurationProfile FromDeclaration(string brand, string cameraType)
        {
            return new CameraConfigurationProfile(brand, cameraType);
        }

        /// <summary>
        /// 判断已读取的采集配置是否符合已知格式族和品牌声明。
        /// 仅检查类型及品牌，不验证字段数值、资源 Key 或实际硬件兼容性。
        /// </summary>
        /// <param name="capture">已读取的采集配置；为空时返回 false。</param>
        /// <returns>品牌和具体配置类型均匹配时为 true。</returns>
        public bool MatchesCaptureSchema(CameraCaptureConfig capture)
        {
            // 3、先核对声明，再核对具体 DTO 类型；未知品牌不会误判为支持。
            if (capture == null || !string.Equals(Brand, capture.Brand, StringComparison.Ordinal))
                return false;

            switch (CaptureSchema)
            {
                case CameraCaptureSchema.Kwm:
                    return capture is KwmCaptureConfig;
                case CameraCaptureSchema.Rvb:
                    return capture is RvbCaptureConfig;
                default:
                    return false;
            }
        }
    }
}
