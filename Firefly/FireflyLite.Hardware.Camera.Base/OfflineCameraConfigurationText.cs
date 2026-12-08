using System;
using System.Globalization;
using FireflyLite.Model.Devices;

namespace FireflyLite.Hardware.Camera.Base
{
    /// <summary>
    /// 公共相机配置资料的中文只读文本描述。
    /// 仅格式化现有 Model 的声明，不依赖 UI 控件、厂家 SDK 或设备实例。
    /// </summary>
    public static class OfflineCameraConfigurationText
    {
        /// <summary>生成配置资料摘要，保留原始声明并明确资料边界。</summary>
        /// <param name="profile">现有配置格式描述；为空表示设备配置缺失。</param>
        /// <returns>供离线资料浏览复用的独立文本。</returns>
        public static string Describe(CameraConfigurationProfile profile)
        {
            if (profile == null) return "设备配置缺失";

            // 1、沿用 Model 已识别的配置格式及成像类型，不自行增加厂家或类型映射。
            string schema = profile.CaptureSchema == CameraCaptureSchema.Unknown
                ? "未知配置格式" : profile.CaptureSchema.ToString();
            string layout;
            switch (profile.ImagingLayout)
            {
                case CameraImagingLayout.Mono: layout = "单目"; break;
                case CameraImagingLayout.Stereo: layout = "双目"; break;
                default: layout = "未知成像类型"; break;
            }

            // 2、原始声明独立展示，未知值不替换为默认厂家或成像类型。
            return "离线配置描述 · " + schema + " · " + layout
                + Environment.NewLine + "原始声明：" + DisplayDeclaration(profile.Brand)
                + " · " + DisplayDeclaration(profile.CameraType)
                + Environment.NewLine + "内参预期单元数："
                + (profile.ExpectedIntrinsicUnitCount?.ToString(CultureInfo.InvariantCulture) ?? "未知")
                + "（仅描述配置结构）"
                + Environment.NewLine + "实际设备支持未验证";
        }

        /// <summary>缺失声明使用占位；其余文本保持原样，不归一化。</summary>
        /// <param name="value">原始声明值。</param>
        /// <returns>供只读资料显示的文本。</returns>
        private static string DisplayDeclaration(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "—" : value;
        }
    }
}
