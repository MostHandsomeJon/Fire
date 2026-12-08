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
        /// <summary>原编辑确认及历史操作组，独立于顶部视图操作。</summary>
        private ResponsiveToolPanel _tools;
        /// <summary>顶部纯视图操作组；窄窗口由公共工具栏自动换行。</summary>
        private ResponsiveToolPanel _viewTools;
        /// <summary>网格及坐标轴共用紧凑显示组，不分散至不同工具栏行。</summary>
        private ResponsiveToolPanel _displayTools;
        private TableLayoutPanel _footer;
        /// <summary>完整状态文字提示，随画布组件容器释放。</summary>
        private ToolTip _statusTips;
        private DrawingCanvasSurface _surface;
        /// <summary>参考图左侧固定绘制栏，短视口使用公共滚动宿主。</summary>
        private Panel _drawingRailViewport;
        private ResponsiveToolPanel _drawingRail;
        private TableLayoutPanel _drawingBody;
        private SecondaryButton _drawselect;
        private SecondaryButton _drawpoint;
        private SecondaryButton _drawline;
        private SecondaryButton _drawcurve;
        private SecondaryButton _drawrectangle;
        private SecondaryButton _drawcircle;
        private SecondaryButton _drawellipse;
        private SecondaryButton _drawpolygon;
        private SecondaryButton _drawtext;
        private SecondaryButton _drawbarcode;
        private SecondaryButton _drawimage;
        private PrimaryButton _applyGesture;
        private SecondaryButton _cancelGesture;
        private SecondaryButton _undoButton;
        private SecondaryButton _redoButton;
        private SecondaryButton _panView;
        private SecondaryButton _zoomIn;
        private SecondaryButton _zoomOut;
        private SecondaryButton _fit;
        private SecondaryButton _reset;
        private CheckBox _grid;
        private CheckBox _axes;
        private Label _position;
        private Label _scale;
        private Label _hint;
        /// <summary>只读手势状态、当前选择及对象数量，保留完整辅助访问提示。</summary>
        private Label _editStatus;

        /// <summary>先解除运行时状态，再销毁提示组件及设计器子控件。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseRuntimeState();
                if (_position != null) _position.TextChanged -= OnStatusTextChanged;
                if (_scale != null) _scale.TextChanged -= OnStatusTextChanged;
                if (_hint != null) _hint.TextChanged -= OnStatusTextChanged;
                if (_editStatus != null) _editStatus.TextChanged -= OnStatusTextChanged;
                if (components != null) { components.Dispose(); components = null; }
                _statusTips = null;
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>建立真实公共工具栏、独立参考显示区及两列状态栏。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._statusTips = new ToolTip(this.components);
            this._layout = new TableLayoutPanel();
            this._tools = new ResponsiveToolPanel();
            this._viewTools = new ResponsiveToolPanel();
            this._displayTools = new ResponsiveToolPanel();
            this._footer = new TableLayoutPanel();
            this._surface = new DrawingCanvasSurface();
            // 视图操作统一复用公共次要按钮，仅调整外观，不改变原有事件及显示行为。
            this._drawingRailViewport = new Panel();
            this._drawingRail = new ResponsiveToolPanel();
            this._drawingBody = new TableLayoutPanel();
            this._drawselect = new SecondaryButton();
            this._drawpoint = new SecondaryButton();
            this._drawline = new SecondaryButton();
            this._drawcurve = new SecondaryButton();
            this._drawrectangle = new SecondaryButton();
            this._drawcircle = new SecondaryButton();
            this._drawellipse = new SecondaryButton();
            this._drawpolygon = new SecondaryButton();
            this._drawtext = new SecondaryButton();
            this._drawbarcode = new SecondaryButton();
            this._drawimage = new SecondaryButton();
            this._applyGesture = new PrimaryButton();
            this._cancelGesture = new SecondaryButton();
            this._undoButton = new SecondaryButton();
            this._redoButton = new SecondaryButton();
            this._panView = new SecondaryButton();
            this._zoomIn = new SecondaryButton();
            this._zoomOut = new SecondaryButton();
            this._fit = new SecondaryButton();
            this._reset = new SecondaryButton();
            this._grid = new CheckBox();
            this._axes = new CheckBox();
            this._position = new Label();
            this._scale = new Label();
            this._hint = new Label();
            this._editStatus = new Label();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            // 使用公共内容区背景，避免独立画布外壳与主界面产生配色差异。
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            // 顶部视图、提示、可伸缩画布、底部编辑、坐标状态；两个工具行按实际宽度测量。
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            this._layout.Controls.Add(this._viewTools, 0, 0);
            this._layout.Controls.Add(this._hint, 0, 1);
            this._layout.Controls.Add(this._drawingBody, 0, 2);
            this._drawingBody.Dock = DockStyle.Fill;
            this._drawingBody.Margin = Padding.Empty;
            this._drawingBody.ColumnCount = 2;
            this._drawingBody.RowCount = 1;
            this._drawingBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46F));
            this._drawingBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._drawingBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._drawingRailViewport.Name = "_drawingRailViewport";
            this._drawingRailViewport.Margin = Padding.Empty;
            this._drawingRailViewport.Dock = DockStyle.Fill;
            this._drawingRailViewport.BackColor = FireflyTheme.ContentBack;
            this._drawingRail.Name = "_drawingRail";
            this._drawingRail.FlowDirection = FlowDirection.TopDown;
            this._drawingRail.WrapContents = false;
            this._drawingRail.AutoSize = false;
            this._drawingRail.CompactIcons = true;
            this._drawingRail.Padding = Padding.Empty;
            this._drawingRail.Size = new Size(46, 352);
            this._drawingRail.Dock = DockStyle.Top;
            this._drawingRailViewport.Controls.Add(this._drawingRail);
            this._drawingBody.Controls.Add(this._drawingRailViewport, 0, 0);
            this._drawingBody.Controls.Add(this._surface, 1, 0);
            this._layout.Controls.Add(this._tools, 0, 3);
            this._layout.Controls.Add(this._footer, 0, 4);
            // 复用同一公共工具栏，不复制命令；两个区域独立换行且保留原按钮事件。
            this._viewTools.Name = "_viewTools";
            this._viewTools.AccessibleName = "画布视图工具";
            this._viewTools.Dock = DockStyle.Fill;
            this._viewTools.CompactIcons = true;
            this._viewTools.WrapContents = true;
            this._viewTools.AutoScroll = false;
            this._tools.Name = "_tools";
            this._tools.AccessibleName = "画布编辑操作";
            this._tools.Dock = DockStyle.Fill;
            this._tools.BackColor = FireflyTheme.ContentBack;
            this._tools.WrapContents = true;
            this._tools.AutoScroll = false;
            this._tools.AutoSize = true;
            this._tools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._tools.CompactIcons = true;
            // 编辑工具与按钮在设计器中声明，运行时代码只绑定事件及更新状态。
            this._drawselect.Name = "_drawselect";
            this._drawselect.Text = "选择";
            this._drawselect.AccessibleName = "选择";
            this._drawselect.ToolbarIcon = ButtonIconKind.SelectPointer;
            this._drawselect.Size = new Size(28, 28);
            this._drawselect.Margin = new Padding(1, 2, 1, 2);
            this._drawselect.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawselect);
            this._drawpoint.Name = "_drawpoint";
            this._drawpoint.Text = "点";
            this._drawpoint.AccessibleName = "点";
            this._drawpoint.ToolbarIcon = ButtonIconKind.DrawPoint;
            this._drawpoint.Size = new Size(28, 28);
            this._drawpoint.Margin = new Padding(1, 2, 1, 2);
            this._drawpoint.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawpoint);
            this._drawline.Name = "_drawline";
            this._drawline.Text = "直线";
            this._drawline.AccessibleName = "直线";
            this._drawline.ToolbarIcon = ButtonIconKind.DrawLine;
            this._drawline.Size = new Size(28, 28);
            this._drawline.Margin = new Padding(1, 2, 1, 2);
            this._drawline.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawline);
            this._drawcurve.Name = "_drawcurve";
            this._drawcurve.Text = "曲线（添加默认对象，随后编辑属性）";
            this._drawcurve.AccessibleName = "曲线";
            this._drawcurve.ToolbarIcon = ButtonIconKind.DrawCurve;
            this._drawcurve.Size = new Size(28, 28);
            this._drawcurve.Margin = new Padding(1, 2, 1, 2);
            this._drawcurve.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawcurve);
            this._drawrectangle.Name = "_drawrectangle";
            this._drawrectangle.Text = "矩形";
            this._drawrectangle.AccessibleName = "矩形";
            this._drawrectangle.ToolbarIcon = ButtonIconKind.DrawRectangle;
            this._drawrectangle.Size = new Size(28, 28);
            this._drawrectangle.Margin = new Padding(1, 2, 1, 2);
            this._drawrectangle.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawrectangle);
            this._drawcircle.Name = "_drawcircle";
            this._drawcircle.Text = "圆";
            this._drawcircle.AccessibleName = "圆";
            this._drawcircle.ToolbarIcon = ButtonIconKind.DrawCircle;
            this._drawcircle.Size = new Size(28, 28);
            this._drawcircle.Margin = new Padding(1, 2, 1, 2);
            this._drawcircle.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawcircle);
            this._drawellipse.Name = "_drawellipse";
            this._drawellipse.Text = "椭圆";
            this._drawellipse.AccessibleName = "椭圆";
            this._drawellipse.ToolbarIcon = ButtonIconKind.DrawEllipse;
            this._drawellipse.Size = new Size(28, 28);
            this._drawellipse.Margin = new Padding(1, 2, 1, 2);
            this._drawellipse.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawellipse);
            this._drawpolygon.Name = "_drawpolygon";
            this._drawpolygon.Text = "多边形（添加默认对象，随后编辑属性）";
            this._drawpolygon.AccessibleName = "多边形";
            this._drawpolygon.ToolbarIcon = ButtonIconKind.DrawPolygon;
            this._drawpolygon.Size = new Size(28, 28);
            this._drawpolygon.Margin = new Padding(1, 2, 1, 2);
            this._drawpolygon.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawpolygon);
            this._drawtext.Name = "_drawtext";
            this._drawtext.Text = "文字（添加默认对象，随后编辑属性）";
            this._drawtext.AccessibleName = "文字";
            this._drawtext.ToolbarIcon = ButtonIconKind.DrawText;
            this._drawtext.Size = new Size(28, 28);
            this._drawtext.Margin = new Padding(1, 2, 1, 2);
            this._drawtext.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawtext);
            this._drawbarcode.Name = "_drawbarcode";
            this._drawbarcode.Text = "条码（添加默认对象，随后编辑属性）";
            this._drawbarcode.AccessibleName = "条码";
            this._drawbarcode.ToolbarIcon = ButtonIconKind.DrawBarcode;
            this._drawbarcode.Size = new Size(28, 28);
            this._drawbarcode.Margin = new Padding(1, 2, 1, 2);
            this._drawbarcode.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawbarcode);
            this._drawimage.Name = "_drawimage";
            this._drawimage.Text = "图片（添加默认对象，随后编辑属性）";
            this._drawimage.AccessibleName = "图片";
            this._drawimage.ToolbarIcon = ButtonIconKind.DrawImage;
            this._drawimage.Size = new Size(28, 28);
            this._drawimage.Margin = new Padding(1, 2, 1, 2);
            this._drawimage.AutoSize = false;
            this._drawingRail.Controls.Add(this._drawimage);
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
            // 平移只改变视图，沿用公共四向移动图标及完整操作提示。
            this._panView.Name = "_panView";
            this._panView.Text = "平移视图";
            this._panView.AccessibleName = this._panView.Text;
            this._panView.ToolbarIcon = ButtonIconKind.Translate;
            this._panView.AutoSize = true;
            this._panView.Margin = new Padding(2);
            this._viewTools.Controls.Add(this._panView);
            this._zoomIn.Name = "_zoomIn";
            this._zoomIn.Text = "放大";
            this._zoomIn.ToolbarIcon = ButtonIconKind.ZoomIn;
            this._zoomIn.AutoSize = true;
            this._zoomIn.Margin = new Padding(2);
            this._zoomIn.AccessibleName = this._zoomIn.Text;
            this._viewTools.Controls.Add(this._zoomIn);
            this._zoomOut.Name = "_zoomOut";
            this._zoomOut.Text = "缩小";
            this._zoomOut.ToolbarIcon = ButtonIconKind.ZoomOut;
            this._zoomOut.AutoSize = true;
            this._zoomOut.Margin = new Padding(2);
            this._zoomOut.AccessibleName = this._zoomOut.Text;
            this._viewTools.Controls.Add(this._zoomOut);
            this._fit.Name = "_fit";
            this._fit.Text = "适配可见对象";
            this._fit.ToolbarIcon = ButtonIconKind.FitView;
            this._fit.AutoSize = true;
            this._fit.Margin = new Padding(2);
            this._fit.AccessibleName = this._fit.Text;
            this._viewTools.Controls.Add(this._fit);
            this._reset.Name = "_reset";
            this._reset.Text = "复位视图";
            this._reset.ToolbarIcon = ButtonIconKind.ResetView;
            this._reset.AutoSize = true;
            this._reset.Margin = new Padding(2);
            this._reset.AccessibleName = this._reset.Text;
            this._viewTools.Controls.Add(this._reset);
            // 网格及坐标轴独立显示，沿用公共工具栏主题和原生复选框。
            this._grid.Name = "_grid";
            this._grid.Text = "网格";
            this._grid.AccessibleName = "显示网格";
            this._grid.Checked = true;
            this._grid.AutoSize = true;
            this._grid.Margin = new Padding(2);
            // 复用公共工具栏组成不可拆散的小组，宽裕时仍与其他画布工具同排。
            this._displayTools.Name = "_displayTools";
            this._displayTools.WrapContents = false;
            this._displayTools.Padding = Padding.Empty;
            this._displayTools.Margin = new Padding(4, 2, 2, 2);
            this._displayTools.Controls.Add(this._grid);
            this._axes.Name = "_axes";
            this._axes.Text = "坐标轴";
            this._axes.AccessibleName = "显示坐标轴";
            this._axes.Checked = true;
            this._axes.AutoSize = true;
            this._axes.Margin = new Padding(2);
            this._displayTools.Controls.Add(this._axes);
            this._viewTools.Controls.Add(this._displayTools);
            this._hint.Text = "离线图形预览（含螺旋示意）｜参考范围选择，中键平移，滚轮缩放";
            this._hint.Dock = DockStyle.Fill;
            this._hint.Name = "_hint";
            this._hint.ForeColor = FireflyTheme.ReferenceHintText;
            this._hint.AutoEllipsis = true;
            this._hint.AutoSize = false;
            this._hint.TextAlign = ContentAlignment.MiddleLeft;
            this._hint.AccessibleName = "参考编辑提示";
            this._hint.TabStop = false;
            this._surface.Name = "_surface";
            this._surface.Dock = DockStyle.Fill;
            this._surface.BackColor = FireflyTheme.ReferenceCanvasBack;
            this._footer.Dock = DockStyle.Fill;
            this._footer.BackColor = FireflyTheme.ContentBack;
            // 坐标及比例各有独立单元格；窄窗省略可见文字而不隐藏整项。
            this._footer.Name = "_footer";
            this._footer.Margin = Padding.Empty;
            this._footer.ColumnCount = 2;
            this._footer.RowCount = 2;
            this._footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            this._footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            this._footer.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            this._footer.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            // 第一行提供完整编辑状态；第二行保留原坐标、比例的独立列宽和提示。
            this._editStatus.Name="_editStatus";
            this._editStatus.AccessibleName="画布编辑状态及对象选择";
            this._editStatus.AutoSize=false;
            this._editStatus.AutoEllipsis=true;
            this._editStatus.Dock=DockStyle.Fill;
            this._editStatus.TextAlign=ContentAlignment.MiddleLeft;
            this._editStatus.Margin=new Padding(5,0,5,0);
            this._editStatus.ForeColor=FireflyTheme.Text;
            this._editStatus.TabStop=false;
            this._footer.Controls.Add(this._editStatus,0,0);
            this._footer.SetColumnSpan(this._editStatus,2);
            this._position.Name = "_position";
            this._position.AutoSize = false;
            this._position.AutoEllipsis = true;
            this._position.Dock = DockStyle.Fill;
            this._position.TextAlign = ContentAlignment.MiddleLeft;
            this._position.Margin = new Padding(5, 0, 3, 0);
            this._position.ForeColor = FireflyTheme.MutedText;
            this._position.AccessibleName = "参考坐标";
            this._position.TabStop = false;
            this._scale.Name = "_scale";
            this._scale.AutoSize = false;
            this._scale.AutoEllipsis = true;
            this._scale.Dock = DockStyle.Fill;
            this._scale.TextAlign = ContentAlignment.MiddleRight;
            this._scale.Margin = new Padding(3, 0, 5, 0);
            this._scale.ForeColor = FireflyTheme.MutedText;
            this._scale.AccessibleName = "参考视图比例";
            this._scale.TabStop = false;
            this._footer.Controls.Add(this._position, 0, 1);
            this._footer.Controls.Add(this._scale, 1, 1);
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
