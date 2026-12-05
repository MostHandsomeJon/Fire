using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Net.Security;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Transports
{
    /// <summary>
    /// TCP 字节流客户端
    /// <para>
    /// 后台循环是唯一网络读取入口。
    /// 订阅 DataReceived 时使用事件模式，否则使用 Receive 队列模式；连接期间不要切换模式。
    /// 不提供设备心跳、自动重连或业务指令重放。
    /// </para>
    /// </summary>
    public class TcpTransport : ITransport, ITimedTransport, IConnectionScopedTransport
    {
        /// <summary>
        /// 主机地址
        /// </summary>
        private readonly string _host;

        /// <summary>
        /// 端口号
        /// </summary>
        private readonly int _port;

        /// <summary>
        /// 生命周期信号量
        /// </summary>
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 写入信号量
        /// </summary>
        private readonly SemaphoreSlim _writer = new SemaphoreSlim(1, 1);

        /// <summary>
        /// 同步锁
        /// </summary>
        private readonly object _gate = new object();

        /// <summary>
        /// TCP 客户端
        /// </summary>
        private TcpClient _client;

        /// <summary>
        /// 网络流
        /// <para>用于读取和写入网络数据</para>
        /// </summary>
        private Stream _stream;

        /// <summary>
        /// TLS 配置
        /// <para>用于配置 SSL/TLS 连接</para>
        /// </summary>
        private readonly TcpTlsOptions _tls;

        /// <summary>
        /// 连接取消令牌源
        /// </summary>
        private CancellationTokenSource _connection;

        /// <summary>
        /// 接收队列
        /// </summary>
        private BlockingCollection<byte[]> _queue;

        /// <summary>
        /// 连接状态
        /// </summary>
        private ConnectionState _state = ConnectionState.Disconnected;

        /// <summary>
        /// 是否已释放
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 状态事件队列
        /// </summary>
        private readonly ConcurrentQueue<ConnectionStateChangedEventArgs> _stateEvents =
            new ConcurrentQueue<ConnectionStateChangedEventArgs>();

        /// <summary>
        /// 正在分发状态事件标志
        /// </summary>
        private int _dispatchingStateEvents;

        /// <summary>
        /// 丢弃的状态通知数量
        /// </summary>
        private int _droppedStateNotifications;

        /// <summary>
        /// 获取丢弃的状态通知数量
        /// </summary>
        public int DroppedStateNotifications => Volatile.Read(ref _droppedStateNotifications);

        /// <summary>
        /// 构造函数
        /// </summary>
        public TcpTransport(string remoteAddress, int remotePort)
            : this(remoteAddress, remotePort, null)
        {
        }

        /// <summary>安全接入入口：TLS 配置缺失立即失败，握手失败不回退明文。</summary>
        public static TcpTransport CreateSecure(string remoteAddress, int remotePort, TcpTlsOptions tlsOptions)
        {
            if (tlsOptions == null) throw new ArgumentNullException(nameof(tlsOptions));
            return new TcpTransport(remoteAddress, remotePort, tlsOptions);
        }

        /// <summary>是否配置 TLS；不代表已完成握手或设备业务就绪。</summary>
        public bool IsTlsEnabled => _tls != null;

        public TcpTransport(string remoteAddress, int remotePort, TcpTlsOptions tlsOptions)
        {
            // 1. 验证远程地址
            if (string.IsNullOrWhiteSpace(remoteAddress))
            {
                throw new ArgumentNullException(nameof(remoteAddress));
            }

            // 2. 验证端口号
            if (remotePort < 1 || remotePort > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(remotePort));
            }

            // 3. 保存主机地址和端口号
            _host = remoteAddress;
            _port = remotePort;

            // 4. 创建 TLS 选项快照
            _tls = tlsOptions?.Snapshot(remoteAddress);
        }

        /// <summary>
        /// 传输层ID
        /// </summary>
        public string TransportId => "TCP-" + RemoteAddress;

        /// <summary>
        /// 远程地址
        /// </summary>
        public string RemoteAddress => _host + ":" + _port;

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected
        {
            get
            {
                lock (_gate)
                {
                    return !_disposed && _state == ConnectionState.Connected;
                }
            }
        }

        /// <summary>
        /// 本地地址
        /// </summary>
        public string LocalAddress
        {
            get
            {
                lock (_gate)
                {
                    try
                    {
                        return _client?.Client.LocalEndPoint?.ToString() ?? "N/A";
                    }
                    catch
                    {
                        return "N/A";
                    }
                }
            }
        }

        /// <summary>
        /// 数据接收事件
        /// </summary>
        public event EventHandler<byte[]> DataReceived;
        private Guid _connectionId;
        /// <summary>仅描述字节来源，不代表设备业务就绪；断开即失效。</summary>
        public Guid ConnectionId { get { lock (_gate) return _connectionId; } }
        public event EventHandler<ConnectionDataReceivedEventArgs> ConnectionDataReceived;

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
        private static void ValidateTimeout(TimeSpan timeout)
        {
            // 1. 验证超时时间必须为正数且在 int 范围内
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
            // 1. 如果对象已释放，抛出 ObjectDisposedException
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TcpTransport));
            }
        }

        /// <summary>
        /// 异步连接
        /// </summary>
        public Task ConnectAsync(CancellationToken cancellationToken = default) =>
            ConnectCoreAsync(TimeSpan.FromSeconds(10), cancellationToken);

        /// <summary>
        /// 同步连接
        /// </summary>
        public void Connect(TimeSpan timeout) => ConnectCoreAsync(timeout, CancellationToken.None).GetAwaiter().GetResult();

        /// <summary>
        /// 连接核心逻辑
        /// </summary>
        private async Task ConnectCoreAsync(TimeSpan timeout, CancellationToken token)
        {
            // 1. 验证超时参数
            ValidateTimeout(timeout);

            // 2. 创建链接的取消令牌源（组合调用方令牌和超时）
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                // 2.1 设置超时时间
                deadline.CancelAfter(timeout);

                try
                {
                    // 2.2 等待生命周期信号量（序列化连接操作）
                    await _lifecycle.WaitAsync(deadline.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    // 2.3 如果超时（非调用方取消），抛出超时异常
                    throw new TimeoutException("等待TCP生命周期操作超时");
                }

                TcpClient client = null;
                Exception connectFailure = null;

                try
                {
                    lock (_gate)
                    {
                        // 3. 检查对象是否已释放
                        ThrowIfDisposed();

                        // 3.1 如果已连接，直接返回
                        if (IsConnected)
                        {
                            return;
                        }
                    }

                    // 4. 关闭当前连接（如果有）
                    CloseCurrent();

                    // 5. 设置连接状态为连接中
                    ChangeState(ConnectionState.Connecting);

                    // 6. 创建 TCP 客户端（禁用 Nagle 算法）
                    client = new TcpClient { NoDelay = true };

                    // 7. 连接到远程主机
                    using (deadline.Token.Register(client.Close))
                    {
                        await client.ConnectAsync(_host, _port).ConfigureAwait(false);
                        deadline.Token.ThrowIfCancellationRequested();
                    }

                    CancellationTokenSource connection;
                    BlockingCollection<byte[]> queue;
                    Guid connectionId;
                    Stream stream = client.GetStream();

                    // 8. 如果配置了 TLS，进行 TLS 握手
                    if (_tls != null)
                    {
                        // 8.1 创建 SSL 流，按信任模式验证证书
                        var secure = new SslStream(stream, false, _tls.ValidateCertificate);
                        stream = secure;

                        try
                        {
                            // 8.2 进行 TLS 握手
                            using (deadline.Token.Register(client.Close))
                                await secure.AuthenticateAsClientAsync(_tls.TargetHost, _tls.ClientCertificates,
                                    _tls.EnabledProtocols, (!_tls.UsesCertificatePin || _tls.RequireSystemTrustWithPin) && _tls.CheckCertificateRevocation)
                                    .ConfigureAwait(false);
                            deadline.Token.ThrowIfCancellationRequested();
                        }
                        catch
                        {
                            // 8.3 握手失败，释放 SSL 流并重新抛出异常
                            secure.Dispose();
                            throw;
                        }
                    }

                    lock (_gate)
                    {
                        // 9. 检查对象是否已释放
                        ThrowIfDisposed();

                        // 9.1 保存客户端、流、连接令牌和队列
                        _client = client;
                        _connectionId = connectionId = Guid.NewGuid();
                        _stream = stream;
                        _connection = connection = new CancellationTokenSource();
                        _queue = queue = new BlockingCollection<byte[]>(128);

                        // 9.2 设置连接状态为已连接
                        ChangeState(ConnectionState.Connected);
                    }

                    // 10. 启动后台读取循环
                    _ = Task.Run(() => ReadLoopAsync(client, stream, connection, queue, connectionId));
                }
                catch (Exception ex)
                {
                    // 11. 连接失败，关闭客户端
                    client?.Close();

                    lock (_gate)
                    {
                        // 11.1 如果未释放且是当前客户端，清理资源
                        if (!_disposed)
                        {
                            if (ReferenceEquals(_client, client))
                            {
                                CloseCurrent();
                            }

                            // 11.2 设置连接状态为错误
                            ChangeState(ConnectionState.Error);
                        }
                    }

                    // 12. 区分取消和超时
                    if (token.IsCancellationRequested)
                    {
                        throw new OperationCanceledException(token);
                    }

                    if (deadline.IsCancellationRequested)
                    {
                        throw new TimeoutException("TCP连接超时", ex);
                    }

                    // 13. 保存连接失败异常
                    connectFailure = ex;
                    throw;
                }
                finally
                {
                    // 14. 释放生命周期信号量
                    _lifecycle.Release();

                    // 15. 错误订阅者可能同步断开或再次连接，不能在持有生命周期资格时调用外部代码
                    if (connectFailure != null)
                    {
                        Report(TransportErrorType.ConnectionFailed, connectFailure);
                    }
                }
            }
        }

        /// <summary>
        /// 异步断开连接
        /// </summary>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            // 1. 等待生命周期信号量
            await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                // 2. 关闭当前连接
                CloseCurrent();

                // 3. 设置连接状态为已断开
                ChangeState(ConnectionState.Disconnected);
            }
            finally
            {
                // 4. 释放生命周期信号量
                _lifecycle.Release();
            }
        }

        /// <summary>
        /// 同步断开连接
        /// </summary>
        public void Disconnect() => DisconnectAsync().GetAwaiter().GetResult();

        /// <summary>
        /// 关闭当前连接
        /// </summary>
        private void CloseCurrent()
        {
            lock (_gate)
            {
                // 1. 取消连接令牌
                _connection?.Cancel();

                // 2. 关闭 TCP 客户端
                _client?.Close();

                // 3. 释放流
                _stream?.Dispose();
                _stream = null;
                _connectionId = Guid.Empty;

                // 4. 完成队列添加
                _queue?.CompleteAdding();

                // 5. 清空客户端和连接引用
                _client = null;
                _connection = null;
            }
        }

        /// <summary>
        /// 异步发送数据（使用默认超时）
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task SendAsync(byte[] data, CancellationToken cancellationToken = default) =>
            SendCoreAsync(data, TimeSpan.FromSeconds(5), cancellationToken);

        /// <summary>
        /// 异步发送数据（带超时）
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">超时时间</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>异步任务</returns>
        public Task SendAsync(byte[] data, TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken)) =>
            SendCoreAsync(data, timeout, cancellationToken);

        /// <summary>
        /// 同步发送数据
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">超时时间</param>
        public void Send(byte[] data, TimeSpan timeout) =>
            SendCoreAsync(data, timeout, CancellationToken.None).GetAwaiter().GetResult();

        /// <summary>
        /// 发送数据核心逻辑
        /// </summary>
        private async Task SendCoreAsync(byte[] data, TimeSpan timeout, CancellationToken token)
        {
            // 1. 验证数据非空
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // 2. 验证超时参数
            ValidateTimeout(timeout);

            // 3. 检查对象是否已释放
            ThrowIfDisposed();

            // 4. 克隆数据（避免修改调用方数据）
            var snapshot = (byte[])data.Clone();

            // 5. 创建链接的取消令牌源（组合调用方令牌和超时）
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                // 5.1 设置超时时间
                deadline.CancelAfter(timeout);

                try
                {
                    // 5.2 等待写入信号量（序列化发送操作）
                    await _writer.WaitAsync(deadline.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    // 5.3 如果超时（非调用方取消），抛出超时异常
                    throw new TimeoutException("等待TCP发送资格超时");
                }

                TcpClient client = null;
                Guid sourceId = Guid.Empty;
                Exception failure = null;
                Stream stream = null;

                try
                {
                    lock (_gate)
                    {
                        // 6. 检查对象是否已释放
                        ThrowIfDisposed();

                        // 6.1 检查连接状态和客户端
                        if (_state != ConnectionState.Connected || _client == null)
                        {
                            // 会话检查之后也可能断线，必须使用具体状态异常，不能与重复事务号等逻辑错误混为一类。
                            throw new TransportUnavailableException(TransportId);
                        }

                        // 6.2 获取客户端和流引用
                        client = _client;
                        sourceId = _connectionId;
                        stream = _stream;
                    }

                    // 7. 使用 socket 关闭来中断阻塞的写入操作
                    using (deadline.Token.Register(client.Close))
                    {
                        // 7.1 异步写入数据到流
                        await stream.WriteAsync(snapshot, 0, snapshot.Length, deadline.Token).ConfigureAwait(false);
                    }

                    // 8. 检查取消令牌
                    deadline.Token.ThrowIfCancellationRequested();
                }
                catch (Exception ex)
                {
                    // 9. 如果发送失败，标记连接失败
                    if (client != null)
                    {
                        FailConnection(client);
                    }

                    // 10. 区分取消和超时
                    if (token.IsCancellationRequested)
                    {
                        throw new OperationCanceledException(token);
                    }

                    if (deadline.IsCancellationRequested)
                    {
                        throw new TimeoutException("TCP发送超时，连接已关闭；发送结果未知", ex);
                    }

                    // 11. 保存发送失败异常
                    failure = ex;
                    throw;
                }
                finally
                {
                    // 12. 释放写入信号量
                    _writer.Release();

                    // 13. 如果发送失败，报告错误
                    if (failure != null)
                    {
                        Report(TransportErrorType.SendFailed, failure, sourceId);
                    }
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
            ValidateTimeout(timeout);

            BlockingCollection<byte[]> queue;
            lock (_gate)
            {
                // 2. 检查对象是否已释放
                ThrowIfDisposed();

                // 3. 检查是否为事件模式
                if (DataReceived != null || ConnectionDataReceived != null)
                {
                    throw new InvalidOperationException("事件接收模式不能同时调用Receive");
                }

                // 4. 获取接收队列
                queue = _queue;
            }

            // 5. 检查队列是否存在
            if (queue == null)
            {
                throw new InvalidOperationException("TCP未连接");
            }

            // 6. 尝试从队列中获取数据
            byte[] data;
            if (queue.TryTake(out data, (int)timeout.TotalMilliseconds, token))
            {
                return data;
            }

            // 7. 检查队列是否已完成（连接已关闭）
            if (queue.IsCompleted)
            {
                throw new IOException("TCP连接已关闭");
            }

            // 8. 超时
            throw new TimeoutException("TCP接收超时");
        }

        /// <summary>
        /// 读取循环
        /// </summary>
        private async Task ReadLoopAsync(TcpClient client, Stream stream, CancellationTokenSource connection, BlockingCollection<byte[]> queue, Guid connectionId)
        {
            try
            {
                // 1. 创建读取缓冲区
                var buffer = new byte[4096];

                // 2. 循环读取数据，直到连接取消
                while (!connection.IsCancellationRequested)
                {
                    // 2.1 异步读取数据
                    var count = await stream.ReadAsync(buffer, 0, buffer.Length, connection.Token).ConfigureAwait(false);

                    // 2.2 如果读取字节数为 0，表示远端关闭连接
                    if (count == 0)
                    {
                        throw new IOException("远端关闭TCP连接");
                    }

                    lock (_gate)
                    {
                        // 2.3 检查是否为当前客户端或已取消
                        if (!ReferenceEquals(_client, client) || connection.IsCancellationRequested)
                        {
                            break;
                        }
                    }

                    // 2.4 复制读取的数据
                    var data = new byte[count];
                    Array.Copy(buffer, data, count);

                    // 2.5 获取数据接收事件处理器
                    var handlers = DataReceived;

                    // 2.6 如果有事件处理器，发布事件
                    if (handlers != null || ConnectionDataReceived != null)
                    {
                        Publish(handlers, data);
                        // 即使诊断观察者阻塞到重连之后，仍交付原始身份；会话必须拒绝旧来源。
                        var scoped = ConnectionDataReceived;
                        if (scoped != null)
                            foreach (EventHandler<ConnectionDataReceivedEventArgs> receiver in scoped.GetInvocationList())
                            {
                                try { receiver(this, new ConnectionDataReceivedEventArgs(connectionId, data)); }
                                catch (Exception observerError) { System.Diagnostics.Debug.WriteLine(observerError); }
                            }
                    }
                    // 2.7 否则添加到队列
                    else if (!queue.TryAdd(data))
                    {
                        throw new IOException("TCP接收队列已满");
                    }
                }
            }
            catch (Exception ex)
            {
                // 3. 如果连接未取消且标记连接失败，报告错误
                if (!connection.IsCancellationRequested && FailConnection(client))
                {
                    Report(TransportErrorType.Disconnected, ex, connectionId);
                }
            }
            finally
            {
                // 4. 完成队列添加
                queue.CompleteAdding();

                lock (_gate)
                {
                    // 4.1 清理连接令牌源
                    if (ReferenceEquals(_connection, connection))
                    {
                        _connection = null;
                    }

                    // 4.2 释放连接令牌源
                    connection.Dispose();
                }
            }
        }

        /// <summary>
        /// 标记连接失败
        /// </summary>
        private bool FailConnection(TcpClient client)
        {
            lock (_gate)
            {
                // 1. 检查是否为当前客户端
                if (!ReferenceEquals(_client, client))
                {
                    return false;
                }

                // 2. 关闭当前连接
                CloseCurrent();

                // 3. 设置连接状态为已断开
                ChangeState(ConnectionState.Disconnected);
            }

            // 4. 返回成功标记
            return true;
        }

        /// <summary>
        /// 发布事件
        /// </summary>
        private void Publish<T>(EventHandler<T> handlers, T args)
        {
            // 1. 如果没有事件处理器，直接返回
            if (handlers == null)
            {
                return;
            }

            // 2. 遍历所有事件处理器
            foreach (EventHandler<T> handler in handlers.GetInvocationList())
            {
                try
                {
                    // 2.1 克隆事件参数（防止处理器修改影响其他处理器）
                    var delivered = args;
                    if (args is TransportErrorEventArgs error)
                    {
                        delivered = (T)(object)error.Snapshot();
                    }
                    else if (args is byte[] bytes)
                    {
                        delivered = (T)(object)bytes.Clone();
                    }
                    else if (args is ConnectionStateChangedEventArgs state)
                    {
                        delivered = (T)(object)new ConnectionStateChangedEventArgs
                        {
                            OldState = state.OldState,
                            NewState = state.NewState,
                            ChangedAtUtc = state.ChangedAtUtc
                        };
                    }

                    // 2.2 调用事件处理器
                    handler(this, delivered);
                }
                catch (Exception ex)
                {
                    // 2.3 记录异常（不影响其他处理器）
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }
        }
        /// <summary>
        /// 报告错误
        /// </summary>
        private void Report(TransportErrorType type, Exception ex, Guid sourceId = default(Guid))
        {
            // 调用 Publish 方法发布错误事件
            Publish(ErrorOccurred,
                new TransportErrorEventArgs(sourceId)
                {
                    ErrorType = type,
                    Exception = ex,
                    ErrorMessage = ex.Message,
                    ErrorTimeUtc = DateTime.UtcNow
                });
        }

        /// <summary>
        /// 改变连接状态
        /// </summary>
        private void ChangeState(ConnectionState next)
        {
            lock (_gate)
            {
                // 1. 保存旧状态
                var previous = _state;

                // 2. 如果状态未改变，直接返回
                if (previous == next)
                {
                    return;
                }

                // 3. 更新当前状态
                _state = next;

                // 4. 检查事件队列容量（限制为 256）
                if (_stateEvents.Count >= 256)
                {
                    // 4.1 丢弃最旧的事件
                    ConnectionStateChangedEventArgs dropped;
                    if (_stateEvents.TryDequeue(out dropped))
                    {
                        Interlocked.Increment(ref _droppedStateNotifications);
                    }
                }

                // 5. 将状态变化事件加入队列
                _stateEvents.Enqueue(new ConnectionStateChangedEventArgs
                {
                    OldState = previous,
                    NewState = next,
                    ChangedAtUtc = DateTime.UtcNow
                });
            }

            // 6. 启动状态投递任务
            StartStateDelivery();
        }
        /// <summary>
        /// 启动状态投递
        /// </summary>
        private void StartStateDelivery()
        {
            // 1. 使用 CAS 操作确保只有一个投递任务在运行
            if (Interlocked.CompareExchange(ref _dispatchingStateEvents, 1, 0) != 0)
            {
                return;
            }

            // 2. 启动状态投递任务
            _ = Task.Run(() =>
            {
                try
                {
                    ConnectionStateChangedEventArgs changed;

                    // 2.1 循环处理队列中的所有状态事件
                    while (_stateEvents.TryDequeue(out changed))
                    {
                        // 2.2 发布状态变化事件
                        Publish(ConnectionStateChanged, changed);
                    }
                }
                finally
                {
                    // 3. 重置投递标志
                    Interlocked.Exchange(ref _dispatchingStateEvents, 0);

                    // 4. 如果队列中还有新事件，重新启动投递
                    if (!_stateEvents.IsEmpty)
                    {
                        StartStateDelivery();
                    }
                }
            });
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            lock (_gate)
            {
                // 1. 检查是否已释放
                if (_disposed)
                {
                    return;
                }

                // 2. 标记为已释放
                _disposed = true;

                // 3. 关闭当前连接
                CloseCurrent();
            }

            // 4. 设置连接状态为已断开
            ChangeState(ConnectionState.Disconnected);
        }
    }
}
