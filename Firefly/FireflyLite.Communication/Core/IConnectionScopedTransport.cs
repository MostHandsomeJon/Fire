using System;

namespace FireflyLite.Communication.Core
{
    /// <summary>可追溯来源的接收契约。连接身份在成功连接时生成，断开后失效，不能从交付时的当前连接反推。</summary>
    public interface IConnectionScopedTransport
    {
        Guid ConnectionId { get; }
        event EventHandler<ConnectionDataReceivedEventArgs> ConnectionDataReceived;
    }

    /// <summary>来源身份不可改写；每位订阅者拥有独立数据副本，避免观察者影响协议解析。</summary>
    public sealed class ConnectionDataReceivedEventArgs : EventArgs
    {
        public Guid ConnectionId { get; }
        public byte[] Data { get; }
        public ConnectionDataReceivedEventArgs(Guid connectionId, byte[] data)
        {
            if (connectionId == Guid.Empty) throw new ArgumentException("连接身份不能为空", nameof(connectionId));
            ConnectionId = connectionId;
            Data = (byte[])(data ?? throw new ArgumentNullException(nameof(data))).Clone();
        }
    }
}
