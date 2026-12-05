using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Workflow
{
    /// <summary>校验流程结构及数据依赖，不调用任何视觉算法或硬件接口。</summary>
    public sealed class WorkflowValidator
    {
        private readonly OperatorRegistry registry;

        /// <summary>使用当前工程所支持的算子注册器。</summary>
        public WorkflowValidator(OperatorRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        /// <summary>检查结构、参数、端口及执行关系。编辑时允许尚未绑定的必需输入。</summary>
        public IReadOnlyList<string> Validate(VisionWorkflow workflow, bool requireComplete = true)
        {
            if (workflow == null) throw new ArgumentNullException(nameof(workflow));
            var errors = new List<string>();
            if (workflow.Nodes == null || workflow.ExecutionConnections == null || workflow.DataBindings == null || workflow.Outputs == null)
            {
                errors.Add("流程集合不能为空。");
                return errors.AsReadOnly();
            }

            var nodes = new Dictionary<Guid, VisionOperatorNode>();
            var definitions = new Dictionary<Guid, OperatorDefinition>();
            foreach (var node in workflow.Nodes)
            {
                if (node == null || node.Id == Guid.Empty || nodes.ContainsKey(node.Id))
                { errors.Add("存在空节点、空 ID 或重复节点 ID。"); continue; }
                nodes.Add(node.Id, node);
                OperatorDefinition definition;
                if (!registry.TryGet(node.OperatorTypeId, out definition))
                { errors.Add("未注册算子：" + node.OperatorTypeId); continue; }
                definitions.Add(node.Id, definition);
                if (double.IsNaN(node.X) || double.IsInfinity(node.X) || double.IsNaN(node.Y) || double.IsInfinity(node.Y))
                    errors.Add("节点坐标无效：" + node.Id);
                if (node.Parameters == null) { errors.Add("节点参数集合为空：" + node.Id); continue; }
                foreach (var parameter in definition.Parameters)
                {
                    string value;
                    if (!node.Parameters.TryGetValue(parameter.Key, out value) || !parameter.IsValid(value))
                        errors.Add("参数无效：" + node.Id + "." + parameter.Key);
                }
                foreach (var key in node.Parameters.Keys)
                    if (!definition.Parameters.Any(p => p.Key == key)) errors.Add("未知参数：" + node.Id + "." + key);
            }

            var edges = nodes.Keys.ToDictionary(id => id, id => new HashSet<Guid>());
            foreach (var connection in workflow.ExecutionConnections)
            {
                if (connection == null || !Active(nodes, connection.SourceNodeId) || !Active(nodes, connection.TargetNodeId)
                    || connection.SourceNodeId == connection.TargetNodeId)
                { errors.Add("执行线端点无效或节点已禁用。"); continue; }
                if (!edges[connection.SourceNodeId].Add(connection.TargetNodeId)) errors.Add("执行线重复。");
            }
            var ordered = Sort(nodes.Values.Where(n => n.IsEnabled).Select(n => n.Id), edges);
            if (ordered.Count != nodes.Values.Count(n => n.IsEnabled)) errors.Add("执行关系存在循环。");

            var targets = new HashSet<Tuple<Guid, string>>();
            foreach (var binding in workflow.DataBindings)
            {
                if (binding == null || !ValidRef(binding.Source) || !ValidRef(binding.Target)
                    || !Active(nodes, binding.Source.NodeId) || !Active(nodes, binding.Target.NodeId))
                { errors.Add("数据绑定端点无效或节点已禁用。"); continue; }
                var source = FindPort(definitions, binding.Source, false);
                var target = FindPort(definitions, binding.Target, true);
                if (source == null || target == null) { errors.Add("数据端口不存在或方向错误。"); continue; }
                if (!targets.Add(Tuple.Create(binding.Target.NodeId, binding.Target.PortKey)))
                    errors.Add("同一输入端口只能绑定一个来源。");
                if (source.DataType != target.DataType) errors.Add("端口数据类型不兼容：" + source.DataType + " -> " + target.DataType);
                // 数据来源必须在执行图上严格位于目标上游，禁止依靠画布位置或节点列表顺序猜测。
                if (binding.Source.NodeId == binding.Target.NodeId || !Reachable(edges, binding.Source.NodeId, binding.Target.NodeId))
                    errors.Add("数据来源不在执行上游。");
            }

            if (requireComplete)
            {
                if (!nodes.Values.Any(n => n.IsEnabled)) errors.Add("没有可执行节点。");
                foreach (var pair in definitions.Where(p => nodes[p.Key].IsEnabled))
                    foreach (var port in pair.Value.Inputs.Where(p => p.Required))
                        if (!targets.Contains(Tuple.Create(pair.Key, port.Key)))
                            errors.Add("必需输入未绑定：" + pair.Key + "." + port.Key);
            }
            foreach (var output in workflow.Outputs)
                if (string.IsNullOrWhiteSpace(output.Key) || !ValidRef(output.Value) ||
                    !Active(nodes, output.Value.NodeId) || FindPort(definitions, output.Value, false) == null)
                    errors.Add("流程输出引用无效：" + output.Key);
            return errors.AsReadOnly();
        }

        /// <summary>返回确定的拓扑顺序；只有完整有效的流程才可调度。</summary>
        public IReadOnlyList<Guid> GetExecutionOrder(VisionWorkflow workflow)
        {
            var errors = Validate(workflow);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            var ids = workflow.Nodes.Where(n => n.IsEnabled).Select(n => n.Id).ToList();
            var edges = ids.ToDictionary(id => id, id => new HashSet<Guid>());
            foreach (var connection in workflow.ExecutionConnections) edges[connection.SourceNodeId].Add(connection.TargetNodeId);
            return Sort(ids, edges).AsReadOnly();
        }

        private static bool Active(Dictionary<Guid, VisionOperatorNode> nodes, Guid id)
        {
            VisionOperatorNode node;
            return nodes.TryGetValue(id, out node) && node.IsEnabled;
        }

        private static bool ValidRef(VisionPortReference reference)
        { return reference != null && reference.NodeId != Guid.Empty && !string.IsNullOrWhiteSpace(reference.PortKey); }

        private static VisionPortDefinition FindPort(Dictionary<Guid, OperatorDefinition> definitions, VisionPortReference reference, bool input)
        {
            OperatorDefinition definition;
            if (!definitions.TryGetValue(reference.NodeId, out definition)) return null;
            return (input ? definition.Inputs : definition.Outputs).FirstOrDefault(p => p.Key == reference.PortKey);
        }

        private static bool Reachable(Dictionary<Guid, HashSet<Guid>> edges, Guid start, Guid target)
        {
            var visited = new HashSet<Guid>();
            var pending = new Stack<Guid>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                var id = pending.Pop();
                if (!visited.Add(id)) continue;
                if (id == target) return true;
                foreach (var next in edges[id]) pending.Push(next);
            }
            return false;
        }

        private static List<Guid> Sort(IEnumerable<Guid> ids, Dictionary<Guid, HashSet<Guid>> edges)
        {
            // 同级节点采用原始节点列表顺序作为稳定调度顺序，第一版不启用并行执行。
            var remaining = ids.ToList();
            var counts = remaining.ToDictionary(id => id, id => 0);
            foreach (var id in remaining)
                foreach (var next in edges[id]) counts[next]++;
            var result = new List<Guid>();
            while (remaining.Count > 0)
            {
                int index = remaining.FindIndex(id => counts[id] == 0);
                if (index < 0) break;
                var id = remaining[index]; remaining.RemoveAt(index); result.Add(id);
                foreach (var next in edges[id]) counts[next]--;
            }
            return result;
        }
    }
}
