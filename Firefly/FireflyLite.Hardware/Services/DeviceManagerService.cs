using System;
using FireflyLite.Hardware.Management;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 设备管理服务实现。
    /// <para>与注册中心复用通用集合实现，但仍持有独立集合；同名键覆盖属于既有行为。</para>
    /// <para>单次字典操作支持并发，但不保证组合操作、实例状态或实例自身的线程安全。</para>
    /// </summary>
    public class DeviceManagerService : IDeviceManagerService
    {
        /// <summary>
        /// 设备字典
        /// <para>保存实例引用，默认按区分大小写的键匹配；不管理引用对象的生命周期。</para>
        /// </summary>
        private readonly ReferenceMap _devices = new ReferenceMap();

        /// <summary>
        /// 注册设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">非空实例引用。</param>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串，或者实例为空。</exception>
        /// <remarks>同名键将替换旧引用；不释放旧实例。此行为不同于 DeviceRegistry 的重复键拒绝策略。</remarks>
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

            // 3. 使用字典索引器登记实例；同名键会原子替换对应引用。
            // 不先查询再写入，避免人为制造检查与写入之间的竞争窗口。
            // 此处不改变旧实例或新实例的生命周期，也不代表设备已在线。
            _devices.Set(deviceKey, device);
        }

        /// <summary>
        /// 获取设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>匹配类型的引用；键不存在或类型不兼容时返回 null。</returns>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串。</exception>
        public T GetDevice<T>(string deviceKey) where T : class
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 复用通用类型查询；保留未命中及类型不匹配时返回 null 的语义。
            return _devices.Get<T>(deviceKey);
        }

        /// <summary>
        /// 移除设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <remarks>键不存在时为无操作，不关闭或释放引用对象。</remarks>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串。</exception>
        public void RemoveDevice(string deviceKey)
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 原子移除键和引用的关联；忽略返回值是既有的幂等删除语义。
            // 实例的生命周期由其持有方负责，不能据此认定已断开或释放。
            _devices.Remove(deviceKey);
        }

        /// <summary>
        /// 检查设备是否存在
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>当前是否存在登记项，不代表设备连接状态。</returns>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串。</exception>
        public bool ContainsDevice(string deviceKey)
        {
            // 1. 参数验证：设备键名不能为空
            if (string.IsNullOrEmpty(deviceKey))
            {
                throw new ArgumentNullException(nameof(deviceKey));
            }

            // 2. 检查当前字典状态；并发修改可能使下一次查询得到不同结果。
            // 不应将本次检查视为后续操作的原子前置条件。
            return _devices.Contains(deviceKey);
        }
    }
}
