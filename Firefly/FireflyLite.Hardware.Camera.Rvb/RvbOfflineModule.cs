using FireflyLite.Hardware.Camera.Base;
using FireflyLite.Model.Devices;

namespace FireflyLite.Hardware.Camera.Rvb
{
    /// <summary>如本（RVBUST 配置）模块的离线配置资料入口，不包含设备驱动或 SDK。</summary>
    public static class RvbOfflineModule
    {
        /// <summary>提供当前项目已有配置格式的只读示例，不声明实机能力。</summary>
        /// <returns>独立的离线模块资料。</returns>
        public static OfflineCameraModuleDescription Describe()
        {
            // 复用 Model 的精确品牌及成像类型声明，不重复定义采集 DTO。
            return new OfflineCameraModuleDescription("如本（RVBUST 配置）", new[]
            {
                CameraConfigurationProfile.FromDeclaration("RVBUST", "Mono"),
                CameraConfigurationProfile.FromDeclaration("RVBUST", "Stereo")
            });
        }
    }
}
