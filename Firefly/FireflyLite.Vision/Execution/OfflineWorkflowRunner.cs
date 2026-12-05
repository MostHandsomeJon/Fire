using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Vision.Execution
{
    /// <summary>仅用于离线软件逻辑验证的顺序执行器，不接入真实设备或原生资源。</summary>
    public sealed class OfflineWorkflowRunner
    {
        private readonly OperatorRegistry registry;
        private readonly Dictionary<string, IVisionOperatorExecutor> executors;

        /// <summary>仅接受 mock. 命名空间中的测试执行器；此约束并非安全沙箱。</summary>
        public OfflineWorkflowRunner(OperatorRegistry registry, IEnumerable<IVisionOperatorExecutor> executors)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            if (executors == null) throw new ArgumentNullException(nameof(executors));
            this.executors = executors.ToDictionary(e => e.TypeId, StringComparer.Ordinal);
            if (this.executors.Keys.Any(k => !k.StartsWith("mock.", StringComparison.Ordinal)))
                throw new ArgumentException("离线运行器仅接受 mock. 类型。", nameof(executors));
        }

        /// <summary>验证、复制运行配置、执行，并仅在全部成功后返回显式业务输出。</summary>
        public async Task<IReadOnlyDictionary<string, VisionValue>> RunAsync(VisionWorkflow workflow, CancellationToken token)
        {
            // 调用方须在 UI 线程启动本方法，不得在同步快照阶段从其他线程修改文档。
            token.ThrowIfCancellationRequested();
            var order = new WorkflowValidator(registry).GetExecutionOrder(workflow);
            var nodes = workflow.Nodes.ToDictionary(n => n.Id, n => new
            {
                n.OperatorTypeId,
                Parameters = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(n.Parameters, StringComparer.Ordinal)),
                Inputs = workflow.DataBindings.Where(b => b.Target.NodeId == n.Id)
                    .Select(b => new { SourceId = b.Source.NodeId, SourceKey = b.Source.PortKey, TargetKey = b.Target.PortKey }).ToList()
            });
            var outputs = workflow.Outputs.Select(p => new { Name = p.Key, p.Value.NodeId, p.Value.PortKey }).ToList();
            // 先检查全部执行器，避免执行到一半才发现算子未接入。
            foreach (var id in order)
                if (!executors.ContainsKey(nodes[id].OperatorTypeId))
                    throw new InvalidOperationException("缺少离线执行器：" + nodes[id].OperatorTypeId);

            var results = new Dictionary<Guid, IReadOnlyDictionary<string, VisionValue>>();
            foreach (var id in order)
            {
                token.ThrowIfCancellationRequested();
                var node = nodes[id];
                OperatorDefinition definition;
                if (!registry.TryGet(node.OperatorTypeId, out definition))
                    throw new InvalidOperationException("算子未注册。");
                var inputs = node.Inputs.ToDictionary(b => b.TargetKey, b => results[b.SourceId][b.SourceKey], StringComparer.Ordinal);
                var result = await executors[node.OperatorTypeId].ExecuteAsync(
                    new ReadOnlyDictionary<string, VisionValue>(inputs), node.Parameters, token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                if (result == null || result.Count != definition.Outputs.Count ||
                    definition.Outputs.Any(p => !result.ContainsKey(p.Key) || result[p.Key] == null || result[p.Key].Type != p.DataType ||
                        !IsScalar(result[p.Key])))
                    throw new InvalidOperationException("离线输出与端口定义不一致：" + id);
                results.Add(id, new ReadOnlyDictionary<string, VisionValue>(result.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal)));
            }
            token.ThrowIfCancellationRequested();
            return new ReadOnlyDictionary<string, VisionValue>(
                outputs.ToDictionary(p => p.Name, p => results[p.NodeId][p.PortKey], StringComparer.Ordinal));
        }

        private static bool IsScalar(VisionValue value)
        {
            // 仅允许无所有权问题的不可变标量；点云、图像和 Mesh 在正式资源管理实现后另行接入。
            if (value.Type == VisionDataType.Number && value.Data is double)
            {
                var number = (double)value.Data;
                return !double.IsNaN(number) && !double.IsInfinity(number);
            }
            return (value.Type == VisionDataType.Boolean && value.Data is bool)
                || (value.Type == VisionDataType.Text && value.Data is string);
        }
    }
}
