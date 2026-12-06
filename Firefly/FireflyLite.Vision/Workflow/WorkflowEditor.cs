using System;
using System.Linq;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Workflow
{
    /// <summary>
    /// 画布无关的流程编辑服务；供后续 Presenter 或 WPF 控件调用。
    /// </summary>
    public sealed class WorkflowEditor
    {
        #region 字段与属性

        /// <summary>
        /// 根据算子类型创建节点并复制默认参数。
        /// </summary>
        private readonly OperatorRegistry registry;
        /// <summary>
        /// 统一的草稿校验器，保障编辑操作不会破坏现有连接结构。
        /// </summary>
        private readonly WorkflowValidator validator;

        #endregion

        /// <summary>
        /// 创建编辑服务。调用方在单一 UI 线程管理编辑文档。
        /// </summary>
        /// <param name="registry">本编辑会话使用的算子注册器。</param>
        /// <exception cref="ArgumentNullException">注册器为空。</exception>
        public WorkflowEditor(OperatorRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            validator = new WorkflowValidator(registry);
        }

        /// <summary>
        /// 从工具箱添加节点并初始化默认参数；不自动连接其他节点。
        /// </summary>
        /// <param name="workflow">目标流程文档。</param>
        /// <param name="typeId">算子类型键。</param>
        /// <param name="x">逻辑画布横坐标。</param>
        /// <param name="y">逻辑画布纵坐标。</param>
        /// <returns>已加入流程的新节点。</returns>
        public VisionOperatorNode AddNode(VisionWorkflow workflow, string typeId, double x, double y)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、由注册器创建节点并复制默认参数，成功后才写入文档。
            var node = registry.CreateNode(typeId, x, y);
            workflow.Nodes.Add(node);
            return node;
        }

        /// <summary>
        /// 提交节点的逻辑画布坐标；只改变布局，不改变执行线、参数或数据绑定。
        /// 拖动期间界面应显示临时位置，鼠标释放后才调用此方法。
        /// </summary>
        /// <param name="workflow">当前编辑流程。</param>
        /// <param name="nodeId">目标节点 ID。</param>
        /// <param name="x">新的逻辑横坐标。</param>
        /// <param name="y">新的逻辑纵坐标。</param>
        /// <exception cref="ArgumentException">坐标非有限数值或节点不存在。</exception>
        /// <exception cref="InvalidOperationException">现有编辑流程不合法。</exception>
        public void MoveNode(VisionWorkflow workflow, Guid nodeId, double x, double y)
        {
            // 1、先校验编辑文档与新坐标，任何非法操作都不得改变原位置。
            EnsureDraft(workflow);
            if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y))
            {
                throw new ArgumentException("画布坐标必须为有限数值。");
            }

            // 2、按稳定 ID 定位节点，不能依赖节点名称或画布中的显示顺序。
            VisionOperatorNode node = workflow.Nodes.FirstOrDefault(n => n.Id == nodeId);
            if (node == null)
            {
                throw new ArgumentException("待移动节点不存在。", nameof(nodeId));
            }

            // 3、只提交布局信息，原有执行关系及数据引用保持不变。
            node.X = x;
            node.Y = y;
        }

        /// <summary>
        /// 添加执行连线，非法操作不改变原有文档。
        /// </summary>
        /// <param name="workflow">目标流程。</param>
        /// <param name="source">前置节点 ID。</param>
        /// <param name="target">后置节点 ID。</param>
        /// <exception cref="InvalidOperationException">原流程无效或新增关系非法。</exception>
        public void Connect(VisionWorkflow workflow, Guid source, Guid target)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、先暂存执行线，再进行完整的编辑态校验。
            var edge = new VisionExecutionConnection { SourceNodeId = source, TargetNodeId = target };
            workflow.ExecutionConnections.Add(edge);
            try { EnsureDraft(workflow); }
            // 3、若新连线非法则回滚，保留原有流程。
            catch { workflow.ExecutionConnections.Remove(edge); throw; }
        }

        /// <summary>
        /// 绑定指定输入端口；重复输入、类型错误或非上游来源均拒绝。
        /// </summary>
        /// <param name="workflow">目标流程。</param>
        /// <param name="source">提供数据的节点 ID。</param>
        /// <param name="outputKey">来源输出端口键。</param>
        /// <param name="target">消费数据的节点 ID。</param>
        /// <param name="inputKey">目标输入端口键。</param>
        /// <exception cref="InvalidOperationException">原流程无效或新绑定非法。</exception>
        public void Bind(VisionWorkflow workflow, Guid source, string outputKey, Guid target, string inputKey)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、构造明确的来源输出与目标输入引用，端口以稳定键标识。
            var binding = new VisionDataBinding
            {
                Source = new VisionPortReference { NodeId = source, PortKey = outputKey },
                Target = new VisionPortReference { NodeId = target, PortKey = inputKey }
            };
            workflow.DataBindings.Add(binding);
            try { EnsureDraft(workflow); }
            // 3、绑定失败时删除候选绑定，避免错误污染工程。
            catch { workflow.DataBindings.Remove(binding); throw; }
        }

        /// <summary>
        /// 解除指定输入的数据引用。未绑定的必需输入在正式运行前由校验器检查。
        /// </summary>
        /// <param name="workflow">目标流程。</param>
        /// <param name="target">目标节点 ID。</param>
        /// <param name="inputKey">待解除的输入端口键。</param>
        public void Unbind(VisionWorkflow workflow, Guid target, string inputKey)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、只解除目标输入绑定，不修改执行线；待后续重新绑定。
            workflow.DataBindings.RemoveAll(b => b.Target.NodeId == target && b.Target.PortKey == inputKey);
        }

        /// <summary>
        /// 删除执行连线；若仍有数据依赖该路径，则拒绝删除，先显式解除相关绑定。
        /// </summary>
        /// <param name="workflow">目标流程。</param>
        /// <param name="source">前置节点 ID。</param>
        /// <param name="target">后置节点 ID。</param>
        /// <exception cref="InvalidOperationException">删除会破坏现有数据依赖。</exception>
        public void Disconnect(VisionWorkflow workflow, Guid source, Guid target)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、定位待删除的执行线；不存在时保持原样。
            var edge = workflow.ExecutionConnections.FirstOrDefault(e => e.SourceNodeId == source && e.TargetNodeId == target);
            if (edge == null) return;
            // 3、记录原始位置并尝试删除，失败时按原顺序恢复。
            var index = workflow.ExecutionConnections.IndexOf(edge);
            workflow.ExecutionConnections.RemoveAt(index);
            try { EnsureDraft(workflow); }
            catch { workflow.ExecutionConnections.Insert(index, edge); throw; }
        }

        /// <summary>
        /// 删除节点及直接关联的连线、绑定和输出；间接依赖冲突时完整回滚。
        /// </summary>
        /// <param name="workflow">目标流程。</param>
        /// <param name="nodeId">待删除节点 ID；不存在则不修改。</param>
        /// <exception cref="InvalidOperationException">剩余流程无法通过草稿校验。</exception>
        public void RemoveNode(VisionWorkflow workflow, Guid nodeId)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、查找节点；不存在时不修改文档。
            var node = workflow.Nodes.FirstOrDefault(n => n.Id == nodeId);
            if (node == null) return;
            // 只修改候选文档的集合；所有剩余结构校验通过后才提交。
            var candidate = new VisionWorkflow
            {
                Id = workflow.Id, Name = workflow.Name,
                Nodes = workflow.Nodes.Where(n => n.Id != nodeId).ToList(),
                ExecutionConnections = workflow.ExecutionConnections.Where(e => e.SourceNodeId != nodeId && e.TargetNodeId != nodeId).ToList(),
                DataBindings = workflow.DataBindings.Where(b => b.Source.NodeId != nodeId && b.Target.NodeId != nodeId).ToList(),
                Outputs = workflow.Outputs.Where(p => p.Value.NodeId != nodeId).ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal)
            };
            // 3、检查剩余节点之间的间接依赖。候选文档有效时才替换原集合。
            EnsureDraft(candidate);
            workflow.Nodes = candidate.Nodes;
            workflow.ExecutionConnections = candidate.ExecutionConnections;
            workflow.DataBindings = candidate.DataBindings;
            workflow.Outputs = candidate.Outputs;
        }

        /// <summary>
        /// 复制节点配置但不复制其连线与运行结果，赋予独立 ID。
        /// </summary>
        /// <param name="workflow">目标流程。</param>
        /// <param name="nodeId">被复制节点 ID。</param>
        /// <param name="x">新节点逻辑横坐标。</param>
        /// <param name="y">新节点逻辑纵坐标。</param>
        /// <returns>已加入流程的独立节点副本。</returns>
        /// <exception cref="InvalidOperationException">原流程无效或源节点不存在。</exception>
        public VisionOperatorNode CopyNode(VisionWorkflow workflow, Guid nodeId, double x, double y)
        {
            // 1、先检查现有编辑文档，避免在错误结构上继续修改。
            EnsureDraft(workflow);
            // 2、根据原类型创建新实例，保留自定义名称和启用状态。
            var source = workflow.Nodes.Single(n => n.Id == nodeId);
            var copy = registry.CreateNode(source.OperatorTypeId, x, y);
            copy.Name = source.Name + " 副本";
            copy.IsEnabled = source.IsEnabled;
            // 3、复制参数值，不共享参数字典，也不复制连接或输出。
            foreach (var p in source.Parameters) copy.Parameters[p.Key] = p.Value;
            workflow.Nodes.Add(copy);
            return copy;
        }

        /// <summary>
        /// 设置命名流程输出。名称必须唯一，已存在的同名输出可显式替换。
        /// 输出必须引用启用节点的真实输出端口，失败时恢复原引用。
        /// </summary>
        /// <param name="workflow">当前编辑流程。</param>
        /// <param name="name">稳定业务输出名称，区分大小写。</param>
        /// <param name="nodeId">提供输出的节点 ID。</param>
        /// <param name="portKey">提供输出的稳定端口键。</param>
        /// <returns>配置实际改变时返回 true。</returns>
        /// <exception cref="ArgumentException">名称为空或包含首尾空白。</exception>
        /// <exception cref="InvalidOperationException">原文档或新引用不合法。</exception>
        public bool SetOutput(VisionWorkflow workflow, string name, Guid nodeId, string portKey)
        {
            // 1、验证原文档与名称，避免无效编辑污染已有流程。
            EnsureDraft(workflow);
            if (string.IsNullOrWhiteSpace(name) || name != name.Trim())
            {
                throw new ArgumentException("输出名称不能为空或包含首尾空白。", nameof(name));
            }

            // 2、记录原引用；完全一致时不发送无意义的变更。
            VisionPortReference previous;
            bool exists = workflow.Outputs.TryGetValue(name, out previous);
            if (exists && previous.NodeId == nodeId && previous.PortKey == portKey)
            {
                return false;
            }

            workflow.Outputs[name] = new VisionPortReference { NodeId = nodeId, PortKey = portKey };
            try
            {
                // 3、统一检查输出端口方向及节点启用状态。
                EnsureDraft(workflow);
            }
            catch
            {
                // 4、校验失败时恢复原引用或清除新增项。
                if (exists)
                {
                    workflow.Outputs[name] = previous;
                }
                else
                {
                    workflow.Outputs.Remove(name);
                }
                throw;
            }

            return true;
        }

        /// <summary>解除命名输出引用，不删除算子或执行关系。</summary>
        /// <param name="workflow">当前流程。</param>
        /// <param name="name">待删除输出的名称。</param>
        /// <returns>存在并删除时返回 true。</returns>
        public bool RemoveOutput(VisionWorkflow workflow, string name)
        {
            EnsureDraft(workflow);
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            return workflow.Outputs.Remove(name);
        }

        /// <summary>
        /// 统一校验编辑态文档；允许暂未绑定的必需输入，但不允许结构或参数错误。
        /// </summary>
        /// <param name="workflow">待校验文档。</param>
        /// <exception cref="InvalidOperationException">存在校验问题，异常消息包含全部问题。</exception>
        private void EnsureDraft(VisionWorkflow workflow)
        {
            var errors = validator.Validate(workflow, false);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }
}
