using System;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 消息编解码器接口
    /// <para>
    /// 提供消息对象与字节数组之间的双向转换能力。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 统一的编解码接口，简化使用
    /// - 支持同步和异步操作，适应不同场景
    /// - 编解码失败时抛出异常，由上层处理
    /// </para>
    /// <para>
    /// 错误处理：
    /// - 编码失败：抛出 SerializationException
    /// - 解码失败：抛出 DeserializationException
    /// - 参数为空：抛出 ArgumentNullException
    /// </para>
    /// </summary>
    public interface IMessageCodec
    {
        /// <summary>
        /// 编码消息为字节数组（同步）
        /// <para>
        /// 将消息对象序列化为字节数组，用于网络传输或串口发送。
        /// </para>
        /// <para>
        /// 异常处理：
        /// - 如果 message 为 null，抛出 ArgumentNullException
        /// - 如果编码失败，抛出 SerializationException
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息对象</param>
        /// <returns>编码后的字节数组</returns>
        /// <exception cref="ArgumentNullException">message 参数为 null</exception>
        /// <exception cref="SerializationException">编码失败</exception>
        byte[] Encode<T>(T message);

        /// <summary>
        /// 从字节数组解码消息（同步）
        /// <para>
        /// 将字节数组反序列化为消息对象。
        /// </para>
        /// <para>
        /// 异常处理：
        /// - 如果 data 为 null，抛出 ArgumentNullException
        /// - 如果解码失败，抛出 DeserializationException
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息对象</returns>
        /// <exception cref="ArgumentNullException">data 参数为 null</exception>
        /// <exception cref="DeserializationException">解码失败</exception>
        T Decode<T>(byte[] data);

        /// <summary>
        /// 从字节数组解码消息（异步）
        /// <para>
        /// 异步版本的解码方法，适用于大量数据或需要避免阻塞的场景。
        /// </para>
        /// <para>
        /// 异常处理：
        /// - 同步版本的异常会在 Task 中抛出
        /// - 调用者应检查 Task.Exception
        /// </para>
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息对象</returns>
        /// <exception cref="ArgumentNullException">data 参数为 null</exception>
        /// <exception cref="DeserializationException">解码失败</exception>
        System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data);
    }
}
