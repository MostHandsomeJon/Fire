using System;
using System.Collections.Concurrent;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 设备管理服务实现
    /// </summary>
    public class DeviceManagerService : IDeviceManagerService
    {
        /// <summary>
        /// 设备字典
        /// <para>使用键名存储设备实例的并发字典</para>
        /// </summary>
        private readonly ConcurrentDictionary<string, object> _devices = new ConcurrentDictionary<string, object>();

        /// <summary>
        /// 注册设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">设备实例</param>
        public void RegisterDevice(string deviceKey, object device)
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 参数验证：设备实例不能为空
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            // 3. 将设备注册到并发字典中
            _devices[deviceKey] = device;
        }

        /// <summary>
        /// 获取设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>设备实例</returns>
        public T GetDevice<T>(string deviceKey) where T : class
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 尝试从并发字典中获取设备
            if (_devices.TryGetValue(deviceKey, out var device))
            {
                // 2.1 将设备转换为指定类型并返回
                return device as T;
            }

            // 3. 设备不存在或类型不匹配，返回 null
            return null;
        }

        /// <summary>
        /// 移除设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        public void RemoveDevice(string deviceKey)
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 从并发字典中移除设备
            _devices.TryRemove(deviceKey, out _);
        }

        /// <summary>
        /// 检查设备是否存在
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>是否存在</returns>
        public bool ContainsDevice(string deviceKey)
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 检查并发字典中是否包含指定键名的设备
            return _devices.ContainsKey(deviceKey);
        }
    }
}
