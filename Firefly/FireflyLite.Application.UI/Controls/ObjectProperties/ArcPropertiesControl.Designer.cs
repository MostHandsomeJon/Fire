using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    partial class ArcPropertiesControl
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel _layout;
        private Label _rotationLabel;
        private Label _startLabel;
        private Label _sweepLabel;
        private TextBox _rotation;
        private TextBox _start;
        private TextBox _sweep;
        private Button _apply;
        private Label _status;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._rotationLabel = new Label();
            this._startLabel = new Label();
            this._sweepLabel = new Label();
            this._rotation = new TextBox();
            this._start = new TextBox();
            this._sweep = new TextBox();
            this._apply = new Button();
            this._status = new Label();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.Dock = DockStyle.Fill;
            this._layout.Padding = new Padding(8);
            this._layout.Name = "_layout";
            this._layout.Controls.Add(this._rotationLabel, 0, 0);
            this._layout.Controls.Add(this._rotation, 1, 0);
            this._layout.Controls.Add(this._startLabel, 0, 1);
            this._layout.Controls.Add(this._start, 1, 1);
            this._layout.Controls.Add(this._sweepLabel, 0, 2);
            this._layout.Controls.Add(this._sweep, 1, 2);
            this._layout.Controls.Add(this._apply, 1, 3);
            this._layout.Controls.Add(this._status, 0, 4);
            this._layout.SetColumnSpan(this._status, 2);
            this._rotationLabel.Anchor = AnchorStyles.Left;
            this._rotationLabel.AutoSize = true;
            this._rotationLabel.Name = "_rotationLabel";
            this._rotationLabel.Text = "局部轴旋转角 (°)";
            this._startLabel.Anchor = AnchorStyles.Left;
            this._startLabel.AutoSize = true;
            this._startLabel.Name = "_startLabel";
            this._startLabel.Text = "参考起始角 (°)";
            this._sweepLabel.Anchor = AnchorStyles.Left;
            this._sweepLabel.AutoSize = true;
            this._sweepLabel.Name = "_sweepLabel";
            this._sweepLabel.Text = "参数扫掠角 (°)";
            this._rotation.Dock = DockStyle.Fill;
            this._rotation.BackColor = Color.FromArgb(32, 43, 62);
            this._rotation.ForeColor = Color.White;
            this._rotation.Name = "_rotation";
            this._rotation.TabIndex = 0;
            this._start.Dock = DockStyle.Fill;
            this._start.BackColor = Color.FromArgb(32, 43, 62);
            this._start.ForeColor = Color.White;
            this._start.Name = "_start";
            this._start.TabIndex = 1;
            this._sweep.Dock = DockStyle.Fill;
            this._sweep.BackColor = Color.FromArgb(32, 43, 62);
            this._sweep.ForeColor = Color.White;
            this._sweep.Name = "_sweep";
            this._sweep.TabIndex = 2;
            this._apply.Dock = DockStyle.Fill;
            this._apply.FlatStyle = FlatStyle.Flat;
            this._apply.BackColor = Color.FromArgb(57, 101, 143);
            this._apply.ForeColor = Color.White;
            this._apply.Name = "_apply";
            this._apply.TabIndex = 3;
            this._apply.Text = "应用";
            this._apply.UseVisualStyleBackColor = false;
            this._status.Dock = DockStyle.Fill;
            this._status.ForeColor = Color.FromArgb(225, 182, 118);
            this._status.Name = "_status";
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.ForeColor = Color.FromArgb(220, 225, 235);
            this.Controls.Add(this._layout);
            this.Name = "ArcPropertiesControl";
            this.Size = new Size(350, 210);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
