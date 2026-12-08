using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Workflow
{
    /// <summary>
    /// 校验流程结构及数据依赖，不调用任何视觉算法或硬件接口。
    /// </summary>
    public sealed class WorkflowValidator
    {
        #region 字段与属性

        /// <summary>
        /// 流程使用的算子注册器，用于解析节点类型及端口、参数定义。
        /// </summary>
        private readonly OperatorRegistry registry;

        #endregion

        /// <summary>
        /// 使用当前工程所支持的算子注册器。
        /// </summary>
        /// <param name="registry">当前工程的算子注册器。</param>
        /// <exception cref="ArgumentNullException">注册器为空。</exception>
        public WorkflowValidator(OperatorRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        /// <summary>
        /// 检查结构、参数、端口及执行关系。编辑时允许尚未绑定的必需输入。
        /// </summary>
        /// <param name="workflow">待检查的流程文档，不会被本方法修改。</param>
        /// <param name="requireComplete">true 检查运行所需输入；false 允许未完成的编辑草稿。</param>
        /// <returns>只读问题列表；空列表表示通过本阶段的结构与参数检查。</returns>
        /// <exception cref="ArgumentNullException">流程为空。</exception>
        public IReadOnlyList<string> Validate(VisionWorkflow workflow, bool requireComplete = true)
        {
            // 1、检查文档及集合是否完整，避免反序列化的空集合造成后续异常。
            if (workflow == null) throw new ArgumentNullException(nameof(workflow));
            var errors = new List<string>();
            if (workflow.Nodes == null || workflow.ExecutionConnections == null || workflow.DataBindings == null || workflow.Outputs == null)
            {
                errors.Add("流程集合不能为空。");
                return errors.AsReadOnly();
            }

            // 2、建立节点及定义索引，同时校验唯一 ID、注册状态、画布坐标及参数。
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

            // 3、建立执行图，只允许有效启用节点之间的单向关系，拒绝自连和重复边。
            var edges = nodes.Keys.ToDictionary(id => id, id => new HashSet<Guid>());
            foreach (var connection in workflow.ExecutionConnections)
            {
                if (connection == null || !Active(nodes, connection.SourceNodeId) || !Active(nodes, connection.TargetNodeId)
                    || connection.SourceNodeId == connection.TargetNodeId)
                { errors.Add("执行线端点无效或节点已禁用。"); continue; }
                if (!edges[connection.SourceNodeId].Add(connection.TargetNodeId)) errors.Add("执行线重复。");
            }
            // 4、执行拓扑检查：无法排出所有启用节点，说明存在循环。
            var ordered = Sort(nodes.Values.Where(n => n.IsEnabled).Select(n => n.Id), edges);
            if (ordered.Count != nodes.Values.Count(n => n.IsEnabled)) errors.Add("执行关系存在循环。");

            // 5、逐条验证数据绑定：先校验端口方向与类型，再检查输入唯一性和执行上游关系。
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
                // 保留原有精确类型判断；诊断同时携带节点与稳定端口键，便于离线编辑定位。
                // 不使用显示名称推断身份，不转换数据类型，也不改变端口接受规则。
                if (source.DataType != target.DataType)
                    errors.Add("端口数据类型不兼容：" + source.DataType + " -> " + target.DataType
                        + "；来源：" + binding.Source.NodeId + "." + binding.Source.PortKey
                        + "；目标：" + binding.Target.NodeId + "." + binding.Target.PortKey);
                // 数据来源必须在执行图上严格位于目标上游，禁止依靠画布位置或节点列表顺序猜测。
                if (binding.Source.NodeId == binding.Target.NodeId || !Reachable(edges, binding.Source.NodeId, binding.Target.NodeId))
                    errors.Add("数据来源不在执行上游。");
            }

            // 6、正式运行时检查启用节点的必需输入；编辑期间可以暂缺。
            if (requireComplete)
            {
                if (!nodes.Values.Any(n => n.IsEnabled)) errors.Add("没有可执行节点。");
                foreach (var pair in definitions.Where(p => nodes[p.Key].IsEnabled))
                    foreach (var port in pair.Value.Inputs.Where(p => p.Required))
                        if (!targets.Contains(Tuple.Create(pair.Key, port.Key)))
                            errors.Add("必需输入未绑定：" + pair.Key + "." + port.Key);
            }
            // 7、检查显式业务输出是否指向启用节点的实际输出端口。
            foreach (var output in workflow.Outputs)
                if (string.IsNullOrWhiteSpace(output.Key) || !ValidRef(output.Value) ||
                    !Active(nodes, output.Value.NodeId) || FindPort(definitions, output.Value, false) == null)
                    errors.Add("流程输出引用无效：" + output.Key);
            return errors.AsReadOnly();
        }

        /// <summary>
        /// 返回确定的拓扑顺序；只有完整有效的流程才可调度。
        /// </summary>
        /// <param name="workflow">已完成配置的流程。</param>
        /// <returns>启用节点的拓扑执行顺序。</returns>
        /// <exception cref="InvalidOperationException">流程校验未通过。</exception>
        public IReadOnlyList<Guid> GetExecutionOrder(VisionWorkflow workflow)
        {
            // 1、仅对完整合法流程生成调度顺序，禁止在无效配置上执行。
            var errors = Validate(workflow);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            // 2、构造仅包含启用节点的执行图，按依赖关系生成顺序。
            var ids = workflow.Nodes.Where(n => n.IsEnabled).Select(n => n.Id).ToList();
            var edges = ids.ToDictionary(id => id, id => new HashSet<Guid>());
            foreach (var connection in workflow.ExecutionConnections) edges[connection.SourceNodeId].Add(connection.TargetNodeId);
            return Sort(ids, edges).AsReadOnly();
        }

        /// <summary>
        /// 检查节点是否存在并处于启用状态。
        /// </summary>
        /// <param name="nodes">按 ID 建立的节点索引。</param>
        /// <param name="id">节点 ID。</param>
        /// <returns>节点存在且启用时为 true。</returns>
        private static bool Active(Dictionary<Guid, VisionOperatorNode> nodes, Guid id)
        {
            VisionOperatorNode node;
            return nodes.TryGetValue(id, out node) && node.IsEnabled;
        }

        /// <summary>
        /// 检查端口引用的基础格式，不解析端口定义。
        /// </summary>
        /// <param name="reference">待检查的引用。</param>
        /// <returns>引用非空、节点 ID 有效且端口键非空时为 true。</returns>
        private static bool ValidRef(VisionPortReference reference)
        { return reference != null && reference.NodeId != Guid.Empty && !string.IsNullOrWhiteSpace(reference.PortKey); }

        /// <summary>
        /// 根据节点及端口键解析指定方向的端口定义。
        /// </summary>
        /// <param name="definitions">节点 ID 到算子定义的索引。</param>
        /// <param name="reference">待解析的端口引用。</param>
        /// <param name="input">true 查输入端口；false 查输出端口。</param>
        /// <returns>找到时返回定义，否则为 null。</returns>
        private static VisionPortDefinition FindPort(Dictionary<Guid, OperatorDefinition> definitions, VisionPortReference reference, bool input)
        {
            OperatorDefinition definition;
            if (!definitions.TryGetValue(reference.NodeId, out definition)) return null;
            return (input ? definition.Inputs : definition.Outputs).FirstOrDefault(p => p.Key == reference.PortKey);
        }

        /// <summary>
        /// 沿执行关系搜索目标节点，验证数据提供者是否位于目标上游。
        /// </summary>
        /// <param name="edges">执行图邻接表。</param>
        /// <param name="start">起始节点。</param>
        /// <param name="target">目标节点。</param>
        /// <returns>可到达目标时为 true。</returns>
        private static bool Reachable(Dictionary<Guid, HashSet<Guid>> edges, Guid start, Guid target)
        {
            // 1、使用栈执行深度优先搜索，已访问集合避免环导致重复遍历。
            var visited = new HashSet<Guid>();
            var pending = new Stack<Guid>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                var id = pending.Pop();
                // 2、每个节点只访问一次；找到目标即可返回。
                if (!visited.Add(id)) continue;
                if (id == target) return true;
                foreach (var next in edges[id]) pending.Push(next);
            }
            return false;
        }

        /// <summary>
        /// 使用入度法执行拓扑排序；若图存在环，则仅返回可排出的节点。
        /// </summary>
        /// <param name="ids">参与执行的节点，原始顺序用于同级节点排序。</param>
        /// <param name="edges">已校验端点的执行图邻接表。</param>
        /// <returns>当前能够排出的执行节点序列。</returns>
        private static List<Guid> Sort(IEnumerable<Guid> ids, Dictionary<Guid, HashSet<Guid>> edges)
        {
            // 同级节点采用原始节点列表顺序作为稳定调度顺序，第一版不启用并行执行。
            var remaining = ids.ToList();
            // 1、计算每个节点的入度，即尚未完成的前置节点数量。
            var counts = remaining.ToDictionary(id => id, id => 0);
            foreach (var id in remaining)
                foreach (var next in edges[id]) counts[next]++;
            // 2、依次取出入度为零的节点，更新其后续节点入度。
            var result = new List<Guid>();
            while (remaining.Count > 0)
            {
                // 使用独立的候选节点变量名，避免与下方选中节点的局部变量 id 发生作用域冲突。
                int index = remaining.FindIndex(candidateId => counts[candidateId] == 0);
                // 3、没有可执行节点但仍有剩余节点时停止，由上层识别循环。
                if (index < 0) break;
                var id = remaining[index];
                remaining.RemoveAt(index);
                result.Add(id);
                foreach (var next in edges[id]) counts[next]--;
            }
            return result;
        }
    }
}
