using System;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 设备管理服务接口
    /// </summary>
    public interface IDeviceManagerService
    {
        /// <summary>
        /// 注册设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">设备实例</param>
        void RegisterDevice(string deviceKey, object device);

        /// <summary>
        /// 获取设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>设备实例</returns>
        T GetDevice<T>(string deviceKey) where T : class;

        /// <summary>
        /// 移除设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        void RemoveDevice(string deviceKey);

        /// <summary>
        /// 检查设备是否存在
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>是否存在</returns>
        bool ContainsDevice(string deviceKey);
    }
}
