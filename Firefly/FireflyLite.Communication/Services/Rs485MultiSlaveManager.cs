using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Dispatching;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;
using FireflyLite.Communication.Sessions;

namespace FireflyLite.Communication.Services
{
    /// <summary>
    /// RS485多从站管理器
    /// <para>
    /// 管理RS485总线上的多个从站设备，提供轮询和错误隔离机制。
    /// </para>
    /// <para>
    /// 职责：
    /// - 管理从站信息（地址、名称、优先级、状态）
    /// - 管理轮询规则（轮询间隔、离线恢复探测）
    /// - 触发从站响应和错误事件
    /// </para>
    /// <para>
    /// 不负责：
    /// - 不负责请求调度（由 RequestDispatcher 负责）
    /// - 不负责物理通信（由 ITransport 负责）
    /// - 不负责协议编码解码（由 IProtocol 负责）
    /// </para>
    /// <para>
    /// 特点：
    /// - 轮询机制，同一时间只有一个设备通信
    /// - 错误隔离，单个从站故障不影响其他从站
    /// - 可配置轮询间隔和超时
    /// - 支持从站优先级
    /// - 离线设备自动恢复探测
    /// </para>
    /// <para>
    /// 使用场景：
    /// - PLC多从站通信
    /// - 传感器网络
    /// - IO模块组
    /// </para>
    /// </summary>
    public class Rs485MultiSlaveManager : IDisposable
    {
        /// <summary>
        /// 底层传输层（串口）
        /// <para>用于实际的RS-485通信</para>
        /// </summary>
        private readonly ITransport _transport;

        /// <summary>
        /// 请求调度器
        /// <para>负责请求的串行化、超时和响应匹配</para>
        /// </summary>
        private readonly IRequestDispatcher _dispatcher;
        private readonly CommunicationSession _session;
        private SessionStatus _lastBusStatus;
        private long _localRejections;
        private readonly ShutdownTracker _shutdownProgress = new ShutdownTracker();
        public ShutdownStatus GetShutdownStatus() => _shutdownProgress.GetStatus();
        public Task StopPollingAsync(TimeSpan timeout, CancellationToken token = default(CancellationToken)) =>
            ShutdownWait.WaitAsync(StopPollingAsync, timeout, token, GetShutdownStatus);
        public long LocalRejections => Interlocked.Read(ref _localRejections);
        public SessionStatus GetBusStatus() => _session != null ? _session.GetStatus() :
            new SessionStatus(_transport.IsConnected ? SessionState.Ready : SessionState.Disconnected, _transport.IsConnected, 0);
        public bool IsBusPaused => !GetBusStatus().CanSubmitRequest;
        public event EventHandler<SessionStatus> BusStateChanged;

        /// <summary>观察状态，不执行设备恢复。恢复后仅恢复轮询，不重放已经提交的命令。</summary>
        private bool ObserveBusReady()
        {
            var status = GetBusStatus(); bool changed;
            lock (_lock)
            {
                changed = _lastBusStatus == null || status.State != _lastBusStatus.State || status.ConnectionEpoch != _lastBusStatus.ConnectionEpoch;
                _lastBusStatus = status;
            }
            if (changed) Publish(BusStateChanged, status);
            return status.CanSubmitRequest;
        }

        private Task<CommunicationResponse> SubmitAsync(CommunicationRequest request, CancellationToken token) =>
            _session != null ? _session.SendAsync(request, token) : _dispatcher.DispatchAsync(request, token);

        private static bool IsLocalRejection(Exception error) => error is SessionUnavailableException ||
            error is RequestQueueFullException || error is PayloadBudgetExceededException || error is ObjectDisposedException;

        /// <summary>
        /// 从站列表
        /// <para>所有已注册的从站设备信息</para>
        /// </summary>
        private readonly List<SlaveStation> _slaveStations;

        /// <summary>
        /// 线程锁
        /// <para>用于保护从站列表的并发访问</para>
        /// </summary>
        private readonly object _lock = new object();
        // UTC 仅用于日志显示；恢复探测间隔使用单调 Stopwatch，不受 NTP/人工校时影响。
        private readonly Dictionary<SlaveStation, long> _lastPollTicks = new Dictionary<SlaveStation, long>();

        /// <summary>
        /// 轮询任务
        /// <para>后台轮询任务</para>
        /// </summary>
        private Task _pollTask;

        /// <summary>
        /// 轮询取消令牌源
        /// <para>用于取消轮询任务</para>
        /// </summary>
        private CancellationTokenSource _pollCts;

        /// <summary>
        /// 停止轮询任务
        /// <para>用于异步停止轮询，确保并发调用共享同一个停止任务</para>
        /// </summary>
        private Task _stopPollingTask;

        /// <summary>
        /// 是否正在轮询
        /// <para>标识轮询任务是否正在运行</para>
        /// </summary>
        private bool _isPolling;

        /// <summary>
        /// 是否已释放资源
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 回调所有者（线程静态）
        /// <para>用于检测递归调用，防止事件处理器中再次调用管理器方法</para>
        /// </summary>
        [ThreadStatic] private static Rs485MultiSlaveManager _callbackOwner;

        /// <summary>
        /// 检查对象是否已释放
        /// </summary>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(Rs485MultiSlaveManager));
            }
        }

        /// <summary>
        /// 轮询间隔（毫秒）
        /// <para>整轮轮询完成后的等待时间</para>
        /// <para>建议值：50-500ms，根据从站数量和响应速度调整</para>
        /// </summary>
        private int _pollInterval = 100;
        // 热更新只接受正数，读写同锁；防止 -1 无限等待或 0 忙循环绕过启动检查。
        public int PollInterval
        {
            get { lock (_lock) return _pollInterval; }
            set { if (value < 1) throw new ArgumentOutOfRangeException(nameof(value)); lock (_lock) _pollInterval = value; }
        }

        /// <summary>
        /// 通信超时（毫秒）
        /// <para>单个从站通信的超时时间</para>
        /// <para>建议值：200-1000ms，根据从站响应速度调整</para>
        /// </summary>
        private int _communicationTimeout = 500;
        // 热更新只接受正数，读写同锁；防止 -1 无限等待或 0 忙循环绕过启动检查。
        public int CommunicationTimeout
        {
            get { lock (_lock) return _communicationTimeout; }
            set { if (value < 1) throw new ArgumentOutOfRangeException(nameof(value)); lock (_lock) _communicationTimeout = value; }
        }

        /// <summary>
        /// 离线恢复探测间隔（毫秒）
        /// <para>离线设备尝试恢复的间隔时间</para>
        /// <para>建议值：5000-30000ms（5-30秒）</para>
        /// </summary>
        private int _offlineRecoveryInterval = 10000;
        // 热更新只接受正数，读写同锁；防止 -1 无限等待或 0 忙循环绕过启动检查。
        public int OfflineRecoveryInterval
        {
            get { lock (_lock) return _offlineRecoveryInterval; }
            set { if (value < 1) throw new ArgumentOutOfRangeException(nameof(value)); lock (_lock) _offlineRecoveryInterval = value; }
        }

        /// <summary>
        /// 最大错误次数
        /// <para>超过此次数后标记为离线，但仍会定期尝试恢复</para>
        /// </summary>
        private int _maxErrorCount = 3;
        // 热更新只接受正数，读写同锁；防止 -1 无限等待或 0 忙循环绕过启动检查。
        public int MaxErrorCount
        {
            get { lock (_lock) return _maxErrorCount; }
            set { if (value < 1) throw new ArgumentOutOfRangeException(nameof(value)); lock (_lock) _maxErrorCount = value; }
        }

        /// <summary>
        /// 是否启用轮询
        /// <para>是否自动周期性轮询所有从站</para>
        /// </summary>
        private volatile bool _enablePolling = true;
        public bool EnablePolling { get { return _enablePolling; } set { _enablePolling = value; } }

        /// <summary>
        /// 按设备实际寄存器表生成完整 RTU 轮询帧
        /// <para>未配置时禁止开始轮询</para>
        /// </summary>
        public Func<byte, byte[]> PollCommandFactory { get; set; }

        /// <summary>
        /// 从站响应事件
        /// <para>当从站成功响应时触发</para>
        /// </summary>
        public event EventHandler<SlaveResponseEventArgs> SlaveResponse;

        /// <summary>
        /// 从站错误事件
        /// <para>当从站通信失败时触发</para>
        /// </summary>
        public event EventHandler<SlaveErrorEventArgs> SlaveError;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="transport">串口传输层</param>
        /// <param name="dispatcher">请求调度器</param>
        public Rs485MultiSlaveManager(ITransport transport, IRequestDispatcher dispatcher) : this(transport, dispatcher, null) { }

        /// <summary>推荐入口：绑定同一总线的会话，感知协议隔离与关闭；不拥有会话资源。</summary>
        public Rs485MultiSlaveManager(ITransport transport, IRequestDispatcher dispatcher, CommunicationSession session)
        {
            // 1. 参数校验：确保传输层不为空
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));

            // 2. 参数校验：确保调度器不为空
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            if (session != null && !session.UsesDependencies(transport, dispatcher))
                throw new ArgumentException("轮询管理器必须绑定同一传输和调度器的会话", nameof(session));
            _session = session;

            // 3. 初始化从站列表
            _slaveStations = new List<SlaveStation>();
        }

        /// <summary>
        /// 添加从站
        /// </summary>
        /// <param name="slaveId">从站地址</param>
        /// <param name="name">从站名称</param>
        /// <param name="priority">优先级（数值越小优先级越高）</param>
        public void AddSlave(byte slaveId, string name, int priority = 0)
        {
            // 1. 验证从站地址范围（1-247）
            if (slaveId < 1 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId));
            }

            lock (_lock)
            {
                // 2. 检查对象是否已释放
                ThrowIfDisposed();

                // 3. 检查从站地址是否已存在
                if (_slaveStations.Any(s => s.SlaveId == slaveId))
                {
                    throw new ArgumentException($"从站地址 {slaveId} 已存在");
                }

                // 4. 添加新从站
                _slaveStations.Add(new SlaveStation
                {
                    SlaveId = slaveId,
                    Name = name,
                    Priority = priority,
                    LastPollTime = DateTime.MinValue,
                    ErrorCount = 0,
                    IsOnline = false
                });

                // 5. 按优先级排序（数值越小优先级越高）
                _slaveStations.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            }
        }

        /// <summary>
        /// 移除从站
        /// </summary>
        /// <param name="slaveId">从站地址</param>
        public void RemoveSlave(byte slaveId)
        {
            lock (_lock)
            {
                // 1. 查找指定从站
                var slave = _slaveStations.FirstOrDefault(s => s.SlaveId == slaveId);

                // 2. 如果找到，则移除
                if (slave != null)
                {
                    _slaveStations.Remove(slave);
                    _lastPollTicks.Remove(slave);
                }
            }
        }

        /// <summary>
        /// 获取所有从站
        /// </summary>
        public List<SlaveStation> GetAllSlaves()
        {
            lock (_lock)
            {
                // 1. 克隆所有从站信息（返回快照，避免外部修改影响内部状态）
                return _slaveStations.Select(CloneStation).ToList();
            }
        }

        /// <summary>
        /// 获取在线从站
        /// </summary>
        public List<SlaveStation> GetOnlineSlaves()
        {
            lock (_lock)
            {
                // 1. 筛选在线从站并克隆（返回快照）
                return _slaveStations.Where(s => s.IsOnline).Select(CloneStation).ToList();
            }
        }

        /// <summary>
        /// 获取离线从站
        /// </summary>
        public List<SlaveStation> GetOfflineSlaves()
        {
            lock (_lock)
            {
                // 1. 筛选离线从站并克隆（返回快照）
                return _slaveStations.Where(s => !s.IsOnline).Select(CloneStation).ToList();
            }
        }

        /// <summary>
        /// 发送命令到指定从站
        /// </summary>
        /// <param name="slaveId">从站地址</param>
        /// <param name="command">命令数据</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>响应数据</returns>
        public async Task<byte[]> SendToSlaveAsync(byte slaveId, byte[] command, CancellationToken cancellationToken = default)
        {
            // 1. 检查对象是否已释放
            ThrowIfDisposed();

            // 2. 检查传输层是否已连接
            if (!ObserveBusReady())
            {
                throw new SessionUnavailableException(GetBusStatus());
            }

            // 3. 验证命令帧格式
            if (command == null || command.Length < 8 || command[0] != slaveId ||
                !ModbusRtuProtocol.HasValidCrc(command))
            {
                throw new ArgumentException("命令必须为目标从站的完整 Modbus RTU 帧", nameof(command));
            }

            // 4. 克隆命令帧（避免修改调用方数据）
            var encodedCommand = (byte[])command.Clone();

            // 5. 生成请求 ID
            var requestId = $"RS485-{slaveId}-{Guid.NewGuid():N}";

            // 6. 创建通信请求
            var request = new CommunicationRequest
            {
                RequestId = requestId,
                TargetAddress = slaveId.ToString(),
                Payload = encodedCommand,
                Timeout = TimeSpan.FromMilliseconds(CommunicationTimeout),
                Priority = 0,
                ResponseMatcher = response => ModbusRtuProtocol.ValidateResponse(encodedCommand, response),
                ResponseErrorMatcher = response => ModbusRtuProtocol.GetExceptionResponse(encodedCommand, response)
            };

            // 7. 通过调度器发送请求
            var commResponse = await SubmitAsync(request, cancellationToken).ConfigureAwait(false);

            // 8. 检查响应是否成功
            if (!commResponse.IsSuccess)
            {
                throw commResponse.Error ?? new InvalidOperationException("请求失败");
            }

            // 9. 发布成功响应事件
            Publish(SlaveResponse, new SlaveResponseEventArgs
            {
                SlaveId = slaveId,
                Command = encodedCommand,
                Response = commResponse.Data,
                Success = true,
                ResponseTimeUtc = DateTime.UtcNow
            });

            // 10. 返回响应数据
            return commResponse.Data;
        }

        /// <summary>
        /// 开始轮询
        /// </summary>
        public void StartPolling()
        {
            // 1. 检查是否配置了轮询命令工厂
            if (PollCommandFactory == null)
            {
                throw new InvalidOperationException("开始轮询前必须配置 PollCommandFactory 和实际寄存器地址");
            }

            lock (_lock)
            {
                // 2. 检查对象是否已释放
                ThrowIfDisposed();

                // 3. 验证配置参数
                if (PollInterval < 1 || CommunicationTimeout < 1 || OfflineRecoveryInterval < 1 || MaxErrorCount < 1)
                {
                    throw new InvalidOperationException("轮询间隔、通信超时、恢复间隔及错误阈值必须为正数");
                }

                // 4. 如果已经在轮询，直接返回
                if (_isPolling)
                {
                    return;
                }

                // 5. 检查上一轮轮询是否已完成
                if (_pollCts != null)
                {
                    if (_stopPollingTask != null || _pollTask == null || !_pollTask.IsCompleted)
                    {
                        throw new InvalidOperationException("上一轮轮询尚未停止");
                    }
                    _pollCts.Dispose();
                    _pollCts = null;
                }

                // 6. 设置轮询状态
                _isPolling = true;
                _pollCts = new CancellationTokenSource();
                var token = _pollCts.Token;

                // 7. 启动轮询任务
                _pollTask = Task.Run(() => PollLoopAsync(token));
            }
        }

        /// <summary>
        /// 停止轮询（同步）
        /// </summary>
        public void StopPolling()
        {
            // 1. 调用异步停止方法
            var stopped = StopPollingAsync();

            // 2. 如果不在回调上下文中，等待停止完成
            if (!ReferenceEquals(_callbackOwner, this))
            {
                stopped.GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// 停止轮询（异步）
        /// <para>
        /// 锁外取消，并让并发调用共享同一个停止任务
        /// </para>
        /// </summary>
        public Task StopPollingAsync()
        {
            Task task;
            CancellationTokenSource cts;
            TaskCompletionSource<bool> completion;

            lock (_lock)
            {
                // 1. 如果已经在停止，返回同一个停止任务（避免重复停止）
                if (_stopPollingTask != null)
                {
                    return _stopPollingTask;
                }

                // 2. 如果没有在轮询，直接返回已完成任务
                if (_pollCts == null)
                {
                    return Task.CompletedTask;
                }

                // 3. 设置轮询状态为停止
                _isPolling = false;
                task = _pollTask;
                cts = _pollCts;
                completion = new TaskCompletionSource<bool>(
                    TaskCreationOptions.RunContinuationsAsynchronously);
                _stopPollingTask = completion.Task;
                _shutdownProgress.Start(); _shutdownProgress.Attach(_stopPollingTask);
            }

            // 4. 在锁外执行停止逻辑（避免死锁）
            _ = FinishStopPollingAsync(cts, task, completion);
            return completion.Task;
        }

        /// <summary>
        /// 完成停止轮询的核心逻辑（在锁外执行）
        /// </summary>
        private async Task FinishStopPollingAsync(
            CancellationTokenSource cts,
            Task pollTask,
            TaskCompletionSource<bool> completion)
        {
            Exception failure = null;

            try
            {
                // 1. 取消轮询任务（确保已经离开 _lock）
                cts.Cancel();
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            try
            {
                // 2. 等待轮询任务完成
                if (pollTask != null)
                {
                    _shutdownProgress.Report("WaitingForPollingWorker", pollTask.IsCompleted ? 0 : 1);
                    await pollTask.ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                // 2.1 合并异常
                failure = failure == null ? ex : new AggregateException(failure, ex);
            }
            finally
            {
                // 3. 释放取消令牌源
                cts.Dispose();

                lock (_lock)
                {
                    // 4. 清理轮询相关字段
                    if (ReferenceEquals(_pollCts, cts))
                    {
                        _pollCts = null;
                        _pollTask = null;
                    }

                    // 5. 设置停止任务结果
                    if (failure == null)
                    {
                        completion.TrySetResult(true);
                    }
                    else
                    {
                        completion.TrySetException(failure);
                    }

                    // 6. 清理停止任务
                    if (ReferenceEquals(_stopPollingTask, completion.Task))
                    {
                        _stopPollingTask = null;
                    }
                }
            }
        }

        /// <summary>
        /// 轮询循环
        /// </summary>
        private async Task PollLoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                // 1. 轮询循环：直到取消或禁用轮询
                while (!cancellationToken.IsCancellationRequested && EnablePolling)
                {
                    try
                    {
                        // 1.1 执行一次轮询
                        if (ObserveBusReady()) await PollOnceAsync(cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        // 1.2 取消操作，退出循环
                        break;
                    }
                    catch (Exception ex)
                    {
                        // 1.3 记录轮询异常（继续轮询）
                        System.Diagnostics.Debug.WriteLine($"轮询异常: {ex.Message}");
                    }

                    try
                    {
                        // 1.4 等待轮询间隔
                        await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        // 1.5 取消操作，退出循环
                        break;
                    }
                }
            }
            finally
            {
                // 2. 清理轮询状态
                lock (_lock)
                {
                    _isPolling = false;
                }
            }
        }

        /// <summary>
        /// 执行一次轮询
        /// </summary>
        private async Task PollOnceAsync(CancellationToken cancellationToken)
        {
            // 1. 复制从站列表（避免在锁内轮询）
            List<SlaveStation> slaves;
            lock (_lock)
            {
                slaves = new List<SlaveStation>(_slaveStations);
            }

            // 2. 遍历所有从站
            foreach (var slave in slaves)
            {
                // 2.1 检查是否取消
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                bool submitted = false;
                try
                {
                    if (!ObserveBusReady()) return;
                    // 2.2 判断是否应该轮询该从站
                    bool shouldPoll = ShouldPollSlave(slave);
                    if (!shouldPoll)
                    {
                        continue;
                    }

                    // 2.3 获取轮询命令
                    var command = PollCommandFactory(slave.SlaveId);

                    // 2.4 验证轮询命令格式
                    if (command == null || command.Length < 8 || command[0] != slave.SlaveId ||
                        !ModbusRtuProtocol.HasValidCrc(command))
                    {
                        throw new ArgumentException($"从站 {slave.SlaveId} 的轮询帧无效，请检查 PollCommandFactory 配置");
                    }

                    // 2.5 克隆命令帧
                    command = (byte[])command.Clone();
                    var requestId = $"POLL-{slave.SlaveId}-{Guid.NewGuid():N}";

                    // 2.6 创建通信请求
                    var request = new CommunicationRequest
                    {
                        RequestId = requestId,
                        TargetAddress = slave.SlaveId.ToString(),
                        Payload = command,
                        Timeout = TimeSpan.FromMilliseconds(CommunicationTimeout),
                        Priority = 10,
                        ResponseMatcher = response => ModbusRtuProtocol.ValidateResponse(command, response),
                        ResponseErrorMatcher = response => ModbusRtuProtocol.GetExceptionResponse(command, response)
                    };

                    // 2.7 提交请求
                    submitted = true;
                    var commResponse = await SubmitAsync(request, cancellationToken).ConfigureAwait(false);

                    // 2.8 处理响应
                    if (commResponse.IsSuccess)
                    {
                        // 2.8.1 记录轮询成功
                        RecordPollSuccess(slave);

                        // 2.8.2 发布成功响应事件
                        Publish(SlaveResponse, new SlaveResponseEventArgs
                        {
                            SlaveId = slave.SlaveId,
                            Command = command,
                            Response = commResponse.Data,
                            Success = true,
                            ResponseTimeUtc = DateTime.UtcNow
                        });
                    }
                    else
                    {
                        if (IsLocalRejection(commResponse.Error))
                        {
                            Interlocked.Increment(ref _localRejections);
                            ObserveBusReady();
                            return;
                        }
                        // 2.8.3 处理失败响应
                        if (commResponse.CompletionReason == RequestCompletionReason.ProtocolError)
                        {
                            // 协议错误不算通信失败（可能是配置错误）
                            RecordPollSuccess(slave);
                        }
                        else
                        {
                            // 记录轮询失败
                            RecordPollFailure(slave, !commResponse.SendTimeUtc.HasValue ||
                                commResponse.CompletionReason == RequestCompletionReason.DispatcherClosed ||
                                commResponse.CompletionReason == RequestCompletionReason.Cancelled ||
                                commResponse.CompletionReason == RequestCompletionReason.DecodeError);
                        }

                        // 2.8.4 发布错误事件
                        Publish(SlaveError, new SlaveErrorEventArgs
                        {
                            SlaveId = slave.SlaveId,
                            SlaveName = slave.Name,
                            Exception = commResponse.Error ?? new Exception("请求失败"),
                            ErrorCount = slave.ErrorCount,
                            ErrorTimeUtc = DateTime.UtcNow
                        });
                    }
                }
                catch (OperationCanceledException)
                {
                    // 2.9 取消操作
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }
                    throw;
                }
                catch (Exception ex)
                {
                    if (IsLocalRejection(ex))
                    {
                        Interlocked.Increment(ref _localRejections);
                        ObserveBusReady();
                        return;
                    }
                    // 2.10 处理异常
                    if (ex is InvalidOperationException && ex.Message.Contains("轮询帧无效"))
                    {
                        // 配置错误，继续轮询其他从站
                        System.Diagnostics.Debug.WriteLine($"从站 {slave.SlaveId} 配置错误: {ex.Message}");
                        continue;
                    }

                    // 判断是否为通信错误
                    var isCommunicationFailure = submitted && (ex is System.IO.IOException || ex is TimeoutException ||
                        ex is System.Net.Sockets.SocketException);

                    // 记录轮询失败
                    RecordPollFailure(slave, !isCommunicationFailure);

                    // 发布错误事件
                    Publish(SlaveError, new SlaveErrorEventArgs
                    {
                        SlaveId = slave.SlaveId,
                        SlaveName = slave.Name,
                        Exception = ex,
                        ErrorCount = slave.ErrorCount,
                        ErrorTimeUtc = DateTime.UtcNow
                    });
                }
            }
        }

        /// <summary>
        /// 判断是否应该轮询该从站
        /// </summary>
        private bool ShouldPollSlave(SlaveStation slave)
        {
            lock (_lock)
            {
                // 1. 如果错误次数未达到阈值，应该轮询
                if (slave.ErrorCount < Math.Max(1, MaxErrorCount))
                {
                    return true;
                }

                // 2. 如果错误次数达到阈值，检查是否到达恢复探测间隔
                long last;
                if (!_lastPollTicks.TryGetValue(slave, out last)) return true;
                return (Stopwatch.GetTimestamp() - last) * 1000.0 / Stopwatch.Frequency >= OfflineRecoveryInterval;
            }
        }

        /// <summary>
        /// 记录轮询成功
        /// </summary>
        private void RecordPollSuccess(SlaveStation slave)
        {
            lock (_lock)
            {
                // 1. 标记从站为在线
                slave.IsOnline = true;

                // 2. 清零错误计数
                slave.ErrorCount = 0;

                // 3. 更新最后轮询时间
                slave.LastPollTime = DateTime.UtcNow;
                if (_slaveStations.Contains(slave)) _lastPollTicks[slave] = Stopwatch.GetTimestamp();
            }
        }

        /// <summary>
        /// 记录轮询失败
        /// <para>
        /// 只有真正的通信错误才会增加错误计数，配置错误不会影响设备在线状态。
        /// </para>
        /// </summary>
        /// <param name="slave">从站对象</param>
        /// <param name="isConfigurationError">是否为配置错误（如果是，不计入通信失败）</param>
        /// <returns>返回当前错误次数</returns>
        private int RecordPollFailure(SlaveStation slave, bool isConfigurationError = false)
        {
            lock (_lock)
            {
                // 1. 如果是配置错误，不计入通信失败
                if (isConfigurationError)
                {
                    return slave.ErrorCount;
                }

                // 2. 增加错误计数
                slave.ErrorCount++;

                // 3. 更新最后轮询时间
                slave.LastPollTime = DateTime.UtcNow;
                if (_slaveStations.Contains(slave)) _lastPollTicks[slave] = Stopwatch.GetTimestamp();

                // 4. 如果错误次数达到阈值，标记从站为离线
                if (slave.ErrorCount >= Math.Max(1, MaxErrorCount))
                {
                    slave.IsOnline = false;
                }

                // 5. 返回当前错误次数
                return slave.ErrorCount;
            }
        }

        /// <summary>
        /// 克隆从站信息（返回快照）
        /// </summary>
        private static SlaveStation CloneStation(SlaveStation slave)
        {
            return new SlaveStation
            {
                SlaveId = slave.SlaveId, Name = slave.Name, Priority = slave.Priority,
                LastPollTime = slave.LastPollTime, ErrorCount = slave.ErrorCount,
                IsOnline = slave.IsOnline
            };
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            lock (_lock)
            {
                // 1. 检查是否已释放
                if (_disposed)
                {
                    return;
                }

                // 2. 标记为已释放
                _disposed = true;
            }

            // 3. 停止轮询
            StopPolling();
        }

        /// <summary>
        /// 发布事件（安全调用，防止递归）
        /// </summary>
        /// <typeparam name="T">事件参数类型</typeparam>
        /// <param name="handlers">事件处理器列表</param>
        /// <param name="args">事件参数</param>
        private void Publish<T>(EventHandler<T> handlers, T args)
        {
            // 1. 如果没有订阅者，直接返回
            if (handlers == null)
            {
                return;
            }

            // 2. 遍历所有事件处理器
            foreach (EventHandler<T> handler in handlers.GetInvocationList())
            {
                // 2.1 保存当前回调所有者（用于检测递归调用）
                var previous = _callbackOwner;
                _callbackOwner = this;

                try
                {
                    // 2.2 调用事件处理器
                    handler(this, args);
                }
                catch (Exception ex)
                {
                    // 2.3 记录异常（不影响其他处理器）
                    System.Diagnostics.Debug.WriteLine(ex);
                }
                finally
                {
                    // 2.4 恢复回调所有者
                    _callbackOwner = previous;
                }
            }
        }
    }
}
