using System;

namespace FireflyLite.Communication.Models
{
    /// <summary>
    /// 设备消息基类
    /// </summary>
    public abstract class DeviceMessage
    {
        /// <summary>
        /// 消息ID
        /// </summary>
        public string MessageId { get; set; }

        /// <summary>
        /// 设备键名
        /// </summary>
        public string DeviceKey { get; set; }

        /// <summary>
        /// 消息类型
        /// </summary>
        public string MessageType { get; set; }

        /// <summary>
        /// 消息时间
        /// </summary>
        public DateTime MessageTimeUtc { get; set; }

        /// <summary>
        /// 消息负载
        /// </summary>
        public object Payload { get; set; }
    }

    /// <summary>
    /// 设备命令消息
    /// </summary>
    public class DeviceCommandMessage : DeviceMessage
    {
        /// <summary>
        /// 命令类型
        /// </summary>
        public string CommandType { get; set; }

        /// <summary>
        /// 命令参数
        /// </summary>
        public object CommandParameters { get; set; }

        /// <summary>
        /// 是否需要响应
        /// </summary>
        public bool RequireResponse { get; set; }
    }

    /// <summary>
    /// 设备响应消息
    /// </summary>
    public class DeviceResponseMessage : DeviceMessage
    {
        /// <summary>
        /// 响应状态
        /// </summary>
        public ResponseStatus Status { get; set; }

        /// <summary>
        /// 响应数据
        /// </summary>
        public object ResponseData { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// 响应状态枚举
    /// </summary>
    public enum ResponseStatus
    {
        /// <summary>
        /// 成功
        /// </summary>
        Success,

        /// <summary>
        /// 失败
        /// </summary>
        Failed,

        /// <summary>
        /// 超时
        /// </summary>
        Timeout,

        /// <summary>
        /// 部分成功
        /// </summary>
        PartialSuccess
    }
}
