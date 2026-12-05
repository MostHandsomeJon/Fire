using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class CameraExtrinsicControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Label _message;
        private TableLayoutPanel _midHost;
        private Panel _rotationCard;
        private TableLayoutPanel _rotationLayout;
        private Label _rotationTitle;
        private Label _rotationSize;
        private TableLayoutPanel _rotationGrid;
        private RoundedTextBox _r00;
        private RoundedTextBox _r01;
        private RoundedTextBox _r02;
        private RoundedTextBox _r10;
        private RoundedTextBox _r11;
        private RoundedTextBox _r12;
        private RoundedTextBox _r20;
        private RoundedTextBox _r21;
        private RoundedTextBox _r22;
        private Panel _translationCard;
        private TableLayoutPanel _translationLayout;
        private Label _translationTitle;
        private Label _translationSize;
        private TableLayoutPanel _translationGrid;
        private Label _txLabel;
        private RoundedTextBox _tx;
        private Label _tyLabel;
        private RoundedTextBox _ty;
        private Label _tzLabel;
        private RoundedTextBox _tz;

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._pageTitle = new Label();
            this._message = new Label();
            this._midHost = new TableLayoutPanel();
            this._rotationCard = new Panel();
            this._rotationLayout = new TableLayoutPanel();
            this._rotationTitle = new Label();
            this._rotationSize = new Label();
            this._rotationGrid = new TableLayoutPanel();
            this._r00 = new RoundedTextBox();
            this._r01 = new RoundedTextBox();
            this._r02 = new RoundedTextBox();
            this._r10 = new RoundedTextBox();
            this._r11 = new RoundedTextBox();
            this._r12 = new RoundedTextBox();
            this._r20 = new RoundedTextBox();
            this._r21 = new RoundedTextBox();
            this._r22 = new RoundedTextBox();
            this._translationCard = new Panel();
            this._translationLayout = new TableLayoutPanel();
            this._translationTitle = new Label();
            this._translationSize = new Label();
            this._translationGrid = new TableLayoutPanel();
            this._txLabel = new Label();
            this._tx = new RoundedTextBox();
            this._tyLabel = new Label();
            this._ty = new RoundedTextBox();
            this._tzLabel = new Label();
            this._tz = new RoundedTextBox();
            this._layout.SuspendLayout();
            this._midHost.SuspendLayout();
            this._rotationCard.SuspendLayout();
            this._rotationLayout.SuspendLayout();
            this._rotationGrid.SuspendLayout();
            this._translationCard.SuspendLayout();
            this._translationLayout.SuspendLayout();
            this._translationGrid.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._message, 0, 1);
            this._layout.Controls.Add(this._midHost, 0, 2);
            this._layout.Dock = DockStyle.Top;
            this._layout.Name = "_layout";
            this._layout.Padding = new Padding(0, 4, 0, 8);
            this._layout.RowCount = 3;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 
            // _pageTitle
            // 
            this._pageTitle.Dock = DockStyle.Fill;
            this._pageTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            this._pageTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Text = "外参标定";
            this._pageTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _message
            // 
            this._message.AutoSize = true;
            this._message.Dock = DockStyle.Top;
            this._message.ForeColor = Color.Salmon;
            this._message.Margin = new Padding(0, 0, 0, 8);
            this._message.Name = "_message";
            this._message.Visible = false;
            // 
            // _midHost：旋转 / 平移并排卡片
            // 
            this._midHost.AutoSize = true;
            this._midHost.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._midHost.ColumnCount = 2;
            this._midHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            this._midHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            this._midHost.Controls.Add(this._rotationCard, 0, 0);
            this._midHost.Controls.Add(this._translationCard, 1, 0);
            this._midHost.Dock = DockStyle.Top;
            this._midHost.Name = "_midHost";
            this._midHost.RowCount = 1;
            this._midHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._rotationCard.Margin = new Padding(0, 0, 6, 12);
            this._translationCard.Margin = new Padding(6, 0, 0, 12);
            // 
            // _rotationCard
            // 
            this._rotationCard.AutoSize = true;
            this._rotationCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._rotationCard.BackColor = Color.FromArgb(42, 44, 70);
            this._rotationCard.BorderStyle = BorderStyle.FixedSingle;
            this._rotationCard.Controls.Add(this._rotationLayout);
            this._rotationCard.Dock = DockStyle.Fill;
            this._rotationCard.Margin = new Padding(0, 0, 0, 12);
            this._rotationCard.Padding = new Padding(12, 10, 12, 12);
            // 
            // _rotationLayout
            // 
            this._rotationLayout.AutoSize = true;
            this._rotationLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._rotationLayout.ColumnCount = 1;
            this._rotationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._rotationLayout.Controls.Add(this._rotationTitle, 0, 0);
            this._rotationLayout.Controls.Add(this._rotationSize, 0, 1);
            this._rotationLayout.Controls.Add(this._rotationGrid, 0, 2);
            this._rotationLayout.Dock = DockStyle.Top;
            this._rotationLayout.RowCount = 3;
            this._rotationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            this._rotationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._rotationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128F));
            // 
            // _rotationTitle
            // 
            this._rotationTitle.AutoSize = true;
            this._rotationTitle.Dock = DockStyle.Fill;
            this._rotationTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._rotationTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._rotationTitle.Margin = new Padding(0, 0, 0, 4);
            this._rotationTitle.Text = "旋转矩阵  R";
            this._rotationTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _rotationSize
            // 
            this._rotationSize.AutoSize = true;
            this._rotationSize.Dock = DockStyle.Fill;
            this._rotationSize.ForeColor = Color.FromArgb(160, 165, 180);
            this._rotationSize.Margin = new Padding(0, 0, 0, 0);
            this._rotationSize.Text = "3 × 3";
            this._rotationSize.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _rotationGrid
            // 
            this._rotationGrid.AutoSize = true;
            this._rotationGrid.ColumnCount = 3;
            this._rotationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            this._rotationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            this._rotationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            this._rotationGrid.Controls.Add(this._r00, 0, 0);
            this._rotationGrid.Controls.Add(this._r01, 1, 0);
            this._rotationGrid.Controls.Add(this._r02, 2, 0);
            this._rotationGrid.Controls.Add(this._r10, 0, 1);
            this._rotationGrid.Controls.Add(this._r11, 1, 1);
            this._rotationGrid.Controls.Add(this._r12, 2, 1);
            this._rotationGrid.Controls.Add(this._r20, 0, 2);
            this._rotationGrid.Controls.Add(this._r21, 1, 2);
            this._rotationGrid.Controls.Add(this._r22, 2, 2);
            this._rotationGrid.Dock = DockStyle.Fill;
            this._rotationGrid.Name = "_rotationGrid";
            this._rotationGrid.RowCount = 3;
            this._rotationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._rotationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._rotationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            // 
            // _r00
            // 
            this._r00.Dock = DockStyle.Fill;
            this._r00.Margin = new Padding(2);
            this._r00.MinimumSize = new Size(40, 32);
            this._r00.ReadOnly = true;
            // 
            // _r01
            // 
            this._r01.Dock = DockStyle.Fill;
            this._r01.Margin = new Padding(2);
            this._r01.MinimumSize = new Size(40, 32);
            this._r01.ReadOnly = true;
            // 
            // _r02
            // 
            this._r02.Dock = DockStyle.Fill;
            this._r02.Margin = new Padding(2);
            this._r02.MinimumSize = new Size(40, 32);
            this._r02.ReadOnly = true;
            // 
            // _r10
            // 
            this._r10.Dock = DockStyle.Fill;
            this._r10.Margin = new Padding(2);
            this._r10.MinimumSize = new Size(40, 32);
            this._r10.ReadOnly = true;
            // 
            // _r11
            // 
            this._r11.Dock = DockStyle.Fill;
            this._r11.Margin = new Padding(2);
            this._r11.MinimumSize = new Size(40, 32);
            this._r11.ReadOnly = true;
            // 
            // _r12
            // 
            this._r12.Dock = DockStyle.Fill;
            this._r12.Margin = new Padding(2);
            this._r12.MinimumSize = new Size(40, 32);
            this._r12.ReadOnly = true;
            // 
            // _r20
            // 
            this._r20.Dock = DockStyle.Fill;
            this._r20.Margin = new Padding(2);
            this._r20.MinimumSize = new Size(40, 32);
            this._r20.ReadOnly = true;
            // 
            // _r21
            // 
            this._r21.Dock = DockStyle.Fill;
            this._r21.Margin = new Padding(2);
            this._r21.MinimumSize = new Size(40, 32);
            this._r21.ReadOnly = true;
            // 
            // _r22
            // 
            this._r22.Dock = DockStyle.Fill;
            this._r22.Margin = new Padding(2);
            this._r22.MinimumSize = new Size(40, 32);
            this._r22.ReadOnly = true;
            // 
            // _translationCard
            // 
            this._translationCard.AutoSize = true;
            this._translationCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._translationCard.BackColor = Color.FromArgb(42, 44, 70);
            this._translationCard.BorderStyle = BorderStyle.FixedSingle;
            this._translationCard.Controls.Add(this._translationLayout);
            this._translationCard.Dock = DockStyle.Fill;
            this._translationCard.Margin = new Padding(0, 0, 0, 12);
            this._translationCard.Padding = new Padding(12, 10, 12, 12);
            // 
            // _translationLayout
            // 
            this._translationLayout.AutoSize = true;
            this._translationLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._translationLayout.ColumnCount = 1;
            this._translationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._translationLayout.Controls.Add(this._translationTitle, 0, 0);
            this._translationLayout.Controls.Add(this._translationSize, 0, 1);
            this._translationLayout.Controls.Add(this._translationGrid, 0, 2);
            this._translationLayout.Dock = DockStyle.Top;
            this._translationLayout.RowCount = 3;
            this._translationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            this._translationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._translationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128F));
            // 
            // _translationTitle
            // 
            this._translationTitle.AutoSize = true;
            this._translationTitle.Dock = DockStyle.Fill;
            this._translationTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._translationTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._translationTitle.Margin = new Padding(0, 0, 0, 4);
            this._translationTitle.Text = "平移向量  t";
            this._translationTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _translationSize
            // 
            this._translationSize.AutoSize = true;
            this._translationSize.Dock = DockStyle.Fill;
            this._translationSize.ForeColor = Color.FromArgb(160, 165, 180);
            this._translationSize.Margin = new Padding(0, 0, 0, 0);
            this._translationSize.Text = "3 × 1";
            this._translationSize.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _translationGrid
            // 
            this._translationGrid.AutoSize = true;
            this._translationGrid.ColumnCount = 2;
            this._translationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28F));
            this._translationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._translationGrid.Controls.Add(this._txLabel, 0, 0);
            this._translationGrid.Controls.Add(this._tx, 1, 0);
            this._translationGrid.Controls.Add(this._tyLabel, 0, 1);
            this._translationGrid.Controls.Add(this._ty, 1, 1);
            this._translationGrid.Controls.Add(this._tzLabel, 0, 2);
            this._translationGrid.Controls.Add(this._tz, 1, 2);
            this._translationGrid.Dock = DockStyle.Fill;
            this._translationGrid.Name = "_translationGrid";
            this._translationGrid.RowCount = 3;
            this._translationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._translationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._translationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            // 
            // _txLabel
            // 
            this._txLabel.Dock = DockStyle.Fill;
            this._txLabel.Font = new Font("Microsoft YaHei UI", 9F);
            this._txLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._txLabel.Text = "X";
            this._txLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _tx
            // 
            this._tx.Dock = DockStyle.Fill;
            this._tx.Margin = new Padding(2);
            this._tx.MinimumSize = new Size(40, 32);
            this._tx.ReadOnly = true;
            // 
            // _tyLabel
            // 
            this._tyLabel.Dock = DockStyle.Fill;
            this._tyLabel.Font = new Font("Microsoft YaHei UI", 9F);
            this._tyLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._tyLabel.Text = "Y";
            this._tyLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _ty
            // 
            this._ty.Dock = DockStyle.Fill;
            this._ty.Margin = new Padding(2);
            this._ty.MinimumSize = new Size(40, 32);
            this._ty.ReadOnly = true;
            // 
            // _tzLabel
            // 
            this._tzLabel.Dock = DockStyle.Fill;
            this._tzLabel.Font = new Font("Microsoft YaHei UI", 9F);
            this._tzLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._tzLabel.Text = "Z";
            this._tzLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _tz
            // 
            this._tz.Dock = DockStyle.Fill;
            this._tz.Margin = new Padding(2);
            this._tz.MinimumSize = new Size(40, 32);
            this._tz.ReadOnly = true;
            // 
            // CameraExtrinsicControl
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = Color.FromArgb(39, 42, 61);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "CameraExtrinsicControl";
            this.Size = new Size(640, 280);
            this._translationGrid.ResumeLayout(false);
            this._translationLayout.ResumeLayout(false);
            this._translationCard.ResumeLayout(false);
            this._rotationGrid.ResumeLayout(false);
            this._rotationLayout.ResumeLayout(false);
            this._rotationCard.ResumeLayout(false);
            this._midHost.ResumeLayout(false);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}