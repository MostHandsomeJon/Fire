using System;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 硬件事件服务接口。
    /// <para>默认实现提供进程内同步通知，不承诺 UI 线程切换、事件持久化或可靠交付。</para>
    /// <para>通知仅用于状态展示等非安全关键用途，不作为真实设备安全确认依据。</para>
    /// </summary>
    public interface IHardwareEventService
    {
        /// <summary>
        /// 发布硬件事件
        /// </summary>
        /// <param name="eventData">非空事件数据；默认实现传递原对象引用。</param>
        /// <exception cref="ArgumentNullException">事件数据为空。</exception>
        void PublishEvent(object eventData);

        /// <summary>
        /// 订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">非空处理器；默认实现对相等委托去重。</param>
        /// <exception cref="ArgumentNullException">处理器为空。</exception>
        void SubscribeEvent(Action<object> eventHandler);

        /// <summary>
        /// 取消订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">原订阅委托；不存在时为无操作。</param>
        /// <remarks>取消订阅不撤销已取得快照的分发。</remarks>
        /// <exception cref="ArgumentNullException">处理器为空。</exception>
        void UnsubscribeEvent(Action<object> eventHandler);
    }
}
