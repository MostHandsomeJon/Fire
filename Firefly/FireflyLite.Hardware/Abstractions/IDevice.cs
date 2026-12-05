using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Hardware.Models;

namespace FireflyLite.Hardware.Abstractions
{
    /// <summary>
    /// 统一设备接口
    /// <para>
    /// 定义所有硬件设备的通用能力，使设备管理器能够统一管理不同类型的设备。
    /// </para>
    /// <para>
    /// 特点：
    /// - 统一的设备状态管理
    /// - 统一的设备生命周期
    /// - 统一的设备信息
    /// - 统一的异步接口
    /// </para>
    /// <para>
    /// 适用设备：
    /// - 振镜设备（IGalvoDevice）
    /// - 相机设备（ICameraDevice）
    /// - 运动控制设备（IMotionDevice）
    /// - IO设备（IODevice）
    /// - 传感器设备（ISensorDevice）
    /// </para>
    /// </summary>
    public interface IDevice : IDisposable
    {
        /// <summary>
        /// 设备ID
        /// <para>设备的唯一标识符，通常是序列号或MAC地址</para>
        /// </summary>
        string DeviceId { get; }

        /// <summary>
        /// 设备名称
        /// <para>设备的显示名称</para>
        /// </summary>
        string DeviceName { get; }

        /// <summary>
        /// 设备类型
        /// <para>设备的类型标识（如 "Galvo"、"Camera"、"Motion"）</para>
        /// </summary>
        string DeviceType { get; }

        /// <summary>
        /// 设备状态
        /// <para>当前设备的运行状态</para>
        /// </summary>
        DeviceState State { get; }

        /// <summary>
        /// 设备状态变化事件
        /// <para>当设备状态发生变化时触发</para>
        /// </summary>
        event EventHandler<DeviceStateChangedEventArgs> StateChanged;

        /// <summary>
        /// 初始化设备
        /// <para>异步版本，初始化设备的通信连接和基本配置</para>
        /// </summary>
        /// <param name="config">设备配置</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>初始化是否成功</returns>
        Task<bool> InitializeAsync(object config = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 连接设备
        /// <para>建立与设备的通信连接</para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>连接是否成功</returns>
        Task<bool> ConnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 断开设备连接
        /// <para>断开与设备的通信连接</para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>断开是否成功</returns>
        Task<bool> DisconnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 重置设备
        /// <para>将设备恢复到初始状态</para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>重置是否成功</returns>
        Task<bool> ResetAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取设备信息
        /// <para>获取设备的详细信息</para>
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>设备信息</returns>
        Task<DeviceInfo> GetDeviceInfoAsync(CancellationToken cancellationToken = default);
    }
}
