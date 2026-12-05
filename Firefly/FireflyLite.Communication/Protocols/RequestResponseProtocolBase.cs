using System;
using System.Collections.Generic;
using System.Threading;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Protocols
{
    // 用户钩子只处理数据，禁止同步回入客户端等待网络/生命周期，否则可能与接收锁互等。
    internal static class ProtocolCallbackScope
    {
        [ThreadStatic] private static bool _active;
        internal static void Check() { if (_active) throw new InvalidOperationException("协议回调不能重入协议或客户端；仅执行有界的组包、拆帧和解析逻辑"); }
        internal static void Enter() { Check(); _active = true; }
        internal static void Exit() { _active = false; }
    }

    /// <summary>
    /// 请求应答协议模板。只覆盖设备规则；连接、队列、期限、来源隔离和恢复由客户端管理。
    /// 每个实例只绑定一个客户端，钩子串行调用；不得保留输入数组、执行 I/O 或同步等待客户端。
    /// 旧 CustomProtocolBase/编解码器接口保持兼容，可在这些钩子内复用其纯数据处理函数。
    /// </summary>
    public abstract class RequestResponseProtocolBase<TRequest, TResponse>
    {
        private readonly object _callbacks = new object();
        private int _bound;
        public string Name { get; }
        public Version Version { get; }
        public int MaxFrameBytes { get; }
        protected RequestResponseProtocolBase(string name, Version version, int maxFrameBytes = 4096)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128) throw new ArgumentException("协议名称须为 1..128 个字符", nameof(name));
            if (maxFrameBytes < 1) throw new ArgumentOutOfRangeException(nameof(maxFrameBytes));
            Name = name; Version = version ?? throw new ArgumentNullException(nameof(version)); MaxFrameBytes = maxFrameBytes;
        }

        protected abstract byte[] EncodeCore(TRequest request);
        protected abstract DecodeResult<byte[]> ExtractFrameCore(byte[] buffer, int offset, int length, byte[] requestFrame);
        /// <summary>必须验证校验码、长度及请求关联，不能仅检查功能码。异常应答由独立钩子验证归属。</summary>
        protected abstract bool MatchesCore(byte[] requestFrame, byte[] responseFrame);
        protected abstract TResponse DecodeCore(byte[] responseFrame);
        /// <summary>只有确属本请求且已完整校验的设备异常应答才返回异常，否则返回 null。</summary>
        protected virtual Exception GetResponseErrorCore(byte[] requestFrame, byte[] responseFrame) => null;
        /// <summary>在无在途操作的新连接准备好后调用；默认无状态。不得重发设备命令。</summary>
        protected virtual void OnConnectionReset() { }

        private TResult Invoke<TResult>(Func<TResult> action)
        {
            ProtocolCallbackScope.Check();
            lock (_callbacks)
            {
                ProtocolCallbackScope.Enter();
                try { return action(); } finally { ProtocolCallbackScope.Exit(); }
            }
        }
        private void CheckFrame(byte[] frame, string parameter)
        {
            if (frame == null || frame.Length == 0) throw new ArgumentException("协议帧不能为空", parameter);
            if (frame.Length > MaxFrameBytes) throw new PayloadBudgetExceededException(frame.Length, MaxFrameBytes);
        }
        public byte[] Encode(TRequest request) => Invoke(() =>
        {
            if (ReferenceEquals(request, null)) throw new ArgumentNullException(nameof(request));
            var frame = EncodeCore(request); CheckFrame(frame, nameof(request));
            return (byte[])frame.Clone();
        });
        public DecodeResult<byte[]> ExtractFrame(byte[] buffer, int offset, int length, byte[] requestFrame) => Invoke(() =>
        {
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset)
                throw new ArgumentOutOfRangeException(nameof(length));
            CheckFrame(requestFrame, nameof(requestFrame));
            var window = new byte[length]; Array.Copy(buffer, offset, window, 0, length);
            var result = ExtractFrameCore(window, 0, length, (byte[])requestFrame.Clone());
            if (result == null) throw new CommunicationException("协议拆帧返回了 null");
            if (result.Status == DecodeStatus.Complete)
            {
                CheckFrame(result.Message, nameof(result));
                if (result.BytesConsumed > length || result.BytesConsumed > MaxFrameBytes)
                    throw new CommunicationException("协议拆帧消费字节数超出输入或单帧上限");
                return new DecodeResult<byte[]>(DecodeStatus.Complete, (byte[])result.Message.Clone(), result.BytesConsumed);
            }
            if (result.Status == DecodeStatus.NeedMoreData && length < MaxFrameBytes) return result;
            // 不自动跳过坏帧或扫描下一个帧头，避免把未知设备结果当作已经恢复。
            string detail = result.Error ?? result.Status.ToString();
            if (detail.Length > 256) detail = detail.Substring(0, 256);
            throw new CommunicationException("协议帧无效或达到上限仍未完整：" + detail);
        });
        public bool Matches(byte[] requestFrame, byte[] responseFrame) => Invoke(() =>
        {
            CheckFrame(requestFrame, nameof(requestFrame)); CheckFrame(responseFrame, nameof(responseFrame));
            return MatchesCore((byte[])requestFrame.Clone(), (byte[])responseFrame.Clone());
        });
        public Exception GetResponseError(byte[] requestFrame, byte[] responseFrame) => Invoke(() =>
        {
            CheckFrame(requestFrame, nameof(requestFrame)); CheckFrame(responseFrame, nameof(responseFrame));
            return GetResponseErrorCore((byte[])requestFrame.Clone(), (byte[])responseFrame.Clone());
        });
        public TResponse Decode(byte[] responseFrame) => Invoke(() =>
        { CheckFrame(responseFrame, nameof(responseFrame)); return DecodeCore((byte[])responseFrame.Clone()); });

        internal bool TryExtract(List<byte> buffer, byte[] requestFrame, out byte[] frame)
        {
            var snapshot = buffer.ToArray();
            var result = ExtractFrame(snapshot, 0, snapshot.Length, requestFrame);
            frame = null;
            if (result.Status != DecodeStatus.Complete) return false;
            buffer.RemoveRange(0, result.BytesConsumed); frame = result.Message; return true;
        }
        internal void Reset() => Invoke(() => { OnConnectionReset(); return true; });
        internal void Bind()
        {
            if (Interlocked.CompareExchange(ref _bound, 1, 0) != 0)
                throw new InvalidOperationException("协议实例已绑定客户端；请为新客户端创建新协议实例");
        }
        internal void UndoFailedBinding() { Volatile.Write(ref _bound, 0); }
    }

    /// <summary>标准适配器封闭，客户端据真实类型选择内置拆帧器；协议名称不能伪装成 Modbus 能力。</summary>
    public sealed class ModbusRtuRequestResponseProtocol : RequestResponseProtocolBase<byte[], byte[]>
    {
        public ModbusRtuRequestResponseProtocol() : base("Modbus-RTU", new Version(1, 0), 256) { }
        protected override byte[] EncodeCore(byte[] request)
        {
            if (ModbusRtuProtocol.DecodeResponseFrame(new byte[0], 0, 0, request).Status != DecodeStatus.NeedMoreData)
                throw new ArgumentException("无效或不支持的 RTU 请求", nameof(request));
            return request;
        }
        protected override DecodeResult<byte[]> ExtractFrameCore(byte[] buffer, int offset, int length, byte[] request) =>
            ModbusRtuProtocol.DecodeResponseFrame(buffer, offset, length, request);
        protected override bool MatchesCore(byte[] request, byte[] response) => ModbusRtuProtocol.ValidateResponse(request, response);
        protected override Exception GetResponseErrorCore(byte[] request, byte[] response) => ModbusRtuProtocol.GetExceptionResponse(request, response);
        protected override byte[] DecodeCore(byte[] response) => response;
    }

    public sealed class ModbusTcpRequestResponseProtocol : RequestResponseProtocolBase<ModbusTcpRequest, ModbusTcpResponse>
    {
        private readonly ModbusTcpEncoder _encoder = new ModbusTcpEncoder();
        public ModbusTcpRequestResponseProtocol() : base("Modbus-TCP", new Version(1, 0), 260) { }
        protected override byte[] EncodeCore(ModbusTcpRequest request)
        {
            var frame = ModbusTcpRequests.Create(_encoder.Encode(request), "validate", TimeSpan.FromSeconds(1)).Payload;
            // 复用现有请求形状校验；仅在校验副本中采用合法 RTU 地址，不改变 TCP 线上 UnitId 的范围或取值。
            var shape = new byte[frame.Length - 4]; Array.Copy(frame, 6, shape, 0, frame.Length - 6);
            shape[0] = 1; ModbusRtuProtocol.AppendCrc(shape);
            if (ModbusRtuProtocol.DecodeResponseFrame(new byte[0], 0, 0, shape).Status != DecodeStatus.NeedMoreData)
                throw new ArgumentException("无效或不支持的 Modbus TCP 请求 PDU", nameof(request));
            return frame;
        }
        protected override DecodeResult<byte[]> ExtractFrameCore(byte[] buffer, int offset, int length, byte[] request)
        {
            var pending = new List<byte>(); for (int i = 0; i < length; i++) pending.Add(buffer[offset + i]);
            byte[] frame;
            return ModbusTcpRequests.TryExtractResponseFrame(pending, request, out frame)
                ? new DecodeResult<byte[]>(DecodeStatus.Complete, frame, length - pending.Count)
                : new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
        }
        protected override bool MatchesCore(byte[] request, byte[] response) =>
            ModbusTcpRequests.Create(request, "match", TimeSpan.FromSeconds(1)).ResponseMatcher(response);
        protected override Exception GetResponseErrorCore(byte[] request, byte[] response) =>
            ModbusTcpRequests.Create(request, "match", TimeSpan.FromSeconds(1)).ResponseErrorMatcher(response);
        protected override ModbusTcpResponse DecodeCore(byte[] response) => new ModbusTcpDecoder().Decode<ModbusTcpResponse>(response);
    }
}
