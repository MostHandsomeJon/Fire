using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    partial class DrawingCanvasControl
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel _layout;
        private FlowLayoutPanel _tools;
        private FlowLayoutPanel _footer;
        private DrawingCanvasSurface _surface;
        private Button _zoomIn;
        private Button _zoomOut;
        private Button _fit;
        private Button _reset;
        private CheckBox _grid;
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
            this._tools = new FlowLayoutPanel();
            this._footer = new FlowLayoutPanel();
            this._surface = new DrawingCanvasSurface();
            this._zoomIn = new Button();
            this._zoomOut = new Button();
            this._fit = new Button();
            this._reset = new Button();
            this._grid = new CheckBox();
            this._position = new Label();
            this._scale = new Label();
            this._hint = new Label();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._layout.Dock = DockStyle.Fill;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.Controls.Add(this._tools, 0, 0);
            this._layout.Controls.Add(this._hint, 0, 1);
            this._layout.Controls.Add(this._surface, 0, 2);
            this._layout.Controls.Add(this._footer, 0, 3);
            this._tools.Dock = DockStyle.Fill;
            this._tools.WrapContents = false;
            this._tools.AutoScroll = true;
            this._zoomIn.Name = "_zoomIn";
            this._zoomIn.Text = "放大";
            this._zoomIn.AutoSize = true;
            this._zoomIn.FlatStyle = FlatStyle.Flat;
            this._zoomIn.BackColor = Color.FromArgb(50,53,82);
            this._zoomIn.ForeColor = Color.White;
            this._zoomIn.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._zoomIn);
            this._zoomOut.Name = "_zoomOut";
            this._zoomOut.Text = "缩小";
            this._zoomOut.AutoSize = true;
            this._zoomOut.FlatStyle = FlatStyle.Flat;
            this._zoomOut.BackColor = Color.FromArgb(50,53,82);
            this._zoomOut.ForeColor = Color.White;
            this._zoomOut.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._zoomOut);
            this._fit.Name = "_fit";
            this._fit.Text = "适配可见对象";
            this._fit.AutoSize = true;
            this._fit.FlatStyle = FlatStyle.Flat;
            this._fit.BackColor = Color.FromArgb(50,53,82);
            this._fit.ForeColor = Color.White;
            this._fit.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._fit);
            this._reset.Name = "_reset";
            this._reset.Text = "复位视图";
            this._reset.AutoSize = true;
            this._reset.FlatStyle = FlatStyle.Flat;
            this._reset.BackColor = Color.FromArgb(50,53,82);
            this._reset.ForeColor = Color.White;
            this._reset.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._reset);
            this._grid.Text = "网格";
            this._grid.Checked = true;
            this._grid.AutoSize = true;
            this._tools.Controls.Add(this._grid);
            this._hint.Text = "离线图形预览（含螺旋示意）｜参考范围选择，中键平移，滚轮缩放";
            this._hint.Dock = DockStyle.Fill;
            this._hint.ForeColor = Color.FromArgb(215,190,144);
            this._surface.Name = "_surface";
            this._surface.Dock = DockStyle.Fill;
            this._surface.BackColor = Color.FromArgb(32,43,62);
            this._footer.Dock = DockStyle.Fill;
            this._footer.WrapContents = false;
            this._position.AutoSize = true;
            this._position.Margin = new Padding(5,8,15,0);
            this._scale.AutoSize = true;
            this._scale.Margin = new Padding(5,8,5,0);
            this._footer.Controls.Add(this._position);
            this._footer.Controls.Add(this._scale);
            this.BackColor = Color.FromArgb(42,44,70);
            this.ForeColor = Color.FromArgb(220,230,240);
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
