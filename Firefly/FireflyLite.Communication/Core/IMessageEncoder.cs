using System;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 消息编码器接口
    /// 负责将消息对象编码为字节数组
    /// </summary>
    public interface IMessageEncoder
    {
        /// <summary>
        /// 编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">消息对象</param>
        /// <returns>字节数组</returns>
        byte[] Encode<T>(T message);

        /// <summary>
        /// 编码消息（异步）
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">消息对象</param>
        /// <returns>字节数组</returns>
        System.Threading.Tasks.Task<byte[]> EncodeAsync<T>(T message);
    }
}
