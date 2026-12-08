using System.Collections.Generic;

namespace FireflyLite.Hardware.Management
{
    /// <summary>
    /// 设备注册中心接口
    /// <para>
    /// 提供设备实例的注册、查找、注销功能。
    /// </para>
    /// <para>
    /// 职责：
    /// - 注册设备实例
    /// - 按键名获取设备
    /// - 按类型获取设备列表
    /// - 注销设备
    /// </para>
    /// <para>
    /// 注意：
    /// - 此接口只负责设备实例的存储和检索
    /// - 不负责设备的连接状态、初始化、关闭等生命周期管理
    /// - 不负责线程安全的设备实例访问；集合并发安全也不代表实例线程安全
    /// - 注册和注销不转移或释放实例所有权，调用方负责实例的生命周期
    /// </para>
    /// </summary>
    public interface IDeviceRegistry
    {
        /// <summary>
        /// 注册设备实例
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">设备实例</param>
        /// <exception cref="System.ArgumentException">设备键名为空或仅含空白字符</exception>
        /// <exception cref="System.InvalidOperationException">设备键名已注册</exception>
        /// <exception cref="System.ArgumentNullException">设备实例为空</exception>
        void RegisterDevice(string deviceKey, object device);

        /// <summary>
        /// 注册设备实例（泛型版本）
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">设备实例；仅登记引用，不改变实例状态或所有权</param>
        /// <exception cref="System.ArgumentException">设备键名为空或仅含空白字符</exception>
        /// <exception cref="System.ArgumentNullException">设备实例为空</exception>
        /// <exception cref="System.InvalidOperationException">设备键名已注册</exception>
        void RegisterDevice<T>(string deviceKey, T device) where T : class;

        /// <summary>
        /// 获取指定键名的设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>设备实例引用；如果不存在或类型不匹配则返回 null</returns>
        /// <exception cref="System.ArgumentException">设备键名为空或仅含空白字符</exception>
        T GetDevice<T>(string deviceKey) where T : class;

        /// <summary>
        /// 获取所有指定类型的设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <returns>当前匹配的实例引用列表，以只读接口返回；不承诺实例不可变或持有期间仍处于注册状态</returns>
        IReadOnlyList<T> GetAllDevices<T>() where T : class;

        /// <summary>
        /// 注销设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>是否移除了对应注册项；不表示实例已断开或释放</returns>
        /// <exception cref="System.ArgumentException">设备键名为空或仅含空白字符</exception>
        bool UnregisterDevice(string deviceKey);
    }
}
