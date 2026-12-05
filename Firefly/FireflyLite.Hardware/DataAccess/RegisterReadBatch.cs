using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace FireflyLite.Hardware.DataAccess
{
    /// <summary>
    /// 分块读取结果。不是设备原子快照；失败时保留已完成块，并立即停止后续提交。
    /// 异常上可通过 <see cref="GetPartialResult"/> 取到已完成证据，而不改变原异常类型。
    /// </summary>
    public sealed class RegisterReadBatch
    {
        // Framework 的 Exception.Data 要求值可序列化；弱关联避免丢失原异常或强迫证据图支持序列化。
        private static readonly ConditionalWeakTable<Exception, RegisterReadBatch> Evidence =
            new ConditionalWeakTable<Exception, RegisterReadBatch>();

        private static readonly object EvidenceGate = new object();

        /// <summary>
        /// 本次批量请求的寄存器总数。
        /// </summary>
        public int RequestedCount { get; }

        /// <summary>
        /// 已完成的块。失败后仍可能非空，表示前面成功或已结束的证据。
        /// </summary>
        public IReadOnlyList<RegisterReadChunk> Chunks { get; }

        /// <summary>
        /// 全部块成功且寄存器个数与请求一致。
        /// </summary>
        public bool IsComplete
        {
            get
            {
                return Chunks.All(c => c.IsSuccess) && Chunks.Sum(c => c.Registers.Count) == RequestedCount;
            }
        }

        /// <summary>
        /// 从异常上取已经完成的只读块快照。保留原异常类型（尤其取消及发送不确定性）。
        /// </summary>
        public static RegisterReadBatch GetPartialResult(Exception error)
        {
            if (error == null)
            {
                return null;
            }

            lock (EvidenceGate)
            {
                RegisterReadBatch result;
                return Evidence.TryGetValue(error, out result) ? result : null;
            }
        }

        /// <summary>
        /// 把部分结果挂到异常上，供上层诊断。不改变异常类型，也不吞掉取消。
        /// </summary>
        internal static void Preserve(Exception error, RegisterReadBatch evidence)
        {
            lock (EvidenceGate)
            {
                Evidence.Remove(error);
                Evidence.Add(error, evidence);
            }
        }

        /// <summary>
        /// 由寄存器客户端在一批读取结束（成功或失败）后构造。
        /// </summary>
        internal RegisterReadBatch(int requested, List<RegisterReadChunk> chunks)
        {
            RequestedCount = requested;
            Chunks = new ReadOnlyCollection<RegisterReadChunk>(chunks.ToArray());
        }
    }
}
