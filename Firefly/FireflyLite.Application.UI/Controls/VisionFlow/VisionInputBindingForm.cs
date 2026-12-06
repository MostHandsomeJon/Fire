using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 输入数据来源选择窗。仅编辑一个输入端口的绑定关系，不执行算子。
    /// 已绑定的输入需要先解除，避免失败时丢失原有配置。
    /// </summary>
    internal sealed partial class VisionInputBindingForm : Form
    {
        #region 字段与属性

        /// <summary>当前 UI 线程持有的流程文档。</summary>
        private readonly VisionWorkflow _workflow;

        /// <summary>算子定义注册器。</summary>
        private readonly OperatorRegistry _registry;

        /// <summary>目标节点的稳定 ID。</summary>
        private readonly Guid _targetId;

        /// <summary>统一流程编辑服务。</summary>
        private readonly WorkflowEditor _editor;

        /// <summary>目标输入端口列表，与下拉框索引对应。</summary>
        private readonly IReadOnlyList<VisionPortDefinition> _inputs;

        /// <summary>兼容的上游输出端口，与来源列表索引对应。</summary>
        private readonly List<VisionPortReference> _sources = new List<VisionPortReference>();

        #endregion

        #region 构造函数

        /// <summary>供 WinForms 设计器创建空白窗体，不加载任何流程或端口。</summary>
        public VisionInputBindingForm()
        {
            InitializeComponent();
            Font = FireflyTheme.UiFont;
        }

        /// <summary>创建选择窗并加载目标节点的输入端口。</summary>
        /// <param name="workflow">当前编辑流程。</param>
        /// <param name="registry">算子定义来源。</param>
        /// <param name="targetId">目标节点 ID。</param>
        public VisionInputBindingForm(VisionWorkflow workflow, OperatorRegistry registry, Guid targetId)
            : this()
        {
            // 1、固定目标及其定义，窗口显示期间宿主使用模态方式阻止其他编辑。
            _workflow = workflow ?? throw new ArgumentNullException(nameof(workflow));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _targetId = targetId;
            _editor = new WorkflowEditor(registry);
            VisionOperatorNode target = workflow.Nodes.Single(n => n.Id == targetId);
            OperatorDefinition definition;
            if (!registry.TryGet(target.OperatorTypeId, out definition))
            {
                throw new InvalidOperationException("目标节点类型未注册。");
            }

            _inputs = definition.Inputs;

            // 2、设计器已创建控件；这里只绑定实际输入端口。
            Text = "输入数据绑定 · " + target.Name;
            foreach (VisionPortDefinition input in _inputs)
            {
                _inputBox.Items.Add(input.Name + " [" + input.DataType + "]");
            }

            // 3、只有明确点击绑定或解除按钮才会修改流程。
            _inputBox.SelectedIndexChanged += delegate { RefreshSources(); };
            _sourceBox.SelectedIndexChanged += delegate
            {
                _bindButton.Enabled = _sourceBox.Enabled && _sourceBox.SelectedIndex >= 0;
            };
            _bindButton.Click += delegate { ApplyBinding(false); };
            _unbindButton.Click += delegate { ApplyBinding(true); };
            if (_inputs.Count > 0)
            {
                _inputBox.SelectedIndex = 0;
            }
            else
            {
                RefreshSources();
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 根据目标输入刷新候选列表；只允许启用、类型相同且位于执行上游的输出。
        /// </summary>
        private void RefreshSources()
        {
            // 1、清理上一输入的候选，防止选择索引对应旧端口。
            _sourceBox.Items.Clear();
            _sources.Clear();
            _bindButton.Enabled = false;
            _unbindButton.Enabled = false;
            _sourceBox.Enabled = false;
            if (_inputBox.SelectedIndex < 0)
            {
                _status.Text = "没有可绑定输入。";
                return;
            }

            VisionPortDefinition input = _inputs[_inputBox.SelectedIndex];
            VisionDataBinding existing = _workflow.DataBindings.FirstOrDefault(b =>
                b.Target.NodeId == _targetId && b.Target.PortKey == input.Key);
            if (existing != null)
            {
                _unbindButton.Enabled = true;
                VisionOperatorNode source = _workflow.Nodes.Single(n => n.Id == existing.Source.NodeId);
                _status.Text = "当前来源：" + source.Name + "." + existing.Source.PortKey + "。更换来源前请先解除绑定。";
                return;
            }

            // 2、沿执行线逆向遍历目标的所有前置节点，排除无执行依赖的同类型端口。
            HashSet<Guid> ancestors = GetAncestors();
            foreach (VisionOperatorNode node in _workflow.Nodes.Where(n => n.IsEnabled && ancestors.Contains(n.Id)))
            {
                OperatorDefinition definition;
                if (!_registry.TryGet(node.OperatorTypeId, out definition))
                {
                    continue;
                }

                foreach (VisionPortDefinition output in definition.Outputs.Where(p => p.DataType == input.DataType))
                {
                    _sources.Add(new VisionPortReference { NodeId = node.Id, PortKey = output.Key });
                    _sourceBox.Items.Add(node.Name + " [" + node.Id.ToString("N").Substring(0, 8) + "] / " + output.Name);
                }
            }

            // 3、无候选时提示先建立执行关系或确认类型，而不是创建隐式连接。
            _sourceBox.Enabled = _sources.Count > 0;
            _status.Text = _sources.Count == 0
                ? "没有兼容的上游输出，请检查执行线及数据类型。"
                : "请选择一个上游输出端口。";
        }

        /// <summary>从目标节点沿执行图逆向查找所有前置节点。</summary>
        /// <returns>不包含目标节点自身的前置节点 ID 集合。</returns>
        private HashSet<Guid> GetAncestors()
        {
            // 使用访问集合避免重复遍历分支；即使异常图中存在环也能结束。
            HashSet<Guid> visited = new HashSet<Guid> { _targetId };
            Stack<Guid> pending = new Stack<Guid>();
            pending.Push(_targetId);
            while (pending.Count > 0)
            {
                Guid id = pending.Pop();
                foreach (VisionExecutionConnection edge in _workflow.ExecutionConnections.Where(e => e.TargetNodeId == id))
                {
                    if (visited.Add(edge.SourceNodeId))
                    {
                        pending.Push(edge.SourceNodeId);
                    }
                }
            }

            visited.Remove(_targetId);
            return visited;
        }

        /// <summary>提交或解除当前输入的绑定；错误时保持窗口及原有配置。</summary>
        /// <param name="remove">true 解除当前绑定，false 新建绑定。</param>
        private void ApplyBinding(bool remove)
        {
            // 1、确认选择有效；所有最终合法性检查由统一编辑服务完成。
            if (_inputBox.SelectedIndex < 0 || (!remove && _sourceBox.SelectedIndex < 0))
            {
                return;
            }

            string key = _inputs[_inputBox.SelectedIndex].Key;
            try
            {
                if (remove)
                {
                    _editor.Unbind(_workflow, _targetId, key);
                }
                else
                {
                    VisionPortReference source = _sources[_sourceBox.SelectedIndex];
                    _editor.Bind(_workflow, source.NodeId, source.PortKey, _targetId, key);
                }
            }
            catch (InvalidOperationException ex)
            {
                _status.Text = ex.Message;
                return;
            }
            catch (ArgumentException ex)
            {
                _status.Text = ex.Message;
                return;
            }

            // 2、成功后才返回 OK，宿主据此发送文档变更通知。
            DialogResult = DialogResult.OK;
            Close();
        }

        #endregion
    }
}
