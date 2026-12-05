using System;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 通信协议接口
    /// <para>
    /// 定义消息的编码/解码规则，作为通信层的数据格式规范。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 协议与传输层解耦，同一协议可用于不同传输方式（TCP、串口等）
    /// - 支持协议版本管理，便于兼容性处理
    /// - 编解码器分离，提供更灵活的定制能力
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 工业设备通信协议（Modbus、自定义协议等）
    /// - 网络通信协议（TCP、UDP数据格式）
    /// - 串口通信协议
    /// </para>
    /// </summary>
    public interface IProtocol
    {
        /// <summary>
        /// 协议名称
        /// <para>用于标识协议类型，如"Modbus-RTU"、"Custom-Binary"等</para>
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 消息编解码器
        /// <para>提供消息对象与字节数组之间的双向转换能力</para>
        /// <para>这是编解码器的组合接口，简化使用</para>
        /// </summary>
        IMessageCodec Codec { get; }

        /// <summary>
        /// 消息编码器
        /// <para>专门负责将消息对象编码为字节数组</para>
        /// <para>用于发送数据前的编码操作</para>
        /// </summary>
        IMessageEncoder Encoder { get; }

        /// <summary>
        /// 消息解码器
        /// <para>专门负责从字节数组解码为消息对象</para>
        /// <para>用于接收数据后的解码操作</para>
        /// <para>支持流式解码，可以处理不完整的数据包</para>
        /// </summary>
        IMessageDecoder Decoder { get; }

        /// <summary>
        /// 协议版本
        /// <para>用于协议版本管理和兼容性处理</para>
        /// <para>格式：主版本号.次版本号.修订号（如 1.0.0）</para>
        /// </summary>
        Version Version { get; }
    }
}
