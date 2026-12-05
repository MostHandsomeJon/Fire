using System;
using System.Collections.Generic;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 硬件事件服务实现
    /// </summary>
    public class HardwareEventService : IHardwareEventService
    {
        /// <summary>
        /// 事件处理器列表
        /// </summary>
        private readonly List<Action<object>> _eventHandlers = new List<Action<object>>();

        /// <summary>
        /// 同步锁
        /// </summary>
        private readonly object _lock = new object();

        /// <summary>
        /// 发布硬件事件
        /// </summary>
        /// <param name="eventData">事件数据</param>
        public void PublishEvent(object eventData)
        {
            // 1. 参数验证：事件数据不能为空
            if (eventData == null)
            {
                throw new ArgumentNullException(nameof(eventData));
            }

            // 2. 复制处理器列表，避免在锁内调用处理器（防止死锁）
            Action<object>[] handlers;
            lock (_lock)
            {
                handlers = _eventHandlers.ToArray();
            }

            // 3. 逐个调用处理器
            foreach (var handler in handlers)
            {
                try
                {
                    // 3.1 调用处理器
                    handler(eventData);
                }
                catch
                {
                    // 3.2 忽略处理器中的异常，避免影响其他处理器
                }
            }
        }

        /// <summary>
        /// 订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">事件处理器</param>
        public void SubscribeEvent(Action<object> eventHandler)
        {
            // 1. 参数验证：事件处理器不能为空
            if (eventHandler == null)
            {
                throw new ArgumentNullException(nameof(eventHandler));
            }

            // 2. 在锁内添加处理器
            lock (_lock)
            {
                // 2.1 避免重复订阅
                if (!_eventHandlers.Contains(eventHandler))
                {
                    _eventHandlers.Add(eventHandler);
                }
            }
        }

        /// <summary>
        /// 取消订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">事件处理器</param>
        public void UnsubscribeEvent(Action<object> eventHandler)
        {
            // 1. 参数验证：事件处理器不能为空
            if (eventHandler == null)
            {
                throw new ArgumentNullException(nameof(eventHandler));
            }

            // 2. 在锁内移除处理器
            lock (_lock)
            {
                _eventHandlers.Remove(eventHandler);
            }
        }
    }
}
