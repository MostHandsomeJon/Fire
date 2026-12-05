using System;

namespace FireflyLite.Communication.Core
{
    /// <summary>Complete 以外不消费字节；InvalidFrame 不提供自动跳帧或重发策略。</summary>
    public enum DecodeStatus { Complete, NeedMoreData, InvalidFrame, UnsupportedType, InvalidArguments,
        Indeterminate, UnsupportedFrame }

    public sealed class DecodeResult<T>
    {
        public DecodeStatus Status { get; }
        public T Message { get; }
        public int BytesConsumed { get; }
        public string Error { get; }
        public DecodeResult(DecodeStatus status, T message = default(T), int consumed = 0, string error = null)
        {
            if (!Enum.IsDefined(typeof(DecodeStatus), status)) throw new ArgumentOutOfRangeException(nameof(status));
            if (status == DecodeStatus.Complete ? consumed <= 0 : consumed != 0)
                throw new ArgumentOutOfRangeException(nameof(consumed), "仅完整帧可以消费正数字节");
            Status = status; Message = status == DecodeStatus.Complete ? message : default(T); BytesConsumed = consumed; Error = error;
        }
    }

    /// <summary>可选的详细解码契约；不改变原 IMessageDecoder 实现者的兼容性。</summary>
    public interface IDetailedMessageDecoder : IMessageDecoder
    {
        DecodeResult<T> DecodeFrame<T>(byte[] buffer, int offset, int length);
    }

    internal sealed class IncompleteFrameException : ArgumentException
    {
        internal IncompleteFrameException() : base("数据帧尚未完整") { }
    }

    /// <summary>
    /// 消息解码器接口
    /// 负责从字节数组解码消息对象
    /// </summary>
    public interface IMessageDecoder
    {
        /// <summary>
        /// 解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>消息对象</returns>
        T Decode<T>(byte[] data);

        /// <summary>
        /// 解码消息（异步）
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>消息对象</returns>
        System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data);

        /// <summary>
        /// 尝试从字节流中解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="buffer">字节缓冲区</param>
        /// <param name="offset">偏移量</param>
        /// <param name="length">长度</param>
        /// <param name="message">解码出的消息</param>
        /// <param name="bytesConsumed">消耗的字节数</param>
        /// <returns>是否成功解码</returns>
        bool TryDecode<T>(byte[] buffer, int offset, int length, out T message, out int bytesConsumed);
    }
}
