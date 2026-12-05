using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Channels
{
    /// <summary>
    /// 帧方向枚举
    /// <para>标识帧的传输方向：入站（接收）或出站（发送）</para>
    /// </summary>
    public enum FrameDirection { Inbound, Outbound }

    /// <summary>
    /// 帧上下文
    /// <para>包含帧处理过程中的上下文信息</para>
    /// </summary>
    public sealed class FrameContext
    {
        /// <summary>
        /// 帧方向
        /// </summary>
        public FrameDirection Direction { get; internal set; }

        /// <summary>
        /// 取消令牌
        /// </summary>
        public CancellationToken CancellationToken { get; internal set; }
    }

    /// <summary>
    /// 帧处理器抽象基类
    /// <para>
    /// 处理器负责对帧进行特定的处理操作，如日志记录、加密、压缩等。
    /// </para>
    /// <para>
    /// 注意事项：
    /// - next 最多调用一次，不调用即表示拦截帧
    /// - 处理器必须合作取消，不得同步等待所在管线停止
    /// - 处理器名称不能为空
    /// </para>
    /// </summary>
    public abstract class FrameHandler
    {
        /// <summary>
        /// 处理器名称
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="name">处理器名称</param>
        protected FrameHandler(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("处理器名称不能为空", nameof(name));
            }
            Name = name;
        }

        /// <summary>
        /// 启动处理器
        /// </summary>
        /// <param name="token">取消令牌</param>
        /// <returns>启动任务</returns>
        public virtual Task StartAsync(CancellationToken token) => Task.CompletedTask;

        /// <summary>
        /// 停止处理器
        /// </summary>
        /// <returns>停止任务</returns>
        public virtual Task StopAsync() => Task.CompletedTask;

        /// <summary>
        /// 处理帧
        /// </summary>
        /// <param name="context">帧上下文</param>
        /// <param name="frame">帧数据</param>
        /// <param name="next">下一个处理器委托</param>
        /// <returns>处理任务</returns>
        public virtual Task InvokeAsync(FrameContext context, byte[] frame, Func<byte[], Task> next) => next(frame);
    }

    /// <summary>
    /// 可执行双向帧管线
    /// <para>
    /// 帧管线负责按顺序调用多个帧处理器，实现帧的链式处理。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 入站帧按处理器正序处理
    /// - 出站帧按处理器逆序处理
    /// - 异常沿 await 链传播
    /// - 运行时配置冻结，停止并排空后可调整
    /// </para>
    /// <para>
    /// 状态机：
    /// - 0 = Configurable（可配置）
    /// - 1 = Starting（启动中）
    /// - 2 = Running（运行中）
    /// - 3 = Stopping（停止中）
    /// </para>
    /// </summary>
    public sealed class FramePipeline
    {
        private Task _stopTask;
        private readonly ShutdownTracker _shutdownProgress = new ShutdownTracker();
        public ShutdownStatus GetShutdownStatus()
        {
            var status = _shutdownProgress.GetStatus();
            if (status.Stage == "WaitingForPipelineDrain")
                lock (_gate) _shutdownProgress.Report("WaitingForPipelineDrain", _active);
            return _shutdownProgress.GetStatus();
        }
        public Task StopAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            ShutdownWait.WaitAsync(StopAsync, timeout, token, GetShutdownStatus);
        /// <summary>
        /// 同步锁
        /// <para>用于保护所有共享状态的线程安全</para>
        /// </summary>
        private readonly object _gate = new object();

        /// <summary>
        /// 处理器列表
        /// <para>配置阶段的处理器列表，可动态修改</para>
        /// </summary>
        private readonly List<FrameHandler> _handlers = new List<FrameHandler>();

        /// <summary>
        /// 运行时处理器数组
        /// <para>启动后冻结的处理器数组，用于高性能访问</para>
        /// </summary>
        private FrameHandler[] _running;

        /// <summary>
        /// 管线状态和活动计数
        /// <para>状态：0=configurable, 1=starting, 2=running, 3=stopping</para>
        /// <para>active：当前处理中的帧数量</para>
        /// </summary>
        private int _state, _active;

        /// <summary>
        /// 排空完成信号
        /// <para>用于等待所有处理中的帧完成</para>
        /// </summary>
        private TaskCompletionSource<bool> _drained;

        /// <summary>
        /// 生命周期信号量
        /// <para>用于序列化启动和停止操作</para>
        /// </summary>
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 处理器数量
        /// </summary>
        public int HandlerCount { get { lock (_gate) return _handlers.Count; } }

        /// <summary>
        /// 是否正在运行
        /// </summary>
        public bool IsRunning { get { lock (_gate) return _state == 2; } }

        /// <summary>
        /// 处理器名称列表
        /// </summary>
        public string[] HandlerNames { get { lock (_gate) return _handlers.Select(h => h.Name).ToArray(); } }

        /// <summary>
        /// 在最后添加处理器
        /// </summary>
        /// <param name="handler">要添加的处理器</param>
        public void AddLast(FrameHandler handler)
        {
            // 使用锁保护，确保线程安全
            lock (_gate) Insert(_handlers.Count, handler);
        }

        /// <summary>
        /// 在最前添加处理器
        /// </summary>
        /// <param name="handler">要添加的处理器</param>
        public void AddFirst(FrameHandler handler)
        {
            // 使用锁保护，确保线程安全
            lock (_gate) Insert(0, handler);
        }

        /// <summary>
        /// 在指定处理器之前添加
        /// </summary>
        /// <param name="name">参考处理器名称</param>
        /// <param name="handler">要添加的处理器</param>
        public void AddBefore(string name, FrameHandler handler)
        {
            // 使用锁保护，确保线程安全
            lock (_gate) Insert(Index(name), handler);
        }

        /// <summary>
        /// 在指定处理器之后添加
        /// </summary>
        /// <param name="name">参考处理器名称</param>
        /// <param name="handler">要添加的处理器</param>
        public void AddAfter(string name, FrameHandler handler)
        {
            // 使用锁保护，确保线程安全
            lock (_gate) Insert(Index(name) + 1, handler);
        }

        /// <summary>
        /// 移除处理器
        /// </summary>
        /// <param name="name">处理器名称</param>
        /// <returns>是否成功移除</returns>
        public bool Remove(string name)
        {
            lock (_gate)
            {
                // 1. 检查是否可配置
                Configurable();

                // 2. 查找处理器索引
                var index = _handlers.FindIndex(h => h.Name == name);
                if (index < 0)
                {
                    // 2.1 未找到，返回 false
                    return false;
                }

                // 3. 移除处理器
                _handlers.RemoveAt(index);
                return true;
            }
        }

        /// <summary>
        /// 替换处理器
        /// </summary>
        /// <param name="name">要替换的处理器名称</param>
        /// <param name="handler">新处理器</param>
        public void Replace(string name, FrameHandler handler)
        {
            lock (_gate)
            {
                // 1. 检查是否可配置
                Configurable();

                // 2. 查找要替换的处理器索引
                var index = Index(name);

                // 3. 验证新处理器非空
                if (handler == null)
                {
                    throw new ArgumentNullException(nameof(handler));
                }

                // 4. 检查新处理器名称是否重复（排除自身）
                if (_handlers.Where((h, i) => i != index).Any(h => h.Name == handler.Name))
                {
                    throw new ArgumentException("处理器名称重复");
                }

                // 5. 替换处理器
                _handlers[index] = handler;
            }
        }

        /// <summary>
        /// 在指定位置插入处理器
        /// </summary>
        private void Insert(int index, FrameHandler handler)
        {
            // 1. 检查是否可配置
            Configurable();

            // 2. 验证处理器非空
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            // 3. 检查处理器名称是否重复
            if (_handlers.Any(h => h.Name == handler.Name))
            {
                throw new ArgumentException("处理器名称重复");
            }

            // 4. 在指定位置插入处理器
            _handlers.Insert(index, handler);
        }

        /// <summary>
        /// 获取处理器索引
        /// </summary>
        private int Index(string name)
        {
            // 1. 查找处理器索引
            var index = _handlers.FindIndex(h => h.Name == name);
            if (index < 0)
            {
                // 1.1 未找到，抛出异常
                throw new ArgumentException("找不到处理器: " + name);
            }
            return index;
        }

        /// <summary>
        /// 检查是否可配置
        /// </summary>
        private void Configurable()
        {
            // 检查状态是否为可配置（0）
            if (_state != 0)
            {
                throw new InvalidOperationException("请先停止并排空管线再修改配置");
            }
        }

        /// <summary>
        /// 启动管线
        /// </summary>
        /// <param name="token">取消令牌</param>
        public async Task StartAsync(CancellationToken token = default(CancellationToken))
        {
            // 1. 等待生命周期信号量，序列化启动和停止操作
            await _lifecycle.WaitAsync(token).ConfigureAwait(false);
            try
            {
                FrameHandler[] handlers;
                lock (_gate)
                {
                    // 2. 如果已经运行，直接返回
                    if (_state == 2)
                    {
                        return;
                    }

                    // 3. 设置状态为启动中（1）
                    _state = 1;

                    // 4. 复制处理器列表（冻结配置）
                    handlers = _handlers.ToArray();
                }

                int started = 0;
                try
                {
                    // 5. 按顺序启动所有处理器
                    foreach (var handler in handlers)
                    {
                        // 5.1 检查取消令牌
                        token.ThrowIfCancellationRequested();

                        // 5.2 启动处理器
                        await handler.StartAsync(token).ConfigureAwait(false);
                        started++;
                    }

                    // 6. 所有处理器启动成功，设置状态为运行中（2）
                    lock (_gate) { _running = handlers; _state = 2; }
                }
                catch
                {
                    // 7. 启动失败时，回滚已启动的处理器（逆序停止）
                    for (int i = started - 1; i >= 0; i--)
                    {
                        try { await handlers[i].StopAsync().ConfigureAwait(false); } catch { }
                    }

                    // 8. 恢复状态为可配置（0）
                    lock (_gate) _state = 0;
                    throw;
                }
            }
            finally
            {
                // 9. 释放生命周期信号量
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 处理帧
        /// </summary>
        /// <param name="frame">帧数据</param>
        /// <param name="direction">帧方向</param>
        /// <param name="terminal">终端处理器</param>
        /// <param name="token">取消令牌</param>
        public async Task ProcessAsync(byte[] frame, FrameDirection direction,
            Func<byte[], CancellationToken, Task> terminal, CancellationToken token = default(CancellationToken))
        {
            // 1. 验证帧数据非空
            if (frame == null)
            {
                throw new ArgumentNullException(nameof(frame));
            }

            // 2. 验证终端处理器非空
            if (terminal == null)
            {
                throw new ArgumentNullException(nameof(terminal));
            }

            // 3. 验证帧方向有效
            if (direction != FrameDirection.Inbound && direction != FrameDirection.Outbound)
            {
                throw new ArgumentOutOfRangeException(nameof(direction));
            }

            FrameHandler[] handlers;
            lock (_gate)
            {
                // 4. 检查管线是否运行
                if (_state != 2)
                {
                    throw new InvalidOperationException("管线尚未运行");
                }

                // 5. 获取运行时处理器数组
                handlers = _running;

                // 6. 增加活动计数
                _active++;
            }

            try
            {
                // 7. 创建帧上下文
                var context = new FrameContext { Direction = direction, CancellationToken = token };

                // 8. 克隆帧数据（确保输入隔离）
                //    入站正序（从0开始，步长1），出站逆序（从末尾开始，步长-1）
                await Invoke(handlers, direction == FrameDirection.Inbound ? 0 : handlers.Length - 1,
                    direction == FrameDirection.Inbound ? 1 : -1, context, (byte[])frame.Clone(), terminal).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    // 9. 减少活动计数
                    if (--_active == 0)
                    {
                        // 9.1 如果活动计数归零，设置排空完成信号
                        _drained?.TrySetResult(true);
                    }
                }
            }
        }

        /// <summary>
        /// 递归调用处理器链
        /// </summary>
        private static async Task Invoke(FrameHandler[] handlers, int index, int step, FrameContext context,
            byte[] frame, Func<byte[], CancellationToken, Task> terminal)
        {
            // 1. 检查取消令牌
            context.CancellationToken.ThrowIfCancellationRequested();

            // 2. 验证帧数据非空
            if (frame == null)
            {
                throw new ArgumentException("处理器不能传递null帧");
            }

            // 3. 如果索引超出范围，调用终端处理器
            if (index < 0 || index >= handlers.Length)
            {
                await terminal(frame, context.CancellationToken).ConfigureAwait(false);
                return;
            }

            // 4. 转发计数器（用于确保每个处理器只转发一次）
            var scope = new object();
            bool closed = false, forwarded = false;
            Task downstream = null;
            try
            {
                await handlers[index].InvokeAsync(context, frame, next =>
                {
                    lock (scope)
                    {
                        if (closed) throw new InvalidOperationException("处理器完成后不能再转发帧");
                        if (forwarded) throw new InvalidOperationException("一个处理器只能转发一次");
                        forwarded = true;
                        return downstream = Invoke(handlers, index + step, step, context, next, terminal);
                    }
                }).ConfigureAwait(false);
            }
            finally
            {
                Task pending;
                lock (scope) { closed = true; pending = downstream; }
                // 即使扩展忘记 await next，活动计数也不能提前归零。
                if (pending != null) await pending.ConfigureAwait(false);
            }
        }

        /// <summary>
        /// 停止管线
        /// </summary>
        public Task StopAsync()
        {
            TaskCompletionSource<bool> completion;
            lock (_gate)
            {
                if (_stopTask != null && !_stopTask.IsCompleted) return _stopTask;
                completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _stopTask = completion.Task;
                _shutdownProgress.Start(); _shutdownProgress.Attach(_stopTask);
            }
            _ = FinishStopAsync(completion);
            return completion.Task;
        }

        private async Task FinishStopAsync(TaskCompletionSource<bool> completion)
        {
            try { await StopCoreAsync().ConfigureAwait(false); completion.TrySetResult(true); }
            catch (Exception ex) { completion.TrySetException(ex); }
        }

        private async Task StopCoreAsync()
        {
            // 1. 等待生命周期信号量，序列化启动和停止操作
            _shutdownProgress.Report("WaitingForPipelineLifecycle", 1);
            await _lifecycle.WaitAsync().ConfigureAwait(false);
            try
            {
                FrameHandler[] handlers; Task drain;
                lock (_gate)
                {
                    // 2. 如果已经停止，直接返回
                    if (_state == 0)
                    {
                        return;
                    }

                    // 3. 设置状态为停止中（3）
                    _state = 3;

                    // 4. 获取运行时处理器数组
                    handlers = _running;

                    // 5. 创建排空完成信号
                    _drained = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                    // 6. 如果没有活动帧，立即设置排空完成
                    if (_active == 0)
                    {
                        _drained.TrySetResult(true);
                    }

                    // 7. 获取排空任务
                    drain = _drained.Task;
                }

                // 8. 等待所有处理中的帧完成
                lock (_gate) _shutdownProgress.Report("WaitingForPipelineDrain", _active);
                await drain.ConfigureAwait(false);

                // 9. 收集停止时的错误
                var errors = new List<Exception>();

                // 10. 逆序停止处理器（与启动顺序相反）
                for (int i = handlers.Length - 1; i >= 0; i--)
                {
                    _shutdownProgress.Report("StoppingHandler:" + handlers[i].Name, handlers.Length == 0 ? 0 : i + 1);
                    try { await handlers[i].StopAsync().ConfigureAwait(false); } catch (Exception ex) { errors.Add(ex); }
                }

                lock (_gate)
                {
                    // 11. 清理运行时状态
                    _running = null;
                    _drained = null;

                    // 12. 恢复状态为可配置（0）
                    _state = 0;
                }

                // 13. 如果有错误，抛出聚合异常
                if (errors.Count > 0)
                {
                    throw new AggregateException(errors);
                }
            }
            finally
            {
                // 14. 释放生命周期信号量
                _lifecycle.Release();
            }
        }
    }
}
