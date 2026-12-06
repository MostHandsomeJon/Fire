using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 工程编辑窗。当前先提供视觉流程的离线编辑入口。
    /// 对象列表、二维对象编辑及工程持久化尚未接入，不在此处模拟正式业务。
    /// </summary>
    public sealed class ProjectEditorForm : Form
    {
        #region 字段与属性

        /// <summary>
        /// 当前工程编辑窗生命周期内的临时视觉草稿。
        /// 关闭工程编辑窗后丢弃，不会写入 .firefly 文件。
        /// </summary>
        private readonly VisionWorkflow _visionDraft = new VisionWorkflow { Name = "离线视觉草稿" };

        /// <summary>
        /// 当前离线编辑使用的示例算子定义，不包含算法或设备执行器。
        /// </summary>
        private readonly OperatorRegistry _visionRegistry = OfflineVisionCatalog.Create();

        /// <summary>
        /// 已打开的视觉编辑子窗。同一工程编辑窗内只允许存在一份。
        /// </summary>
        private VisionEditorForm _visionForm;

        #endregion

        #region 构造函数

        /// <summary>
        /// 创建工程编辑窗并提供视觉流程入口；保留后续对象编辑区的扩展位置。
        /// </summary>
        public ProjectEditorForm()
        {
            // 1、使用公共主题；工程窗仍由现有 WindowService 负责非模态打开。
            Text = "工程编辑";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1000, 680);
            MinimumSize = new Size(650, 420);
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;

            // 2、仅加入本阶段已经实现的入口，不将临时草稿冒充可保存工程。
            FlowLayoutPanel toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(8, 4, 8, 4)
            };
            Button visionButton = new Button
            {
                Text = "视觉流程配置（离线）",
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = FireflyTheme.PrimaryButton,
                ForeColor = FireflyTheme.Text
            };
            visionButton.FlatAppearance.BorderColor = FireflyTheme.Border;
            visionButton.Click += OnOpenVision;
            toolbar.Controls.Add(visionButton);

            Label notice = new Label
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                TextAlign = ContentAlignment.TopLeft,
                Text = "当前阶段：视觉流程离线编辑。\r\n\r\n" +
                    "视觉草稿仅在本工程编辑窗内保留，关闭工程编辑窗后不会保存。\r\n" +
                    "二维对象编辑、工程资源保存及实际视觉接口尚未接入。"
            };
            Controls.Add(notice);
            Controls.Add(toolbar);
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 打开或激活视觉流程编辑窗。关闭子窗后重新打开仍使用本会话的同一草稿。
        /// </summary>
        /// <param name="sender">视觉配置按钮。</param>
        /// <param name="e">点击事件。</param>
        private void OnOpenVision(object sender, EventArgs e)
        {
            // 1、复用现有窗口，避免同一草稿被两个画布同时编辑。
            if (_visionForm != null && !_visionForm.IsDisposed)
            {
                _visionForm.Activate();
                return;
            }

            // 2、创建非模态子窗并绑定当前会话的临时草稿，由 Owner 管理窗口关系。
            _visionForm = new VisionEditorForm(_visionDraft, _visionRegistry);
            _visionForm.Show(this);
        }

        #endregion
    }
}
