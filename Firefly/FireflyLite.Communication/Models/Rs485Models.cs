using System;
using System.Collections.Generic;

namespace FireflyLite.Communication.Models
{
    /// <summary>
    /// 从站信息
    /// <para>
    /// 表示RS-485总线上的一个从站设备的状态和配置信息。
    /// </para>
    /// </summary>
    public class SlaveStation
    {
        /// <summary>
        /// 从站地址
        /// <para>RS-485总线上的唯一地址（1-247）</para>
        /// </summary>
        public byte SlaveId { get; set; }

        /// <summary>
        /// 从站名称
        /// <para>设备的可读名称，便于识别和管理</para>
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 优先级
        /// <para>数值越小优先级越高，轮询时优先处理</para>
        /// </summary>
        public int Priority { get; set; }

        /// <summary>
        /// 是否在线
        /// <para>根据最近轮询结果判断从站是否在线</para>
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// 最后轮询时间
        /// <para>最后一次成功轮询的时间</para>
        /// </summary>
        public DateTime LastPollTime { get; set; }

        /// <summary>
        /// 错误计数
        /// <para>连续失败的轮询次数，超过阈值将暂停轮询</para>
        /// </summary>
        public int ErrorCount { get; set; }

        /// <summary>
        /// 扩展属性
        /// <para>用于存储从站的自定义属性</para>
        /// </summary>
        public Dictionary<string, object> ExtendedProperties { get; set; } = new Dictionary<string, object>();
    }

    /// <summary>
    /// 从站响应事件参数
    /// <para>
    /// 当从站成功响应时触发的事件参数。
    /// </para>
    /// </summary>
    public class SlaveResponseEventArgs : EventArgs
    {
        /// <summary>
        /// 从站地址
        /// </summary>
        public byte SlaveId { get; set; }

        /// <summary>
        /// 命令
        /// <para>发送给从站的原始命令数据</para>
        /// </summary>
        public byte[] Command { get; set; }

        /// <summary>
        /// 响应
        /// <para>从站返回的响应数据</para>
        /// </summary>
        public byte[] Response { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 响应时间
        /// <para>响应的UTC时间戳</para>
        /// </summary>
        public DateTime ResponseTimeUtc { get; set; }
    }

    /// <summary>
    /// 从站错误事件参数
    /// <para>
    /// 当从站通信失败时触发的事件参数。
    /// </para>
    /// </summary>
    public class SlaveErrorEventArgs : EventArgs
    {
        /// <summary>
        /// 从站地址
        /// </summary>
        public byte SlaveId { get; set; }

        /// <summary>
        /// 从站名称
        /// </summary>
        public string SlaveName { get; set; }

        /// <summary>
        /// 异常
        /// <para>通信失败时的异常信息</para>
        /// </summary>
        public Exception Exception { get; set; }

        /// <summary>
        /// 错误计数
        /// <para>当前连续失败的次数</para>
        /// </summary>
        public int ErrorCount { get; set; }

        /// <summary>
        /// 错误时间
        /// <para>错误发生的UTC时间戳</para>
        /// </summary>
        public DateTime ErrorTimeUtc { get; set; }
    }
}
