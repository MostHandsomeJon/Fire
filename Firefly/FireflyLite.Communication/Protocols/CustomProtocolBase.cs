using System;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Protocols
{
    /// <summary>
    /// 自定义协议基类
    /// <para>
    /// 提供一个基类，便于用户快速实现自定义协议。
    /// </para>
    /// <para>
    /// 使用方法：
    /// 1. 继承此类
    /// 2. 实现编码器和解码器
    /// 3. 指定协议名称和版本
    /// </para>
    /// <para>
    /// 示例：
    /// <code>
    /// public class MyCustomProtocol : CustomProtocolBase
    /// {
    ///     public MyCustomProtocol() : base("MyProtocol", new Version(1, 0, 0))
    ///     {
    ///         Codec = new MyCustomCodec();
    ///         Encoder = new MyCustomEncoder();
    ///         Decoder = new MyCustomDecoder();
    ///     }
    /// }
    /// </code>
    /// </para>
    /// </summary>
    public abstract class CustomProtocolBase : IProtocol
    {
        /// <summary>
        /// 协议名称
        /// </summary>
        public string Name { get; protected set; }

        /// <summary>
        /// 协议版本
        /// </summary>
        public Version Version { get; protected set; }

        /// <summary>
        /// 编解码器
        /// <para>
        /// 子类需要在构造函数中设置此属性。
        /// </para>
        /// </summary>
        public IMessageCodec Codec { get; protected set; }

        /// <summary>
        /// 编码器
        /// <para>
        /// 子类需要在构造函数中设置此属性。
        /// </para>
        /// </summary>
        public IMessageEncoder Encoder { get; protected set; }

        /// <summary>
        /// 解码器
        /// <para>
        /// 子类需要在构造函数中设置此属性。
        /// </para>
        /// </summary>
        public IMessageDecoder Decoder { get; protected set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="name">协议名称</param>
        /// <param name="version">协议版本</param>
        protected CustomProtocolBase(string name, Version version)
        {
            // 1. 验证协议名称非空
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            // 2. 验证版本非空
            if (version == null)
            {
                throw new ArgumentNullException(nameof(version));
            }

            // 3. 保存协议名称和版本
            Name = name;
            Version = version;
        }
    }

    /// <summary>
    /// 自定义编解码器基类
    /// <para>
    /// 提供一个基类，便于用户快速实现自定义编解码器。
    /// </para>
    /// </summary>
    public abstract class CustomCodecBase : IMessageCodec
    {
        /// <summary>
        /// 编码器
        /// <para>
        /// 子类需要在构造函数中设置此属性。
        /// </para>
        /// </summary>
        protected IMessageEncoder Encoder { get; set; }

        /// <summary>
        /// 解码器
        /// <para>
        /// 子类需要在构造函数中设置此属性。
        /// </para>
        /// </summary>
        protected IMessageDecoder Decoder { get; set; }

        /// <summary>
        /// 编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public byte[] Encode<T>(T message)
        {
            // 委托给编码器进行编码
            return Encoder.Encode(message);
        }

        /// <summary>
        /// 解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public T Decode<T>(byte[] data)
        {
            // 委托给解码器进行解码
            return Decoder.Decode<T>(data);
        }

        /// <summary>
        /// 异步解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data)
        {
            // 异步版本，在线程池中执行解码
            return System.Threading.Tasks.Task.Run(() => Decode<T>(data));
        }
    }

    /// <summary>
    /// 自定义编码器基类
    /// <para>
    /// 提供一个基类，简化编码器的实现。
    /// </para>
    /// </summary>
    public abstract class CustomEncoderBase : IMessageEncoder
    {
        /// <summary>
        /// 编码消息（抽象方法，子类必须实现）
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">消息对象</param>
        /// <returns>字节数组</returns>
        protected abstract byte[] DoEncode<T>(T message);

        /// <summary>
        /// 编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public byte[] Encode<T>(T message)
        {
            // 委托给抽象方法 DoEncode，由子类实现具体编码逻辑
            return DoEncode(message);
        }

        /// <summary>
        /// 异步编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public System.Threading.Tasks.Task<byte[]> EncodeAsync<T>(T message)
        {
            // 异步版本，在线程池中执行编码
            return System.Threading.Tasks.Task.Run(() => Encode(message));
        }
    }

    /// <summary>
    /// 自定义解码器基类
    /// <para>
    /// 提供一个基类，简化解码器的实现。
    /// </para>
    /// </summary>
    public abstract class CustomDecoderBase : IDetailedMessageDecoder
    {
        /// <summary>新实现覆盖此方法明确分类；旧 false 不足以证明半包或坏帧。</summary>
        protected virtual DecodeResult<T> DoDecodeFrame<T>(byte[] buffer, int offset, int length)
        {
            T message; int consumed;
            if (!DoTryDecode(buffer, offset, length, out message, out consumed))
                return new DecodeResult<T>(DecodeStatus.Indeterminate, error: "旧解码器未提供失败分类");
            if (consumed <= 0 || consumed > length)
                throw new InvalidOperationException("自定义解码器消费字节数超出输入窗口");
            return new DecodeResult<T>(DecodeStatus.Complete, message, consumed);
        }

        public DecodeResult<T> DecodeFrame<T>(byte[] buffer, int offset, int length)
        {
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset)
                return new DecodeResult<T>(DecodeStatus.InvalidArguments, error: "无效的缓冲区窗口");
            var result = DoDecodeFrame<T>(buffer, offset, length);
            if (result == null || result.BytesConsumed > length)
                throw new InvalidOperationException("自定义解码器违反结果契约");
            return result;
        }

        /// <summary>
        /// 解码消息（抽象方法，子类必须实现）
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>消息对象</returns>
        protected abstract T DoDecode<T>(byte[] data);

        /// <summary>
        /// 尝试从流中解码消息（可选实现）
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="buffer">字节缓冲区</param>
        /// <param name="offset">偏移量</param>
        /// <param name="length">长度</param>
        /// <param name="message">解码出的消息</param>
        /// <param name="bytesConsumed">消耗的字节数</param>
        /// <returns>是否成功解码</returns>
        protected virtual bool DoTryDecode<T>(byte[] buffer, int offset, int length, out T message, out int bytesConsumed)
        {
            try
            {
                // 1. 复制数据到新数组
                var data = new byte[length];
                Array.Copy(buffer, offset, data, 0, length);

                // 2. 调用抽象方法解码
                message = DoDecode<T>(data);
                bytesConsumed = length;
                return true;
            }
            catch
            {
                // 3. 解码失败，返回默认值
                message = default(T);
                bytesConsumed = 0;
                return false;
            }
        }

        /// <summary>
        /// 解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public T Decode<T>(byte[] data)
        {
            // 委托给抽象方法 DoDecode，由子类实现具体解码逻辑
            return DoDecode<T>(data);
        }

        /// <summary>
        /// 异步解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data)
        {
            // 异步版本，在线程池中执行解码
            return System.Threading.Tasks.Task.Run(() => Decode<T>(data));
        }

        /// <summary>
        /// 尝试解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="offset">偏移量</param>
        /// <param name="length">数据长度</param>
        /// <param name="message">解码后的消息</param>
        /// <param name="bytesConsumed">消耗的字节数</param>
        /// <returns>是否解码成功</returns>
        public bool TryDecode<T>(byte[] buffer, int offset, int length, out T message, out int bytesConsumed)
        {
            var result = DecodeFrame<T>(buffer, offset, length);
            message = result.Message; bytesConsumed = result.BytesConsumed;
            return result.Status == DecodeStatus.Complete;
        }
    }

    /// <summary>
    /// 自定义传输层基类
    /// <para>
    /// 提供一个基类，便于用户快速实现自定义传输层。
    /// 操作失败通过异常或失败的 Task 返回，事件仅用于通知且隔离订阅者异常。
    /// 连接、发送、接收均支持带期限与令牌的受保护重载；旧实现只能在返回后检查超期，
    /// 新实现应在底层 I/O 中协作处理期限与取消。本基类不保证强制中断驱动。
    /// 断开支持协作取消重载，旧驱动只能在返回后检测取消。
    /// 同一实例只允许一个驱动操作；并发或回调重入立即拒绝，避免阻塞读与生命周期互锁。
    /// </para>
    /// </summary>
    public abstract class CustomTransportBase : ITransport, ITimedTransport
    {
        /// <summary>
        /// 传输层唯一标识
        /// <para>用于标识不同的传输层实例</para>
        /// </summary>
        private string _transportId;

        /// <summary>
        /// 连接状态
        /// <para>当前传输层的连接状态</para>
        /// </summary>
        private volatile ConnectionState _connectionState = ConnectionState.Disconnected;
        private int _operationActive;

        private void EnterOperation()
        {
            if (System.Threading.Interlocked.CompareExchange(ref _operationActive, 1, 0) != 0)
                throw new InvalidOperationException("自定义传输已有驱动操作进行中；不允许并发或回调重入");
        }

        private void ExitOperation() => System.Threading.Volatile.Write(ref _operationActive, 0);

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="transportId">传输层唯一标识</param>
        protected CustomTransportBase(string transportId)
        {
            // 1. 验证传输层 ID 非空
            if (string.IsNullOrEmpty(transportId))
            {
                throw new ArgumentNullException(nameof(transportId));
            }

            // 2. 保存传输层 ID
            _transportId = transportId;
        }

        /// <summary>
        /// 传输层唯一标识
        /// </summary>
        public string TransportId => _transportId;

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected => _connectionState == ConnectionState.Connected;

        /// <summary>
        /// 本地地址
        /// <para>本地端点的地址信息</para>
        /// </summary>
        public abstract string LocalAddress { get; }

        /// <summary>
        /// 远程地址
        /// <para>远程端点的地址信息</para>
        /// </summary>
        public abstract string RemoteAddress { get; }

        /// <summary>
        /// 数据接收事件
        /// </summary>
        public event EventHandler<byte[]> DataReceived;

        /// <summary>
        /// 错误发生事件
        /// </summary>
        public event EventHandler<TransportErrorEventArgs> ErrorOccurred;

        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        public event EventHandler<ConnectionStateChangedEventArgs> ConnectionStateChanged;

        /// <summary>
        /// 连接实现（抽象方法，子类必须实现）
        /// </summary>
        protected abstract void DoConnect();

        /// <summary>新驱动可覆盖以协作执行连接期限与取消；默认适配旧驱动。</summary>
        protected virtual void DoConnect(TimeSpan timeout, System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            DoConnect();
        }

        /// <summary>
        /// 断开连接实现（抽象方法，子类必须实现）
        /// </summary>
        protected abstract void DoDisconnect();

        /// <summary>协作取消断开；默认适配旧驱动，不能强行中断。</summary>
        protected virtual void DoDisconnect(System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            DoDisconnect();
        }

        /// <summary>
        /// 发送数据实现（抽象方法，子类必须实现）
        /// </summary>
        /// <param name="data">要发送的数据</param>
        protected abstract void DoSend(byte[] data);

        /// <summary>
        /// 可协作的发送扩展点。新驱动应覆盖此重载，并在底层 I/O 中使用剩余期限与取消令牌。
        /// 默认实现兼容旧驱动，不能强制中断旧 DoSend。
        /// </summary>
        protected virtual void DoSend(byte[] data, TimeSpan timeout, System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            DoSend(data);
        }

        /// <summary>
        /// 接收数据实现（抽象方法，子类必须实现）
        /// </summary>
        /// <returns>接收到的数据</returns>
        protected abstract byte[] DoReceive();

        /// <summary>新驱动可覆盖以协作执行接收期限与取消；默认适配旧驱动。</summary>
        protected virtual byte[] DoReceive(TimeSpan timeout, System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return DoReceive();
        }

        /// <summary>
        /// 异步连接
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>连接任务</returns>
        public System.Threading.Tasks.Task ConnectAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            return ConnectAsync(TimeSpan.FromSeconds(10), cancellationToken);
        }

        /// <summary>连接预算包括排队。旧驱动超期或取消只能在返回后检测，不能强制中断。</summary>
        public System.Threading.Tasks.Task ConnectAsync(TimeSpan timeout,
            System.Threading.CancellationToken cancellationToken = default)
        {
            ValidateTimeout(timeout);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            return System.Threading.Tasks.Task.Run(() => ConnectCore(timeout, watch, cancellationToken), cancellationToken);
        }

        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="timeout">超时时间</param>
        public void Connect(System.TimeSpan timeout)
        {
            ValidateTimeout(timeout);
            ConnectCore(timeout, System.Diagnostics.Stopwatch.StartNew(), System.Threading.CancellationToken.None);
        }

        private void ConnectCore(TimeSpan timeout, System.Diagnostics.Stopwatch watch,
            System.Threading.CancellationToken token)
        {
            EnterOperation();
            try
            {
                // 1. 改变状态为连接中
                ChangeState(ConnectionState.Connecting);

                // 2. 调用抽象方法执行连接
                DoConnect(Remaining(timeout, watch, token), token);
                CheckCompleted(timeout, watch, token);

                // 3. 连接成功，改变状态为已连接
                ChangeState(ConnectionState.Connected);
            }
            catch (Exception ex)
            {
                // 4. 连接失败，改变状态为错误
                ChangeState(ConnectionState.Error);

                // 5. 触发错误事件
                OnError(TransportErrorType.ConnectionFailed, ex, "连接失败");
                throw;
            }
            finally { ExitOperation(); }
        }

        /// <summary>
        /// 异步断开连接
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>断开连接任务</returns>
        public System.Threading.Tasks.Task DisconnectAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            // 在线程池中执行同步断开连接方法
            return System.Threading.Tasks.Task.Run(() => DisconnectCore(cancellationToken), cancellationToken);
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            DisconnectCore(System.Threading.CancellationToken.None);
        }

        private void DisconnectCore(System.Threading.CancellationToken token)
        {
            EnterOperation();
            try
            {
                token.ThrowIfCancellationRequested();
                // 1. 改变状态为断开中
                ChangeState(ConnectionState.Disconnecting);

                // 2. 调用抽象方法执行断开连接
                DoDisconnect(token);
                token.ThrowIfCancellationRequested();

                // 3. 断开成功，改变状态为已断开
                ChangeState(ConnectionState.Disconnected);
            }
            catch (Exception ex)
            {
                // 4. 断开失败，改变状态为错误
                ChangeState(ConnectionState.Error);

                // 5. 触发错误事件
                OnError(TransportErrorType.Disconnected, ex, "断开失败");
                throw;
            }
            finally { ExitOperation(); }
        }

        /// <summary>
        /// 异步发送数据
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>发送任务</returns>
        public System.Threading.Tasks.Task SendAsync(byte[] data, System.Threading.CancellationToken cancellationToken = default)
        {
            return SendAsync(data, TimeSpan.FromSeconds(5), cancellationToken);
        }

        /// <summary>
        /// 发送期限包括线程池排队。旧驱动若忽略期限，只能在返回后检测超期；
        /// 超时或取消不表示数据未发送，不可据此自动重发。
        /// </summary>
        public System.Threading.Tasks.Task SendAsync(byte[] data, TimeSpan timeout,
            System.Threading.CancellationToken cancellationToken = default)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            ValidateTimeout(timeout);
            var snapshot = (byte[])data.Clone();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            return System.Threading.Tasks.Task.Run(() => SendCore(snapshot, timeout, watch, cancellationToken), cancellationToken);
        }

        private static void ValidateTimeout(TimeSpan timeout)
        {
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        private static TimeSpan Remaining(TimeSpan timeout, System.Diagnostics.Stopwatch watch,
            System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var remaining = timeout - watch.Elapsed;
            if (remaining.TotalMilliseconds < 1)
                throw new TimeoutException("自定义传输预算已耗尽，未开始驱动操作");
            return remaining;
        }

        private static void CheckCompleted(TimeSpan timeout, System.Diagnostics.Stopwatch watch,
            System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (watch.Elapsed >= timeout)
                throw new TimeoutException("自定义传输操作超期，底层操作结果未知");
        }

        /// <summary>
        /// 发送数据
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">超时时间</param>
        public void Send(byte[] data, System.TimeSpan timeout)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            ValidateTimeout(timeout);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            SendCore((byte[])data.Clone(), timeout, watch, System.Threading.CancellationToken.None);
        }

        private void SendCore(byte[] data, TimeSpan timeout, System.Diagnostics.Stopwatch watch,
            System.Threading.CancellationToken token)
        {
            EnterOperation();
            try
            {
                // 1. 检查连接状态
                if (!IsConnected)
                {
                    throw new InvalidOperationException("发送失败：未连接");
                }

                // 2. 调用抽象方法执行发送
                token.ThrowIfCancellationRequested();
                var remaining = timeout - watch.Elapsed;
                if (remaining.TotalMilliseconds < 1)
                    throw new TimeoutException("自定义传输发送预算在排队期间耗尽，未开始发送");
                DoSend(data, remaining, token);
                token.ThrowIfCancellationRequested();
                if (watch.Elapsed >= timeout)
                    throw new TimeoutException("自定义传输发送超期，数据是否已发送未知");
            }
            catch (Exception ex)
            {
                // 3. 发送失败，触发错误事件
                OnError(TransportErrorType.SendFailed, ex, "发送失败");
                throw;
            }
            finally { ExitOperation(); }
        }

        /// <summary>
        /// 异步接收数据
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>接收到的数据</returns>
        public System.Threading.Tasks.Task<byte[]> ReceiveAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            return ReceiveAsync(TimeSpan.FromSeconds(5), cancellationToken);
        }

        /// <summary>接收预算包括排队；超期返回的数据不会作为成功结果交付。</summary>
        public System.Threading.Tasks.Task<byte[]> ReceiveAsync(TimeSpan timeout,
            System.Threading.CancellationToken cancellationToken = default)
        {
            ValidateTimeout(timeout);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            return System.Threading.Tasks.Task.Run(() => ReceiveCore(timeout, watch, cancellationToken), cancellationToken);
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        /// <param name="timeout">超时时间</param>
        /// <returns>接收到的数据</returns>
        public byte[] Receive(System.TimeSpan timeout)
        {
            ValidateTimeout(timeout);
            return ReceiveCore(timeout, System.Diagnostics.Stopwatch.StartNew(), System.Threading.CancellationToken.None);
        }

        private byte[] ReceiveCore(TimeSpan timeout, System.Diagnostics.Stopwatch watch,
            System.Threading.CancellationToken token)
        {
            EnterOperation();
            try
            {
                // 1. 检查连接状态
                if (!IsConnected)
                {
                    throw new InvalidOperationException("接收失败：未连接");
                }

                // 2. 调用抽象方法执行接收
                var data = DoReceive(Remaining(timeout, watch, token), token);
                CheckCompleted(timeout, watch, token);
                return data == null ? null : (byte[])data.Clone();
            }
            catch (Exception ex)
            {
                // 3. 接收失败，触发错误事件
                OnError(TransportErrorType.ReceiveFailed, ex, "接收失败");
                throw;
            }
            finally { ExitOperation(); }
        }

        /// <summary>
        /// 触发数据接收事件
        /// </summary>
        /// <param name="data">接收到的数据</param>
        protected void OnDataReceived(byte[] data)
        {
            // 触发数据接收事件，通知订阅者
            if (data == null) throw new ArgumentNullException(nameof(data));
            var handlers = DataReceived;
            if (handlers == null) return;
            foreach (EventHandler<byte[]> handler in handlers.GetInvocationList())
            {
                try { handler(this, (byte[])data.Clone()); }
                catch (Exception) { /* 观察者不能阻止其他接收者或破坏传输操作。 */ }
            }
        }

        /// <summary>
        /// 触发错误事件
        /// </summary>
        /// <param name="errorType">错误类型</param>
        /// <param name="exception">异常对象</param>
        /// <param name="message">错误消息</param>
        protected void OnError(TransportErrorType errorType, Exception exception, string message)
        {
            // 触发错误事件，通知订阅者
            Notify(ErrorOccurred, new TransportErrorEventArgs
            {
                ErrorType = errorType,
                Exception = exception,
                ErrorMessage = message,
                ErrorTimeUtc = System.DateTime.UtcNow
            });
        }

        /// <summary>
        /// 改变连接状态
        /// </summary>
        /// <param name="newState">新的连接状态</param>
        protected void ChangeState(ConnectionState newState)
        {
            // 1. 保存旧状态
            var oldState = _connectionState;

            // 2. 更新当前状态
            _connectionState = newState;

            // 3. 触发连接状态变化事件，通知订阅者
            Notify(ConnectionStateChanged, new ConnectionStateChangedEventArgs
            {
                OldState = oldState,
                NewState = newState,
                ChangedAtUtc = System.DateTime.UtcNow
            });
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public abstract void Dispose();

        private void Notify<T>(EventHandler<T> handlers, T args) where T : EventArgs
        {
            if (handlers == null) return;
            foreach (EventHandler<T> handler in handlers.GetInvocationList())
            {
                try { handler(this, args); }
                catch (Exception) { /* 事件仅用于通知，操作异常通过调用栈或 Task 返回。 */ }
            }
        }
    }
}
