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
    public sealed partial class ProjectEditorForm : Form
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
        private OperatorRegistry _visionRegistry;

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
            // 1、设计器负责静态界面；运行时才响应视觉配置入口。
            InitializeComponent();
            Font = FireflyTheme.UiFont;
            visionButton.Click += OnOpenVision;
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
            if (_visionRegistry == null)
            {
                _visionRegistry = OfflineVisionCatalog.Create();
            }

            _visionForm = new VisionEditorForm(_visionDraft, _visionRegistry);
            _visionForm.Show(this);
        }

        #endregion
    }
}
