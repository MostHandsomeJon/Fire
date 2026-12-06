using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls.VisionFlow;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 非模态视觉编辑窗，仅承载公共编辑工作区。
    /// 本阶段没有工程保存接口，也不提供算法或设备执行入口。
    /// </summary>
    public sealed class VisionEditorForm : Form
    {
        #region 字段与属性

        /// <summary>
        /// 公共视觉工作区，窗口关闭时由 WinForms 控件树统一释放。
        /// </summary>
        private readonly VisionEditorControl _workspace = new VisionEditorControl();

        #endregion

        #region 构造函数

        /// <summary>
        /// 创建窗口并绑定宿主提供的临时视觉流程及算子定义。
        /// </summary>
        /// <param name="workflow">宿主持有的编辑草稿。</param>
        /// <param name="registry">当前使用的离线算子注册器。</param>
        /// <exception cref="ArgumentNullException">草稿或注册器为空。</exception>
        public VisionEditorForm(VisionWorkflow workflow, OperatorRegistry registry)
        {
            // 1、检查宿主数据，避免窗口自行创建第二份流程模型。
            if (workflow == null)
            {
                throw new ArgumentNullException(nameof(workflow));
            }

            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            // 2、显式显示离线临时状态，不让用户误以为流程已经保存。
            Text = "视觉流程配置 · 离线临时草稿";
            Size = new Size(1200, 780);
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
            _workspace.Dock = DockStyle.Fill;
            Controls.Add(_workspace);

            // 3、全部编辑操作交给已绑定的公共工作区和 WorkflowEditor。
            _workspace.BindWorkflow(workflow, registry);
        }

        #endregion
    }
}
