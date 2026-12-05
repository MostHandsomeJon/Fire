using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class RvbCaptureControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _shootCard;
        private TableLayoutPanel _shootLayout;
        private Label _shootTitle;
        private Label _captureModeLabel;
        private DarkComboBox _captureMode;
        private Label _projectionColorLabel;
        private DarkComboBox _projectionColor;
        private TableLayoutPanel _midHost;
        private Panel _card2d;
        private TableLayoutPanel _layout2d;
        private Label _title2d;
        private Label _exposure2dLabel;
        private RoundedTextBox _exposure2d;
        private Label _gain2dLabel;
        private RoundedTextBox _gain2d;
        private Label _gamma2dLabel;
        private RoundedTextBox _gamma2d;
        private CheckBox _useProjector;
        private Panel _card3d;
        private TableLayoutPanel _layout3d;
        private Label _title3d;
        private Label _exposure3dLabel;
        private RoundedTextBox _exposure3d;
        private Label _gain3dLabel;
        private RoundedTextBox _gain3d;
        private Label _scanCountLabel;
        private RoundedTextBox _scanCount;
        private CheckBox _capture2dDuring3d;
        private Panel _otherCard;
        private TableLayoutPanel _otherLayout;
        private Label _otherTitle;
        private Label _contrastThresholdLabel;
        private RoundedTextBox _contrastThreshold;
        private Label _projectionBrightnessLabel;
        private RoundedTextBox _projectionBrightness;
        private Label _bandwidthLabel;
        private RoundedTextBox _bandwidth;
        private RvbHdrControl _hdr;
        private Label _footerHint;

        private void InitializeComponent()
        {
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._pageTitle = new System.Windows.Forms.Label();
            this._shootCard = new System.Windows.Forms.Panel();
            this._shootLayout = new System.Windows.Forms.TableLayoutPanel();
            this._shootTitle = new System.Windows.Forms.Label();
            this._captureModeLabel = new System.Windows.Forms.Label();
            this._projectionColorLabel = new System.Windows.Forms.Label();
            this._captureMode = new FireflyLite.Application.UI.ControlStyle.DarkComboBox();
            this._projectionColor = new FireflyLite.Application.UI.ControlStyle.DarkComboBox();
            this._midHost = new System.Windows.Forms.TableLayoutPanel();
            this._card2d = new System.Windows.Forms.Panel();
            this._layout2d = new System.Windows.Forms.TableLayoutPanel();
            this._title2d = new System.Windows.Forms.Label();
            this._exposure2dLabel = new System.Windows.Forms.Label();
            this._exposure2d = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._gain2dLabel = new System.Windows.Forms.Label();
            this._gain2d = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._gamma2dLabel = new System.Windows.Forms.Label();
            this._gamma2d = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._useProjector = new System.Windows.Forms.CheckBox();
            this._card3d = new System.Windows.Forms.Panel();
            this._layout3d = new System.Windows.Forms.TableLayoutPanel();
            this._title3d = new System.Windows.Forms.Label();
            this._exposure3dLabel = new System.Windows.Forms.Label();
            this._exposure3d = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._gain3dLabel = new System.Windows.Forms.Label();
            this._gain3d = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._scanCountLabel = new System.Windows.Forms.Label();
            this._scanCount = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._capture2dDuring3d = new System.Windows.Forms.CheckBox();
            this._otherCard = new System.Windows.Forms.Panel();
            this._otherLayout = new System.Windows.Forms.TableLayoutPanel();
            this._otherTitle = new System.Windows.Forms.Label();
            this._contrastThresholdLabel = new System.Windows.Forms.Label();
            this._projectionBrightnessLabel = new System.Windows.Forms.Label();
            this._bandwidthLabel = new System.Windows.Forms.Label();
            this._contrastThreshold = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._projectionBrightness = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._bandwidth = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._hdr = new FireflyLite.Application.Settings.DeviceSettings.RvbHdrControl();
            this._footerHint = new System.Windows.Forms.Label();
            this._layout.SuspendLayout();
            this._shootCard.SuspendLayout();
            this._shootLayout.SuspendLayout();
            this._midHost.SuspendLayout();
            this._card2d.SuspendLayout();
            this._layout2d.SuspendLayout();
            this._card3d.SuspendLayout();
            this._layout3d.SuspendLayout();
            this._otherCard.SuspendLayout();
            this._otherLayout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._shootCard, 0, 1);
            this._layout.Controls.Add(this._midHost, 0, 2);
            this._layout.Controls.Add(this._otherCard, 0, 3);
            this._layout.Controls.Add(this._hdr, 0, 4);
            this._layout.Controls.Add(this._footerHint, 0, 5);
            this._layout.Dock = System.Windows.Forms.DockStyle.Top;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this._layout.RowCount = 6;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.Size = new System.Drawing.Size(619, 862);
            this._layout.TabIndex = 0;
            // 
            // _pageTitle
            // 
            this._pageTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pageTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 11F, System.Drawing.FontStyle.Bold);
            this._pageTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._pageTitle.Location = new System.Drawing.Point(11, 4);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Size = new System.Drawing.Size(597, 36);
            this._pageTitle.TabIndex = 0;
            this._pageTitle.Text = "如本相机采集参数";
            this._pageTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _shootCard
            // 
            this._shootCard.AutoSize = true;
            this._shootCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._shootCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._shootCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._shootCard.Controls.Add(this._shootLayout);
            this._shootCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this._shootCard.Location = new System.Drawing.Point(8, 40);
            this._shootCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._shootCard.Name = "_shootCard";
            this._shootCard.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._shootCard.Size = new System.Drawing.Size(603, 108);
            this._shootCard.TabIndex = 1;
            // 
            // _shootLayout
            // 
            this._shootLayout.AutoSize = true;
            this._shootLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._shootLayout.ColumnCount = 2;
            this._shootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._shootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._shootLayout.Controls.Add(this._shootTitle, 0, 0);
            this._shootLayout.Controls.Add(this._captureModeLabel, 0, 1);
            this._shootLayout.Controls.Add(this._projectionColorLabel, 1, 1);
            this._shootLayout.Controls.Add(this._captureMode, 0, 2);
            this._shootLayout.Controls.Add(this._projectionColor, 1, 2);
            this._shootLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._shootLayout.Location = new System.Drawing.Point(12, 10);
            this._shootLayout.Name = "_shootLayout";
            this._shootLayout.RowCount = 3;
            this._shootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._shootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._shootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._shootLayout.Size = new System.Drawing.Size(577, 84);
            this._shootLayout.TabIndex = 0;
            // 
            // _shootTitle
            // 
            this._shootTitle.AutoSize = true;
            this._shootLayout.SetColumnSpan(this._shootTitle, 2);
            this._shootTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._shootTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._shootTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._shootTitle.Location = new System.Drawing.Point(0, 0);
            this._shootTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._shootTitle.Name = "_shootTitle";
            this._shootTitle.Size = new System.Drawing.Size(577, 24);
            this._shootTitle.TabIndex = 0;
            this._shootTitle.Text = "拍摄设置";
            this._shootTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _captureModeLabel
            // 
            this._captureModeLabel.AutoSize = true;
            this._captureModeLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._captureModeLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._captureModeLabel.Location = new System.Drawing.Point(0, 32);
            this._captureModeLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._captureModeLabel.Name = "_captureModeLabel";
            this._captureModeLabel.Size = new System.Drawing.Size(280, 24);
            this._captureModeLabel.TabIndex = 1;
            this._captureModeLabel.Text = "拍摄模式";
            this._captureModeLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _projectionColorLabel
            // 
            this._projectionColorLabel.AutoSize = true;
            this._projectionColorLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectionColorLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._projectionColorLabel.Location = new System.Drawing.Point(288, 32);
            this._projectionColorLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._projectionColorLabel.Name = "_projectionColorLabel";
            this._projectionColorLabel.Size = new System.Drawing.Size(281, 24);
            this._projectionColorLabel.TabIndex = 2;
            this._projectionColorLabel.Text = "投影颜色";
            this._projectionColorLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _captureMode
            // 
            this._captureMode.ArrowColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(242)))));
            this._captureMode.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._captureMode.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._captureMode.Dock = System.Windows.Forms.DockStyle.Fill;
            this._captureMode.Enabled = false;
            this._captureMode.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(80)))), ((int)(((byte)(180)))), ((int)(((byte)(222)))));
            this._captureMode.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._captureMode.HoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(153)))), ((int)(((byte)(184)))));
            this._captureMode.ItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._captureMode.Location = new System.Drawing.Point(0, 58);
            this._captureMode.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._captureMode.MinimumSize = new System.Drawing.Size(80, 32);
            this._captureMode.Name = "_captureMode";
            this._captureMode.Padding = new System.Windows.Forms.Padding(1);
            this._captureMode.PlaceholderColor = System.Drawing.Color.FromArgb(((int)(((byte)(193)))), ((int)(((byte)(202)))), ((int)(((byte)(221)))));
            this._captureMode.SelectedItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(71)))), ((int)(((byte)(98)))));
            this._captureMode.SelectedItemForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this._captureMode.Size = new System.Drawing.Size(280, 32);
            this._captureMode.TabIndex = 3;
            this._captureMode.TabStop = false;
            // 
            // _projectionColor
            // 
            this._projectionColor.ArrowColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(242)))));
            this._projectionColor.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._projectionColor.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._projectionColor.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectionColor.Enabled = false;
            this._projectionColor.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(80)))), ((int)(((byte)(180)))), ((int)(((byte)(222)))));
            this._projectionColor.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._projectionColor.HoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(153)))), ((int)(((byte)(184)))));
            this._projectionColor.ItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._projectionColor.Location = new System.Drawing.Point(288, 58);
            this._projectionColor.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this._projectionColor.MinimumSize = new System.Drawing.Size(80, 32);
            this._projectionColor.Name = "_projectionColor";
            this._projectionColor.Padding = new System.Windows.Forms.Padding(1);
            this._projectionColor.PlaceholderColor = System.Drawing.Color.FromArgb(((int)(((byte)(193)))), ((int)(((byte)(202)))), ((int)(((byte)(221)))));
            this._projectionColor.SelectedItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(71)))), ((int)(((byte)(98)))));
            this._projectionColor.SelectedItemForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this._projectionColor.Size = new System.Drawing.Size(289, 32);
            this._projectionColor.TabIndex = 4;
            this._projectionColor.TabStop = false;
            // 
            // _midHost
            // 
            this._midHost.AutoSize = true;
            this._midHost.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._midHost.ColumnCount = 2;
            this._midHost.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._midHost.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._midHost.Controls.Add(this._card2d, 0, 0);
            this._midHost.Controls.Add(this._card3d, 1, 0);
            this._midHost.Dock = System.Windows.Forms.DockStyle.Top;
            this._midHost.Location = new System.Drawing.Point(8, 160);
            this._midHost.Margin = new System.Windows.Forms.Padding(0);
            this._midHost.Name = "_midHost";
            this._midHost.RowCount = 1;
            this._midHost.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._midHost.Size = new System.Drawing.Size(603, 260);
            this._midHost.TabIndex = 2;
            // 
            // _card2d
            // 
            this._card2d.AutoSize = true;
            this._card2d.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._card2d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._card2d.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._card2d.Controls.Add(this._layout2d);
            this._card2d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._card2d.Location = new System.Drawing.Point(0, 0);
            this._card2d.Margin = new System.Windows.Forms.Padding(0, 0, 6, 12);
            this._card2d.Name = "_card2d";
            this._card2d.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._card2d.Size = new System.Drawing.Size(295, 248);
            this._card2d.TabIndex = 0;
            // 
            // _layout2d
            // 
            this._layout2d.AutoSize = true;
            this._layout2d.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._layout2d.ColumnCount = 1;
            this._layout2d.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout2d.Controls.Add(this._title2d, 0, 0);
            this._layout2d.Controls.Add(this._exposure2dLabel, 0, 1);
            this._layout2d.Controls.Add(this._exposure2d, 0, 2);
            this._layout2d.Controls.Add(this._gain2dLabel, 0, 3);
            this._layout2d.Controls.Add(this._gain2d, 0, 4);
            this._layout2d.Controls.Add(this._gamma2dLabel, 0, 5);
            this._layout2d.Controls.Add(this._gamma2d, 0, 6);
            this._layout2d.Controls.Add(this._useProjector, 0, 7);
            this._layout2d.Dock = System.Windows.Forms.DockStyle.Top;
            this._layout2d.Location = new System.Drawing.Point(12, 10);
            this._layout2d.Name = "_layout2d";
            this._layout2d.RowCount = 8;
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout2d.Size = new System.Drawing.Size(269, 224);
            this._layout2d.TabIndex = 0;
            // 
            // _title2d
            // 
            this._title2d.AutoSize = true;
            this._title2d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._title2d.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._title2d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._title2d.Location = new System.Drawing.Point(0, 0);
            this._title2d.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._title2d.Name = "_title2d";
            this._title2d.Size = new System.Drawing.Size(269, 24);
            this._title2d.TabIndex = 0;
            this._title2d.Text = "2D 采集参数";
            this._title2d.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _exposure2dLabel
            // 
            this._exposure2dLabel.AutoSize = true;
            this._exposure2dLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposure2dLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._exposure2dLabel.Location = new System.Drawing.Point(0, 32);
            this._exposure2dLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._exposure2dLabel.Name = "_exposure2dLabel";
            this._exposure2dLabel.Size = new System.Drawing.Size(261, 24);
            this._exposure2dLabel.TabIndex = 1;
            this._exposure2dLabel.Text = "曝光时间 (ms)";
            this._exposure2dLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _exposure2d
            // 
            this._exposure2d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._exposure2d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposure2d.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._exposure2d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._exposure2d.Location = new System.Drawing.Point(0, 58);
            this._exposure2d.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._exposure2d.MinimumSize = new System.Drawing.Size(40, 32);
            this._exposure2d.Name = "_exposure2d";
            this._exposure2d.ReadOnly = true;
            this._exposure2d.Size = new System.Drawing.Size(261, 28);
            this._exposure2d.TabIndex = 2;
            // 
            // _gain2dLabel
            // 
            this._gain2dLabel.AutoSize = true;
            this._gain2dLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gain2dLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._gain2dLabel.Location = new System.Drawing.Point(0, 88);
            this._gain2dLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._gain2dLabel.Name = "_gain2dLabel";
            this._gain2dLabel.Size = new System.Drawing.Size(261, 24);
            this._gain2dLabel.TabIndex = 3;
            this._gain2dLabel.Text = "相机增益";
            this._gain2dLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _gain2d
            // 
            this._gain2d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._gain2d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gain2d.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._gain2d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._gain2d.Location = new System.Drawing.Point(0, 114);
            this._gain2d.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._gain2d.MinimumSize = new System.Drawing.Size(40, 32);
            this._gain2d.Name = "_gain2d";
            this._gain2d.ReadOnly = true;
            this._gain2d.Size = new System.Drawing.Size(261, 28);
            this._gain2d.TabIndex = 4;
            // 
            // _gamma2dLabel
            // 
            this._gamma2dLabel.AutoSize = true;
            this._gamma2dLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gamma2dLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._gamma2dLabel.Location = new System.Drawing.Point(0, 144);
            this._gamma2dLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._gamma2dLabel.Name = "_gamma2dLabel";
            this._gamma2dLabel.Size = new System.Drawing.Size(261, 24);
            this._gamma2dLabel.TabIndex = 5;
            this._gamma2dLabel.Text = "Gamma";
            this._gamma2dLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _gamma2d
            // 
            this._gamma2d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._gamma2d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gamma2d.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._gamma2d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._gamma2d.Location = new System.Drawing.Point(0, 170);
            this._gamma2d.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._gamma2d.MinimumSize = new System.Drawing.Size(40, 32);
            this._gamma2d.Name = "_gamma2d";
            this._gamma2d.ReadOnly = true;
            this._gamma2d.Size = new System.Drawing.Size(261, 28);
            this._gamma2d.TabIndex = 6;
            // 
            // _useProjector
            // 
            this._useProjector.AutoSize = true;
            this._useProjector.Dock = System.Windows.Forms.DockStyle.Left;
            this._useProjector.Enabled = false;
            this._useProjector.ForeColor = System.Drawing.Color.Gainsboro;
            this._useProjector.Location = new System.Drawing.Point(0, 202);
            this._useProjector.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this._useProjector.Name = "_useProjector";
            this._useProjector.Size = new System.Drawing.Size(89, 22);
            this._useProjector.TabIndex = 7;
            this._useProjector.Text = "使用光机";
            this._useProjector.ThreeState = true;
            // 
            // _card3d
            // 
            this._card3d.AutoSize = true;
            this._card3d.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._card3d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._card3d.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._card3d.Controls.Add(this._layout3d);
            this._card3d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._card3d.Location = new System.Drawing.Point(307, 0);
            this._card3d.Margin = new System.Windows.Forms.Padding(6, 0, 0, 12);
            this._card3d.Name = "_card3d";
            this._card3d.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._card3d.Size = new System.Drawing.Size(296, 248);
            this._card3d.TabIndex = 1;
            // 
            // _layout3d
            // 
            this._layout3d.AutoSize = true;
            this._layout3d.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._layout3d.ColumnCount = 1;
            this._layout3d.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout3d.Controls.Add(this._title3d, 0, 0);
            this._layout3d.Controls.Add(this._exposure3dLabel, 0, 1);
            this._layout3d.Controls.Add(this._exposure3d, 0, 2);
            this._layout3d.Controls.Add(this._gain3dLabel, 0, 3);
            this._layout3d.Controls.Add(this._gain3d, 0, 4);
            this._layout3d.Controls.Add(this._scanCountLabel, 0, 5);
            this._layout3d.Controls.Add(this._scanCount, 0, 6);
            this._layout3d.Controls.Add(this._capture2dDuring3d, 0, 7);
            this._layout3d.Dock = System.Windows.Forms.DockStyle.Top;
            this._layout3d.Location = new System.Drawing.Point(12, 10);
            this._layout3d.Name = "_layout3d";
            this._layout3d.RowCount = 8;
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout3d.Size = new System.Drawing.Size(270, 224);
            this._layout3d.TabIndex = 0;
            // 
            // _title3d
            // 
            this._title3d.AutoSize = true;
            this._title3d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._title3d.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._title3d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._title3d.Location = new System.Drawing.Point(0, 0);
            this._title3d.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._title3d.Name = "_title3d";
            this._title3d.Size = new System.Drawing.Size(270, 24);
            this._title3d.TabIndex = 0;
            this._title3d.Text = "3D 采集参数";
            this._title3d.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _exposure3dLabel
            // 
            this._exposure3dLabel.AutoSize = true;
            this._exposure3dLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposure3dLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._exposure3dLabel.Location = new System.Drawing.Point(0, 32);
            this._exposure3dLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._exposure3dLabel.Name = "_exposure3dLabel";
            this._exposure3dLabel.Size = new System.Drawing.Size(262, 24);
            this._exposure3dLabel.TabIndex = 1;
            this._exposure3dLabel.Text = "曝光时间 (ms)";
            this._exposure3dLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _exposure3d
            // 
            this._exposure3d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._exposure3d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposure3d.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._exposure3d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._exposure3d.Location = new System.Drawing.Point(0, 58);
            this._exposure3d.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._exposure3d.MinimumSize = new System.Drawing.Size(40, 32);
            this._exposure3d.Name = "_exposure3d";
            this._exposure3d.ReadOnly = true;
            this._exposure3d.Size = new System.Drawing.Size(262, 28);
            this._exposure3d.TabIndex = 2;
            // 
            // _gain3dLabel
            // 
            this._gain3dLabel.AutoSize = true;
            this._gain3dLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gain3dLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._gain3dLabel.Location = new System.Drawing.Point(0, 88);
            this._gain3dLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._gain3dLabel.Name = "_gain3dLabel";
            this._gain3dLabel.Size = new System.Drawing.Size(262, 24);
            this._gain3dLabel.TabIndex = 3;
            this._gain3dLabel.Text = "相机增益";
            this._gain3dLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _gain3d
            // 
            this._gain3d.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._gain3d.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gain3d.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._gain3d.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._gain3d.Location = new System.Drawing.Point(0, 114);
            this._gain3d.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._gain3d.MinimumSize = new System.Drawing.Size(40, 32);
            this._gain3d.Name = "_gain3d";
            this._gain3d.ReadOnly = true;
            this._gain3d.Size = new System.Drawing.Size(262, 28);
            this._gain3d.TabIndex = 4;
            // 
            // _scanCountLabel
            // 
            this._scanCountLabel.AutoSize = true;
            this._scanCountLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._scanCountLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._scanCountLabel.Location = new System.Drawing.Point(0, 144);
            this._scanCountLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._scanCountLabel.Name = "_scanCountLabel";
            this._scanCountLabel.Size = new System.Drawing.Size(262, 24);
            this._scanCountLabel.TabIndex = 5;
            this._scanCountLabel.Text = "扫描次数";
            this._scanCountLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _scanCount
            // 
            this._scanCount.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._scanCount.Dock = System.Windows.Forms.DockStyle.Fill;
            this._scanCount.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._scanCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._scanCount.Location = new System.Drawing.Point(0, 170);
            this._scanCount.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._scanCount.MinimumSize = new System.Drawing.Size(40, 32);
            this._scanCount.Name = "_scanCount";
            this._scanCount.ReadOnly = true;
            this._scanCount.Size = new System.Drawing.Size(262, 28);
            this._scanCount.TabIndex = 6;
            // 
            // _capture2dDuring3d
            // 
            this._capture2dDuring3d.AutoSize = true;
            this._capture2dDuring3d.Dock = System.Windows.Forms.DockStyle.Left;
            this._capture2dDuring3d.Enabled = false;
            this._capture2dDuring3d.ForeColor = System.Drawing.Color.Gainsboro;
            this._capture2dDuring3d.Location = new System.Drawing.Point(0, 202);
            this._capture2dDuring3d.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this._capture2dDuring3d.Name = "_capture2dDuring3d";
            this._capture2dDuring3d.Size = new System.Drawing.Size(151, 22);
            this._capture2dDuring3d.TabIndex = 7;
            this._capture2dDuring3d.Text = "同时采集 2D 图像";
            this._capture2dDuring3d.ThreeState = true;
            // 
            // _otherCard
            // 
            this._otherCard.AutoSize = true;
            this._otherCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._otherCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._otherCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._otherCard.Controls.Add(this._otherLayout);
            this._otherCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this._otherCard.Location = new System.Drawing.Point(8, 420);
            this._otherCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._otherCard.Name = "_otherCard";
            this._otherCard.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._otherCard.Size = new System.Drawing.Size(603, 108);
            this._otherCard.TabIndex = 3;
            // 
            // _otherLayout
            // 
            this._otherLayout.AutoSize = true;
            this._otherLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._otherLayout.ColumnCount = 3;
            this._otherLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            this._otherLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            this._otherLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.34F));
            this._otherLayout.Controls.Add(this._otherTitle, 0, 0);
            this._otherLayout.Controls.Add(this._contrastThresholdLabel, 0, 1);
            this._otherLayout.Controls.Add(this._projectionBrightnessLabel, 1, 1);
            this._otherLayout.Controls.Add(this._bandwidthLabel, 2, 1);
            this._otherLayout.Controls.Add(this._contrastThreshold, 0, 2);
            this._otherLayout.Controls.Add(this._projectionBrightness, 1, 2);
            this._otherLayout.Controls.Add(this._bandwidth, 2, 2);
            this._otherLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._otherLayout.Location = new System.Drawing.Point(12, 10);
            this._otherLayout.Name = "_otherLayout";
            this._otherLayout.RowCount = 3;
            this._otherLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._otherLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._otherLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._otherLayout.Size = new System.Drawing.Size(577, 84);
            this._otherLayout.TabIndex = 0;
            // 
            // _otherTitle
            // 
            this._otherTitle.AutoSize = true;
            this._otherLayout.SetColumnSpan(this._otherTitle, 3);
            this._otherTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._otherTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._otherTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._otherTitle.Location = new System.Drawing.Point(0, 0);
            this._otherTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._otherTitle.Name = "_otherTitle";
            this._otherTitle.Size = new System.Drawing.Size(577, 24);
            this._otherTitle.TabIndex = 0;
            this._otherTitle.Text = "其他参数";
            this._otherTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _contrastThresholdLabel
            // 
            this._contrastThresholdLabel.AutoSize = true;
            this._contrastThresholdLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contrastThresholdLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._contrastThresholdLabel.Location = new System.Drawing.Point(0, 32);
            this._contrastThresholdLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._contrastThresholdLabel.Name = "_contrastThresholdLabel";
            this._contrastThresholdLabel.Size = new System.Drawing.Size(184, 24);
            this._contrastThresholdLabel.TabIndex = 1;
            this._contrastThresholdLabel.Text = "光强对比度";
            this._contrastThresholdLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _projectionBrightnessLabel
            // 
            this._projectionBrightnessLabel.AutoSize = true;
            this._projectionBrightnessLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectionBrightnessLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._projectionBrightnessLabel.Location = new System.Drawing.Point(192, 32);
            this._projectionBrightnessLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._projectionBrightnessLabel.Name = "_projectionBrightnessLabel";
            this._projectionBrightnessLabel.Size = new System.Drawing.Size(184, 24);
            this._projectionBrightnessLabel.TabIndex = 2;
            this._projectionBrightnessLabel.Text = "投影亮度";
            this._projectionBrightnessLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _bandwidthLabel
            // 
            this._bandwidthLabel.AutoSize = true;
            this._bandwidthLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._bandwidthLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._bandwidthLabel.Location = new System.Drawing.Point(384, 32);
            this._bandwidthLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._bandwidthLabel.Name = "_bandwidthLabel";
            this._bandwidthLabel.Size = new System.Drawing.Size(185, 24);
            this._bandwidthLabel.TabIndex = 3;
            this._bandwidthLabel.Text = "带宽 (%)";
            this._bandwidthLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _contrastThreshold
            // 
            this._contrastThreshold.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._contrastThreshold.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contrastThreshold.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._contrastThreshold.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._contrastThreshold.Location = new System.Drawing.Point(0, 58);
            this._contrastThreshold.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._contrastThreshold.MinimumSize = new System.Drawing.Size(40, 32);
            this._contrastThreshold.Name = "_contrastThreshold";
            this._contrastThreshold.ReadOnly = true;
            this._contrastThreshold.Size = new System.Drawing.Size(184, 28);
            this._contrastThreshold.TabIndex = 4;
            // 
            // _projectionBrightness
            // 
            this._projectionBrightness.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._projectionBrightness.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectionBrightness.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._projectionBrightness.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._projectionBrightness.Location = new System.Drawing.Point(192, 58);
            this._projectionBrightness.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._projectionBrightness.MinimumSize = new System.Drawing.Size(40, 32);
            this._projectionBrightness.Name = "_projectionBrightness";
            this._projectionBrightness.ReadOnly = true;
            this._projectionBrightness.Size = new System.Drawing.Size(184, 28);
            this._projectionBrightness.TabIndex = 5;
            // 
            // _bandwidth
            // 
            this._bandwidth.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._bandwidth.Dock = System.Windows.Forms.DockStyle.Fill;
            this._bandwidth.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._bandwidth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._bandwidth.Location = new System.Drawing.Point(384, 58);
            this._bandwidth.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._bandwidth.MinimumSize = new System.Drawing.Size(40, 32);
            this._bandwidth.Name = "_bandwidth";
            this._bandwidth.ReadOnly = true;
            this._bandwidth.Size = new System.Drawing.Size(185, 28);
            this._bandwidth.TabIndex = 6;
            // 
            // _hdr
            // 
            this._hdr.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._hdr.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._hdr.Dock = System.Windows.Forms.DockStyle.Top;
            this._hdr.ForeColor = System.Drawing.Color.Gainsboro;
            this._hdr.Location = new System.Drawing.Point(8, 540);
            this._hdr.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._hdr.Name = "_hdr";
            this._hdr.Padding = new System.Windows.Forms.Padding(8, 6, 8, 8);
            this._hdr.Size = new System.Drawing.Size(603, 274);
            this._hdr.TabIndex = 4;
            // 
            // _footerHint
            // 
            this._footerHint.Dock = System.Windows.Forms.DockStyle.Fill;
            this._footerHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._footerHint.Location = new System.Drawing.Point(11, 826);
            this._footerHint.Name = "_footerHint";
            this._footerHint.Size = new System.Drawing.Size(597, 28);
            this._footerHint.TabIndex = 5;
            this._footerHint.Text = "单目与双目共用本采集参数页。";
            this._footerHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // RvbCaptureControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(42)))), ((int)(((byte)(61)))));
            this.Controls.Add(this._layout);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "RvbCaptureControl";
            this.Size = new System.Drawing.Size(619, 780);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._shootCard.ResumeLayout(false);
            this._shootCard.PerformLayout();
            this._shootLayout.ResumeLayout(false);
            this._shootLayout.PerformLayout();
            this._midHost.ResumeLayout(false);
            this._midHost.PerformLayout();
            this._card2d.ResumeLayout(false);
            this._card2d.PerformLayout();
            this._layout2d.ResumeLayout(false);
            this._layout2d.PerformLayout();
            this._card3d.ResumeLayout(false);
            this._card3d.PerformLayout();
            this._layout3d.ResumeLayout(false);
            this._layout3d.PerformLayout();
            this._otherCard.ResumeLayout(false);
            this._otherCard.PerformLayout();
            this._otherLayout.ResumeLayout(false);
            this._otherLayout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}