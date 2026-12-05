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
    /// <summary>
    /// 仅用于离线软件逻辑验证的顺序执行器，不接入真实设备或原生资源。
    /// </summary>
    public sealed class OfflineWorkflowRunner
    {
        #region 字段与属性

        /// <summary>
        /// 算子元数据来源，用于运行前验证及输出端口检查。
        /// </summary>
        private readonly OperatorRegistry registry;
        /// <summary>
        /// 离线模拟执行器索引，构造后固定，不面向真实设备。
        /// </summary>
        private readonly Dictionary<string, IVisionOperatorExecutor> executors;

        #endregion

        /// <summary>
        /// 仅接受 mock. 命名空间中的测试执行器；此约束并非安全沙箱。
        /// </summary>
        /// <param name="registry">算子注册器。</param>
        /// <param name="executors">离线测试执行器集合，类型键必须以 mock. 开头。</param>
        /// <exception cref="ArgumentNullException">注册器或执行器集合为空。</exception>
        /// <exception cref="ArgumentException">重复类型键或非模拟类型键。</exception>
        public OfflineWorkflowRunner(OperatorRegistry registry, IEnumerable<IVisionOperatorExecutor> executors)
        {
            // 1、保存注册器并检查执行器集合，禁止重复类型键。
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            if (executors == null) throw new ArgumentNullException(nameof(executors));
            this.executors = executors.ToDictionary(e => e.TypeId, StringComparer.Ordinal);
            // 2、仅接受模拟命名空间，避免误接入正式执行器。
            if (this.executors.Keys.Any(k => !k.StartsWith("mock.", StringComparison.Ordinal)))
                throw new ArgumentException("离线运行器仅接受 mock. 类型。", nameof(executors));
        }

        /// <summary>
        /// 验证、复制运行配置、执行，并仅在全部成功后返回显式业务输出。
        /// </summary>
        /// <param name="workflow">调用方持有的流程配置，启动快照阶段不得并发编辑。</param>
        /// <param name="token">取消标记。</param>
        /// <returns>所有节点成功后返回只读显式输出；失败时不返回部分结果。</returns>
        /// <exception cref="InvalidOperationException">流程、执行器或输出不合法。</exception>
        /// <exception cref="OperationCanceledException">请求取消执行。</exception>
        public async Task<IReadOnlyDictionary<string, VisionValue>> RunAsync(VisionWorkflow workflow, CancellationToken token)
        {
            // 调用方须在 UI 线程启动本方法，不得在同步快照阶段从其他线程修改文档。
            // 1、启动前检查取消状态，并校验完整流程取得执行顺序。
            token.ThrowIfCancellationRequested();
            var order = new WorkflowValidator(registry).GetExecutionOrder(workflow);
            // 2、冻结节点类型、参数及数据绑定；异步执行不再读取可编辑文档。
            var nodes = workflow.Nodes.ToDictionary(n => n.Id, n => new
            {
                n.OperatorTypeId,
                Parameters = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(n.Parameters, StringComparer.Ordinal)),
                Inputs = workflow.DataBindings.Where(b => b.Target.NodeId == n.Id)
                    .Select(b => new { SourceId = b.Source.NodeId, SourceKey = b.Source.PortKey, TargetKey = b.Target.PortKey }).ToList()
            });
            // 3、冻结最终业务输出引用。
            var outputs = workflow.Outputs.Select(p => new { Name = p.Key, p.Value.NodeId, p.Value.PortKey }).ToList();
            // 4、先检查全部执行器，避免执行到一半才发现算子未接入。
            foreach (var id in order)
                if (!executors.ContainsKey(nodes[id].OperatorTypeId))
                    throw new InvalidOperationException("缺少离线执行器：" + nodes[id].OperatorTypeId);

            // 5、创建本次运行独立的中间结果字典，不复用历史执行结果。
            var results = new Dictionary<Guid, IReadOnlyDictionary<string, VisionValue>>();
            foreach (var id in order)
            {
                token.ThrowIfCancellationRequested();
                var node = nodes[id];
                OperatorDefinition definition;
                if (!registry.TryGet(node.OperatorTypeId, out definition))
                    throw new InvalidOperationException("算子未注册。");
                // 6、按照输入绑定解析上游结果，执行器不直接访问流程图。
                var inputs = node.Inputs.ToDictionary(b => b.TargetKey, b => results[b.SourceId][b.SourceKey], StringComparer.Ordinal);
                // 7、调用统一执行接口，并传入只读参数和输入。
                var result = await executors[node.OperatorTypeId].ExecuteAsync(
                    new ReadOnlyDictionary<string, VisionValue>(inputs), node.Parameters, token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                // 8、执行返回后检查取消状态、端口数量、键、数据类型及标量载荷。
                if (result == null || result.Count != definition.Outputs.Count ||
                    definition.Outputs.Any(p => !result.ContainsKey(p.Key) || result[p.Key] == null || result[p.Key].Type != p.DataType ||
                        !IsScalar(result[p.Key])))
                    throw new InvalidOperationException("离线输出与端口定义不一致：" + id);
                // 9、仅保存已通过校验的节点结果，以供后续节点引用。
                results.Add(id, new ReadOnlyDictionary<string, VisionValue>(result.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal)));
            }
            token.ThrowIfCancellationRequested();
            // 10、所有节点成功并再次确认未取消后，按业务名称提取最终输出。
            return new ReadOnlyDictionary<string, VisionValue>(
                outputs.ToDictionary(p => p.Name, p => results[p.NodeId][p.PortKey], StringComparer.Ordinal));
        }

        /// <summary>
        /// 检查离线运行器允许的标量载荷及其声明类型。
        /// </summary>
        /// <param name="value">非空运行值。</param>
        /// <returns>有限 double、bool 或 string 与其声明类型一致时为 true。</returns>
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
