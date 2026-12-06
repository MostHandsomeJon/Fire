using System;
using System.Linq;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Workflow
{
    /// <summary>
    /// 参数编辑会话服务。集中负责创建草稿、校验、冲突检测及整体应用。
    /// 应用成功仅修改参数字典，不改变布局、连接和任何设备状态。
    /// </summary>
    public sealed class ParameterApplyService
    {
        #region 字段与属性

        /// <summary>编辑会话使用的算子注册器。</summary>
        private readonly OperatorRegistry _registry;

        /// <summary>统一流程结构校验器。</summary>
        private readonly WorkflowValidator _validator;

        #endregion

        #region 构造函数

        /// <summary>使用当前工程的算子注册器创建服务。</summary>
        /// <param name="registry">算子注册器。</param>
        /// <exception cref="ArgumentNullException">注册器为空。</exception>
        public ParameterApplyService(OperatorRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _validator = new WorkflowValidator(registry);
        }

        #endregion

        #region 公共方法

        /// <summary>定位当前节点，并从已校验的工程参数创建编辑草稿。</summary>
        /// <param name="workflow">当前工程流程。</param>
        /// <param name="nodeId">待编辑的节点标识。</param>
        /// <returns>与工程参数隔离的草稿。</returns>
        /// <exception cref="InvalidOperationException">流程不合法、节点不存在或算子未注册。</exception>
        public OperatorEditDraft CreateDraft(VisionWorkflow workflow, Guid nodeId)
        {
            // 1、允许必需输入暂未绑定，但原工程结构和参数必须合法。
            EnsureValid(workflow);
            VisionOperatorNode node = workflow.Nodes.FirstOrDefault(n => n.Id == nodeId);
            OperatorDefinition definition;
            if (node == null || !_registry.TryGet(node.OperatorTypeId, out definition))
            {
                throw new InvalidOperationException("目标节点不存在或算子未注册。");
            }

            // 2、复制原参数，而不是让控件直接持有节点字典。
            return new OperatorEditDraft(workflow, node, definition);
        }

        /// <summary>
        /// 应用草稿。只有目标仍存在、基线未变化且所有参数合法时才整体替换。
        /// 校验失败时保留原参数字典；成功后刷新草稿基线。
        /// </summary>
        /// <param name="workflow">当前工程流程。</param>
        /// <param name="draft">待提交草稿。</param>
        /// <returns>参数实际发生变化并成功提交时返回 true；无变化时返回 false。</returns>
        /// <exception cref="ArgumentNullException">草稿为空。</exception>
        /// <exception cref="InvalidOperationException">工程、目标、基线或参数校验失败。</exception>
        public bool Apply(VisionWorkflow workflow, OperatorEditDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            // 1、核对编辑会话及节点身份，拒绝跨工程、删除节点或类型变更后的旧草稿。
            EnsureValid(workflow);
            VisionOperatorNode node = workflow.Nodes.FirstOrDefault(n => n.Id == draft.NodeId);
            OperatorDefinition definition;
            if (!ReferenceEquals(workflow, draft.Workflow) || !ReferenceEquals(node, draft.Node) ||
                node == null || !_registry.TryGet(node.OperatorTypeId, out definition) ||
                !ReferenceEquals(definition, draft.Definition))
            {
                throw new InvalidOperationException("编辑目标已变化，请重新打开参数窗口。");
            }

            // 2、检查基线，防止两个编辑会话相互覆盖已应用的参数。
            if (!draft.MatchesCurrent())
            {
                throw new InvalidOperationException("节点参数已被其他编辑操作修改，请重新打开参数窗口。");
            }

            var issues = draft.Validate();
            if (issues.Count != 0)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine, issues));
            }

            if (!draft.HasChanges)
            {
                return false;
            }

            // 3、一次性替换独立参数字典，并执行统一流程校验。
            //    调用方须在单一 UI 线程提交，不允许其他线程并发编辑文档。
            var original = node.Parameters;
            node.Parameters = draft.CreateCandidate();
            try
            {
                EnsureValid(workflow);
            }
            catch
            {
                // 4、任何校验异常均恢复原字典，草稿仍可继续修正。
                node.Parameters = original;
                throw;
            }

            // 5、成功后才更新基线；后续修改不会影响本次提交。
            draft.Accept();
            return true;
        }

        #endregion

        #region 私有方法

        /// <summary>检查编辑态流程，集中转换为可供界面展示的错误。</summary>
        /// <param name="workflow">待检查流程。</param>
        /// <exception cref="InvalidOperationException">流程存在结构或参数问题。</exception>
        private void EnsureValid(VisionWorkflow workflow)
        {
            var issues = _validator.Validate(workflow, false);
            if (issues.Count != 0)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine, issues));
            }
        }

        #endregion
    }
}
