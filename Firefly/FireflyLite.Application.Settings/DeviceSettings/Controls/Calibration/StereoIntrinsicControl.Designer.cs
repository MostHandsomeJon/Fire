using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class StereoIntrinsicControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _infoCard;
        private TableLayoutPanel _infoLayout;
        private Label _infoTitle;
        private Label _brandLabel;
        private RoundedTextBox _brand;
        private Label _cameraTypeLabel;
        private RoundedTextBox _cameraType;
        private TableLayoutPanel _unitsHost;
        private Label _leftTitle;
        private CameraIntrinsicUnitControl _leftUnit;
        private Label _rightTitle;
        private CameraIntrinsicUnitControl _rightUnit;

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._pageTitle = new Label();
            this._infoCard = new Panel();
            this._infoLayout = new TableLayoutPanel();
            this._infoTitle = new Label();
            this._brandLabel = new Label();
            this._brand = new RoundedTextBox();
            this._cameraTypeLabel = new Label();
            this._cameraType = new RoundedTextBox();
            this._unitsHost = new TableLayoutPanel();
            this._leftTitle = new Label();
            this._leftUnit = new CameraIntrinsicUnitControl();
            this._rightTitle = new Label();
            this._rightUnit = new CameraIntrinsicUnitControl();
            this._layout.SuspendLayout();
            this._infoCard.SuspendLayout();
            this._infoLayout.SuspendLayout();
            this._unitsHost.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._infoCard, 0, 1);
            this._layout.Controls.Add(this._unitsHost, 0, 2);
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
            this._pageTitle.Text = "内参标定";
            this._pageTitle.TextAlign = ContentAlignment.MiddleLeft;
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
            this._infoCard.Padding = new Padding(12, 10, 12, 12);
            // 
            // _infoLayout
            // 
            this._infoLayout.AutoSize = true;
            this._infoLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._infoLayout.ColumnCount = 2;
            this._infoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._infoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._infoLayout.Controls.Add(this._infoTitle, 0, 0);
            this._infoLayout.SetColumnSpan(this._infoTitle, 2);
            this._infoLayout.Controls.Add(this._brandLabel, 0, 1);
            this._infoLayout.Controls.Add(this._cameraTypeLabel, 1, 1);
            this._infoLayout.Controls.Add(this._brand, 0, 2);
            this._infoLayout.Controls.Add(this._cameraType, 1, 2);
            this._infoLayout.Dock = DockStyle.Top;
            this._infoLayout.RowCount = 3;
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _infoTitle
            // 
            this._infoTitle.AutoSize = true;
            this._infoTitle.Dock = DockStyle.Fill;
            this._infoTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._infoTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._infoTitle.Margin = new Padding(0, 0, 0, 4);
            this._infoTitle.Text = "基本信息";
            this._infoTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _brandLabel
            // 
            this._brandLabel.AutoSize = true;
            this._brandLabel.Dock = DockStyle.Fill;
            this._brandLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._brandLabel.Margin = new Padding(0, 4, 8, 0);
            this._brandLabel.Text = "品牌";
            this._brandLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _brand
            // 
            this._brand.Dock = DockStyle.Fill;
            this._brand.Margin = new Padding(0, 2, 8, 4);
            this._brand.MinimumSize = new Size(40, 32);
            this._brand.Name = "_brand";
            this._brand.ReadOnly = true;
            // 
            // _cameraTypeLabel
            // 
            this._cameraTypeLabel.AutoSize = true;
            this._cameraTypeLabel.Dock = DockStyle.Fill;
            this._cameraTypeLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._cameraTypeLabel.Margin = new Padding(0, 4, 8, 0);
            this._cameraTypeLabel.Text = "类型";
            this._cameraTypeLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _cameraType
            // 
            this._cameraType.Dock = DockStyle.Fill;
            this._cameraType.Margin = new Padding(0, 2, 8, 4);
            this._cameraType.MinimumSize = new Size(40, 32);
            this._cameraType.Name = "_cameraType";
            this._cameraType.ReadOnly = true;
            // 
            // _unitsHost：左 / 右并排
            // 
            this._unitsHost.AutoSize = true;
            this._unitsHost.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._unitsHost.ColumnCount = 2;
            this._unitsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._unitsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._unitsHost.Controls.Add(this._leftTitle, 0, 0);
            this._unitsHost.Controls.Add(this._rightTitle, 1, 0);
            this._unitsHost.Controls.Add(this._leftUnit, 0, 1);
            this._unitsHost.Controls.Add(this._rightUnit, 1, 1);
            this._unitsHost.Dock = DockStyle.Top;
            this._unitsHost.Name = "_unitsHost";
            this._unitsHost.RowCount = 2;
            this._unitsHost.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._unitsHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 
            // _leftTitle
            // 
            this._leftTitle.AutoSize = true;
            this._leftTitle.Dock = DockStyle.Fill;
            this._leftTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._leftTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._leftTitle.Margin = new Padding(0, 0, 6, 4);
            this._leftTitle.Text = "左相机";
            this._leftTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _leftUnit
            // 
            this._leftUnit.Dock = DockStyle.Top;
            this._leftUnit.Margin = new Padding(0, 0, 6, 0);
            this._leftUnit.Name = "_leftUnit";
            // 
            // _rightTitle
            // 
            this._rightTitle.AutoSize = true;
            this._rightTitle.Dock = DockStyle.Fill;
            this._rightTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._rightTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._rightTitle.Margin = new Padding(6, 0, 0, 4);
            this._rightTitle.Text = "右相机";
            this._rightTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _rightUnit
            // 
            this._rightUnit.Dock = DockStyle.Top;
            this._rightUnit.Margin = new Padding(6, 0, 0, 0);
            this._rightUnit.Name = "_rightUnit";
            // 
            // StereoIntrinsicControl
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = Color.FromArgb(39, 42, 61);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "StereoIntrinsicControl";
            this.Size = new Size(860, 720);
            this._unitsHost.ResumeLayout(false);
            this._infoLayout.ResumeLayout(false);
            this._infoCard.ResumeLayout(false);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}