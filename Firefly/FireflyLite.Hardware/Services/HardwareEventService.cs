using System;
using System.Collections.Generic;

namespace FireflyLite.Hardware.Services
{
    /// <summary>
    /// 硬件事件服务实现。
    /// <para>在发布者线程同步分发；多个发布者可能并发进入同一订阅者。</para>
    /// <para>当前不记录订阅异常，也不提供重试、顺序保证或可靠送达确认。</para>
    /// </summary>
    public class HardwareEventService : IHardwareEventService
    {
        /// <summary>
        /// 事件处理器列表；保存委托引用，订阅者负责适时取消订阅。
        /// </summary>
        private readonly List<Action<object>> _eventHandlers = new List<Action<object>>();

        /// <summary>
        /// 仅保护处理器列表的修改和复制，不用于串行执行订阅者代码。
        /// </summary>
        private readonly object _lock = new object();

        /// <summary>
        /// 发布硬件事件
        /// </summary>
        /// <param name="eventData">非空事件对象；按引用传递，不克隆、不冻结。</param>
        /// <exception cref="ArgumentNullException">事件数据为空。</exception>
        /// <remarks>通知在当前线程执行，慢处理器会阻塞发布者；不得把返回视作设备状态确认。</remarks>
        public void PublishEvent(object eventData)
        {
            // 1. 参数验证：事件数据不能为空
            if (eventData == null)
            {
                throw new ArgumentNullException(nameof(eventData));
            }

            // 2. 锁内仅复制订阅列表，锁外执行用户回调，减少锁占用和回调重入风险。
            // 该快照确定本次分发目标；后续订阅变化只影响之后取得的快照。
            Action<object>[] handlers;
            lock (_lock)
            {
                handlers = _eventHandlers.ToArray();
            }

            // 3. 当前线程依照本次快照逐个通知，不执行 UI 线程调度。
            // 不同线程同时发布时，本循环可能并发运行。
            foreach (var handler in handlers)
            {
                try
                {
                    // 3.1 调用处理器
                    handler(eventData);
                }
                catch
                {
                    // 3.2 保持既有异常隔离策略：继续通知其他处理器。
                    // 当前异常未记录、未反馈给发布者；后续需独立评估诊断策略。
                    // 此机制不得用于需要可靠送达或安全确认的事件。
                }
            }
        }

        /// <summary>
        /// 订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">非空处理器；相等委托不会重复登记。</param>
        /// <exception cref="ArgumentNullException">处理器为空。</exception>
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
                // 2.1 在同一锁内检查及添加，避免并发订阅产生重复条目。
                if (!_eventHandlers.Contains(eventHandler))
                {
                    _eventHandlers.Add(eventHandler);
                }
            }
        }

        /// <summary>
        /// 取消订阅硬件事件
        /// </summary>
        /// <param name="eventHandler">需要移除的原订阅委托。</param>
        /// <exception cref="ArgumentNullException">处理器为空。</exception>
        /// <remarks>不存在时无操作；已经复制到分发快照的委托仍可能被调用。</remarks>
        public void UnsubscribeEvent(Action<object> eventHandler)
        {
            // 1. 参数验证：事件处理器不能为空
            if (eventHandler == null)
            {
                throw new ArgumentNullException(nameof(eventHandler));
            }

            // 2. 仅从后续分发使用的列表中移除，不等待正在进行的回调结束。
            lock (_lock)
            {
                _eventHandlers.Remove(eventHandler);
            }
        }
    }
}
