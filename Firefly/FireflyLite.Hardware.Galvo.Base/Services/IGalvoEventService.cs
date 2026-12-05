using System;
using FireflyLite.Hardware.Galvo.Base.Events;

namespace FireflyLite.Hardware.Galvo.Base.Services
{
    /// <summary>
    /// 振镜事件服务接口
    /// <para>
    /// 提供振镜设备相关的事件通知功能。
    /// </para>
    /// </summary>
    public interface IGalvoEventService
    {
        /// <summary>
        /// 振镜标刻完成事件
        /// </summary>
        event EventHandler<GalvoMarkCompletedEventArgs> GalvoMarkCompleted;

        /// <summary>
        /// 振镜标刻停止事件
        /// </summary>
        event EventHandler<GalvoMarkStoppedEventArgs> GalvoMarkStopped;
    }
}
