using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Hardware.Management
{
    /// <summary>
    /// 设备注册中心实现
    /// <para>
    /// 提供线程安全的设备实例注册、查找、注销功能。
    /// </para>
    /// <para>
    /// 特点：
    /// - 使用 ConcurrentDictionary 保证单次集合操作的并发安全，不保证设备实例或多步组合操作的线程安全
    /// - 支持泛型和非泛型注册
    /// - 拒绝重复注册
    /// - 提供注销功能；注册中心不拥有实例，不负责实例生命周期
    /// </para>
    /// </summary>
    public sealed class DeviceRegistry : IDeviceRegistry
    {
        /// <summary>
        /// 设备字典
        /// <para>使用 ConcurrentDictionary 保证线程安全</para>
        /// </summary>
        private readonly ConcurrentDictionary<string, object> _devices = new ConcurrentDictionary<string, object>();

        /// <summary>
        /// 注册设备实例
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">设备实例</param>
        /// <exception cref="ArgumentException">设备键名为空或仅含空白字符</exception>
        /// <exception cref="InvalidOperationException">设备键名已注册</exception>
        /// <exception cref="ArgumentNullException">设备实例为空</exception>
        public void RegisterDevice(string deviceKey, object device)
        {
            if (string.IsNullOrWhiteSpace(deviceKey))
            {
                throw new ArgumentException("设备键名不能为空", nameof(deviceKey));
            }

            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            // 使用单次原子添加操作拒绝重复键，避免先查询再添加时发生竞争。
            // 此处仅保存实例引用，不表示实例已初始化，也不改变实例状态。
            if (!_devices.TryAdd(deviceKey, device))
            {
                throw new InvalidOperationException($"设备 {deviceKey} 已注册");
            }
        }

        /// <summary>
        /// 注册设备实例（泛型版本）
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">设备实例</param>
        public void RegisterDevice<T>(string deviceKey, T device) where T : class
        {
            // 显式转换为 object，避免递归调用泛型重载
            RegisterDevice(deviceKey, (object)device);
        }

        /// <summary>
        /// 获取指定键名的设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>设备实例，如果不存在或类型不匹配则返回null</returns>
        public T GetDevice<T>(string deviceKey) where T : class
        {
            if (string.IsNullOrWhiteSpace(deviceKey))
            {
                throw new ArgumentException("设备键名不能为空", nameof(deviceKey));
            }

            // 尝试从字典中获取设备
            if (_devices.TryGetValue(deviceKey, out var device))
            {
                // 如果找到，尝试转换为指定类型
                return device as T;
            }

            // 未找到或类型不匹配，返回null
            return null;
        }

        /// <summary>
        /// 获取所有指定类型的设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <returns>当前匹配的实例引用数组，以只读列表接口返回；不保证实例本身不可变</returns>
        public IReadOnlyList<T> GetAllDevices<T>() where T : class
        {
            // 筛选可赋值给 T 的实例并创建独立数组，调用方不直接枚举注册字典。
            // 数组内仍为原实例引用；后续注册或注销不会修改该数组。
            // 调用方不能据此推断实例的实时状态或生命周期。
            return _devices.Values.OfType<T>().ToArray();
        }

        /// <summary>
        /// 注销设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>是否成功移除注册项；不表示实例已关闭或释放</returns>
        /// <exception cref="ArgumentException">设备键名为空或仅含空白字符</exception>
        public bool UnregisterDevice(string deviceKey)
        {
            if (string.IsNullOrWhiteSpace(deviceKey))
            {
                throw new ArgumentException("设备键名不能为空", nameof(deviceKey));
            }

            // 原子移除键与实例的关联；没有对应键时返回 false。
            // 不在注册中心释放对象，避免影响仍持有该实例引用的其他调用方。
            return _devices.TryRemove(deviceKey, out _);
        }
    }
}
