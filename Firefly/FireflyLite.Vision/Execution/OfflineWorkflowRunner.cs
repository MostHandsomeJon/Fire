using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Vision.Execution
{
    /// <summary>
    /// 离线顺序执行器，仅验证标量模拟数据与流程软件逻辑。
    /// 配置快照在调用线程同步创建，模拟执行器在后台线程调用。
    /// 同一运行器禁止并发运行；不接入真实设备或原生资源。
    /// </summary>
    public sealed class OfflineWorkflowRunner
    {
        #region 字段与属性

        /// <summary>算子元数据来源，用于结构和结果检查。</summary>
        private readonly OperatorRegistry _registry;

        /// <summary>本运行器专用的模拟执行器索引。</summary>
        private readonly Dictionary<string, IVisionOperatorExecutor> _executors;

        /// <summary>并发运行保护，0 为空闲，1 为运行中。</summary>
        private int _running;

        #endregion

        #region 构造函数

        /// <summary>创建仅接受 mock. 模拟执行器的运行器。</summary>
        /// <param name="registry">算子定义注册器。</param>
        /// <param name="executors">模拟执行器集合，调用方保证不在其他运行器共享可变实例。</param>
        public OfflineWorkflowRunner(OperatorRegistry registry, IEnumerable<IVisionOperatorExecutor> executors)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            if (executors == null)
            {
                throw new ArgumentNullException(nameof(executors));
            }

            // 先验证集合，再保存索引，防止空实例或重复类型进入调度。
            _executors = new Dictionary<string, IVisionOperatorExecutor>(StringComparer.Ordinal);
            foreach (IVisionOperatorExecutor executor in executors)
            {
                if (executor == null || string.IsNullOrWhiteSpace(executor.TypeId) ||
                    !executor.TypeId.StartsWith("mock.", StringComparison.Ordinal))
                {
                    throw new ArgumentException("离线运行器仅接受 mock. 模拟执行器。", nameof(executors));
                }
                _executors.Add(executor.TypeId, executor);
            }
        }

        #endregion

        #region 公共方法

        /// <summary>兼容原有接口：全部成功才返回输出，失败或取消仍抛出异常。</summary>
        /// <param name="workflow">当前流程；调用线程不得在快照阶段并发修改。</param>
        /// <param name="token">协作取消标记。</param>
        /// <returns>只读命名输出。</returns>
        public async Task<IReadOnlyDictionary<string, VisionValue>> RunAsync(VisionWorkflow workflow, CancellationToken token)
        {
            VisionExecutionReport report = await RunCoreAsync(workflow, token, true).ConfigureAwait(false);
            return report.Outputs;
        }

        /// <summary>运行并返回节点级诊断报告；执行前结构、缺失执行器等错误仍抛出异常。</summary>
        /// <param name="workflow">当前流程；调用线程不得在快照阶段并发修改。</param>
        /// <param name="token">协作取消标记，不保证任意执行器能立即停止。</param>
        /// <returns>本次独立报告；失败或取消不发布命名输出。</returns>
        public Task<VisionExecutionReport> RunDetailedAsync(VisionWorkflow workflow, CancellationToken token)
        {
            return RunCoreAsync(workflow, token, false);
        }

        #endregion

        #region 内部方法

        /// <summary>判断声明类型是否属于当前支持的不可变模拟标量。</summary>
        /// <param name="type">数据类型。</param>
        /// <returns>支持时为 true。</returns>
        internal static bool IsScalarType(VisionDataType type)
        {
            return type == VisionDataType.Number || type == VisionDataType.Boolean || type == VisionDataType.Text;
        }

        #endregion

        #region 私有方法

        /// <summary>统一调度、校验及报告生成逻辑，两个公共接口共享同一实现。</summary>
        /// <param name="workflow">待运行流程。</param>
        /// <param name="token">取消标记。</param>
        /// <param name="throwOnFailure">兼容旧接口时保留原异常传播行为。</param>
        /// <returns>本次运行报告。</returns>
        private async Task<VisionExecutionReport> RunCoreAsync(VisionWorkflow workflow, CancellationToken token, bool throwOnFailure)
        {
            // 1、禁止同一执行器实例被并发使用，任何退出路径均释放运行占用。
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                throw new InvalidOperationException("当前离线运行器正在执行。");
            }

            try
            {
                token.ThrowIfCancellationRequested();
                Stopwatch total = Stopwatch.StartNew();
                Guid runId = Guid.NewGuid();

                // 2、在第一次 await 之前完成拓扑排序及配置快照，后续不读取可编辑文档。
                var order = new WorkflowValidator(_registry).GetExecutionOrder(workflow);
                Guid workflowId = workflow.Id;
                var nodes = workflow.Nodes.ToDictionary(n => n.Id, n => new
                {
                    n.Name,
                    n.OperatorTypeId,
                    Parameters = new ReadOnlyDictionary<string, string>(
                        new Dictionary<string, string>(n.Parameters, StringComparer.Ordinal)),
                    Inputs = workflow.DataBindings.Where(b => b.Target.NodeId == n.Id)
                        .Select(b => new { SourceId = b.Source.NodeId, SourceKey = b.Source.PortKey, TargetKey = b.Target.PortKey }).ToList()
                });
                var outputs = workflow.Outputs.Select(p => new { Name = p.Key, p.Value.NodeId, p.Value.PortKey }).ToList();
                var definitions = new Dictionary<Guid, OperatorDefinition>();

                // 3、预检全部启用节点：缺失执行器或非标量端口时拒绝整个流程，不进行部分执行。
                foreach (Guid id in order)
                {
                    OperatorDefinition definition;
                    if (!_registry.TryGet(nodes[id].OperatorTypeId, out definition) ||
                        !_executors.ContainsKey(nodes[id].OperatorTypeId))
                    {
                        throw new InvalidOperationException("缺少离线执行器：" + nodes[id].OperatorTypeId);
                    }

                    if (definition.Inputs.Concat(definition.Outputs).Any(p => !IsScalarType(p.DataType)))
                    {
                        throw new InvalidOperationException("离线运行不支持非标量端口：" + definition.Name);
                    }

                    definitions.Add(id, definition);
                }

                var results = new Dictionary<Guid, IReadOnlyDictionary<string, VisionValue>>();
                var records = new List<VisionNodeRunResult>();
                VisionRunState state = VisionRunState.Succeeded;
                string message = string.Empty;

                // 4、按拓扑顺序执行；每次运行创建新的结果字典，绝不读取历史结果。
                foreach (Guid id in order)
                {
                    var node = nodes[id];
                    if (state != VisionRunState.Succeeded || token.IsCancellationRequested)
                    {
                        if (state == VisionRunState.Succeeded)
                        {
                            if (throwOnFailure) token.ThrowIfCancellationRequested();
                            state = VisionRunState.Cancelled;
                            message = "运行已取消。";
                        }

                        records.Add(new VisionNodeRunResult(id, node.Name, VisionRunState.NotRun, TimeSpan.Zero, "未启动。"));
                        continue;
                    }

                    Stopwatch timer = Stopwatch.StartNew();
                    try
                    {
                        // 5、解析本次上游结果，传入只读参数和输入；后台线程只执行模拟逻辑。
                        var inputs = new ReadOnlyDictionary<string, VisionValue>(node.Inputs.ToDictionary(
                            b => b.TargetKey, b => results[b.SourceId][b.SourceKey], StringComparer.Ordinal));
                        var executor = _executors[node.OperatorTypeId];
                        var result = await Task.Run(() => executor.ExecuteAsync(inputs, node.Parameters, token), token).ConfigureAwait(false);
                        token.ThrowIfCancellationRequested();

                        // 6、验证完整端口契约并复制结果。只有已验证的结果可被下游读取。
                        var definition = definitions[id];
                        if (result == null || result.Count != definition.Outputs.Count ||
                            definition.Outputs.Any(p => !result.ContainsKey(p.Key) || result[p.Key] == null ||
                                result[p.Key].Type != p.DataType || !IsScalar(result[p.Key])))
                        {
                            throw new InvalidOperationException("离线输出与端口定义不一致：" + id);
                        }

                        var verified = new ReadOnlyDictionary<string, VisionValue>(
                            result.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
                        results.Add(id, verified);
                        records.Add(new VisionNodeRunResult(id, node.Name, VisionRunState.Succeeded, timer.Elapsed, "", verified));
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        if (throwOnFailure) throw;
                        state = VisionRunState.Cancelled;
                        message = "运行已取消。";
                        records.Add(new VisionNodeRunResult(id, node.Name, state, timer.Elapsed, message));
                    }
                    catch (Exception ex)
                    {
                        if (throwOnFailure) throw;
                        state = VisionRunState.Failed;
                        message = node.Name + "：" + ex.Message;
                        records.Add(new VisionNodeRunResult(id, node.Name, state, timer.Elapsed, ex.Message));
                    }
                }

                // 7、仅在全部成功且未取消时发布命名输出；已完成节点记录仍可用于诊断。
                if (state == VisionRunState.Succeeded && token.IsCancellationRequested)
                {
                    if (throwOnFailure) token.ThrowIfCancellationRequested();
                    state = VisionRunState.Cancelled;
                    message = "运行已取消。";
                }

                IReadOnlyDictionary<string, VisionValue> finalOutputs = null;
                if (state == VisionRunState.Succeeded)
                {
                    finalOutputs = outputs.ToDictionary(p => p.Name, p => results[p.NodeId][p.PortKey], StringComparer.Ordinal);
                }

                return new VisionExecutionReport(runId, workflowId, state, total.Elapsed, message, records, finalOutputs);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        }

        /// <summary>核对标量实际载荷与声明类型，拒绝 NaN、无穷及其他对象。</summary>
        /// <param name="value">待检查运行值。</param>
        /// <returns>类型与载荷一致时为 true。</returns>
        private static bool IsScalar(VisionValue value)
        {
            if (value.Type == VisionDataType.Number && value.Data is double)
            {
                double number = (double)value.Data;
                return !double.IsNaN(number) && !double.IsInfinity(number);
            }

            return (value.Type == VisionDataType.Boolean && value.Data is bool) ||
                (value.Type == VisionDataType.Text && value.Data is string);
        }

        #endregion
    }
}
