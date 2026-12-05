using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class CameraDeviceControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _infoCard;
        private TableLayoutPanel _infoLayout;
        private Label _infoTitle;
        private Label _keyLabel;
        private RoundedTextBox _key;
        private Label _deviceNameLabel;
        private RoundedTextBox _deviceName;
        private Label _brandLabel;
        private RoundedTextBox _brand;
        private Label _cameraTypeLabel;
        private RoundedTextBox _cameraType;
        private CheckBox _enabled;
        private Panel _commCard;
        private TableLayoutPanel _commLayout;
        private Label _commTitle;
        private Label _ipAddressLabel;
        private RoundedTextBox _ipAddress;
        private Label _portLabel;
        private RoundedTextBox _port;
        private Panel _timeoutCard;
        private TableLayoutPanel _timeoutLayout;
        private Label _timeoutTitle;
        private Label _connectTimeoutLabel;
        private RoundedTextBox _connectTimeout;
        private Label _receiveTimeoutLabel;
        private RoundedTextBox _receiveTimeout;

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._pageTitle = new Label();
            this._infoCard = new Panel();
            this._infoLayout = new TableLayoutPanel();
            this._infoTitle = new Label();
            this._keyLabel = new Label();
            this._key = new RoundedTextBox();
            this._deviceNameLabel = new Label();
            this._deviceName = new RoundedTextBox();
            this._brandLabel = new Label();
            this._brand = new RoundedTextBox();
            this._cameraTypeLabel = new Label();
            this._cameraType = new RoundedTextBox();
            this._enabled = new CheckBox();
            this._commCard = new Panel();
            this._commLayout = new TableLayoutPanel();
            this._commTitle = new Label();
            this._ipAddressLabel = new Label();
            this._ipAddress = new RoundedTextBox();
            this._portLabel = new Label();
            this._port = new RoundedTextBox();
            this._timeoutCard = new Panel();
            this._timeoutLayout = new TableLayoutPanel();
            this._timeoutTitle = new Label();
            this._connectTimeoutLabel = new Label();
            this._connectTimeout = new RoundedTextBox();
            this._receiveTimeoutLabel = new Label();
            this._receiveTimeout = new RoundedTextBox();
            this._layout.SuspendLayout();
            this._infoCard.SuspendLayout();
            this._infoLayout.SuspendLayout();
            this._commCard.SuspendLayout();
            this._commLayout.SuspendLayout();
            this._timeoutCard.SuspendLayout();
            this._timeoutLayout.SuspendLayout();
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
            this._layout.Controls.Add(this._commCard, 0, 2);
            this._layout.Controls.Add(this._timeoutCard, 0, 3);
            this._layout.Dock = DockStyle.Top;
            this._layout.Name = "_layout";
            this._layout.Padding = new Padding(0, 4, 0, 8);
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 
            // _pageTitle
            // 
            this._pageTitle.AutoSize = true;
            this._pageTitle.Dock = DockStyle.Fill;
            this._pageTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            this._pageTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Text = "相机设备配置";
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
            this._infoCard.Margin = new Padding(0, 0, 0, 8);
            this._infoCard.Padding = new Padding(10, 8, 10, 8);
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
            this._infoLayout.Controls.Add(this._keyLabel, 0, 1);
            this._infoLayout.Controls.Add(this._deviceNameLabel, 1, 1);
            this._infoLayout.Controls.Add(this._key, 0, 2);
            this._infoLayout.Controls.Add(this._deviceName, 1, 2);
            this._infoLayout.Controls.Add(this._brandLabel, 0, 3);
            this._infoLayout.Controls.Add(this._cameraTypeLabel, 1, 3);
            this._infoLayout.Controls.Add(this._brand, 0, 4);
            this._infoLayout.Controls.Add(this._cameraType, 1, 4);
            this._infoLayout.Controls.Add(this._enabled, 0, 5);
            this._infoLayout.SetColumnSpan(this._enabled, 2);
            this._infoLayout.Dock = DockStyle.Top;
            this._infoLayout.Name = "_cardLayout";
            this._infoLayout.RowCount = 6;
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            // 
            // _infoTitle
            // 
            this._infoTitle.AutoSize = true;
            this._infoTitle.Dock = DockStyle.Fill;
            this._infoTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._infoTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._infoTitle.Margin = new Padding(0, 0, 0, 4);
            this._infoTitle.Text = "设备信息";
            this._infoTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _keyLabel
            // 
            this._keyLabel.AutoSize = true;
            this._keyLabel.Dock = DockStyle.Fill;
            this._keyLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._keyLabel.Margin = new Padding(0, 4, 8, 0);
            this._keyLabel.Text = "设备 Key";
            this._keyLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _key
            // 
            this._key.Dock = DockStyle.Fill;
            this._key.Margin = new Padding(0, 2, 8, 4);
            this._key.MinimumSize = new Size(40, 32);
            this._key.Name = "_key";
            this._key.ReadOnly = true;
            // 
            // _deviceNameLabel
            // 
            this._deviceNameLabel.AutoSize = true;
            this._deviceNameLabel.Dock = DockStyle.Fill;
            this._deviceNameLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._deviceNameLabel.Margin = new Padding(0, 4, 8, 0);
            this._deviceNameLabel.Text = "设备名称";
            this._deviceNameLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _deviceName
            // 
            this._deviceName.Dock = DockStyle.Fill;
            this._deviceName.Margin = new Padding(0, 2, 8, 4);
            this._deviceName.MinimumSize = new Size(40, 32);
            this._deviceName.Name = "_deviceName";
            this._deviceName.ReadOnly = true;
            // 
            // _brandLabel
            // 
            this._brandLabel.AutoSize = true;
            this._brandLabel.Dock = DockStyle.Fill;
            this._brandLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._brandLabel.Margin = new Padding(0, 4, 8, 0);
            this._brandLabel.Text = "相机品牌";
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
            this._cameraTypeLabel.Text = "相机类型";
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
            // _enabled
            // 
            this._enabled.AutoSize = true;
            this._enabled.Dock = DockStyle.Left;
            this._enabled.Enabled = false;
            this._enabled.ForeColor = Color.Gainsboro;
            this._enabled.Margin = new Padding(0, 6, 0, 0);
            this._enabled.Name = "_enabled";
            this._enabled.Text = "启用当前设备";
            this._enabled.ThreeState = true;
            this._enabled.UseVisualStyleBackColor = true;
            // 
            // _commCard
            // 
            this._commCard.AutoSize = true;
            this._commCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._commCard.BackColor = Color.FromArgb(42, 44, 70);
            this._commCard.BorderStyle = BorderStyle.FixedSingle;
            this._commCard.Controls.Add(this._commLayout);
            this._commCard.Dock = DockStyle.Top;
            this._commCard.Margin = new Padding(0, 0, 0, 8);
            this._commCard.Padding = new Padding(10, 8, 10, 8);
            // 
            // _commLayout
            // 
            this._commLayout.AutoSize = true;
            this._commLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._commLayout.ColumnCount = 2;
            this._commLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._commLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._commLayout.Controls.Add(this._commTitle, 0, 0);
            this._commLayout.SetColumnSpan(this._commTitle, 2);
            this._commLayout.Controls.Add(this._ipAddressLabel, 0, 1);
            this._commLayout.Controls.Add(this._portLabel, 1, 1);
            this._commLayout.Controls.Add(this._ipAddress, 0, 2);
            this._commLayout.Controls.Add(this._port, 1, 2);
            this._commLayout.Dock = DockStyle.Top;
            this._commLayout.Name = "_cardLayout";
            this._commLayout.RowCount = 3;
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _commTitle
            // 
            this._commTitle.AutoSize = true;
            this._commTitle.Dock = DockStyle.Fill;
            this._commTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._commTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._commTitle.Margin = new Padding(0, 0, 0, 4);
            this._commTitle.Text = "通信配置";
            this._commTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _ipAddressLabel
            // 
            this._ipAddressLabel.AutoSize = true;
            this._ipAddressLabel.Dock = DockStyle.Fill;
            this._ipAddressLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._ipAddressLabel.Margin = new Padding(0, 4, 8, 0);
            this._ipAddressLabel.Text = "IP 地址";
            this._ipAddressLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _ipAddress
            // 
            this._ipAddress.Dock = DockStyle.Fill;
            this._ipAddress.Margin = new Padding(0, 2, 8, 4);
            this._ipAddress.MinimumSize = new Size(40, 32);
            this._ipAddress.Name = "_ipAddress";
            this._ipAddress.ReadOnly = true;
            // 
            // _portLabel
            // 
            this._portLabel.AutoSize = true;
            this._portLabel.Dock = DockStyle.Fill;
            this._portLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._portLabel.Margin = new Padding(0, 4, 8, 0);
            this._portLabel.Text = "端口";
            this._portLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _port
            // 
            this._port.Dock = DockStyle.Fill;
            this._port.Margin = new Padding(0, 2, 8, 4);
            this._port.MinimumSize = new Size(40, 32);
            this._port.Name = "_port";
            this._port.ReadOnly = true;
            // 
            // _timeoutCard
            // 
            this._timeoutCard.AutoSize = true;
            this._timeoutCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._timeoutCard.BackColor = Color.FromArgb(42, 44, 70);
            this._timeoutCard.BorderStyle = BorderStyle.FixedSingle;
            this._timeoutCard.Controls.Add(this._timeoutLayout);
            this._timeoutCard.Dock = DockStyle.Top;
            this._timeoutCard.Margin = new Padding(0, 0, 0, 8);
            this._timeoutCard.Padding = new Padding(10, 8, 10, 8);
            // 
            // _timeoutLayout
            // 
            this._timeoutLayout.AutoSize = true;
            this._timeoutLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._timeoutLayout.ColumnCount = 2;
            this._timeoutLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._timeoutLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._timeoutLayout.Controls.Add(this._timeoutTitle, 0, 0);
            this._timeoutLayout.SetColumnSpan(this._timeoutTitle, 2);
            this._timeoutLayout.Controls.Add(this._connectTimeoutLabel, 0, 1);
            this._timeoutLayout.Controls.Add(this._receiveTimeoutLabel, 1, 1);
            this._timeoutLayout.Controls.Add(this._connectTimeout, 0, 2);
            this._timeoutLayout.Controls.Add(this._receiveTimeout, 1, 2);
            this._timeoutLayout.Dock = DockStyle.Top;
            this._timeoutLayout.Name = "_cardLayout";
            this._timeoutLayout.RowCount = 3;
            this._timeoutLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._timeoutLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._timeoutLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _timeoutTitle
            // 
            this._timeoutTitle.AutoSize = true;
            this._timeoutTitle.Dock = DockStyle.Fill;
            this._timeoutTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._timeoutTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._timeoutTitle.Margin = new Padding(0, 0, 0, 4);
            this._timeoutTitle.Text = "超时配置";
            this._timeoutTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _connectTimeoutLabel
            // 
            this._connectTimeoutLabel.AutoSize = true;
            this._connectTimeoutLabel.Dock = DockStyle.Fill;
            this._connectTimeoutLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._connectTimeoutLabel.Margin = new Padding(0, 4, 8, 0);
            this._connectTimeoutLabel.Text = "连接超时 (ms)";
            this._connectTimeoutLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _connectTimeout
            // 
            this._connectTimeout.Dock = DockStyle.Fill;
            this._connectTimeout.Margin = new Padding(0, 2, 8, 4);
            this._connectTimeout.MinimumSize = new Size(40, 32);
            this._connectTimeout.Name = "_connectTimeout";
            this._connectTimeout.ReadOnly = true;
            // 
            // _receiveTimeoutLabel
            // 
            this._receiveTimeoutLabel.AutoSize = true;
            this._receiveTimeoutLabel.Dock = DockStyle.Fill;
            this._receiveTimeoutLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._receiveTimeoutLabel.Margin = new Padding(0, 4, 8, 0);
            this._receiveTimeoutLabel.Text = "接收超时 (ms)";
            this._receiveTimeoutLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _receiveTimeout
            // 
            this._receiveTimeout.Dock = DockStyle.Fill;
            this._receiveTimeout.Margin = new Padding(0, 2, 8, 4);
            this._receiveTimeout.MinimumSize = new Size(40, 32);
            this._receiveTimeout.Name = "_receiveTimeout";
            this._receiveTimeout.ReadOnly = true;
            // 
            // CameraDeviceControl
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = Color.FromArgb(39, 42, 61);
            this.ForeColor = Color.Gainsboro;
            this.Controls.Add(this._layout);
            this.Name = "CameraDeviceControl";
            this.Size = new Size(640, 420);
            this._timeoutLayout.ResumeLayout(false);
            this._timeoutCard.ResumeLayout(false);
            this._commLayout.ResumeLayout(false);
            this._commCard.ResumeLayout(false);
            this._infoLayout.ResumeLayout(false);
            this._infoLayout.PerformLayout();
            this._infoCard.ResumeLayout(false);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}