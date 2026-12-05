using System;
using System.IO;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;

namespace FireflyLite.Communication.Serializers
{
    /// <summary>
    /// 旧 BinaryFormatter 格式的兼容占位类型
    /// <para>
    /// 所有读写明确拒绝执行，禁止隐式转换报文格式。
    /// 新协议请显式选择 JsonSerializer 或经过审核的类型化二进制协议。
    /// 历史 BinaryFormatter 文件需要在独立、受控的迁移流程处理。
    /// </para>
    /// </summary>
    [Obsolete("BinaryFormatter已停用。请显式迁移到JsonSerializer或类型化协议；新旧格式不兼容。")]
    public class BinarySerializer : ISerializer
    {
        /// <summary>
        /// 序列化器名称
        /// </summary>
        public string Name => "Binary";

        /// <summary>
        /// 返回不支持异常
        /// </summary>
        private static NotSupportedException Removed() => new NotSupportedException(
            "旧BinaryFormatter序列化已停用。请显式迁移格式，不能通过本通信库读写历史BinaryFormatter载荷。");

        /// <summary>
        /// 序列化对象（已停用）
        /// </summary>
        public byte[] Serialize<T>(T obj) => throw Removed();

        /// <summary>
        /// 序列化对象到流（已停用）
        /// </summary>
        public void Serialize<T>(T obj, Stream stream) => throw Removed();

        /// <summary>
        /// 反序列化字节数组（已停用）
        /// </summary>
        public T Deserialize<T>(byte[] data) => throw Removed();

        /// <summary>
        /// 反序列化流（已停用）
        /// </summary>
        public T Deserialize<T>(Stream stream) => throw Removed();

        /// <summary>
        /// 异步序列化对象（已停用）
        /// </summary>
        public Task<byte[]> SerializeAsync<T>(T obj) => Task.FromException<byte[]>(Removed());

        /// <summary>
        /// 异步序列化对象到流（已停用）
        /// </summary>
        public Task SerializeAsync<T>(T obj, Stream stream) => Task.FromException(Removed());

        /// <summary>
        /// 异步反序列化字节数组（已停用）
        /// </summary>
        public Task<T> DeserializeAsync<T>(byte[] data) => Task.FromException<T>(Removed());

        /// <summary>
        /// 异步反序列化流（已停用）
        /// </summary>
        public Task<T> DeserializeAsync<T>(Stream stream) => Task.FromException<T>(Removed());
    }
}
