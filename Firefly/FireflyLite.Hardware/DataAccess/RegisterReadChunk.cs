using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using FireflyLite.Communication.Models;

namespace FireflyLite.Hardware.DataAccess
{
    /// <summary>
    /// 只读的单块读取证据。一次批量读取可能拆成多块，每块对应一次功能码 03 请求。
    /// <see cref="ReceivedAtUtc"/> 是本机收到并校验后的时间，不是设备采样时刻。
    /// </summary>
    public sealed class RegisterReadChunk
    {
        /// <summary>
        /// 本块起始寄存器地址。
        /// </summary>
        public ushort StartAddress { get; }

        /// <summary>
        /// 本块请求的寄存器个数。
        /// </summary>
        public int RequestedCount { get; }

        /// <summary>
        /// 成功时的寄存器快照；失败时为空列表。
        /// </summary>
        public IReadOnlyList<ushort> Registers { get; }

        /// <summary>
        /// 已校验响应的接收时间；超时或未收到有效响应时为 null。
        /// </summary>
        public DateTime? ReceivedAtUtc { get; }

        /// <summary>
        /// 本机操作终态时间。超时也有完成时间，但没有响应接收时间。
        /// </summary>
        public DateTime CompletedAtUtc { get; }

        /// <summary>
        /// 本块是否校验成功。
        /// </summary>
        public bool IsSuccess { get; }

        /// <summary>
        /// 报文可能已发出（取消或超时后仍不确定设备侧是否执行）。
        /// </summary>
        public bool MayHaveBeenSent { get; }

        /// <summary>
        /// 是否拿到并通过协议校验的响应。
        /// </summary>
        public bool HasValidatedResponse { get; }

        /// <summary>
        /// 失败原因；成功时为 null。
        /// </summary>
        public Exception Error { get; }

        /// <summary>
        /// 从会话响应构造证据。寄存器数组会被复制，调用方可以继续改自己的缓冲。
        /// </summary>
        internal RegisterReadChunk(ushort start, int count, ushort[] values, CommunicationResponse response)
        {
            StartAddress = start;
            RequestedCount = count;
            Registers = new ReadOnlyCollection<ushort>((ushort[])values.Clone());
            CompletedAtUtc = response.CompletedTimeUtc;
            ReceivedAtUtc = response.HasValidatedResponse ? (DateTime?)CompletedAtUtc : null;
            IsSuccess = response.IsSuccess;
            MayHaveBeenSent = response.MayHaveBeenSent;
            HasValidatedResponse = response.HasValidatedResponse;
            Error = response.Error;
        }
    }
}
