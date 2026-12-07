using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class DrawingCanvasControl
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel _layout;
        private ResponsiveToolPanel _tools;
        private FlowLayoutPanel _footer;
        private DrawingCanvasSurface _surface;
        private DarkComboBox _editTool;
        private PrimaryButton _applyGesture;
        private SecondaryButton _cancelGesture;
        private SecondaryButton _undoButton;
        private SecondaryButton _redoButton;
        private SecondaryButton _zoomIn;
        private SecondaryButton _zoomOut;
        private SecondaryButton _fit;
        private SecondaryButton _reset;
        private CheckBox _grid;
        private CheckBox _axes;
        private Label _position;
        private Label _scale;
        private Label _hint;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._tools = new ResponsiveToolPanel();
            this._footer = new FlowLayoutPanel();
            this._surface = new DrawingCanvasSurface();
            // 视图操作统一复用公共次要按钮，仅调整外观，不改变原有事件及显示行为。
            this._editTool = new DarkComboBox();
            this._applyGesture = new PrimaryButton();
            this._cancelGesture = new SecondaryButton();
            this._undoButton = new SecondaryButton();
            this._redoButton = new SecondaryButton();
            this._zoomIn = new SecondaryButton();
            this._zoomOut = new SecondaryButton();
            this._fit = new SecondaryButton();
            this._reset = new SecondaryButton();
            this._grid = new CheckBox();
            this._axes = new CheckBox();
            this._position = new Label();
            this._scale = new Label();
            this._hint = new Label();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            // 使用公共内容区背景，避免独立画布外壳与主界面产生配色差异。
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.Controls.Add(this._tools, 0, 0);
            this._layout.Controls.Add(this._hint, 0, 1);
            this._layout.Controls.Add(this._surface, 0, 2);
            this._layout.Controls.Add(this._footer, 0, 3);
            this._tools.Dock = DockStyle.Fill;
            this._tools.BackColor = FireflyTheme.ContentBack;
            this._tools.WrapContents = true;
            this._tools.AutoScroll = false;
            this._tools.AutoSize = true;
            this._tools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._tools.CompactIcons = true;
            // 编辑工具与按钮在设计器中声明，运行时代码只绑定事件及更新状态。
            this._editTool.Name = "_editTool";
            this._editTool.AccessibleName = "画布编辑工具";
            this._editTool.Size = new Size(100, 32);
            this._editTool.ItemHeight = 22;
            this._editTool.BackColor = FireflyTheme.PrimaryButton;
            this._editTool.ForeColor = FireflyTheme.Text;
            this._editTool.PlaceholderText = "编辑工具";
            this._editTool.Items.AddRange(new object[] { "选择", "点", "直线", "矩形", "圆", "椭圆", "移动选中", "调整尺寸", "直线起点", "直线终点" });
            this._editTool.SelectedIndex = 0;
            this._tools.Controls.Add(this._editTool);
            this._applyGesture.Name = "_applyGesture";
            this._applyGesture.Text = "应用编辑";
            this._applyGesture.AccessibleName = "应用编辑";
            this._applyGesture.AutoSize = true;
            this._applyGesture.Margin = new Padding(2);
            this._applyGesture.Enabled = false;
            this._tools.Controls.Add(this._applyGesture);
            this._cancelGesture.Name = "_cancelGesture";
            this._cancelGesture.Text = "取消";
            this._cancelGesture.AccessibleName = "取消";
            this._cancelGesture.AutoSize = true;
            this._cancelGesture.Margin = new Padding(2);
            this._cancelGesture.Enabled = false;
            this._tools.Controls.Add(this._cancelGesture);
            this._undoButton.Name = "_undoButton";
            this._undoButton.Text = "撤销";
            this._undoButton.AccessibleName = "撤销";
            this._undoButton.ToolbarIcon = ButtonIconKind.Undo;
            this._undoButton.AutoSize = true;
            this._undoButton.Margin = new Padding(10, 2, 2, 2);
            this._undoButton.Enabled = false;
            this._tools.Controls.Add(this._undoButton);
            this._redoButton.Name = "_redoButton";
            this._redoButton.Text = "重做";
            this._redoButton.AccessibleName = "重做";
            this._redoButton.ToolbarIcon = ButtonIconKind.Redo;
            this._redoButton.AutoSize = true;
            this._redoButton.Margin = new Padding(2);
            this._redoButton.Enabled = false;
            this._tools.Controls.Add(this._redoButton);
            this._zoomIn.Name = "_zoomIn";
            this._zoomIn.Text = "放大";
            this._zoomIn.ToolbarIcon = ButtonIconKind.ZoomIn;
            this._zoomIn.AutoSize = true;
            this._zoomIn.Margin = new Padding(10, 2, 2, 2);
            this._zoomIn.AccessibleName = this._zoomIn.Text;
            this._tools.Controls.Add(this._zoomIn);
            this._zoomOut.Name = "_zoomOut";
            this._zoomOut.Text = "缩小";
            this._zoomOut.ToolbarIcon = ButtonIconKind.ZoomOut;
            this._zoomOut.AutoSize = true;
            this._zoomOut.Margin = new Padding(2);
            this._zoomOut.AccessibleName = this._zoomOut.Text;
            this._tools.Controls.Add(this._zoomOut);
            this._fit.Name = "_fit";
            this._fit.Text = "适配可见对象";
            this._fit.ToolbarIcon = ButtonIconKind.FitView;
            this._fit.AutoSize = true;
            this._fit.Margin = new Padding(2);
            this._fit.AccessibleName = this._fit.Text;
            this._tools.Controls.Add(this._fit);
            this._reset.Name = "_reset";
            this._reset.Text = "复位视图";
            this._reset.ToolbarIcon = ButtonIconKind.ResetView;
            this._reset.AutoSize = true;
            this._reset.Margin = new Padding(2);
            this._reset.AccessibleName = this._reset.Text;
            this._tools.Controls.Add(this._reset);
            // 网格及坐标轴独立显示，沿用公共工具栏主题和原生复选框。
            this._grid.Name = "_grid";
            this._grid.Text = "网格";
            this._grid.AccessibleName = "显示网格";
            this._grid.Checked = true;
            this._grid.AutoSize = true;
            this._grid.Margin = new Padding(10, 2, 2, 2);
            this._tools.Controls.Add(this._grid);
            this._axes.Name = "_axes";
            this._axes.Text = "坐标轴";
            this._axes.AccessibleName = "显示坐标轴";
            this._axes.Checked = true;
            this._axes.AutoSize = true;
            this._axes.Margin = new Padding(2);
            this._tools.Controls.Add(this._axes);
            this._hint.Text = "离线图形预览（含螺旋示意）｜参考范围选择，中键平移，滚轮缩放";
            this._hint.Dock = DockStyle.Fill;
            this._hint.ForeColor = Color.FromArgb(215,190,144);
            this._surface.Name = "_surface";
            this._surface.Dock = DockStyle.Fill;
            this._surface.BackColor = Color.FromArgb(32,43,62);
            this._footer.Dock = DockStyle.Fill;
            this._footer.BackColor = FireflyTheme.ContentBack;
            this._footer.WrapContents = false;
            this._position.AutoSize = true;
            this._position.Margin = new Padding(5,8,15,0);
            this._scale.AutoSize = true;
            this._scale.Margin = new Padding(5,8,5,0);
            this._footer.Controls.Add(this._position);
            this._footer.Controls.Add(this._scale);
            // 外壳字体和颜色由主题统一提供；保留画布绘制表面的独立背景及对比度。
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._layout);
            this.Name = "DrawingCanvasControl";
            this.Size = new Size(640,500);
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
