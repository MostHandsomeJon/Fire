using System;
using System.Linq;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Workflow
{
    /// <summary>画布无关的流程编辑服务；供后续 Presenter 或 WPF 控件调用。</summary>
    public sealed class WorkflowEditor
    {
        private readonly OperatorRegistry registry;
        private readonly WorkflowValidator validator;

        /// <summary>创建编辑服务。调用方在单一 UI 线程管理编辑文档。</summary>
        public WorkflowEditor(OperatorRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            validator = new WorkflowValidator(registry);
        }

        /// <summary>从工具箱添加节点并初始化默认参数；不自动连接其他节点。</summary>
        public VisionOperatorNode AddNode(VisionWorkflow workflow, string typeId, double x, double y)
        {
            EnsureDraft(workflow);
            var node = registry.CreateNode(typeId, x, y);
            workflow.Nodes.Add(node);
            return node;
        }

        /// <summary>添加执行连线，非法操作不改变原有文档。</summary>
        public void Connect(VisionWorkflow workflow, Guid source, Guid target)
        {
            EnsureDraft(workflow);
            var edge = new VisionExecutionConnection { SourceNodeId = source, TargetNodeId = target };
            workflow.ExecutionConnections.Add(edge);
            try { EnsureDraft(workflow); }
            catch { workflow.ExecutionConnections.Remove(edge); throw; }
        }

        /// <summary>绑定指定输入端口；重复输入、类型错误或非上游来源均拒绝。</summary>
        public void Bind(VisionWorkflow workflow, Guid source, string outputKey, Guid target, string inputKey)
        {
            EnsureDraft(workflow);
            var binding = new VisionDataBinding
            {
                Source = new VisionPortReference { NodeId = source, PortKey = outputKey },
                Target = new VisionPortReference { NodeId = target, PortKey = inputKey }
            };
            workflow.DataBindings.Add(binding);
            try { EnsureDraft(workflow); }
            catch { workflow.DataBindings.Remove(binding); throw; }
        }

        /// <summary>解除指定输入的数据引用。未绑定的必需输入在正式运行前由校验器检查。</summary>
        public void Unbind(VisionWorkflow workflow, Guid target, string inputKey)
        {
            EnsureDraft(workflow);
            workflow.DataBindings.RemoveAll(b => b.Target.NodeId == target && b.Target.PortKey == inputKey);
        }

        /// <summary>删除执行连线；若仍有数据依赖该路径，则拒绝删除，先显式解除相关绑定。</summary>
        public void Disconnect(VisionWorkflow workflow, Guid source, Guid target)
        {
            EnsureDraft(workflow);
            var edge = workflow.ExecutionConnections.FirstOrDefault(e => e.SourceNodeId == source && e.TargetNodeId == target);
            if (edge == null) return;
            var index = workflow.ExecutionConnections.IndexOf(edge);
            workflow.ExecutionConnections.RemoveAt(index);
            try { EnsureDraft(workflow); }
            catch { workflow.ExecutionConnections.Insert(index, edge); throw; }
        }

        /// <summary>删除节点及直接关联的连线、绑定和输出；间接依赖冲突时完整回滚。</summary>
        public void RemoveNode(VisionWorkflow workflow, Guid nodeId)
        {
            EnsureDraft(workflow);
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
            EnsureDraft(candidate);
            workflow.Nodes = candidate.Nodes;
            workflow.ExecutionConnections = candidate.ExecutionConnections;
            workflow.DataBindings = candidate.DataBindings;
            workflow.Outputs = candidate.Outputs;
        }

        /// <summary>复制节点配置但不复制其连线与运行结果，赋予独立 ID。</summary>
        public VisionOperatorNode CopyNode(VisionWorkflow workflow, Guid nodeId, double x, double y)
        {
            EnsureDraft(workflow);
            var source = workflow.Nodes.Single(n => n.Id == nodeId);
            var copy = registry.CreateNode(source.OperatorTypeId, x, y);
            copy.Name = source.Name + " 副本";
            copy.IsEnabled = source.IsEnabled;
            foreach (var p in source.Parameters) copy.Parameters[p.Key] = p.Value;
            workflow.Nodes.Add(copy);
            return copy;
        }

        private void EnsureDraft(VisionWorkflow workflow)
        {
            var errors = validator.Validate(workflow, false);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }
}
