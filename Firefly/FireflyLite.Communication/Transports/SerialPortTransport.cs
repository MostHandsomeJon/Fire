using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Transports
{
    /// <summary>
    /// 串口连接接口
    /// <para>
    /// 每次连接独占一个实例。Open/Write/Dispose 由传输层串行调用，接收事件可并发。
    /// </para>
    /// </summary>
    public interface ISerialPortConnection : IDisposable
    {
        /// <summary>
        /// 数据接收事件
        /// </summary>
        event EventHandler<byte[]> DataReceived;

        /// <summary>
        /// 错误发生事件
        /// </summary>
        event EventHandler<Exception> ErrorOccurred;

        /// <summary>
        /// 打开串口
        /// </summary>
        void Open();

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="data">要写入的数据</param>
        /// <param name="timeoutMilliseconds">超时时间（毫秒）</param>
        void Write(byte[] data, int timeoutMilliseconds);
    }

    /// <summary>
    /// 串口字节流客户端
    /// <para>
    /// 每次重连使用独立端口实例和接收队列。
    /// 事件模式与 Receive 队列模式互斥；连接期间不应切换接收模式。
    /// SerialPort.Open/Close 由系统驱动执行，无法保证在指定期限内强制终止。
    /// </para>
    /// </summary>
    public class SerialPortTransport : ITransport, ITimedTransport, IConnectionScopedTransport
    {
        /// <summary>
        /// 串口名称
        /// </summary>
        private readonly string _portName;

        /// <summary>
        /// 串口连接工厂
        /// </summary>
        private readonly Func<ISerialPortConnection> _factory;

        /// <summary>
        /// 操作信号量（串行化 Open/Write/Dispose）
        /// </summary>
        private readonly SemaphoreSlim _operations = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 同步锁
        /// </summary>
        private readonly object _gate = new object();

        /// <summary>
        /// 当前连接上下文
        /// </summary>
        private Context _current;

        /// <summary>
        /// 是否已释放
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 连接状态
        /// </summary>
        private ConnectionState _state = ConnectionState.Disconnected;
        private long _coalescedErrors;
        /// <summary>已有错误通知未完成期间被合并的错误数；避免错误风暴无限创建线程池任务。</summary>
        public long CoalescedErrorNotifications => Interlocked.Read(ref _coalescedErrors);

        /// <summary>
        /// 连接上下文
        /// </summary>
        private sealed class Context
        {
            public readonly Guid Id = Guid.NewGuid();
            /// <summary>
            /// 串口连接实例
            /// </summary>
            public ISerialPortConnection Port;

            /// <summary>
            /// 接收队列
            /// </summary>
            public readonly BlockingCollection<byte[]> Queue = new BlockingCollection<byte[]>(128);

            /// <summary>
            /// 数据接收处理器
            /// </summary>
            public EventHandler<byte[]> DataHandler;

            /// <summary>
            /// 错误处理器
            /// </summary>
            public EventHandler<Exception> ErrorHandler;

            /// <summary>
            /// 是否为事件模式
            /// </summary>
            public bool EventMode;
            public int ErrorNotificationPending;
        }

        /// <summary>
        /// 构造函数 - 使用默认串口参数
        /// </summary>
        public SerialPortTransport(string portName) : this(portName, 9600, Parity.None, 8, StopBits.One) { }

        /// <summary>
        /// 构造函数 - 使用指定串口参数
        /// </summary>
        public SerialPortTransport(string portName, int baudRate, Parity parity, int dataBits, StopBits stopBits)
            : this(portName, () => new NativeConnection(portName, baudRate, parity, dataBits, stopBits))
        {
            using (var validation = new SerialPort(portName, baudRate, parity, dataBits, stopBits)) { }
        }

        /// <summary>
        /// 构造函数 - 使用自定义连接工厂
        /// </summary>
        public SerialPortTransport(string portName, Func<ISerialPortConnection> connectionFactory)
        {
            // 1. 验证串口名称
            if (string.IsNullOrWhiteSpace(portName))
            {
                throw new ArgumentNullException(nameof(portName));
            }

            // 2. 保存串口名称
            _portName = portName;

            // 3. 设置连接工厂
            _factory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        /// <summary>
        /// 传输层ID
        /// </summary>
        public string TransportId => "SerialPort-" + _portName;

        /// <summary>
        /// 本地地址
        /// </summary>
        public string LocalAddress => _portName;

        /// <summary>
        /// 远程地址
        /// </summary>
        public string RemoteAddress => _portName;

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected
        {
            get
            {
                lock (_gate)
                {
                    return !_disposed && _current != null && _state == ConnectionState.Connected;
                }
            }
        }

        /// <summary>
        /// 数据接收事件
        /// </summary>
        public event EventHandler<byte[]> DataReceived;
        public event EventHandler<ConnectionDataReceivedEventArgs> ConnectionDataReceived;
        public Guid ConnectionId { get { lock (_gate) return _current == null ? Guid.Empty : _current.Id; } }

        /// <summary>
        /// 错误发生事件
        /// </summary>
        public event EventHandler<TransportErrorEventArgs> ErrorOccurred;

        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        public event EventHandler<ConnectionStateChangedEventArgs> ConnectionStateChanged;

        /// <summary>
        /// 验证超时参数
        /// </summary>
        private static void Validate(TimeSpan timeout)
        {
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout));
            }
        }

        /// <summary>
        /// 检查对象是否已释放
        /// </summary>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SerialPortTransport));
            }
        }

        /// <summary>
        /// 计算剩余超时时间
        /// </summary>
        /// <param name="timeout">总超时时间</param>
        /// <param name="elapsed">已用时间</param>
        /// <returns>剩余超时时间（毫秒）</returns>
        private static int Remaining(TimeSpan timeout, Stopwatch elapsed)
        {
            // 1. 计算剩余超时时间
            var remaining = timeout.TotalMilliseconds - elapsed.Elapsed.TotalMilliseconds;

            // 2. 检查是否已超时
            if (remaining < 1)
            {
                throw new TimeoutException("串口操作等待超时");
            }

            // 3. 返回剩余超时时间（向上取整）
            return (int)Math.Ceiling(remaining);
        }

        /// <summary>
        /// 异步连接
        /// </summary>
        public Task ConnectAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => ConnectCore(TimeSpan.FromSeconds(5), cancellationToken), cancellationToken);

        /// <summary>
        /// 同步连接
        /// </summary>
        public void Connect(TimeSpan timeout) => ConnectCore(timeout, CancellationToken.None);

        /// <summary>
        /// 连接核心逻辑
        /// </summary>
        private void ConnectCore(TimeSpan timeout, CancellationToken token)
        {
            // 1. 验证超时参数
            Validate(timeout);

            // 2. 启动计时器
            var elapsed = Stopwatch.StartNew();

            // 3. 等待操作信号量（串行化 Open/Write/Dispose）
            if (!_operations.Wait((int)Math.Ceiling(timeout.TotalMilliseconds), token))
            {
                throw new TimeoutException("等待串口生命周期操作超时");
            }

            Context context = null;
            Exception failure = null;
            ConnectionStateChangedEventArgs changed = null;

            try
            {
                lock (_gate)
                {
                    // 4. 检查对象是否已释放
                    ThrowIfDisposed();

                    // 5. 检查是否已连接
                    if (_current != null)
                    {
                        return;
                    }
                }

                // 6. 创建连接上下文
                context = new Context { Port = _factory() ?? throw new InvalidOperationException("串口工厂返回空实例"), EventMode = DataReceived != null || ConnectionDataReceived != null };

                // 7. 绑定数据接收处理器
                context.DataHandler = (s, data) => ReceiveBytes(context, data);

                // 8. 绑定错误处理器
                context.ErrorHandler = (s, error) => QueueError(context, error);

                // 9. 订阅串口事件
                context.Port.DataReceived += context.DataHandler;
                context.Port.ErrorOccurred += context.ErrorHandler;

                // 10. 在 Open 前准备并登记队列，保留设备打开后立即发送的数据
                lock (_gate)
                {
                    _current = context;
                }

                // 11. 打开串口
                context.Port.Open();

                // 12. 检查取消令牌
                token.ThrowIfCancellationRequested();

                // 13. 检查剩余超时时间
                Remaining(timeout, elapsed);

                lock (_gate)
                {
                    // 14. 设置连接状态为已连接
                    changed = SetState(ConnectionState.Connected);
                }

                // 15. 如果是事件模式，启动事件投递任务
                if (context.EventMode)
                {
                    Task.Run(() => DeliverEvents(context));
                }
            }
            catch (Exception ex)
            {
                // 16. 记录失败异常
                failure = ex;

                // 17. 分离连接上下文
                Detach(context);

                lock (_gate)
                {
                    // 18. 设置连接状态为错误
                    if (!_disposed)
                    {
                        changed = SetState(ConnectionState.Error);
                    }
                }

                // 19. 重新抛出异常
                throw;
            }
            finally
            {
                // 20. 释放操作信号量
                _operations.Release();

                // 21. 发布连接状态变化事件
                Publish(ConnectionStateChanged, changed);

                // 22. 如果连接失败，报告错误
                if (failure != null)
                {
                    Report(TransportErrorType.ConnectionFailed, failure);
                }
            }
        }

        /// <summary>
        /// 异步断开连接
        /// </summary>
        public Task DisconnectAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => DisconnectCore(false, cancellationToken), cancellationToken);

        /// <summary>
        /// 同步断开连接
        /// </summary>
        public void Disconnect() => DisconnectCore(false, CancellationToken.None);

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose() => DisconnectCore(true, CancellationToken.None);

        /// <summary>
        /// 断开连接核心逻辑
        /// </summary>
        private void DisconnectCore(bool dispose, CancellationToken token)
        {
            // 1. 等待操作信号量
            _operations.Wait(token);

            ConnectionStateChangedEventArgs changed = null;

            try
            {
                lock (_gate)
                {
                    // 2. 检查是否已释放
                    if (_disposed)
                    {
                        return;
                    }

                    // 3. 如果是释放操作，标记为已释放
                    if (dispose)
                    {
                        _disposed = true;
                    }
                }

                // 4. 分离连接上下文
                Detach(_current);

                lock (_gate)
                {
                    // 5. 设置连接状态为已断开
                    changed = SetState(ConnectionState.Disconnected);
                }
            }
            finally
            {
                // 6. 释放操作信号量
                _operations.Release();

                // 7. 发布连接状态变化事件
                Publish(ConnectionStateChanged, changed);
            }
        }

        /// <summary>
        /// 分离连接上下文
        /// </summary>
        private void Detach(Context context)
        {
            // 1. 如果上下文为空，直接返回
            if (context == null)
            {
                return;
            }

            lock (_gate)
            {
                // 2. 检查是否为当前上下文
                if (ReferenceEquals(_current, context))
                {
                    // 2.1 清空当前上下文
                    _current = null;
                }

                // 3. 完成队列添加
                context.Queue.CompleteAdding();
            }

            // 4. 取消订阅串口事件
            context.Port.DataReceived -= context.DataHandler;
            context.Port.ErrorOccurred -= context.ErrorHandler;

            // 5. 释放串口资源
            context.Port.Dispose();
        }

        /// <summary>
        /// 异步发送数据（使用默认超时）
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task SendAsync(byte[] data, CancellationToken cancellationToken = default)
        {
            // 1. 验证数据不为空
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // 2. 调用带超时的发送方法
            return SendAsync(data, TimeSpan.FromSeconds(5), cancellationToken);
        }

        /// <summary>
        /// 异步发送数据（带超时）
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">超时时间</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task SendAsync(byte[] data, TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken))
        {
            // 1. 验证数据不为空
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // 2. 验证超时参数
            Validate(timeout);

            // 3. 克隆数据（避免外部修改）
            var snapshot = (byte[])data.Clone();

            // 4. 启动计时器
            var elapsed = Stopwatch.StartNew();

            // 5. 在后台线程中执行发送
            return Task.Run(() =>
            {
                // 5.1 计算剩余超时时间
                var remaining = timeout - elapsed.Elapsed;

                // 5.2 检查是否已超时
                if (remaining.TotalMilliseconds < 1)
                {
                    throw new TimeoutException("串口发送预算在排队期间耗尽，未开始写入");
                }

                // 5.3 调用核心发送方法
                SendCore(snapshot, remaining, cancellationToken);
            }, cancellationToken);
        }

        /// <summary>
        /// 同步发送数据
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">超时时间</param>
        public void Send(byte[] data, TimeSpan timeout)
        {
            // 1. 验证数据不为空
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // 2. 克隆数据并调用核心发送方法
            SendCore((byte[])data.Clone(), timeout, CancellationToken.None);
        }

        /// <summary>
        /// 发送数据核心逻辑
        /// </summary>
        private void SendCore(byte[] data, TimeSpan timeout, CancellationToken token)
        {
            // 1. 验证超时参数
            Validate(timeout);

            // 2. 启动计时器
            var elapsed = Stopwatch.StartNew();

            // 3. 等待操作信号量
            if (!_operations.Wait((int)Math.Ceiling(timeout.TotalMilliseconds), token))
            {
                throw new TimeoutException("等待串口写入超时");
            }

            Exception failure = null;
            Context context = null;

            try
            {
                lock (_gate)
                {
                    // 4. 检查对象是否已释放
                    ThrowIfDisposed();

                    // 5. 获取当前连接上下文
                    context = _current;

                    // 6. 检查连接状态
                    if (_state != ConnectionState.Connected || context == null)
                    {
                        throw new TransportUnavailableException(TransportId);
                    }
                }

                // 7. 检查取消令牌
                token.ThrowIfCancellationRequested();

                // 8. 写入数据到串口
                context.Port.Write(data, Remaining(timeout, elapsed));

                // 9. 已开始的驱动写入无法通过取消令牌撤销；不得伪报为未发送
                token.ThrowIfCancellationRequested();
                if (elapsed.Elapsed >= timeout)
                    throw new TimeoutException("串口写入超期，数据是否已发送未知");
            }
            catch (Exception ex)
            {
                // 10. 记录失败异常
                failure = ex;

                // 11. 重新抛出异常
                throw;
            }
            finally
            {
                // 12. 释放操作信号量
                _operations.Release();

                // 13. 如果发送失败，报告错误
                if (failure != null)
                {
                    Report(TransportErrorType.SendFailed, failure, context == null ? Guid.Empty : context.Id);
                }
            }
        }

        /// <summary>
        /// 异步接收数据
        /// </summary>
        public Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => ReceiveCore(TimeSpan.FromSeconds(5), cancellationToken), cancellationToken);

        /// <summary>
        /// 同步接收数据
        /// </summary>
        public byte[] Receive(TimeSpan timeout) => ReceiveCore(timeout, CancellationToken.None);

        /// <summary>
        /// 接收数据核心逻辑
        /// </summary>
        private byte[] ReceiveCore(TimeSpan timeout, CancellationToken token)
        {
            // 1. 验证超时参数
            Validate(timeout);

            Context context;
            lock (_gate)
            {
                // 2. 检查对象是否已释放
                ThrowIfDisposed();

                // 3. 获取当前连接上下文
                context = _current;

                // 4. 检查是否已连接
                if (context == null)
                {
                    throw new InvalidOperationException("串口未连接");
                }

                // 5. 检查是否为事件模式
                if (context.EventMode)
                {
                    throw new InvalidOperationException("事件接收模式不能同时调用Receive");
                }
            }

            // 6. 尝试从队列中获取数据
            byte[] data;
            if (context.Queue.TryTake(out data, (int)Math.Ceiling(timeout.TotalMilliseconds), token))
            {
                return data;
            }

            // 7. 检查队列是否已完成（串口已断开）
            if (context.Queue.IsCompleted)
            {
                throw new IOException("串口已断开");
            }

            // 8. 超时
            throw new TimeoutException("串口接收超时");
        }
        /// <summary>
        /// 接收字节数据
        /// </summary>
        private void ReceiveBytes(Context context, byte[] data)
        {
            // 1. 验证数据
            if (data == null || data.Length == 0)
            {
                return;
            }

            lock (_gate)
            {
                // 2. 检查是否已释放或上下文是否匹配
                if (_disposed || !ReferenceEquals(_current, context))
                {
                    return;
                }

                // 3. 尝试将数据添加到队列
                if (!context.Queue.TryAdd((byte[])data.Clone()))
                {
                    // 3.1 队列已满，报告错误
                    QueueError(context, new IOException("串口接收队列已满"));
                }
            }
        }

        /// <summary>
        /// 投递事件
        /// </summary>
        private void DeliverEvents(Context context)
        {
            // 单一消费者保持分片到达顺序，并与 SerialPort 原生事件线程隔离
            foreach (var data in context.Queue.GetConsumingEnumerable())
            {
                lock (_gate)
                {
                    // 1. 检查是否已释放或上下文是否匹配
                    if (_disposed || !ReferenceEquals(_current, context))
                    {
                        return;
                    }
                }

                // 2. 获取事件处理器
                var handlers = DataReceived;
                if (handlers == null && ConnectionDataReceived == null) continue;

                // 3. 遍历所有事件处理器
                foreach (EventHandler<byte[]> handler in handlers == null ? new Delegate[0] : handlers.GetInvocationList())
                {
                    lock (_gate)
                    {
                        // 3.1 检查是否已释放或上下文是否匹配
                        if (_disposed || !ReferenceEquals(_current, context))
                        {
                            return;
                        }
                    }

                    try
                    {
                        // 3.2 调用事件处理器
                        handler(this, (byte[])data.Clone());
                    }
                    catch (Exception ex)
                    {
                        // 3.3 记录异常（不影响其他处理器）
                        Debug.WriteLine(ex);
                    }
                }
                // 原生串口上下文身份随事件传递；不能在会话收到事件时重贴新连接代龄。
                var scoped = ConnectionDataReceived;
                if (scoped != null)
                    foreach (EventHandler<ConnectionDataReceivedEventArgs> receiver in scoped.GetInvocationList())
                    {
                        try { receiver(this, new ConnectionDataReceivedEventArgs(context.Id, data)); }
                        catch (Exception observerError) { Debug.WriteLine(observerError); }
                    }
            }
        }
        /// <summary>
        /// 队列错误
        /// <para>
        /// 将错误通知添加到队列，异步报告错误事件。
        /// </para>
        /// </summary>
        /// <param name="context">连接上下文</param>
        /// <param name="error">错误信息</param>
        private void QueueError(Context context, Exception error)
        {
            lock (_gate)
            {
                // 1. 检查是否已释放或上下文是否匹配
                if (_disposed || !ReferenceEquals(_current, context))
                {
                    return;
                }

                // 2. 检查是否已有错误通知待处理
                if (Interlocked.CompareExchange(ref context.ErrorNotificationPending, 1, 0) != 0)
                {
                    // 2.1 增加合并错误计数
                    Interlocked.Increment(ref _coalescedErrors);
                    return;
                }
            }

            // 3. 在后台线程中报告错误
            Task.Run(() =>
            {
                try
                {
                    lock (_gate)
                    {
                        // 3.1 检查是否已释放或上下文是否匹配
                        if (_disposed || !ReferenceEquals(_current, context))
                        {
                            return;
                        }
                    }

                    // 3.2 报告错误事件
                    Report(TransportErrorType.ReceiveFailed, error, context.Id);
                }
                finally
                {
                    // 3.3 清除错误通知待处理标记
                    Volatile.Write(ref context.ErrorNotificationPending, 0);
                }
            });
        }

        /// <summary>
        /// 设置连接状态
        /// </summary>
        private ConnectionStateChangedEventArgs SetState(ConnectionState state)
        {
            // 1. 如果状态未改变，返回 null
            if (_state == state)
            {
                return null;
            }

            // 2. 创建连接状态变化事件参数
            var changed = new ConnectionStateChangedEventArgs
            {
                OldState = _state,
                NewState = state,
                ChangedAtUtc = DateTime.UtcNow
            };

            // 3. 更新当前状态
            _state = state;

            // 4. 返回事件参数
            return changed;
        }

        /// <summary>
        /// 报告错误
        /// </summary>
        private void Report(TransportErrorType type, Exception error, Guid sourceId = default(Guid)) => Publish(ErrorOccurred,
            new TransportErrorEventArgs(sourceId)
            {
                ErrorType = type,
                Exception = error,
                ErrorMessage = error.Message,
                ErrorTimeUtc = DateTime.UtcNow
            });

        /// <summary>
        /// 发布事件
        /// </summary>
        private void Publish<T>(EventHandler<T> handlers, T args)
        {
            // 1. 检查处理器和参数
            if (handlers == null || args == null)
            {
                return;
            }

            // 2. 遍历所有事件处理器
            foreach (EventHandler<T> handler in handlers.GetInvocationList())
            {
                try
                {
                    // 2.1 调用事件处理器
                    handler(this, args is TransportErrorEventArgs error ? (T)(object)error.Snapshot() : args);
                }
                catch (Exception ex)
                {
                    // 2.2 记录异常（不影响其他处理器）
                    Debug.WriteLine(ex);
                }
            }
        }

        /// <summary>
        /// 原生串口连接实现
        /// </summary>
        private sealed class NativeConnection : ISerialPortConnection
        {
            /// <summary>
            /// 串口实例
            /// </summary>
            private readonly SerialPort _port;

            /// <summary>
            /// 构造函数
            /// </summary>
            public NativeConnection(string name, int baud, Parity parity, int bits, StopBits stop)
            {
                // 1. 创建串口实例
                _port = new SerialPort(name, baud, parity, bits, stop)
                {
                    ReadTimeout = 1000,
                    WriteTimeout = 5000
                };

                // 2. 订阅串口事件
                _port.DataReceived += OnData;
                _port.ErrorReceived += OnError;
            }

            /// <summary>
            /// 数据接收事件
            /// </summary>
            public event EventHandler<byte[]> DataReceived;

            /// <summary>
            /// 错误发生事件
            /// </summary>
            public event EventHandler<Exception> ErrorOccurred;

            /// <summary>
            /// 打开串口
            /// </summary>
            public void Open() => _port.Open();

            /// <summary>
            /// 写入数据
            /// </summary>
            public void Write(byte[] data, int timeoutMilliseconds)
            {
                // 1. 设置写入超时
                _port.WriteTimeout = timeoutMilliseconds;

                // 2. 写入数据到串口
                _port.Write(data, 0, data.Length);
            }

            /// <summary>
            /// 数据接收处理
            /// </summary>
            private void OnData(object sender, SerialDataReceivedEventArgs args)
            {
                try
                {
                    // 1. 检查事件类型（忽略 EOF 事件）
                    if (args.EventType == SerialData.Eof || !_port.IsOpen)
                    {
                        return;
                    }

                    // 2. 获取可读字节数
                    var count = _port.BytesToRead;
                    if (count == 0)
                    {
                        return;
                    }

                    // 3. 读取数据
                    var data = new byte[count];
                    var read = _port.Read(data, 0, count);

                    // 4. 调整数组大小（如果读取字节数小于预期）
                    if (read != count)
                    {
                        Array.Resize(ref data, read);
                    }

                    // 5. 触发数据接收事件
                    DataReceived?.Invoke(this, data);
                }
                catch (Exception ex)
                {
                    // 6. 触发错误事件
                    ErrorOccurred?.Invoke(this, ex);
                }
            }

            /// <summary>
            /// 错误处理
            /// </summary>
            private void OnError(object sender, SerialErrorReceivedEventArgs args) =>
                ErrorOccurred?.Invoke(this, new IOException("串口错误: " + args.EventType));

            /// <summary>
            /// 释放资源
            /// </summary>
            public void Dispose()
            {
                // 1. 取消订阅串口事件
                _port.DataReceived -= OnData;
                _port.ErrorReceived -= OnError;

                // 2. 释放串口资源
                _port.Dispose();
            }
        }
    }
}
