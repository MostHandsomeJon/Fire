using System;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 设备管理服务接口。
    /// <para>当前契约负责实例引用的登记和查询，不保证与 IDeviceRegistry 共用存储。</para>
    /// <para>登记、替换和移除不代表实例已经初始化、连接或释放。</para>
    /// </summary>
    public interface IDeviceManagerService
    {
        /// <summary>
        /// 注册设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <param name="device">非空实例引用；当前默认实现允许覆盖同名登记项。</param>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串，或者实例为空。</exception>
        void RegisterDevice(string deviceKey, object device);

        /// <summary>
        /// 获取设备
        /// </summary>
        /// <typeparam name="T">设备类型</typeparam>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>匹配类型的实例引用；键不存在或类型不兼容时返回 null。</returns>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串。</exception>
        T GetDevice<T>(string deviceKey) where T : class;

        /// <summary>
        /// 移除设备
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <remarks>默认实现仅移除登记；不存在时不报错，也不释放实例。</remarks>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串。</exception>
        void RemoveDevice(string deviceKey);

        /// <summary>
        /// 检查设备是否存在
        /// </summary>
        /// <param name="deviceKey">设备键名</param>
        /// <returns>查询时是否有对应登记项；不表示设备在线或可用。</returns>
        /// <exception cref="ArgumentNullException">键为 null 或空字符串。</exception>
        bool ContainsDevice(string deviceKey);
    }
}
