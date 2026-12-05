using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class DistortionControl
    {
        private TableLayoutPanel _layout;
        private Label _radialTitle;
        private Label _k1Label;
        private RoundedTextBox _k1;
        private Label _k2Label;
        private RoundedTextBox _k2;
        private Label _k3Label;
        private RoundedTextBox _k3;
        private Label _tangentialTitle;
        private Label _p1Label;
        private RoundedTextBox _p1;
        private Label _p2Label;
        private RoundedTextBox _p2;

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._radialTitle = new Label();
            this._k1Label = new Label();
            this._k1 = new RoundedTextBox();
            this._k2Label = new Label();
            this._k2 = new RoundedTextBox();
            this._k3Label = new Label();
            this._k3 = new RoundedTextBox();
            this._tangentialTitle = new Label();
            this._p1Label = new Label();
            this._p1 = new RoundedTextBox();
            this._p2Label = new Label();
            this._p2 = new RoundedTextBox();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 3;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            this._layout.Controls.Add(this._radialTitle, 0, 0);
            this._layout.SetColumnSpan(this._radialTitle, 3);
            this._layout.Controls.Add(this._k1Label, 0, 1);
            this._layout.Controls.Add(this._k2Label, 1, 1);
            this._layout.Controls.Add(this._k3Label, 2, 1);
            this._layout.Controls.Add(this._k1, 0, 2);
            this._layout.Controls.Add(this._k2, 1, 2);
            this._layout.Controls.Add(this._k3, 2, 2);
            this._layout.Controls.Add(this._tangentialTitle, 0, 3);
            this._layout.SetColumnSpan(this._tangentialTitle, 3);
            this._layout.Controls.Add(this._p1Label, 0, 4);
            this._layout.Controls.Add(this._p2Label, 1, 4);
            this._layout.Controls.Add(this._p1, 0, 5);
            this._layout.Controls.Add(this._p2, 1, 5);
            this._layout.Dock = DockStyle.Fill;
            this._layout.MinimumSize = new Size(560, 170);
            this._layout.Name = "_layout";
            this._layout.RowCount = 6;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _radialTitle
            // 
            this._radialTitle.AutoSize = true;
            this._radialTitle.Dock = DockStyle.Fill;
            this._radialTitle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            this._radialTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._radialTitle.Margin = new Padding(0, 4, 0, 0);
            this._radialTitle.Text = "径向畸变";
            this._radialTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _k1Label
            // 
            this._k1Label.AutoSize = true;
            this._k1Label.Dock = DockStyle.Fill;
            this._k1Label.ForeColor = Color.FromArgb(160, 165, 180);
            this._k1Label.Margin = new Padding(0, 4, 8, 0);
            this._k1Label.Text = "K1";
            this._k1Label.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _k1
            // 
            this._k1.Dock = DockStyle.Fill;
            this._k1.Margin = new Padding(0, 2, 8, 4);
            this._k1.MinimumSize = new Size(40, 32);
            this._k1.Name = "_k1";
            this._k1.ReadOnly = true;
            // 
            // _k2Label
            // 
            this._k2Label.AutoSize = true;
            this._k2Label.Dock = DockStyle.Fill;
            this._k2Label.ForeColor = Color.FromArgb(160, 165, 180);
            this._k2Label.Margin = new Padding(0, 4, 8, 0);
            this._k2Label.Text = "K2";
            this._k2Label.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _k2
            // 
            this._k2.Dock = DockStyle.Fill;
            this._k2.Margin = new Padding(0, 2, 8, 4);
            this._k2.MinimumSize = new Size(40, 32);
            this._k2.Name = "_k2";
            this._k2.ReadOnly = true;
            // 
            // _k3Label
            // 
            this._k3Label.AutoSize = true;
            this._k3Label.Dock = DockStyle.Fill;
            this._k3Label.ForeColor = Color.FromArgb(160, 165, 180);
            this._k3Label.Margin = new Padding(0, 4, 8, 0);
            this._k3Label.Text = "K3";
            this._k3Label.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _k3
            // 
            this._k3.Dock = DockStyle.Fill;
            this._k3.Margin = new Padding(0, 2, 8, 4);
            this._k3.MinimumSize = new Size(40, 32);
            this._k3.Name = "_k3";
            this._k3.ReadOnly = true;
            // 
            // _tangentialTitle
            // 
            this._tangentialTitle.AutoSize = true;
            this._tangentialTitle.Dock = DockStyle.Fill;
            this._tangentialTitle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            this._tangentialTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._tangentialTitle.Margin = new Padding(0, 4, 0, 0);
            this._tangentialTitle.Text = "切向畸变";
            this._tangentialTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _p1Label
            // 
            this._p1Label.AutoSize = true;
            this._p1Label.Dock = DockStyle.Fill;
            this._p1Label.ForeColor = Color.FromArgb(160, 165, 180);
            this._p1Label.Margin = new Padding(0, 4, 8, 0);
            this._p1Label.Text = "P1";
            this._p1Label.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _p1
            // 
            this._p1.Dock = DockStyle.Fill;
            this._p1.Margin = new Padding(0, 2, 8, 4);
            this._p1.MinimumSize = new Size(40, 32);
            this._p1.Name = "_p1";
            this._p1.ReadOnly = true;
            // 
            // _p2Label
            // 
            this._p2Label.AutoSize = true;
            this._p2Label.Dock = DockStyle.Fill;
            this._p2Label.ForeColor = Color.FromArgb(160, 165, 180);
            this._p2Label.Margin = new Padding(0, 4, 8, 0);
            this._p2Label.Text = "P2";
            this._p2Label.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _p2
            // 
            this._p2.Dock = DockStyle.Fill;
            this._p2.Margin = new Padding(0, 2, 8, 4);
            this._p2.MinimumSize = new Size(40, 32);
            this._p2.Name = "_p2";
            this._p2.ReadOnly = true;
            // 
            // DistortionControl
            // 关闭 AutoSize：Percent 列在设计器里 PreferredWidth=0，会整页黑屏。
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.MinimumSize = new Size(560, 160);
            this.Name = "DistortionControl";
            this.Size = new Size(600, 180);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}