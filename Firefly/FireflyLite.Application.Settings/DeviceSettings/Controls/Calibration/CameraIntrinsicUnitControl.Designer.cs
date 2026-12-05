using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class CameraIntrinsicUnitControl
    {
        private TableLayoutPanel _layout;
        private Panel _infoCard;
        private TableLayoutPanel _infoLayout;
        private Label _infoTitle;
        private Label _unitNameLabel;
        private RoundedTextBox _unitName;
        private Panel _matrixCard;
        private TableLayoutPanel _matrixLayout;
        private Label _matrixTitle;
        private Label _matrixSize;
        private TableLayoutPanel _matrixGrid;
        private RoundedTextBox _k00;
        private RoundedTextBox _k01;
        private RoundedTextBox _k02;
        private RoundedTextBox _k10;
        private RoundedTextBox _k11;
        private RoundedTextBox _k12;
        private RoundedTextBox _k20;
        private RoundedTextBox _k21;
        private RoundedTextBox _k22;
        private Panel _distortionCard;
        private TableLayoutPanel _distortionLayout;
        private Label _distortionTitle;
        private DistortionControl _distortion;

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._infoCard = new Panel();
            this._infoLayout = new TableLayoutPanel();
            this._infoTitle = new Label();
            this._unitNameLabel = new Label();
            this._unitName = new RoundedTextBox();
            this._matrixCard = new Panel();
            this._matrixLayout = new TableLayoutPanel();
            this._matrixTitle = new Label();
            this._matrixSize = new Label();
            this._matrixGrid = new TableLayoutPanel();
            this._k00 = new RoundedTextBox();
            this._k01 = new RoundedTextBox();
            this._k02 = new RoundedTextBox();
            this._k10 = new RoundedTextBox();
            this._k11 = new RoundedTextBox();
            this._k12 = new RoundedTextBox();
            this._k20 = new RoundedTextBox();
            this._k21 = new RoundedTextBox();
            this._k22 = new RoundedTextBox();
            this._distortionCard = new Panel();
            this._distortionLayout = new TableLayoutPanel();
            this._distortionTitle = new Label();
            this._distortion = new DistortionControl();
            this._layout.SuspendLayout();
            this._infoCard.SuspendLayout();
            this._infoLayout.SuspendLayout();
            this._matrixCard.SuspendLayout();
            this._matrixLayout.SuspendLayout();
            this._matrixGrid.SuspendLayout();
            this._distortionCard.SuspendLayout();
            this._distortionLayout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.Controls.Add(this._infoCard, 0, 0);
            this._layout.Controls.Add(this._matrixCard, 0, 1);
            this._layout.Controls.Add(this._distortionCard, 0, 2);
            this._layout.Dock = DockStyle.Fill;
            this._layout.MinimumSize = new Size(600, 0);
            this._layout.Name = "_layout";
            this._layout.RowCount = 3;
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 
            // _infoCard
            // 
            this._infoCard.AutoSize = true;
            this._infoCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._infoCard.BackColor = Color.FromArgb(42, 44, 70);
            this._infoCard.BorderStyle = BorderStyle.FixedSingle;
            this._infoCard.Controls.Add(this._infoLayout);
            this._infoCard.Dock = DockStyle.Top;
            this._infoCard.Margin = new Padding(0, 0, 0, 12);
            this._infoCard.Name = "_infoCard";
            this._infoCard.Padding = new Padding(12, 10, 12, 12);
            // 
            // _infoLayout
            // 
            this._infoLayout.AutoSize = true;
            this._infoLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._infoLayout.ColumnCount = 1;
            this._infoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._infoLayout.Controls.Add(this._infoTitle, 0, 0);
            this._infoLayout.Controls.Add(this._unitNameLabel, 0, 1);
            this._infoLayout.Controls.Add(this._unitName, 0, 2);
            this._infoLayout.Dock = DockStyle.Top;
            this._infoLayout.Name = "_infoLayout";
            this._infoLayout.RowCount = 3;
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _infoTitle
            // 
            this._infoTitle.Dock = DockStyle.Fill;
            this._infoTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._infoTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._infoTitle.Margin = new Padding(0, 0, 0, 4);
            this._infoTitle.Name = "_infoTitle";
            this._infoTitle.Text = "成像单元";
            this._infoTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _unitNameLabel
            // 
            this._unitNameLabel.Dock = DockStyle.Fill;
            this._unitNameLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._unitNameLabel.Margin = new Padding(0, 4, 8, 0);
            this._unitNameLabel.Name = "_unitNameLabel";
            this._unitNameLabel.Text = "名称";
            this._unitNameLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _unitName
            // 
            this._unitName.Dock = DockStyle.Fill;
            this._unitName.Margin = new Padding(0, 2, 8, 4);
            this._unitName.MinimumSize = new Size(40, 32);
            this._unitName.Name = "_unitName";
            this._unitName.ReadOnly = true;
            // 
            // _matrixCard
            // 
            this._matrixCard.AutoSize = true;
            this._matrixCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._matrixCard.BackColor = Color.FromArgb(42, 44, 70);
            this._matrixCard.BorderStyle = BorderStyle.FixedSingle;
            this._matrixCard.Controls.Add(this._matrixLayout);
            this._matrixCard.Dock = DockStyle.Top;
            this._matrixCard.Margin = new Padding(0, 0, 0, 12);
            this._matrixCard.Name = "_matrixCard";
            this._matrixCard.Padding = new Padding(12, 10, 12, 12);
            // 
            // _matrixLayout
            // 
            this._matrixLayout.AutoSize = true;
            this._matrixLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._matrixLayout.ColumnCount = 1;
            this._matrixLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._matrixLayout.Controls.Add(this._matrixTitle, 0, 0);
            this._matrixLayout.Controls.Add(this._matrixSize, 0, 1);
            this._matrixLayout.Controls.Add(this._matrixGrid, 0, 2);
            this._matrixLayout.Dock = DockStyle.Top;
            this._matrixLayout.Name = "_matrixLayout";
            this._matrixLayout.RowCount = 3;
            this._matrixLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._matrixLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._matrixLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128F));
            // 
            // _matrixTitle
            // 
            this._matrixTitle.Dock = DockStyle.Fill;
            this._matrixTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._matrixTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._matrixTitle.Margin = new Padding(0, 0, 0, 4);
            this._matrixTitle.Name = "_matrixTitle";
            this._matrixTitle.Text = "内参矩阵  K";
            this._matrixTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _matrixSize
            // 
            this._matrixSize.Dock = DockStyle.Fill;
            this._matrixSize.ForeColor = Color.FromArgb(160, 165, 180);
            this._matrixSize.Margin = new Padding(0);
            this._matrixSize.Name = "_matrixSize";
            this._matrixSize.Text = "3 × 3";
            this._matrixSize.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _matrixGrid
            // 
            this._matrixGrid.ColumnCount = 3;
            this._matrixGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            this._matrixGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            this._matrixGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            this._matrixGrid.Controls.Add(this._k00, 0, 0);
            this._matrixGrid.Controls.Add(this._k01, 1, 0);
            this._matrixGrid.Controls.Add(this._k02, 2, 0);
            this._matrixGrid.Controls.Add(this._k10, 0, 1);
            this._matrixGrid.Controls.Add(this._k11, 1, 1);
            this._matrixGrid.Controls.Add(this._k12, 2, 1);
            this._matrixGrid.Controls.Add(this._k20, 0, 2);
            this._matrixGrid.Controls.Add(this._k21, 1, 2);
            this._matrixGrid.Controls.Add(this._k22, 2, 2);
            this._matrixGrid.Dock = DockStyle.Fill;
            this._matrixGrid.Name = "_matrixGrid";
            this._matrixGrid.RowCount = 3;
            this._matrixGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._matrixGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._matrixGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            // 
            // _k00
            // 
            this._k00.Dock = DockStyle.Fill;
            this._k00.Margin = new Padding(2);
            this._k00.MinimumSize = new Size(40, 32);
            this._k00.Name = "_k00";
            this._k00.ReadOnly = true;
            // 
            // _k01
            // 
            this._k01.Dock = DockStyle.Fill;
            this._k01.Margin = new Padding(2);
            this._k01.MinimumSize = new Size(40, 32);
            this._k01.Name = "_k01";
            this._k01.ReadOnly = true;
            // 
            // _k02
            // 
            this._k02.Dock = DockStyle.Fill;
            this._k02.Margin = new Padding(2);
            this._k02.MinimumSize = new Size(40, 32);
            this._k02.Name = "_k02";
            this._k02.ReadOnly = true;
            // 
            // _k10
            // 
            this._k10.Dock = DockStyle.Fill;
            this._k10.Margin = new Padding(2);
            this._k10.MinimumSize = new Size(40, 32);
            this._k10.Name = "_k10";
            this._k10.ReadOnly = true;
            // 
            // _k11
            // 
            this._k11.Dock = DockStyle.Fill;
            this._k11.Margin = new Padding(2);
            this._k11.MinimumSize = new Size(40, 32);
            this._k11.Name = "_k11";
            this._k11.ReadOnly = true;
            // 
            // _k12
            // 
            this._k12.Dock = DockStyle.Fill;
            this._k12.Margin = new Padding(2);
            this._k12.MinimumSize = new Size(40, 32);
            this._k12.Name = "_k12";
            this._k12.ReadOnly = true;
            // 
            // _k20
            // 
            this._k20.Dock = DockStyle.Fill;
            this._k20.Margin = new Padding(2);
            this._k20.MinimumSize = new Size(40, 32);
            this._k20.Name = "_k20";
            this._k20.ReadOnly = true;
            // 
            // _k21
            // 
            this._k21.Dock = DockStyle.Fill;
            this._k21.Margin = new Padding(2);
            this._k21.MinimumSize = new Size(40, 32);
            this._k21.Name = "_k21";
            this._k21.ReadOnly = true;
            // 
            // _k22
            // 
            this._k22.Dock = DockStyle.Fill;
            this._k22.Margin = new Padding(2);
            this._k22.MinimumSize = new Size(40, 32);
            this._k22.Name = "_k22";
            this._k22.ReadOnly = true;
            // 
            // _distortionCard
            // 
            this._distortionCard.AutoSize = true;
            this._distortionCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._distortionCard.BackColor = Color.FromArgb(42, 44, 70);
            this._distortionCard.BorderStyle = BorderStyle.FixedSingle;
            this._distortionCard.Controls.Add(this._distortionLayout);
            this._distortionCard.Dock = DockStyle.Top;
            this._distortionCard.Margin = new Padding(0, 0, 0, 12);
            this._distortionCard.Name = "_distortionCard";
            this._distortionCard.Padding = new Padding(12, 10, 12, 12);
            // 
            // _distortionLayout
            // 
            this._distortionLayout.AutoSize = true;
            this._distortionLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._distortionLayout.ColumnCount = 1;
            this._distortionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._distortionLayout.Controls.Add(this._distortionTitle, 0, 0);
            this._distortionLayout.Controls.Add(this._distortion, 0, 1);
            this._distortionLayout.Dock = DockStyle.Top;
            this._distortionLayout.Name = "_distortionLayout";
            this._distortionLayout.RowCount = 2;
            this._distortionLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._distortionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 
            // _distortionTitle
            // 
            this._distortionTitle.Dock = DockStyle.Fill;
            this._distortionTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._distortionTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._distortionTitle.Margin = new Padding(0, 0, 0, 4);
            this._distortionTitle.Name = "_distortionTitle";
            this._distortionTitle.Text = "畸变系数";
            this._distortionTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _distortion
            // 
            this._distortion.BackColor = Color.FromArgb(42, 44, 70);
            this._distortion.Dock = DockStyle.Top;
            this._distortion.MinimumSize = new Size(560, 170);
            this._distortion.Name = "_distortion";
            // 
            // CameraIntrinsicUnitControl
            // 关闭 AutoSize：设计器里 Percent 列会把宽度算成 0，表面一片黑。
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(39, 42, 61);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.MinimumSize = new Size(640, 400);
            this.Name = "CameraIntrinsicUnitControl";
            this.Size = new Size(640, 580);
            this._distortionLayout.ResumeLayout(false);
            this._distortionLayout.PerformLayout();
            this._distortionCard.ResumeLayout(false);
            this._distortionCard.PerformLayout();
            this._matrixGrid.ResumeLayout(false);
            this._matrixLayout.ResumeLayout(false);
            this._matrixLayout.PerformLayout();
            this._matrixCard.ResumeLayout(false);
            this._matrixCard.PerformLayout();
            this._infoLayout.ResumeLayout(false);
            this._infoLayout.PerformLayout();
            this._infoCard.ResumeLayout(false);
            this._infoCard.PerformLayout();
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
