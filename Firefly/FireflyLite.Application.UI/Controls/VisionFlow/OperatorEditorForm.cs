using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 算子参数配置窗。采用设计器维护的静态布局及通用动态参数区。
    /// 应用只提交软件配置；不加载算法、不执行算子、不产生真实结果预览。
    /// </summary>
    public sealed partial class OperatorEditorForm : Form
    {
        #region 字段与属性

        /// <summary>当前工程流程，仅由参数服务提交修改。</summary>
        private VisionWorkflow _workflow;

        /// <summary>当前参数应用服务。</summary>
        private ParameterApplyService _service;

        /// <summary>当前独立草稿。</summary>
        private OperatorEditDraft _draft;

        /// <summary>当前参数编辑器契约；通用及专用控件共享同一草稿。</summary>
        private IOperatorParameterEditor _activeEditor;

        /// <summary>本窗口是否曾成功提交参数；即使后来取消草稿也保留此状态。</summary>
        public bool HasAppliedChanges { get; private set; }

        /// <summary>每次成功应用后通知宿主刷新节点详情。</summary>
        public event EventHandler ParametersApplied;

        #endregion

        #region 构造函数

        /// <summary>供 WinForms 设计器创建空白配置窗，不读取工程。</summary>
        public OperatorEditorForm()
        {
            // 1、静态布局由 Designer.cs 管理。
            InitializeComponent();
            Font = FireflyTheme.UiFont;

            // 2、事件只处理草稿与应用状态，不创建固定布局控件。
            _activeEditor = parameterEditor;
            _activeEditor.DraftChanged += OnDraftChanged;
            defaultButton.Click += delegate
            {
                if (_draft == null) return;
                _draft.RestoreDefaults();
                _activeEditor.RefreshValues();
                RefreshState();
            };
            revertButton.Click += delegate
            {
                if (_draft == null) return;
                _draft.Revert();
                _activeEditor.RefreshValues();
                RefreshState();
            };
            applyButton.Click += delegate { ApplyChanges(); };
            closeButton.Click += delegate { Close(); };
            RefreshState();
        }

        /// <summary>使用真实编辑文档创建参数草稿并显示对应定义。</summary>
        /// <param name="workflow">当前工程流程。</param>
        /// <param name="service">当前参数应用服务。</param>
        /// <param name="nodeId">被编辑节点 ID。</param>
        /// <param name="editors">编辑器注册器；为空时仅支持通用参数控件。</param>
        public OperatorEditorForm(VisionWorkflow workflow, ParameterApplyService service, Guid nodeId,
            OperatorEditorRegistry editors = null)
            : this()
        {
            // 1、由服务校验并创建草稿，窗体不直接复制或修改节点参数。
            _workflow = workflow ?? throw new ArgumentNullException(nameof(workflow));
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _draft = service.CreateDraft(workflow, nodeId);

            // 2、显示基本信息和端口契约；实际结果区保留为明确的未接入状态。
            var definition = _draft.Definition;
            Text = "算子配置 · " + workflow.Nodes.Single(n => n.Id == nodeId).Name;
            titleLabel.Text = definition.Name + "  /  " + definition.TypeId;
            contractBox.Text = "分类：" + definition.Category + Environment.NewLine +
                "输入：" + string.Join("；", definition.Inputs.Select(p => p.Name + " [" + p.DataType + "]")) +
                Environment.NewLine + "输出：" + string.Join("；", definition.Outputs.Select(p => p.Name + " [" + p.DataType + "]"));
            // 3、静态设计器保留通用参数控件；需要专用编辑器时才替换对应单元格。
            if (definition.EditorKey != OperatorEditorRegistry.AutoKey)
            {
                Control custom = (editors ?? new OperatorEditorRegistry()).Create(definition);
                _activeEditor.DraftChanged -= OnDraftChanged;
                parameterEditor.Visible = false;
                custom.Dock = DockStyle.Fill;
                layout.Controls.Remove(parameterEditor);
                try
                {
                    layout.Controls.Add(custom, 1, 2);
                }
                catch
                {
                    custom.Dispose();
                    throw;
                }
                parameterEditor.Dispose();
                _activeEditor = (IOperatorParameterEditor)custom;
                _activeEditor.DraftChanged += OnDraftChanged;
            }

            _activeEditor.BindDraft(_draft);
            RefreshState();
        }

        #endregion

        #region 交互方法

        /// <summary>关闭窗口时只处理尚未应用的草稿；已应用的修改不会被撤销。</summary>
        /// <param name="e">关闭事件。</param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 系统退出或宿主关闭不弹出阻塞确认；临时草稿直接随窗口释放。
            if (e.CloseReason == CloseReason.UserClosing && _draft != null && _draft.HasChanges)
            {
                if (MessageBox.Show(this, "尚有未应用的参数，是否放弃这些修改？", "关闭参数配置",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    e.Cancel = true;
                }
            }

            base.OnFormClosing(e);
        }

        #endregion

        #region 私有方法

        /// <summary>收到当前编辑器的草稿变更通知后刷新应用状态。</summary>
        /// <param name="sender">参数编辑器。</param>
        /// <param name="e">事件数据。</param>
        private void OnDraftChanged(object sender, EventArgs e)
        {
            RefreshState();
        }

        /// <summary>根据草稿合法性和变化状态更新按钮及提示。</summary>
        private void RefreshState()
        {
            // 1、空白设计器实例不具备业务上下文，所有提交操作均禁用。
            if (_draft == null)
            {
                defaultButton.Enabled = false;
                revertButton.Enabled = false;
                applyButton.Enabled = false;
                statusLabel.Text = "尚未绑定算子。";
                return;
            }

            // 2、草稿允许临时非法输入，但应用按钮只在所有参数合法且有变化时启用。
            var issues = _draft.Validate();
            defaultButton.Enabled = _draft.Definition.Parameters.Count > 0;
            revertButton.Enabled = _draft.HasChanges;
            applyButton.Enabled = _draft.HasChanges && issues.Count == 0;
            statusLabel.ForeColor = issues.Count == 0 ? FireflyTheme.Text : Color.LightSalmon;
            statusLabel.Text = issues.Count > 0 ? string.Join("；", issues) :
                (_draft.HasChanges ? "参数已修改，尚未应用。" : "参数与上次应用一致。");
        }

        /// <summary>请求服务整体应用；失败时保留草稿，成功后通知宿主。</summary>
        private void ApplyChanges()
        {
            if (_draft == null || _service == null)
            {
                return;
            }

            bool changed;
            try
            {
                // 1、服务校验节点身份、草稿基线与完整参数，再整体提交。
                changed = _service.Apply(_workflow, _draft);
            }
            catch (InvalidOperationException ex)
            {
                statusLabel.ForeColor = Color.LightSalmon;
                statusLabel.Text = ex.Message;
                return;
            }

            // 2、成功应用后更新状态。关闭窗口不会撤销已应用的配置。
            RefreshState();
            if (changed)
            {
                HasAppliedChanges = true;
                statusLabel.Text = "参数已应用。";
                ParametersApplied?.Invoke(this, EventArgs.Empty);
            }
        }

        #endregion
    }
}
