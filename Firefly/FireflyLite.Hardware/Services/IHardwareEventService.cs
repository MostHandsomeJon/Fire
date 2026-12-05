using System;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 硬件事件服务接口
    /// </summary>
    public interface IHardwareEventService
    {
        /// <summary>
        /// 发布硬件事件
        /// </summary>
        /// <param name="eventData">事件数据</param>
        void PublishEvent(object eventData);

        /// <summary>
        /// 订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">事件处理器</param>
        void SubscribeEvent(Action<object> eventHandler);

        /// <summary>
        /// 取消订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">事件处理器</param>
        void UnsubscribeEvent(Action<object> eventHandler);
    }
}
