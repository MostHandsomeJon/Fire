using System;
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
    /// 可嵌入工程窗口的视觉编辑工作区。
    /// 组织工具箱、画布、节点详情及操作状态，不负责工程保存或实际视觉执行。
    /// </summary>
    public sealed partial class VisionEditorControl : UserControl
    {
        #region 字段与属性

        /// <summary>当前编辑文档。</summary>
        private VisionWorkflow workflow;

        /// <summary>当前算子定义来源。</summary>
        private OperatorRegistry registry;

        /// <summary>当前工作区的编辑器工厂注册器，由宿主在打开编辑窗口前登记专用控件。</summary>
        private readonly OperatorEditorRegistry _editorRegistry = new OperatorEditorRegistry();

        /// <summary>外部订阅此事件更新工程未保存状态。</summary>
        public event EventHandler WorkflowChanged;

        #endregion

        #region 构造函数

        /// <summary>初始化工具栏、三栏工作区及底部状态栏。</summary>
        public VisionEditorControl()
        {
            // 1、由设计器创建命名控件及三栏布局，运行逻辑不再构建界面。
            InitializeComponent();
            Font = FireflyTheme.UiFont;

            // 2、工具栏事件只委托给画布及编辑服务。
            connectButton.Click += delegate { canvas.BeginConnection(); };
            disconnectButton.Click += delegate { DisconnectSelected(); };
            bindingButton.Click += delegate { EditInputBinding(); };
            parameterButton.Click += delegate { EditParameters(); };
            canvas.NodeEditRequested += delegate { EditParameters(); };
            copyButton.Click += delegate { canvas.CopySelected(); };
            deleteButton.Click += delegate { canvas.DeleteSelected(); };
            resetButton.Click += delegate { canvas.ResetViewport(); };
            validateButton.Click += delegate { ValidateWorkflow(); };
            outputButton.Click += delegate { EditOutputs(); };
            offlineButton.Click += delegate
            {
                // 调试窗口只运行独立标量示例，不读取当前工程。
                using (var form = new VisionExecutionForm())
                {
                    form.ShowDialog(this);
                }
            };

            // 4、画布负责交互，宿主只刷新节点详情及未保存通知。
            canvas.SelectionChanged += delegate { RefreshDetails(); };
            canvas.WorkflowChanged += delegate
            {
                RefreshDetails();
                WorkflowChanged?.Invoke(this, EventArgs.Empty);
            };
            canvas.MessageChanged += delegate(object sender, VisionCanvasMessageEventArgs e)
            {
                status.Text = e.Message;
                status.ForeColor = e.IsError ? Color.LightSalmon : FireflyTheme.Text;
            };
        }

        #endregion

        #region 公共方法

        /// <summary>注册专用编辑器工厂，不改变算子定义或工程数据。</summary>
        /// <param name="editorKey">算子定义中的编辑器键。</param>
        /// <param name="factory">新建专用控件的工厂。</param>
        public void RegisterParameterEditor(string editorKey, Func<Control> factory)
        {
            _editorRegistry.Register(editorKey, factory);
        }

        /// <summary>绑定工程持有的流程和算子定义，复用同一文档而非另建一份节点列表。</summary>
        /// <param name="document">目标流程。</param>
        /// <param name="definitions">算子注册器。</param>
        public void BindWorkflow(VisionWorkflow document, OperatorRegistry definitions)
        {
            // 1、先让画布完成校验，失败时保留原宿主文档。
            canvas.BindWorkflow(document, definitions);

            // 2、同步宿主与工具箱的引用，最后刷新详情。
            workflow = document;
            registry = definitions;
            toolbox.BindRegistry(definitions);
            RefreshDetails();
        }

        #endregion

        #region 私有方法

        /// <summary>根据选中节点的稳定 ID 显示定义、参数和绑定关系。</summary>
        private void RefreshDetails()
        {
            // 1、未选择节点或文档尚未绑定时，清空历史详情。
            VisionOperatorNode node = workflow == null ? null : workflow.Nodes.FirstOrDefault(n => n.Id == canvas.SelectedNodeId);
            OperatorDefinition definition;
            if (node == null || registry == null || !registry.TryGet(node.OperatorTypeId, out definition))
            {
                details.Text = "请选择一个节点。";
                return;
            }

            // 2、显示参数与端口定义；不在本阶段提供未经校验的直接编辑。
            var lines = new System.Collections.Generic.List<string>
            {
                node.Name, node.OperatorTypeId, "位置：" + node.X.ToString("0.##") + ", " + node.Y.ToString("0.##"),
                "", "参数"
            };
            lines.AddRange(definition.Parameters.Select(p => p.Name + " = " + node.Parameters[p.Key] + " " + p.Unit));
            lines.Add("");
            lines.Add("输入端口");
            lines.AddRange(definition.Inputs.Select(p =>
            {
                VisionDataBinding binding = workflow.DataBindings.FirstOrDefault(b => b.Target.NodeId == node.Id && b.Target.PortKey == p.Key);
                return p.Name + " [" + p.DataType + "] " + (binding == null ? "未绑定" :
                    "← " + workflow.Nodes.Single(n => n.Id == binding.Source.NodeId).Name + "." + binding.Source.PortKey);
            }));
            lines.Add("");
            lines.Add("输出端口");
            lines.AddRange(definition.Outputs.Select(p => p.Name + " [" + p.DataType + "]"));
            details.Lines = lines.ToArray();
        }

        /// <summary>打开当前节点的参数编辑窗口，每次应用成功即刷新宿主状态。</summary>
        private void EditParameters()
        {
            // 1、检查实际选中节点及定义，不对空白区域打开参数窗。
            VisionOperatorNode node = workflow == null ? null : workflow.Nodes.FirstOrDefault(n => n.Id == canvas.SelectedNodeId);
            if (node == null || registry == null)
            {
                ShowStatus("请先选择待配置的算子。", true);
                return;
            }

            // 2、模态参数窗口限定当前编辑会话；成功应用才通知工程变化。
            try
            {
                using (OperatorEditorForm form = new OperatorEditorForm(workflow, new ParameterApplyService(registry), node.Id, _editorRegistry))
                {
                    form.ParametersApplied += delegate
                    {
                        RefreshDetails();
                        canvas.Invalidate();
                        WorkflowChanged?.Invoke(this, EventArgs.Empty);
                        ShowStatus("算子参数已应用。", false);
                    };
                    form.ShowDialog(this);
                }
            }
            catch (InvalidOperationException ex)
            {
                ShowStatus(ex.Message, true);
            }
        }

        /// <summary>
        /// 对当前选中节点的输入端口建立或解除数据引用。
        /// 执行顺序仍由执行线决定；数据绑定不隐式创建执行线。
        /// </summary>
        private void EditInputBinding()
        {
            // 1、定位当前选中节点及其算子定义，不以显示名称识别端口。
            VisionOperatorNode target = workflow == null ? null : workflow.Nodes.FirstOrDefault(n => n.Id == canvas.SelectedNodeId);
            OperatorDefinition definition;
            if (target == null || registry == null || !registry.TryGet(target.OperatorTypeId, out definition))
            {
                ShowStatus("请先选择目标节点。", true);
                return;
            }

            if (!target.IsEnabled || definition.Inputs.Count == 0)
            {
                ShowStatus("当前节点没有可编辑的输入端口。", true);
                return;
            }

            // 2、弹出绑定选择窗，仅列出类型一致且可通过执行图到达目标的上游节点。
            using (VisionInputBindingForm form = new VisionInputBindingForm(workflow, registry, target.Id))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
            }

            // 3、选择窗通过编辑服务提交；只在确认成功之后通知工程状态变化。
            RefreshDetails();
            canvas.Invalidate();
            WorkflowChanged?.Invoke(this, EventArgs.Empty);
            ShowStatus("输入绑定已修改。", false);
        }

        /// <summary>
        /// 列出当前选中节点的入站与出站执行线，选择后由画布调用统一校验服务删除。
        /// </summary>
        private void DisconnectSelected()
        {
            // 1、没有选中节点或相关执行线时不打开空白选择窗。
            if (workflow == null || canvas.SelectedNodeId == Guid.Empty)
            {
                ShowStatus("请先选择执行线关联节点。", true);
                return;
            }

            var edges = workflow.ExecutionConnections.Where(e => e.SourceNodeId == canvas.SelectedNodeId ||
                e.TargetNodeId == canvas.SelectedNodeId).ToList();
            if (edges.Count == 0)
            {
                ShowStatus("选中节点没有执行线。", true);
                return;
            }

            // 2、将待选执行线交给独立的设计器窗体；选择窗只返回索引，不修改文档。
            using (VisionDisconnectForm dialog = new VisionDisconnectForm())
            {
                foreach (VisionExecutionConnection edge in edges)
                {
                    VisionOperatorNode a = workflow.Nodes.Single(n => n.Id == edge.SourceNodeId);
                    VisionOperatorNode b = workflow.Nodes.Single(n => n.Id == edge.TargetNodeId);
                    dialog.AddChoice(a.Name + " [" + a.Id.ToString("N").Substring(0, 8) + "] → " +
                        b.Name + " [" + b.Id.ToString("N").Substring(0, 8) + "]");
                }

                // 3、仍由画布提交删除，保留原有依赖校验及回滚机制。
                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.SelectedIndex >= 0)
                {
                    VisionExecutionConnection edge = edges[dialog.SelectedIndex];
                    canvas.Disconnect(edge.SourceNodeId, edge.TargetNodeId);
                }
            }
        }

        /// <summary>更新编辑工作区状态栏，不弹出额外窗口。</summary>
        /// <param name="message">状态说明。</param>
        /// <param name="isError">是否为错误。</param>
        private void ShowStatus(string message, bool isError)
        {
            status.Text = message;
            status.ForeColor = isError ? Color.LightSalmon : FireflyTheme.Text;
        }

        /// <summary>打开流程输出选择窗，关闭后同步已应用的配置变化。</summary>
        private void EditOutputs()
        {
            if (workflow == null || registry == null)
            {
                ShowStatus("尚未绑定流程。", true);
                return;
            }

            // 1、输出选择窗仅编辑命名引用，模态显示期间禁止并发编辑。
            using (OperatorOutputSelector form = new OperatorOutputSelector(workflow, registry))
            {
                form.ShowDialog(this);
                // 2、已应用的输出不因关闭窗口而撤销。
                if (form.HasChanges)
                {
                    RefreshDetails();
                    WorkflowChanged?.Invoke(this, EventArgs.Empty);
                    ShowStatus("流程输出已修改。", false);
                }
            }
        }

        /// <summary>检查流程完整性，只显示问题，不执行算子。</summary>
        private void ValidateWorkflow()
        {
            if (workflow == null || registry == null)
            {
                status.Text = "尚未绑定流程。";
                return;
            }

            // 编辑态允许输入缺失，点击检查时采用正式运行所需的完整校验。
            var issues = new WorkflowValidator(registry).Validate(workflow);
            status.ForeColor = issues.Count == 0 ? FireflyTheme.Text : Color.LightSalmon;
            status.Text = issues.Count == 0 ? "流程结构及必需输入检查通过。" :
                "共 " + issues.Count + " 项问题：" + issues[0];
            if (issues.Count != 0)
            {
                MessageBox.Show(this, string.Join(Environment.NewLine, issues), "流程检查",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        #endregion
    }
}
