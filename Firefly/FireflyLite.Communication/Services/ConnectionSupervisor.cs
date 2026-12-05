using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Policies;

namespace FireflyLite.Communication.Services
{
    /// <summary>
    /// 主管状态枚举
    /// <para>描述连接主管的当前状态</para>
    /// </summary>
    public enum SupervisorState
    {
        // 1. 已停止状态
        //    主管已被停止（调用 StopAsync 或 Dispose），不再尝试连接
        Stopped,

        // 2. 正在连接状态
        //    正在尝试建立连接（调用连接函数）
        Connecting,

        // 3. 已连接状态
        //    连接已建立且健康，正在监控连接健康状态
        Connected,

        // 4. 退避等待状态
        //    连接失败后，正在等待重试延迟时间（指数退避策略）
        Backoff,

        // 5. 故障状态
        //    连接失败且不再重试（超过最大重试次数或不可恢复的异常）
        Faulted
    }

    /// <summary>
    /// 连接主管
    /// <para>
    /// 负责自动恢复连接，但不发送心跳、不重放命令。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 调用方将 Session.ConnectAsync 及健康查询交给唯一主管
    /// - 只恢复连接，不涉及业务逻辑
    /// - 支持可配置的重试策略
    /// - 提供状态监控和错误报告
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 需要自动重连的 TCP 连接
    /// - 需要健康检查的会话管理
    /// - 需要错误恢复的通信链路
    /// </para>
    /// </summary>
    public sealed class ConnectionSupervisor : IDisposable
    {
        /// <summary>
        /// 同步锁
        /// </summary>
        private readonly object _gate = new object();

        /// <summary>
        /// 健康检查函数
        /// </summary>
        private readonly Func<bool> _healthy;

        /// <summary>
        /// 连接函数
        /// </summary>
        private readonly Func<CancellationToken, Task> _connect;

        /// <summary>
        /// 重试策略
        /// </summary>
        private readonly IRetryPolicy _retry;

        /// <summary>
        /// 健康检查间隔
        /// </summary>
        private readonly TimeSpan _probeInterval;

        /// <summary>
        /// 连接超时时间
        /// </summary>
        private readonly TimeSpan _connectTimeout;

        /// <summary>
        /// 停止令牌源
        /// </summary>
        private CancellationTokenSource _stop;

        /// <summary>
        /// 运行任务
        /// </summary>
        private Task _run = Task.CompletedTask;

        /// <summary>
        /// 是否已释放
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 当前状态
        /// </summary>
        private SupervisorState _state;

        /// <summary>
        /// 最后一次错误
        /// </summary>
        private Exception _lastError;

        /// <summary>
        /// 连接尝试次数
        /// </summary>
        private long _attempts;

        /// <summary>
        /// 当前状态
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>_state 可能被 SetState() 方法在后台线程中修改</item>
        /// <item>读取引用类型字段（尤其是 Task 和 Exception）需要保证内存可见性</item>
        /// <item>没有 lock 可能读到过期的值（缓存一致性问题）</item>
        /// </list>
        /// <para>lock + return 保证：</para>
        /// <list type="bullet">
        /// <item>读取 _state 时获取锁，保证内存屏障</item>
        /// <item>返回后立即释放锁，不阻塞其他线程</item>
        /// <item>返回的是值类型副本，后续修改不影响返回值</item>
        /// </list>
        /// </remarks>
        public SupervisorState State { get { lock (_gate) return _state; } }

        /// <summary>
        /// 最后一次错误
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>_lastError 可能被多个线程同时修改（异常捕获时）</item>
        /// <item>读取 Exception 引用需要保证引用的稳定性</item>
        /// <item>没有 lock 可能读到 null 或部分构造的异常对象</item>
        /// </list>
        /// <para>注意：</para>
        /// <list type="bullet">
        /// <item>返回的是 Exception 引用，不是副本</item>
        /// <item>调用方不应修改返回的异常对象</item>
        /// <item>如果需要长期持有，应该拷贝异常信息而不是持有引用</item>
        /// </list>
        /// </remarks>
        public Exception LastError { get { lock (_gate) return _lastError; } }

        /// <summary>
        /// 连接尝试次数
        /// </summary>
        /// <remarks>
        /// <para>使用 Interlocked.Read 而不是 lock：</para>
        /// <list type="bullet">
        /// <item>_attempts 是原子操作的 long 类型</item>
        /// <item>Interlocked.Read 保证原子读取，性能优于 lock</item>
        /// <item>写操作使用 Interlocked.Increment，读操作使用 Interlocked.Read 配对</item>
        /// </list>
        /// </remarks>
        public long ConnectionAttempts => Interlocked.Read(ref _attempts);

        /// <summary>
        /// 完成任务
        /// </summary>
        /// <remarks>
        /// <para>线程安全属性读取模式：lock + return</para>
        /// <para>为什么需要 lock：</para>
        /// <list type="bullet">
        /// <item>_run 是一个 Task 对象，可能在构造或 StopAsync 中被修改</item>
        /// <item>读取 Task 引用需要保证引用的稳定性</item>
        /// <item>没有 lock 可能读到 null 或未初始化的 Task</item>
        /// </list>
        /// <para>注意：</para>
        /// <list type="bullet">
        /// <item>返回的是 Task 引用，调用方可以 await 它</item>
        /// <item>Task 本身是线程安全的，可以安全地在多个线程中 await</item>
        /// <item>返回后 lock 立即释放，不会阻塞调用方</item>
        /// </list>
        /// </remarks>
        public Task Completion { get { lock (_gate) return _run; } }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="healthy">健康检查函数，返回 true 表示连接健康</param>
        /// <param name="connect">连接函数</param>
        /// <param name="retry">重试策略（可选）</param>
        /// <param name="probeInterval">健康检查间隔（可选）</param>
        /// <param name="connectTimeout">连接超时（可选）</param>
        public ConnectionSupervisor(Func<bool> healthy, Func<CancellationToken, Task> connect,
            IRetryPolicy retry = null, TimeSpan? probeInterval = null, TimeSpan? connectTimeout = null)
        {
            // 1. 验证必需参数 healthy 非空，否则抛出 ArgumentNullException
            //    使用 null 合并运算符 ??，如果 healthy 为 null 则抛出异常
            _healthy = healthy ?? throw new ArgumentNullException(nameof(healthy));

            // 2. 验证必需参数 connect 非空，否则抛出 ArgumentNullException
            _connect = connect ?? throw new ArgumentNullException(nameof(connect));

            // 3. 如果未提供重试策略，使用默认的指数退避策略
            //    参数说明：最多5次重试，初始延迟200ms，最大延迟10s，退避因子2，抖动因子1
            _retry = retry ?? new ExponentialBackoffRetryPolicy(5, TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(10), 2, 1);

            // 4. 如果未提供健康检查间隔，使用默认值 200ms
            _probeInterval = probeInterval ?? TimeSpan.FromMilliseconds(200);

            // 5. 如果未提供连接超时，使用默认值 10秒
            _connectTimeout = connectTimeout ?? TimeSpan.FromSeconds(10);

            // 6. 验证健康检查间隔的有效性（必须大于零）
            Validate(_probeInterval);

            // 7. 验证连接超时的有效性（必须大于零）
            Validate(_connectTimeout);

            // 8. 验证重试次数在合理范围内（0-1000）
            //    防止配置错误导致无限重试或资源浪费
            if (_retry.MaxRetryCount < 0 || _retry.MaxRetryCount > 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(retry));
            }
        }

        /// <summary>
        /// 启动主管
        /// </summary>
        public void Start()
        {
            lock (_gate)
            {
                // 1. 检查对象是否已释放，防止在 Dispose 后继续使用
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(ConnectionSupervisor));
                }

                // 2. 检查是否已经在运行，如果任务未完成则直接返回（幂等性）
                //    防止重复启动导致多个连接循环同时运行
                if (!_run.IsCompleted)
                {
                    return;
                }

                // 3. 清理旧的取消令牌（如果有），释放资源
                _stop?.Dispose();

                // 4. 创建新的取消令牌，用于停止新的连接循环
                _stop = new CancellationTokenSource();

                // 5. 重置错误状态，准备新的连接尝试
                _lastError = null;

                // 6. 设置状态为 Connecting，表示正在建立连接
                _state = SupervisorState.Connecting;

                // 7. 获取取消令牌的 Token，传递给后台任务
                var token = _stop.Token;

                // 8. 启动后台任务，执行连接循环
                //    Task.Run 会在线程池中调度任务，不阻塞调用线程
                _run = Task.Run(() => RunAsync(token));
            }
        }

        /// <summary>
        /// 运行主管的主循环
        /// </summary>
        private async Task RunAsync(CancellationToken token)
        {
            // 1. 初始化失败计数器，用于跟踪连续失败次数
            int failures = 0;
            try
            {
                // 2. 无限循环，持续监控连接状态
                while (true)
                {
                    // 3. 检查是否收到取消请求，如果是则抛出 OperationCanceledException
                    token.ThrowIfCancellationRequested();

                    // 4. 检查连接是否健康
                    if (_healthy())
                    {
                        // 4.1 连接健康，重置失败计数器
                        failures = 0;

                        // 4.2 设置状态为 Connected
                        SetState(SupervisorState.Connected);

                        // 4.3 等待健康检查间隔，然后继续下一轮检查
                        await Task.Delay(_probeInterval, token).ConfigureAwait(false);
                        continue;
                    }

                    // 5. 连接不健康，尝试恢复
                    SetState(SupervisorState.Connecting);

                    // 5.1 初始化失败异常变量
                    Exception failure = null;

                    // 5.2 创建带超时的取消令牌源，用于连接超时控制
                    using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        // 5.2.1 设置连接超时时间
                        deadline.CancelAfter(_connectTimeout);

                        try
                        {
                            // 5.2.2 原子递增连接尝试次数（使用 Interlocked 保证线程安全）
                            Interlocked.Increment(ref _attempts);

                            // 5.2.3 调用连接函数，传递带超时的取消令牌
                            await _connect(deadline.Token).ConfigureAwait(false);

                            // 5.2.4 连接成功后，检查是否因为超时被取消（如果超时，抛出异常）
                            deadline.Token.ThrowIfCancellationRequested();

                            // 5.2.5 连接方法返回后，再次检查连接是否真的健康
                            if (!_healthy())
                            {
                                // 5.2.5.1 如果连接方法返回但连接仍不健康，抛出异常
                                throw new IOException("连接方法返回但会话仍不可用");
                            }
                        }
                        // 5.2.6 捕获超时异常：仅当是 deadline 超时导致的取消（不是外部 token 取消）
                        catch (OperationCanceledException) when (!token.IsCancellationRequested && deadline.IsCancellationRequested)
                        {
                            // 5.2.6.1 转换为 TimeoutException，记录为失败
                            failure = new TimeoutException("连接恢复尝试超时");
                        }
                        // 5.2.7 捕获其他异常（排除 OperationCanceledException，因为那是正常的取消）
                        catch (Exception ex) when (!(ex is OperationCanceledException))
                        {
                            // 5.2.7.1 记录失败异常
                            failure = ex;
                        }
                    }

                    // 5.3 如果没有失败（连接成功），继续下一轮循环
                    if (failure == null)
                    {
                        continue;
                    }

                    // 5.4 记录最后一次错误（使用 lock 保证线程安全）
                    lock (_gate)
                    {
                        _lastError = failure;
                    }

                    // 6. 判断是否应该重试
                    //    条件1：失败类型是可重试的异常（IOException、SocketException、TimeoutException）
                    //    条件2：失败次数未超过最大重试次数
                    //    条件3：重试策略允许重试
                    if (!(failure is IOException || failure is SocketException || failure is TimeoutException) ||
                        failures >= _retry.MaxRetryCount || !_retry.ShouldRetry(failure, failures))
                    {
                        // 6.1 不满足重试条件，设置状态为 Faulted 并退出循环
                        SetState(SupervisorState.Faulted);
                        return;
                    }

                    // 7. 获取重试延迟并等待
                    // 7.1 从重试策略获取延迟时间（基于当前失败次数）
                    var delay = _retry.GetDelay(failures++);

                    // 7.2 验证延迟时间的有效性（不能为负数，不能超过 int.MaxValue 毫秒）
                    if (delay < TimeSpan.Zero || delay.TotalMilliseconds > int.MaxValue)
                    {
                        throw new InvalidOperationException("重连策略返回了无效延迟");
                    }

                    // 7.3 设置状态为 Backoff（退避等待）
                    SetState(SupervisorState.Backoff);

                    // 7.4 等待重试延迟时间（可被取消）
                    await Task.Delay(delay, token).ConfigureAwait(false);
                }
            }
            // 8. 捕获外部取消请求（StopAsync 调用）
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // 8.1 设置状态为 Stopped，正常退出
                SetState(SupervisorState.Stopped);
            }
            // 9. 捕获未处理的异常（其他所有异常）
            catch (Exception ex)
            {
                // 9.1 记录异常并设置状态为 Faulted（使用 lock 保证线程安全）
                lock (_gate) { _lastError = ex; _state = SupervisorState.Faulted; }
            }
        }

        /// <summary>
        /// 验证时间范围
        /// </summary>
        private static void Validate(TimeSpan time)
        {
            // 1. 验证时间间隔的有效性
            //    条件1：时间必须大于等于 1 毫秒（不能为零或负数）
            //    条件2：时间不能超过 int.MaxValue 毫秒（Task.Delay 的限制）
            if (time.TotalMilliseconds < 1 || time.TotalMilliseconds > int.MaxValue)
            {
                // 2. 如果时间超出有效范围，抛出 ArgumentOutOfRangeException
                //    使用 nameof(time) 提供参数名称，便于调试
                throw new ArgumentOutOfRangeException(nameof(time));
            }
        }

        /// <summary>
        /// 设置状态
        /// </summary>
        private void SetState(SupervisorState state) { lock (_gate) _state = state; }

        /// <summary>
        /// 停止主管
        /// </summary>
        public Task StopAsync()
        {
            // 1. 声明局部变量，用于在锁外持有取消令牌和任务引用
            CancellationTokenSource stop; Task run;

            // 2. 在锁内获取 _stop 和 _run 的引用
            //    使用局部变量而不是直接在锁外访问，保证引用的稳定性
            lock (_gate) { stop = _stop; run = _run; }

            // 3. 在锁外调用 Cancel，避免死锁
            //    原因：如果 Cancel 触发了同步取消回调，回调可能尝试查询主管状态（需要获取锁）
            //    如果在锁内调用 Cancel，会导致死锁（锁的递归获取）
            try
            {
                // 3.1 如果 stop 不为 null，调用 Cancel 取消后台任务
                //    ?. 运算符：如果 stop 为 null，不调用 Cancel，避免空引用异常
                stop?.Cancel();
            }
            // 3.2 捕获 ObjectDisposedException（CancellationTokenSource 已被释放）
            //    可能场景：多次调用 StopAsync，第一次调用后 _stop 已被 Dispose
            catch (ObjectDisposedException) { }
            // 3.3 捕获 AggregateException（取消过程中抛出的异常）
            //    可能场景：Cancel 触发了某个任务的异常，被包装为 AggregateException
            catch (AggregateException ex)
            {
                // 3.3.1 记录异常到 _lastError（使用 lock 保证线程安全）
                lock (_gate) _lastError = ex;
            }

            // 4. 返回后台任务，调用方可以 await 它以确保任务完全停止
            return run;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            // 1. 获取锁，检查对象是否已释放
            lock (_gate)
            {
                // 1.1 如果已经释放，直接返回（幂等性）
                //    防止多次调用 Dispose 导致重复释放
                if (_disposed)
                {
                    return;
                }

                // 1.2 标记对象为已释放
                //    必须在调用 StopAsync 之前设置，防止 StopAsync 检查到 _disposed 后抛出异常
                _disposed = true;
            }

            // 2. 同步停止后台任务
            //    使用 GetAwaiter().GetResult() 同步等待异步方法完成
            //    Dispose 是同步方法，不能使用 await，必须同步等待
            StopAsync().GetAwaiter().GetResult();

            // 3. 再次获取锁，释放取消令牌资源
            lock (_gate)
            {
                // 3.1 释放取消令牌（如果有）
                //    CancellationTokenSource 实现了 IDisposable，需要显式释放
                _stop?.Dispose();

                // 3.2 将取消令牌设为 null，防止悬空引用
                //    虽然 _disposed 已为 true，但设为 null 是良好的习惯
                _stop = null;
            }
        }
    }
}
