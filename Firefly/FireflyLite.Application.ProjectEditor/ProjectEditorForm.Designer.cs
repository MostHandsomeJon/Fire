using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.ProjectEditor
{
    partial class ProjectEditorForm
    {
        #region 字段与属性

        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel rootLayout;
        private TableLayoutPanel editorLayout;
        private TableLayoutPanel statusLayout;
        private FlowLayoutPanel toolbar;
        private Button visionButton;
        private Button discardButton;
        private Button closeButton;
        private Label notice;
        private Label sessionStatus;
        private Label actionStatus;
        private ObjectListControl objectList;
        private DrawingCanvasControl drawingCanvas;
        private ObjectPropertiesPanel propertiesPanel;

        #endregion

        /// <summary>先解除协调器再释放子控件，避免销毁后仍访问界面。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseEditor();
                if (components != null) components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>建立静态三栏布局；中央二维编辑区始终可见。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.rootLayout = new TableLayoutPanel();
            this.editorLayout = new TableLayoutPanel();
            this.statusLayout = new TableLayoutPanel();
            this.toolbar = new FlowLayoutPanel();
            this.visionButton = new Button();
            this.discardButton = new Button();
            this.closeButton = new Button();
            this.notice = new Label();
            this.sessionStatus = new Label();
            this.actionStatus = new Label();
            this.objectList = new ObjectListControl();
            this.drawingCanvas = new DrawingCanvasControl();
            this.propertiesPanel = new ObjectPropertiesPanel();
            this.SuspendLayout();
            this.rootLayout.SuspendLayout();
            this.editorLayout.SuspendLayout();
            this.statusLayout.SuspendLayout();
            this.toolbar.SuspendLayout();

            this.rootLayout.Dock = DockStyle.Fill;
            this.rootLayout.ColumnCount = 1;
            this.rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.rootLayout.RowCount = 4;
            this.rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            this.rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this.rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            this.rootLayout.Controls.Add(this.toolbar, 0, 0);
            this.rootLayout.Controls.Add(this.notice, 0, 1);
            this.rootLayout.Controls.Add(this.editorLayout, 0, 2);
            this.rootLayout.Controls.Add(this.statusLayout, 0, 3);
            // 工程普通工具栏沿用共享主题；不复制公共主题色值。
            this.toolbar.Dock = DockStyle.Fill;
            this.toolbar.Padding = new Padding(6, 3, 6, 3);
            this.toolbar.WrapContents = false;
            this.toolbar.AutoScroll = true;
            this.visionButton.Name = "visionButton";
            this.visionButton.Text = "视觉流程配置（离线示例）";
            this.visionButton.AutoSize = true;
            this.visionButton.FlatStyle = FlatStyle.Flat;
            this.visionButton.BackColor = FireflyTheme.PrimaryButton;
            this.visionButton.ForeColor = FireflyTheme.Text;
            this.visionButton.UseVisualStyleBackColor = false;
            this.toolbar.Controls.Add(this.visionButton);
            this.discardButton.Name = "discardButton";
            this.discardButton.Text = "放弃未应用属性";
            this.discardButton.AutoSize = true;
            this.discardButton.FlatStyle = FlatStyle.Flat;
            this.discardButton.BackColor = FireflyTheme.PrimaryButton;
            this.discardButton.ForeColor = FireflyTheme.Text;
            this.discardButton.UseVisualStyleBackColor = false;
            this.toolbar.Controls.Add(this.discardButton);
            this.closeButton.Name = "closeButton";
            this.closeButton.Text = "关闭窗口";
            this.closeButton.AutoSize = true;
            this.closeButton.FlatStyle = FlatStyle.Flat;
            this.closeButton.BackColor = FireflyTheme.PrimaryButton;
            this.closeButton.ForeColor = FireflyTheme.Text;
            this.closeButton.UseVisualStyleBackColor = false;
            this.toolbar.Controls.Add(this.closeButton);
            this.notice.Dock = DockStyle.Fill;
            this.notice.Padding = new Padding(6, 4, 6, 0);
            this.notice.ForeColor = Color.FromArgb(215, 190, 144);
            this.notice.Text = "临时离线工程｜对象原稿仅在本窗口保留；中央视图为离线屏幕预览，尚未接入工程文件。";

            this.editorLayout.Dock = DockStyle.Fill;
            this.editorLayout.ColumnCount = 3;
            this.editorLayout.RowCount = 1;
            // 三栏按比例共享实际客户区；避免字体自动缩放后的固定侧栏挤占中央普通编辑区。
            // 默认 1360 宽时接近原 350/590/420 布局，缩小窗口时左右栏共同收缩。
            this.editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26F));
            this.editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43F));
            this.editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31F));
            this.editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.objectList.Name = "objectList";
            this.objectList.Dock = DockStyle.Fill;
            this.drawingCanvas.Name = "drawingCanvas";
            this.drawingCanvas.Dock = DockStyle.Fill;
            this.propertiesPanel.Name = "propertiesPanel";
            this.propertiesPanel.Dock = DockStyle.Fill;
            this.editorLayout.Controls.Add(this.objectList, 0, 0);
            this.editorLayout.Controls.Add(this.drawingCanvas, 1, 0);
            this.editorLayout.Controls.Add(this.propertiesPanel, 2, 0);

            this.statusLayout.Dock = DockStyle.Fill;
            this.statusLayout.ColumnCount = 1;
            this.statusLayout.RowCount = 2;
            this.statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.statusLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            this.statusLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            // 窄窗或较长日志时允许省略显示，避免文字延伸至其他布局区域。
            this.sessionStatus.AutoEllipsis = true;
            this.actionStatus.AutoEllipsis = true;
            this.notice.AutoEllipsis = true;
            this.sessionStatus.Dock = DockStyle.Fill;
            this.sessionStatus.Padding = new Padding(6, 3, 6, 0);
            this.sessionStatus.Text = "对象：0";
            this.actionStatus.Dock = DockStyle.Fill;
            this.actionStatus.Padding = new Padding(6, 3, 6, 0);
            this.actionStatus.ForeColor = Color.FromArgb(215, 190, 144);
            this.actionStatus.Text = "离线参考编辑；工程保存尚未接入。";
            this.statusLayout.Controls.Add(this.sessionStatus, 0, 0);
            this.statusLayout.Controls.Add(this.actionStatus, 0, 1);

            this.Controls.Add(this.rootLayout);
            this.Text = "工程编辑";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(1360, 800);
            this.MinimumSize = new Size(1100, 620);
            this.BackColor = FireflyTheme.WindowBack;
            this.ForeColor = FireflyTheme.Text;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Name = "ProjectEditorForm";
            this.toolbar.ResumeLayout(false);
            this.toolbar.PerformLayout();
            this.editorLayout.ResumeLayout(false);
            this.statusLayout.ResumeLayout(false);
            this.rootLayout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
