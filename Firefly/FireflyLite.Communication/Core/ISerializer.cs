using System;
using System.IO;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 序列化器接口
    /// 负责对象与字节数组之间的序列化/反序列化
    /// </summary>
    public interface ISerializer
    {
        /// <summary>
        /// 序列化器名称
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 序列化对象为字节数组
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">对象</param>
        /// <returns>字节数组</returns>
        byte[] Serialize<T>(T obj);

        /// <summary>
        /// 序列化对象为字节数组（异步）
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">对象</param>
        /// <returns>字节数组</returns>
        System.Threading.Tasks.Task<byte[]> SerializeAsync<T>(T obj);

        /// <summary>
        /// 序列化对象到流
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">对象</param>
        /// <param name="stream">流</param>
        void Serialize<T>(T obj, Stream stream);

        /// <summary>
        /// 序列化对象到流（异步）
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">对象</param>
        /// <param name="stream">流</param>
        System.Threading.Tasks.Task SerializeAsync<T>(T obj, Stream stream);

        /// <summary>
        /// 从字节数组反序列化对象
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>对象</returns>
        T Deserialize<T>(byte[] data);

        /// <summary>
        /// 从字节数组反序列化对象（异步）
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>对象</returns>
        System.Threading.Tasks.Task<T> DeserializeAsync<T>(byte[] data);

        /// <summary>
        /// 从流反序列化对象
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="stream">流</param>
        /// <returns>对象</returns>
        T Deserialize<T>(Stream stream);

        /// <summary>
        /// 从流反序列化对象（异步）
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="stream">流</param>
        /// <returns>对象</returns>
        System.Threading.Tasks.Task<T> DeserializeAsync<T>(Stream stream);
    }
}
