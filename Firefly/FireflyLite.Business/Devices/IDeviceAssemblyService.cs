using FireflyLite.Model.Devices;

namespace FireflyLite.Business.Devices
{
    /// <summary>
    /// 离线加载 DeviceConfig.json 及其引用的设备和资源。
    /// </summary>
    public interface IDeviceAssemblyService
    {
        /// <summary>
        /// 实际读取的 DeviceConfig.json 完整路径。与 Load 是否成功无关。
        /// </summary>
        string ConfigFilePath { get; }

        /// <summary>
        /// 读取并装配。不连接真实设备。
        /// </summary>
        DeviceAssembly Load();
    }
}
