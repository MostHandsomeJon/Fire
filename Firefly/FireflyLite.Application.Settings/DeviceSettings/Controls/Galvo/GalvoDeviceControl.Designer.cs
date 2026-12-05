using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class GalvoDeviceControl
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
        private CheckBox _enabled;
        private Panel _commonCard;
        private TableLayoutPanel _commonLayout;
        private Label _commonTitle;
        private Label _laserTypeLabel;
        private DarkComboBox _laserType;
        private Label _galvoProtocolLabel;
        private DarkComboBox _galvoProtocol;
        private Panel _commCard;
        private TableLayoutPanel _commLayout;
        private Label _commTitle;
        private Label _ipAddressLabel;
        private RoundedTextBox _ipAddress;
        private Label _portLabel;
        private RoundedTextBox _port;
        private Label _serialNumberLabel;
        private RoundedTextBox _serialNumber;
        private Label _ethernetConfigLabel;
        private FlowLayoutPanel _ethernetHost;
        private RoundedTextBox _ethernetConfig;
        private SecondaryButton _browseEthernet;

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
            this._enabled = new CheckBox();
            this._commonCard = new Panel();
            this._commonLayout = new TableLayoutPanel();
            this._commonTitle = new Label();
            this._laserTypeLabel = new Label();
            this._laserType = new DarkComboBox();
            this._galvoProtocolLabel = new Label();
            this._galvoProtocol = new DarkComboBox();
            this._commCard = new Panel();
            this._commLayout = new TableLayoutPanel();
            this._commTitle = new Label();
            this._ipAddressLabel = new Label();
            this._ipAddress = new RoundedTextBox();
            this._portLabel = new Label();
            this._port = new RoundedTextBox();
            this._serialNumberLabel = new Label();
            this._serialNumber = new RoundedTextBox();
            this._ethernetConfigLabel = new Label();
            this._ethernetHost = new FlowLayoutPanel();
            this._ethernetConfig = new RoundedTextBox();
            this._browseEthernet = new SecondaryButton();
            this._layout.SuspendLayout();
            this._infoCard.SuspendLayout();
            this._infoLayout.SuspendLayout();
            this._commonCard.SuspendLayout();
            this._commonLayout.SuspendLayout();
            this._commCard.SuspendLayout();
            this._commLayout.SuspendLayout();
            this._ethernetHost.SuspendLayout();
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
            this._layout.Controls.Add(this._commonCard, 0, 2);
            this._layout.Controls.Add(this._commCard, 0, 3);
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
            this._pageTitle.Dock = DockStyle.Fill;
            this._pageTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            this._pageTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Text = "振镜设备配置";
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
            this._infoLayout.Controls.Add(this._enabled, 0, 3);
            this._infoLayout.SetColumnSpan(this._enabled, 2);
            this._infoLayout.Dock = DockStyle.Top;
            this._infoLayout.RowCount = 4;
            this._infoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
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
            // _enabled
            // 
            this._enabled.AutoSize = true;
            this._enabled.Dock = DockStyle.Left;
            this._enabled.Enabled = false;
            this._enabled.ForeColor = Color.Gainsboro;
            this._enabled.Margin = new Padding(0, 6, 0, 0);
            this._enabled.Name = "_enabled";
            this._enabled.Text = "启用设备";
            this._enabled.ThreeState = true;
            // 
            // _commonCard
            // 
            this._commonCard.AutoSize = true;
            this._commonCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._commonCard.BackColor = Color.FromArgb(42, 44, 70);
            this._commonCard.BorderStyle = BorderStyle.FixedSingle;
            this._commonCard.Controls.Add(this._commonLayout);
            this._commonCard.Dock = DockStyle.Top;
            this._commonCard.Margin = new Padding(0, 0, 0, 8);
            this._commonCard.Padding = new Padding(10, 8, 10, 8);
            // 
            // _commonLayout
            // 
            this._commonLayout.AutoSize = true;
            this._commonLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._commonLayout.ColumnCount = 2;
            this._commonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._commonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._commonLayout.Controls.Add(this._commonTitle, 0, 0);
            this._commonLayout.SetColumnSpan(this._commonTitle, 2);
            this._commonLayout.Controls.Add(this._laserTypeLabel, 0, 1);
            this._commonLayout.Controls.Add(this._galvoProtocolLabel, 1, 1);
            this._commonLayout.Controls.Add(this._laserType, 0, 2);
            this._commonLayout.Controls.Add(this._galvoProtocol, 1, 2);
            this._commonLayout.Dock = DockStyle.Top;
            this._commonLayout.RowCount = 3;
            this._commonLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._commonLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._commonLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _commonTitle
            // 
            this._commonTitle.AutoSize = true;
            this._commonTitle.Dock = DockStyle.Fill;
            this._commonTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._commonTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._commonTitle.Margin = new Padding(0, 0, 0, 4);
            this._commonTitle.Text = "公共参数";
            this._commonTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _laserTypeLabel
            // 
            this._laserTypeLabel.AutoSize = true;
            this._laserTypeLabel.Dock = DockStyle.Fill;
            this._laserTypeLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._laserTypeLabel.Margin = new Padding(0, 4, 8, 0);
            this._laserTypeLabel.Text = "激光器类型";
            this._laserTypeLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _laserType
            // 
            this._laserType.Dock = DockStyle.Fill;
            this._laserType.Enabled = false;
            this._laserType.Margin = new Padding(0, 2, 8, 4);
            this._laserType.MinimumSize = new Size(80, 32);
            this._laserType.Name = "_laserType";
            // 
            // _galvoProtocolLabel
            // 
            this._galvoProtocolLabel.AutoSize = true;
            this._galvoProtocolLabel.Dock = DockStyle.Fill;
            this._galvoProtocolLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._galvoProtocolLabel.Margin = new Padding(0, 4, 8, 0);
            this._galvoProtocolLabel.Text = "振镜协议";
            this._galvoProtocolLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _galvoProtocol
            // 
            this._galvoProtocol.Dock = DockStyle.Fill;
            this._galvoProtocol.Enabled = false;
            this._galvoProtocol.Margin = new Padding(0, 2, 8, 4);
            this._galvoProtocol.MinimumSize = new Size(80, 32);
            this._galvoProtocol.Name = "_galvoProtocol";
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
            this._commLayout.Controls.Add(this._serialNumberLabel, 0, 3);
            this._commLayout.SetColumnSpan(this._serialNumberLabel, 2);
            this._commLayout.Controls.Add(this._serialNumber, 0, 4);
            this._commLayout.SetColumnSpan(this._serialNumber, 2);
            this._commLayout.Controls.Add(this._ethernetConfigLabel, 0, 5);
            this._commLayout.SetColumnSpan(this._ethernetConfigLabel, 2);
            this._commLayout.Controls.Add(this._ethernetHost, 0, 6);
            this._commLayout.SetColumnSpan(this._ethernetHost, 2);
            this._commLayout.Dock = DockStyle.Top;
            this._commLayout.RowCount = 7;
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._commLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            // 
            // _commTitle
            // 
            this._commTitle.AutoSize = true;
            this._commTitle.Dock = DockStyle.Fill;
            this._commTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._commTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._commTitle.Margin = new Padding(0, 0, 0, 4);
            this._commTitle.Text = "通信信息";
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
            // _serialNumberLabel
            // 
            this._serialNumberLabel.AutoSize = true;
            this._serialNumberLabel.Dock = DockStyle.Fill;
            this._serialNumberLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._serialNumberLabel.Margin = new Padding(0, 4, 8, 0);
            this._serialNumberLabel.Text = "板卡序列号";
            this._serialNumberLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _serialNumber
            // 
            this._serialNumber.Dock = DockStyle.Fill;
            this._serialNumber.Margin = new Padding(0, 2, 8, 4);
            this._serialNumber.MinimumSize = new Size(40, 32);
            this._serialNumber.Name = "_serialNumber";
            this._serialNumber.ReadOnly = true;
            // 
            // _ethernetConfigLabel
            // 
            this._ethernetConfigLabel.AutoSize = true;
            this._ethernetConfigLabel.Dock = DockStyle.Fill;
            this._ethernetConfigLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._ethernetConfigLabel.Margin = new Padding(0, 4, 8, 0);
            this._ethernetConfigLabel.Text = "网口配置文件";
            this._ethernetConfigLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _ethernetHost
            // 
            this._ethernetHost.AutoSize = true;
            this._ethernetHost.Controls.Add(this._ethernetConfig);
            this._ethernetHost.Controls.Add(this._browseEthernet);
            this._ethernetHost.Dock = DockStyle.Fill;
            this._ethernetHost.WrapContents = false;
            // 
            // _ethernetConfig
            // 
            this._ethernetConfig.Dock = DockStyle.None;
            this._ethernetConfig.Margin = new Padding(0, 2, 8, 4);
            this._ethernetConfig.MinimumSize = new Size(40, 32);
            this._ethernetConfig.Name = "_ethernetConfig";
            this._ethernetConfig.ReadOnly = true;
            this._ethernetConfig.Width = 420;
            // 
            // _browseEthernet
            // 
            this._browseEthernet.Enabled = false;
            this._browseEthernet.Margin = new Padding(0, 2, 0, 0);
            this._browseEthernet.Name = "_browseEthernet";
            this._browseEthernet.Size = new Size(36, 28);
            this._browseEthernet.Text = "…";
            // 
            // GalvoDeviceControl
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = Color.FromArgb(39, 42, 61);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "GalvoDeviceControl";
            this.Size = new Size(640, 480);
            this._ethernetHost.ResumeLayout(false);
            this._commLayout.ResumeLayout(false);
            this._commCard.ResumeLayout(false);
            this._commonLayout.ResumeLayout(false);
            this._commonCard.ResumeLayout(false);
            this._infoLayout.ResumeLayout(false);
            this._infoCard.ResumeLayout(false);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}