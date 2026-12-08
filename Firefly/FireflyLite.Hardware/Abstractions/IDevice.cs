using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Hardware.Models;

namespace FireflyLite.Hardware.Abstractions
{
    /// <summary>
    /// 统一设备接口
    /// <para>
    /// 定义不同设备共用的接口签名；接口本身不实现状态机、线程安全或资源所有权管理。
    /// 具体实现之间可能存在行为差异，不能仅凭接口名称或布尔返回值推断物理状态。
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
        /// <para>实现方提供的设备标识；不能假定等同于资源文件 Key、登记键或厂商序列号。</para>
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
        /// <para>实现方报告的状态；读取结果不保证实时性，也不是安全许可。</para>
        /// </summary>
        DeviceState State { get; }

        /// <summary>
        /// 设备状态变化事件
        /// <para>由实现方发布状态通知；本接口不约定通知线程、交付顺序或可靠性。</para>
        /// </summary>
        event EventHandler<DeviceStateChangedEventArgs> StateChanged;

        /// <summary>
        /// 初始化设备
        /// <para>异步版本，初始化设备的通信连接和基本配置</para>
        /// </summary>
        /// <param name="config">实现方定义的配置对象；当前公共签名允许 null，不表示所有实现均接受 null。</param>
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
        /// <returns>实现方报告的设备信息；公共接口不保证返回对象的可变性、字段完整性或实时性。</returns>
        Task<DeviceInfo> GetDeviceInfoAsync(CancellationToken cancellationToken = default);
    }
}
