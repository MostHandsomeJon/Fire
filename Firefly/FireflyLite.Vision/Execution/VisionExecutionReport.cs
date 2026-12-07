using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace FireflyLite.Vision.Execution
{
    /// <summary>离线节点或会话的终态，不代表实际设备状态。</summary>
    public enum VisionRunState
    {
        /// <summary>因前置失败或取消而未启动。</summary>
        NotRun,
        /// <summary>执行及返回数据校验均成功。</summary>
        Succeeded,
        /// <summary>模拟执行或校验失败。</summary>
        Failed,
        /// <summary>调用方请求取消，结果未被采纳。</summary>
        Cancelled
    }

    /// <summary>
    /// 单个节点的不可变运行记录。只保留经过校验的离线标量结果。
    /// 不持有工程节点、界面控件或原生资源。
    /// </summary>
    public sealed class VisionNodeRunResult
    {
        #region 字段与属性

        /// <summary>本次快照中的节点 ID。</summary>
        public Guid NodeId { get; }

        /// <summary>本次快照中的显示名称。</summary>
        public string Name { get; }

        /// <summary>节点执行终态。</summary>
        public VisionRunState State { get; }

        /// <summary>执行及校验用时；未执行节点为零。</summary>
        public TimeSpan Duration { get; }

        /// <summary>失败或取消的诊断说明。</summary>
        public string Message { get; }

        /// <summary>已通过校验的只读标量结果，失败和取消时为空。</summary>
        public IReadOnlyDictionary<string, VisionValue> Outputs { get; }

        #endregion

        #region 构造函数

        /// <summary>由离线运行器创建独立节点记录。</summary>
        /// <param name="nodeId">节点 ID。</param>
        /// <param name="name">节点名称快照。</param>
        /// <param name="state">执行终态。</param>
        /// <param name="duration">节点耗时。</param>
        /// <param name="message">诊断说明。</param>
        /// <param name="outputs">已验证输出；无结果时为空。</param>
        internal VisionNodeRunResult(Guid nodeId, string name, VisionRunState state, TimeSpan duration,
            string message, IReadOnlyDictionary<string, VisionValue> outputs = null)
        {
            NodeId = nodeId;
            Name = name;
            State = state;
            Duration = duration;
            Message = message ?? string.Empty;
            Outputs = new ReadOnlyDictionary<string, VisionValue>(outputs == null
                ? new Dictionary<string, VisionValue>(StringComparer.Ordinal)
                : outputs.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
        }

        #endregion
    }

    /// <summary>
    /// 一次独立离线运行的诊断报告。本次全部成功时才提供命名输出。
    /// 失败时已完成节点的数据仅供调试，不是完整流程输出。
    /// </summary>
    public sealed class VisionExecutionReport
    {
        #region 字段与属性

        /// <summary>本次运行的唯一标识。</summary>
        public Guid RunId { get; }

        /// <summary>执行时的流程 ID。</summary>
        public Guid WorkflowId { get; }

        /// <summary>本次运行终态。</summary>
        public VisionRunState State { get; }

        /// <summary>从运行快照创建到结束的总耗时。</summary>
        public TimeSpan Duration { get; }

        /// <summary>失败或取消说明。</summary>
        public string Message { get; }

        /// <summary>按照拓扑顺序记录的启用节点，含未执行节点。</summary>
        public IReadOnlyList<VisionNodeRunResult> Nodes { get; }

        /// <summary>仅在全部成功后发布的命名输出。</summary>
        public IReadOnlyDictionary<string, VisionValue> Outputs { get; }

        #endregion

        #region 构造函数

        /// <summary>冻结本次运行的终态及输出快照。</summary>
        /// <param name="runId">运行 ID。</param>
        /// <param name="workflowId">流程 ID。</param>
        /// <param name="state">终态。</param>
        /// <param name="duration">总耗时。</param>
        /// <param name="message">诊断说明。</param>
        /// <param name="nodes">完整节点记录。</param>
        /// <param name="outputs">成功时的命名输出。</param>
        internal VisionExecutionReport(Guid runId, Guid workflowId, VisionRunState state, TimeSpan duration,
            string message, IEnumerable<VisionNodeRunResult> nodes, IReadOnlyDictionary<string, VisionValue> outputs)
        {
            RunId = runId;
            WorkflowId = workflowId;
            State = state;
            Duration = duration;
            Message = message ?? string.Empty;
            Nodes = nodes.ToList().AsReadOnly();
            Outputs = new ReadOnlyDictionary<string, VisionValue>(state != VisionRunState.Succeeded || outputs == null
                ? new Dictionary<string, VisionValue>(StringComparer.Ordinal)
                : outputs.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
        }

        #endregion
    }
}
