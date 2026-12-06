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
    public sealed class VisionEditorControl : UserControl
    {
        #region 字段与属性

        /// <summary>左侧算子分类和搜索工具箱。</summary>
        private readonly OperatorToolboxControl toolbox = new OperatorToolboxControl();

        /// <summary>中央流程编辑画布。</summary>
        private readonly VisionFlowCanvas canvas = new VisionFlowCanvas();

        /// <summary>右侧当前节点的只读信息区；参数编辑将在下一阶段实现。</summary>
        private readonly TextBox details = new TextBox();

        /// <summary>底部交互状态和校验信息。</summary>
        private readonly Label status = new Label();

        /// <summary>当前编辑文档。</summary>
        private VisionWorkflow workflow;

        /// <summary>当前算子定义来源。</summary>
        private OperatorRegistry registry;

        /// <summary>外部订阅此事件更新工程未保存状态。</summary>
        public event EventHandler WorkflowChanged;

        #endregion

        #region 构造函数

        /// <summary>初始化工具栏、三栏工作区及底部状态栏。</summary>
        public VisionEditorControl()
        {
            // 1、工作区沿用现有深色主题，使用固定侧栏与可伸缩中央画布。
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3,
                Padding = new Padding(4)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 205f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));

            // 2、工具栏只调用画布或校验服务，不直接改写节点集合。
            FlowLayoutPanel toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                AutoScroll = true
            };
            toolbar.Controls.Add(CreateButton("连接节点", canvas.BeginConnection));
            toolbar.Controls.Add(CreateButton("断开执行线", DisconnectSelected));
            toolbar.Controls.Add(CreateButton("输入绑定", EditInputBinding));
            toolbar.Controls.Add(CreateButton("复制节点", canvas.CopySelected));
            toolbar.Controls.Add(CreateButton("删除节点", canvas.DeleteSelected));
            toolbar.Controls.Add(CreateButton("复位视口", canvas.ResetViewport));
            toolbar.Controls.Add(CreateButton("检查流程", ValidateWorkflow));
            layout.Controls.Add(toolbar, 0, 0);
            layout.SetColumnSpan(toolbar, 3);

            // 3、右侧仅显示定义、参数及关系，不允许直接通过文本绕过模型校验。
            toolbox.Dock = DockStyle.Fill;
            canvas.Dock = DockStyle.Fill;
            details.Dock = DockStyle.Fill;
            details.Multiline = true;
            details.ReadOnly = true;
            details.ScrollBars = ScrollBars.Vertical;
            details.BackColor = FireflyTheme.PrimaryButton;
            details.ForeColor = ForeColor;
            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.AutoEllipsis = true;
            status.Text = "拖入算子；左键移动，中键平移，滚轮缩放。";
            layout.Controls.Add(toolbox, 0, 1);
            layout.Controls.Add(canvas, 1, 1);
            layout.Controls.Add(details, 2, 1);
            layout.Controls.Add(status, 0, 2);
            layout.SetColumnSpan(status, 3);
            Controls.Add(layout);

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

        /// <summary>创建统一样式的工具栏按钮。</summary>
        /// <param name="text">按钮标题。</param>
        /// <param name="action">点击后执行的操作。</param>
        /// <returns>可加入工具栏的按钮。</returns>
        private static Button CreateButton(string text, Action action)
        {
            Button button = new Button
            {
                Text = text,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = FireflyTheme.PrimaryButton,
                ForeColor = FireflyTheme.Text
            };
            button.FlatAppearance.BorderColor = FireflyTheme.Border;
            button.Click += delegate { action(); };
            return button;
        }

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

            // 2、显示可读名称及稳定 ID 后缀，以区分同类型、同名节点。
            using (Form dialog = new Form())
            {
                dialog.Text = "选择待断开的执行线";
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.Size = new Size(540, 290);
                dialog.MinimizeBox = false;
                dialog.MaximizeBox = false;
                dialog.BackColor = FireflyTheme.ContentBack;
                dialog.ForeColor = FireflyTheme.Text;
                dialog.Font = FireflyTheme.UiFont;
                ListBox list = new ListBox { Dock = DockStyle.Fill, BackColor = FireflyTheme.PrimaryButton, ForeColor = ForeColor };
                foreach (VisionExecutionConnection edge in edges)
                {
                    VisionOperatorNode a = workflow.Nodes.Single(n => n.Id == edge.SourceNodeId);
                    VisionOperatorNode b = workflow.Nodes.Single(n => n.Id == edge.TargetNodeId);
                    list.Items.Add(a.Name + " [" + a.Id.ToString("N").Substring(0, 8) + "] → " +
                        b.Name + " [" + b.Id.ToString("N").Substring(0, 8) + "]");
                }

                Button confirm = new Button { Text = "断开", Dock = DockStyle.Bottom, Height = 34, DialogResult = DialogResult.OK };
                dialog.Controls.Add(list);
                dialog.Controls.Add(confirm);
                dialog.AcceptButton = confirm;
                list.SelectedIndex = 0;

                // 3、删除可能导致数据依赖失效；画布会报告错误并保留原连接。
                if (dialog.ShowDialog(this) == DialogResult.OK && list.SelectedIndex >= 0)
                {
                    VisionExecutionConnection edge = edges[list.SelectedIndex];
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
