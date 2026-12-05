using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;
using FireflyLite.Communication.Sessions;

namespace FireflyLite.Communication.Examples
{
    public sealed class ExampleCommand
    {
        private readonly byte[] _data;
        public byte Command { get; }
        public byte[] Data => (byte[])_data.Clone();
        public ExampleCommand(byte command, byte[] data)
        {
            if (command > 127) throw new ArgumentOutOfRangeException(nameof(command));
            Command = command; _data = (byte[])(data ?? throw new ArgumentNullException(nameof(data))).Clone();
        }
    }
    public sealed class ExampleReply
    {
        private readonly byte[] _data;
        public byte Command { get; }
        public byte[] Data => (byte[])_data.Clone();
        internal ExampleReply(byte command, byte[] data) { Command = command; _data = (byte[])data.Clone(); }
    }
    public sealed class ExampleDeviceException : CommunicationException
    {
        public byte DeviceErrorCode { get; }
        internal ExampleDeviceException(byte code) : base("示例设备异常应答，代码=" + code) { DeviceErrorCode = code; }
    }

    /// <summary>
    /// 教学协议：A5 | 命令(1) | 数据长度(2,大端) | 数据 | 异或校验(1)。无事务号，只允许单在途。
    /// 真实设备应按厂商文档替换帧格式/校验/关联逻辑，本示例不是任何设备的动作协议。
    /// </summary>
    public sealed class ExampleRequestResponseProtocol : RequestResponseProtocolBase<ExampleCommand, ExampleReply>
    {
        public ExampleRequestResponseProtocol() : base("Example-Length-Xor", new Version(1, 0), 1029) { }
        protected override byte[] EncodeCore(ExampleCommand request) => MakeFrame(request.Command, request.Data);
        protected override DecodeResult<byte[]> ExtractFrameCore(byte[] buffer, int offset, int length, byte[] request)
        {
            if (length == 0) return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
            if (buffer[offset] != 0xA5) return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "帧头错误");
            if (length < 4) return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
            int count = (buffer[offset + 2] << 8) | buffer[offset + 3];
            if (count > 1024) return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "示例数据长度超限");
            int total = count + 5;
            if (length < total) return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
            byte checksum = 0; for (int i = 0; i < total; i++) checksum ^= buffer[offset + i];
            if (checksum != 0) return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "校验错误");
            var frame = new byte[total]; Array.Copy(buffer, offset, frame, 0, total);
            return new DecodeResult<byte[]>(DecodeStatus.Complete, frame, total);
        }
        protected override bool MatchesCore(byte[] request, byte[] response) => Valid(response) && response[1] == request[1];
        protected override Exception GetResponseErrorCore(byte[] request, byte[] response) =>
            Valid(response) && response[1] == (byte)(request[1] | 0x80) && response.Length == 6
                ? new ExampleDeviceException(response[4]) : null;
        protected override ExampleReply DecodeCore(byte[] response)
        {
            if (!Valid(response)) throw new CommunicationException("示例响应结构无效");
            var data = new byte[response.Length - 5]; Array.Copy(response, 4, data, 0, data.Length);
            return new ExampleReply(response[1], data);
        }
        private static bool Valid(byte[] frame)
        {
            if (frame.Length < 5 || frame[0] != 0xA5 || ((frame[2] << 8) | frame[3]) != frame.Length - 5) return false;
            byte xor = 0; foreach (byte b in frame) xor ^= b; return xor == 0;
        }
        /// <summary>仅供本机模拟对端/测试生成报文；真实设备逻辑不应调用此方法假装已经应答。</summary>
        public static byte[] MakeFrame(byte command, byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (data.Length > 1024) throw new ArgumentOutOfRangeException(nameof(data));
            var frame = new byte[data.Length + 5]; frame[0] = 0xA5; frame[1] = command;
            frame[2] = (byte)(data.Length >> 8); frame[3] = (byte)data.Length;
            Array.Copy(data, 0, frame, 4, data.Length);
            for (int i = 0; i < frame.Length - 1; i++) frame[frame.Length - 1] ^= frame[i];
            return frame;
        }
    }

    public static class CustomProtocolExample
    {
        /// <summary>可直接运行的纯内存示例。演示继承协议、建立客户端、分片响应及有序关闭，不打开任何设备端口。</summary>
        public static async Task<ProtocolReply<ExampleReply>> RunSimulatedAsync()
        {
            var client = new RequestResponseClient<ExampleCommand, ExampleReply>(new EchoTransport(), new ExampleRequestResponseProtocol());
            try
            {
                await client.ConnectAsync().ConfigureAwait(false);
                return await client.SendAsync(new ExampleCommand(1, new byte[] { 10, 20 }), TimeSpan.FromSeconds(1)).ConfigureAwait(false);
            }
            finally { await client.DisposeAsync().ConfigureAwait(false); }
        }
        private sealed class EchoTransport : ITransport
        {
            public string TransportId => "example-memory-only";
            public bool IsConnected { get; private set; }
            public string LocalAddress => "memory";
            public string RemoteAddress => "memory";
            public event EventHandler<byte[]> DataReceived;
            public event EventHandler<TransportErrorEventArgs> ErrorOccurred { add { } remove { } }
            public event EventHandler<ConnectionStateChangedEventArgs> ConnectionStateChanged { add { } remove { } }
            public Task ConnectAsync(CancellationToken token = default(CancellationToken)) { token.ThrowIfCancellationRequested(); IsConnected = true; return Task.CompletedTask; }
            public void Connect(TimeSpan timeout) { IsConnected = true; }
            public Task DisconnectAsync(CancellationToken token = default(CancellationToken)) { token.ThrowIfCancellationRequested(); IsConnected = false; return Task.CompletedTask; }
            public void Disconnect() { IsConnected = false; }
            public Task SendAsync(byte[] data, CancellationToken token = default(CancellationToken))
            { token.ThrowIfCancellationRequested(); Send(data, TimeSpan.FromSeconds(1)); return Task.CompletedTask; }
            public void Send(byte[] data, TimeSpan timeout)
            {
                if (!IsConnected) throw new TransportUnavailableException(TransportId);
                var first = new byte[2]; var rest = new byte[data.Length - 2];
                Array.Copy(data, first, 2); Array.Copy(data, 2, rest, 0, rest.Length);
                DataReceived?.Invoke(this, first); DataReceived?.Invoke(this, rest);
            }
            public Task<byte[]> ReceiveAsync(CancellationToken token = default(CancellationToken)) => throw new NotSupportedException();
            public byte[] Receive(TimeSpan timeout) => throw new NotSupportedException();
            public void Dispose() { IsConnected = false; }
        }
    }
}
