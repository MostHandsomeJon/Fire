using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class KwmCaptureControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _basicCard;
        private TableLayoutPanel _basicLayout;
        private Label _basicTitle;
        private Label _engineModeLabel;
        private DarkComboBox _engineMode;
        private Label _gainLabel;
        private RoundedTextBox _gain;
        private Label _exposureTimeLabel;
        private RoundedTextBox _exposureTime;
        private Label _ledCurrentLabel;
        private RoundedTextBox _ledCurrent;
        private Label _confidenceLabel;
        private RoundedTextBox _confidence;
        private Label _smoothLevelLabel;
        private RoundedTextBox _smoothLevel;
        private CheckBox _applyBeforeCapture;
        private Panel _displayCard;
        private TableLayoutPanel _displayLayout;
        private Label _displayTitle;
        private Label _depthRangeLabel;
        private FlowLayoutPanel _depthRangeHost;
        private RoundedTextBox _depthMin;
        private Label _depthToLabel;
        private RoundedTextBox _depthMax;
        private CheckBox _showOverexposure;
        private Panel _exposureCard;
        private TableLayoutPanel _exposureLayout;
        private Label _exposureTitle;
        private FlowLayoutPanel _modeTabs;
        private Button _modeSingle;
        private Button _modeRepeat;
        private Button _modeHdr;
        private Panel _modeHost;
        private Panel _singlePanel;
        private Label _singleHint;
        private Panel _repeatPanel;
        private Label _repeatCountLabel;
        private RoundedTextBox _repeatCount;
        private Panel _hdrPanel;
        private KwmHdrControl _hdr;
        private Label _modeHint;

        private void InitializeComponent()
        {
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._pageTitle = new System.Windows.Forms.Label();
            this._basicCard = new System.Windows.Forms.Panel();
            this._basicLayout = new System.Windows.Forms.TableLayoutPanel();
            this._basicTitle = new System.Windows.Forms.Label();
            this._engineModeLabel = new System.Windows.Forms.Label();
            this._gainLabel = new System.Windows.Forms.Label();
            this._engineMode = new FireflyLite.Application.UI.ControlStyle.DarkComboBox();
            this._gain = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._exposureTimeLabel = new System.Windows.Forms.Label();
            this._ledCurrentLabel = new System.Windows.Forms.Label();
            this._exposureTime = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._ledCurrent = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._confidenceLabel = new System.Windows.Forms.Label();
            this._smoothLevelLabel = new System.Windows.Forms.Label();
            this._confidence = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._smoothLevel = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._applyBeforeCapture = new System.Windows.Forms.CheckBox();
            this._displayCard = new System.Windows.Forms.Panel();
            this._displayLayout = new System.Windows.Forms.TableLayoutPanel();
            this._displayTitle = new System.Windows.Forms.Label();
            this._depthRangeLabel = new System.Windows.Forms.Label();
            this._depthRangeHost = new System.Windows.Forms.FlowLayoutPanel();
            this._depthMin = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._depthToLabel = new System.Windows.Forms.Label();
            this._depthMax = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._showOverexposure = new System.Windows.Forms.CheckBox();
            this._exposureCard = new System.Windows.Forms.Panel();
            this._exposureLayout = new System.Windows.Forms.TableLayoutPanel();
            this._exposureTitle = new System.Windows.Forms.Label();
            this._modeTabs = new System.Windows.Forms.FlowLayoutPanel();
            this._modeSingle = new System.Windows.Forms.Button();
            this._modeRepeat = new System.Windows.Forms.Button();
            this._modeHdr = new System.Windows.Forms.Button();
            this._modeHost = new System.Windows.Forms.Panel();
            this._hdrPanel = new System.Windows.Forms.Panel();
            this._hdr = new FireflyLite.Application.Settings.DeviceSettings.KwmHdrControl();
            this._repeatPanel = new System.Windows.Forms.Panel();
            this._repeatCount = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._repeatCountLabel = new System.Windows.Forms.Label();
            this._singlePanel = new System.Windows.Forms.Panel();
            this._singleHint = new System.Windows.Forms.Label();
            this._modeHint = new System.Windows.Forms.Label();
            this._layout.SuspendLayout();
            this._basicCard.SuspendLayout();
            this._basicLayout.SuspendLayout();
            this._displayCard.SuspendLayout();
            this._displayLayout.SuspendLayout();
            this._depthRangeHost.SuspendLayout();
            this._exposureCard.SuspendLayout();
            this._exposureLayout.SuspendLayout();
            this._modeTabs.SuspendLayout();
            this._modeHost.SuspendLayout();
            this._hdrPanel.SuspendLayout();
            this._repeatPanel.SuspendLayout();
            this._singlePanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._basicCard, 0, 1);
            this._layout.Controls.Add(this._displayCard, 0, 2);
            this._layout.Controls.Add(this._exposureCard, 0, 3);
            this._layout.Controls.Add(this._modeHint, 0, 4);
            this._layout.Dock = System.Windows.Forms.DockStyle.Top;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.Size = new System.Drawing.Size(640, 604);
            this._layout.TabIndex = 0;
            // 
            // _pageTitle
            // 
            this._pageTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pageTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 11F, System.Drawing.FontStyle.Bold);
            this._pageTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._pageTitle.Location = new System.Drawing.Point(11, 4);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Size = new System.Drawing.Size(618, 36);
            this._pageTitle.TabIndex = 0;
            this._pageTitle.Text = "Kwm 相机采集参数";
            this._pageTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _basicCard
            // 
            this._basicCard.AutoSize = true;
            this._basicCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._basicCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._basicCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._basicCard.Controls.Add(this._basicLayout);
            this._basicCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._basicCard.Location = new System.Drawing.Point(8, 40);
            this._basicCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._basicCard.Name = "_basicCard";
            this._basicCard.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._basicCard.Size = new System.Drawing.Size(624, 248);
            this._basicCard.TabIndex = 1;
            // 
            // _basicLayout
            // 
            this._basicLayout.AutoSize = true;
            this._basicLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._basicLayout.ColumnCount = 2;
            this._basicLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicLayout.Controls.Add(this._basicTitle, 0, 0);
            this._basicLayout.Controls.Add(this._engineModeLabel, 0, 1);
            this._basicLayout.Controls.Add(this._gainLabel, 1, 1);
            this._basicLayout.Controls.Add(this._engineMode, 0, 2);
            this._basicLayout.Controls.Add(this._gain, 1, 2);
            this._basicLayout.Controls.Add(this._exposureTimeLabel, 0, 3);
            this._basicLayout.Controls.Add(this._ledCurrentLabel, 1, 3);
            this._basicLayout.Controls.Add(this._exposureTime, 0, 4);
            this._basicLayout.Controls.Add(this._ledCurrent, 1, 4);
            this._basicLayout.Controls.Add(this._confidenceLabel, 0, 5);
            this._basicLayout.Controls.Add(this._smoothLevelLabel, 1, 5);
            this._basicLayout.Controls.Add(this._confidence, 0, 6);
            this._basicLayout.Controls.Add(this._smoothLevel, 1, 6);
            this._basicLayout.Controls.Add(this._applyBeforeCapture, 0, 7);
            this._basicLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._basicLayout.Location = new System.Drawing.Point(12, 10);
            this._basicLayout.Name = "_basicLayout";
            this._basicLayout.RowCount = 8;
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicLayout.Size = new System.Drawing.Size(598, 224);
            this._basicLayout.TabIndex = 0;
            // 
            // _basicTitle
            // 
            this._basicTitle.AutoSize = true;
            this._basicLayout.SetColumnSpan(this._basicTitle, 2);
            this._basicTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._basicTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._basicTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._basicTitle.Location = new System.Drawing.Point(0, 0);
            this._basicTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._basicTitle.Name = "_basicTitle";
            this._basicTitle.Size = new System.Drawing.Size(598, 24);
            this._basicTitle.TabIndex = 0;
            this._basicTitle.Text = "基础参数";
            this._basicTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _engineModeLabel
            // 
            this._engineModeLabel.AutoSize = true;
            this._engineModeLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._engineModeLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._engineModeLabel.Location = new System.Drawing.Point(0, 32);
            this._engineModeLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._engineModeLabel.Name = "_engineModeLabel";
            this._engineModeLabel.Size = new System.Drawing.Size(291, 24);
            this._engineModeLabel.TabIndex = 1;
            this._engineModeLabel.Text = "引擎模式";
            this._engineModeLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _gainLabel
            // 
            this._gainLabel.AutoSize = true;
            this._gainLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gainLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._gainLabel.Location = new System.Drawing.Point(299, 32);
            this._gainLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._gainLabel.Name = "_gainLabel";
            this._gainLabel.Size = new System.Drawing.Size(291, 24);
            this._gainLabel.TabIndex = 2;
            this._gainLabel.Text = "增益";
            this._gainLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _engineMode
            // 
            this._engineMode.ArrowColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(242)))));
            this._engineMode.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._engineMode.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._engineMode.Dock = System.Windows.Forms.DockStyle.Fill;
            this._engineMode.Enabled = false;
            this._engineMode.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(80)))), ((int)(((byte)(180)))), ((int)(((byte)(222)))));
            this._engineMode.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._engineMode.HoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(153)))), ((int)(((byte)(184)))));
            this._engineMode.ItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._engineMode.Location = new System.Drawing.Point(0, 58);
            this._engineMode.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._engineMode.MinimumSize = new System.Drawing.Size(80, 32);
            this._engineMode.Name = "_engineMode";
            this._engineMode.Padding = new System.Windows.Forms.Padding(1);
            this._engineMode.PlaceholderColor = System.Drawing.Color.FromArgb(((int)(((byte)(193)))), ((int)(((byte)(202)))), ((int)(((byte)(221)))));
            this._engineMode.SelectedItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(71)))), ((int)(((byte)(98)))));
            this._engineMode.SelectedItemForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this._engineMode.Size = new System.Drawing.Size(291, 32);
            this._engineMode.TabIndex = 3;
            this._engineMode.TabStop = false;
            // 
            // _gain
            // 
            this._gain.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._gain.Dock = System.Windows.Forms.DockStyle.Fill;
            this._gain.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._gain.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._gain.Location = new System.Drawing.Point(299, 58);
            this._gain.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._gain.MinimumSize = new System.Drawing.Size(40, 32);
            this._gain.Name = "_gain";
            this._gain.ReadOnly = true;
            this._gain.Size = new System.Drawing.Size(291, 28);
            this._gain.TabIndex = 4;
            // 
            // _exposureTimeLabel
            // 
            this._exposureTimeLabel.AutoSize = true;
            this._exposureTimeLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposureTimeLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._exposureTimeLabel.Location = new System.Drawing.Point(0, 88);
            this._exposureTimeLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._exposureTimeLabel.Name = "_exposureTimeLabel";
            this._exposureTimeLabel.Size = new System.Drawing.Size(291, 24);
            this._exposureTimeLabel.TabIndex = 5;
            this._exposureTimeLabel.Text = "曝光时间 (μs)";
            this._exposureTimeLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _ledCurrentLabel
            // 
            this._ledCurrentLabel.AutoSize = true;
            this._ledCurrentLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._ledCurrentLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._ledCurrentLabel.Location = new System.Drawing.Point(299, 88);
            this._ledCurrentLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._ledCurrentLabel.Name = "_ledCurrentLabel";
            this._ledCurrentLabel.Size = new System.Drawing.Size(291, 24);
            this._ledCurrentLabel.TabIndex = 6;
            this._ledCurrentLabel.Text = "投影亮度";
            this._ledCurrentLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _exposureTime
            // 
            this._exposureTime.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._exposureTime.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposureTime.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._exposureTime.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._exposureTime.Location = new System.Drawing.Point(0, 114);
            this._exposureTime.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._exposureTime.MinimumSize = new System.Drawing.Size(40, 32);
            this._exposureTime.Name = "_exposureTime";
            this._exposureTime.ReadOnly = true;
            this._exposureTime.Size = new System.Drawing.Size(291, 28);
            this._exposureTime.TabIndex = 7;
            // 
            // _ledCurrent
            // 
            this._ledCurrent.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._ledCurrent.Dock = System.Windows.Forms.DockStyle.Fill;
            this._ledCurrent.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._ledCurrent.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._ledCurrent.Location = new System.Drawing.Point(299, 114);
            this._ledCurrent.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._ledCurrent.MinimumSize = new System.Drawing.Size(40, 32);
            this._ledCurrent.Name = "_ledCurrent";
            this._ledCurrent.ReadOnly = true;
            this._ledCurrent.Size = new System.Drawing.Size(291, 28);
            this._ledCurrent.TabIndex = 8;
            // 
            // _confidenceLabel
            // 
            this._confidenceLabel.AutoSize = true;
            this._confidenceLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._confidenceLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._confidenceLabel.Location = new System.Drawing.Point(0, 144);
            this._confidenceLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._confidenceLabel.Name = "_confidenceLabel";
            this._confidenceLabel.Size = new System.Drawing.Size(291, 24);
            this._confidenceLabel.TabIndex = 9;
            this._confidenceLabel.Text = "置信度阈值";
            this._confidenceLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _smoothLevelLabel
            // 
            this._smoothLevelLabel.AutoSize = true;
            this._smoothLevelLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._smoothLevelLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._smoothLevelLabel.Location = new System.Drawing.Point(299, 144);
            this._smoothLevelLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._smoothLevelLabel.Name = "_smoothLevelLabel";
            this._smoothLevelLabel.Size = new System.Drawing.Size(291, 24);
            this._smoothLevelLabel.TabIndex = 10;
            this._smoothLevelLabel.Text = "平滑等级";
            this._smoothLevelLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _confidence
            // 
            this._confidence.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._confidence.Dock = System.Windows.Forms.DockStyle.Fill;
            this._confidence.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._confidence.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._confidence.Location = new System.Drawing.Point(0, 170);
            this._confidence.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._confidence.MinimumSize = new System.Drawing.Size(40, 32);
            this._confidence.Name = "_confidence";
            this._confidence.ReadOnly = true;
            this._confidence.Size = new System.Drawing.Size(291, 28);
            this._confidence.TabIndex = 11;
            // 
            // _smoothLevel
            // 
            this._smoothLevel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._smoothLevel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._smoothLevel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._smoothLevel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._smoothLevel.Location = new System.Drawing.Point(299, 170);
            this._smoothLevel.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._smoothLevel.MinimumSize = new System.Drawing.Size(40, 32);
            this._smoothLevel.Name = "_smoothLevel";
            this._smoothLevel.ReadOnly = true;
            this._smoothLevel.Size = new System.Drawing.Size(291, 28);
            this._smoothLevel.TabIndex = 12;
            // 
            // _applyBeforeCapture
            // 
            this._applyBeforeCapture.AutoSize = true;
            this._basicLayout.SetColumnSpan(this._applyBeforeCapture, 2);
            this._applyBeforeCapture.Dock = System.Windows.Forms.DockStyle.Left;
            this._applyBeforeCapture.Enabled = false;
            this._applyBeforeCapture.ForeColor = System.Drawing.Color.Gainsboro;
            this._applyBeforeCapture.Location = new System.Drawing.Point(0, 202);
            this._applyBeforeCapture.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this._applyBeforeCapture.Name = "_applyBeforeCapture";
            this._applyBeforeCapture.Size = new System.Drawing.Size(134, 22);
            this._applyBeforeCapture.TabIndex = 13;
            this._applyBeforeCapture.Text = "拍照前写入参数";
            this._applyBeforeCapture.ThreeState = true;
            // 
            // _displayCard
            // 
            this._displayCard.AutoSize = true;
            this._displayCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._displayCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._displayCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._displayCard.Controls.Add(this._displayLayout);
            this._displayCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._displayCard.Location = new System.Drawing.Point(8, 300);
            this._displayCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._displayCard.Name = "_displayCard";
            this._displayCard.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._displayCard.Size = new System.Drawing.Size(624, 136);
            this._displayCard.TabIndex = 2;
            // 
            // _displayLayout
            // 
            this._displayLayout.AutoSize = true;
            this._displayLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._displayLayout.ColumnCount = 1;
            this._displayLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._displayLayout.Controls.Add(this._displayTitle, 0, 0);
            this._displayLayout.Controls.Add(this._depthRangeLabel, 0, 1);
            this._displayLayout.Controls.Add(this._depthRangeHost, 0, 2);
            this._displayLayout.Controls.Add(this._showOverexposure, 0, 3);
            this._displayLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._displayLayout.Location = new System.Drawing.Point(12, 10);
            this._displayLayout.Name = "_displayLayout";
            this._displayLayout.RowCount = 4;
            this._displayLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._displayLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._displayLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._displayLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._displayLayout.Size = new System.Drawing.Size(598, 112);
            this._displayLayout.TabIndex = 0;
            // 
            // _displayTitle
            // 
            this._displayTitle.AutoSize = true;
            this._displayTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._displayTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._displayTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._displayTitle.Location = new System.Drawing.Point(0, 0);
            this._displayTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._displayTitle.Name = "_displayTitle";
            this._displayTitle.Size = new System.Drawing.Size(598, 24);
            this._displayTitle.TabIndex = 0;
            this._displayTitle.Text = "显示参数";
            this._displayTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _depthRangeLabel
            // 
            this._depthRangeLabel.AutoSize = true;
            this._depthRangeLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._depthRangeLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._depthRangeLabel.Location = new System.Drawing.Point(0, 32);
            this._depthRangeLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._depthRangeLabel.Name = "_depthRangeLabel";
            this._depthRangeLabel.Size = new System.Drawing.Size(590, 24);
            this._depthRangeLabel.TabIndex = 1;
            this._depthRangeLabel.Text = "显示深度 (mm)";
            this._depthRangeLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _depthRangeHost
            // 
            this._depthRangeHost.AutoSize = true;
            this._depthRangeHost.Controls.Add(this._depthMin);
            this._depthRangeHost.Controls.Add(this._depthToLabel);
            this._depthRangeHost.Controls.Add(this._depthMax);
            this._depthRangeHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._depthRangeHost.Location = new System.Drawing.Point(3, 59);
            this._depthRangeHost.Name = "_depthRangeHost";
            this._depthRangeHost.Size = new System.Drawing.Size(592, 36);
            this._depthRangeHost.TabIndex = 2;
            this._depthRangeHost.WrapContents = false;
            // 
            // _depthMin
            // 
            this._depthMin.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._depthMin.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._depthMin.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._depthMin.Location = new System.Drawing.Point(0, 2);
            this._depthMin.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._depthMin.MinimumSize = new System.Drawing.Size(40, 32);
            this._depthMin.Name = "_depthMin";
            this._depthMin.ReadOnly = true;
            this._depthMin.Size = new System.Drawing.Size(120, 32);
            this._depthMin.TabIndex = 0;
            // 
            // _depthToLabel
            // 
            this._depthToLabel.AutoSize = true;
            this._depthToLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._depthToLabel.Location = new System.Drawing.Point(128, 8);
            this._depthToLabel.Margin = new System.Windows.Forms.Padding(0, 8, 8, 0);
            this._depthToLabel.Name = "_depthToLabel";
            this._depthToLabel.Size = new System.Drawing.Size(22, 15);
            this._depthToLabel.TabIndex = 1;
            this._depthToLabel.Text = "至";
            // 
            // _depthMax
            // 
            this._depthMax.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._depthMax.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._depthMax.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._depthMax.Location = new System.Drawing.Point(158, 2);
            this._depthMax.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this._depthMax.MinimumSize = new System.Drawing.Size(40, 32);
            this._depthMax.Name = "_depthMax";
            this._depthMax.ReadOnly = true;
            this._depthMax.Size = new System.Drawing.Size(120, 32);
            this._depthMax.TabIndex = 2;
            // 
            // _showOverexposure
            // 
            this._showOverexposure.AutoSize = true;
            this._showOverexposure.Dock = System.Windows.Forms.DockStyle.Left;
            this._showOverexposure.Enabled = false;
            this._showOverexposure.ForeColor = System.Drawing.Color.Gainsboro;
            this._showOverexposure.Location = new System.Drawing.Point(3, 87);
            this._showOverexposure.Name = "_showOverexposure";
            this._showOverexposure.Size = new System.Drawing.Size(119, 22);
            this._showOverexposure.TabIndex = 3;
            this._showOverexposure.Text = "显示过曝区域";
            this._showOverexposure.ThreeState = true;
            // 
            // _exposureCard
            // 
            this._exposureCard.AutoSize = true;
            this._exposureCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._exposureCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._exposureCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._exposureCard.Controls.Add(this._exposureLayout);
            this._exposureCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._exposureCard.Location = new System.Drawing.Point(8, 448);
            this._exposureCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._exposureCard.Name = "_exposureCard";
            this._exposureCard.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._exposureCard.Size = new System.Drawing.Size(624, 108);
            this._exposureCard.TabIndex = 3;
            // 
            // _exposureLayout
            // 
            this._exposureLayout.AutoSize = true;
            this._exposureLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._exposureLayout.ColumnCount = 1;
            this._exposureLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._exposureLayout.Controls.Add(this._exposureTitle, 0, 0);
            this._exposureLayout.Controls.Add(this._modeTabs, 0, 1);
            this._exposureLayout.Controls.Add(this._modeHost, 0, 2);
            this._exposureLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._exposureLayout.Location = new System.Drawing.Point(12, 10);
            this._exposureLayout.Name = "_exposureLayout";
            this._exposureLayout.RowCount = 3;
            this._exposureLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._exposureLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._exposureLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._exposureLayout.Size = new System.Drawing.Size(598, 84);
            this._exposureLayout.TabIndex = 0;
            // 
            // _exposureTitle
            // 
            this._exposureTitle.AutoSize = true;
            this._exposureTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._exposureTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._exposureTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._exposureTitle.Location = new System.Drawing.Point(0, 0);
            this._exposureTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._exposureTitle.Name = "_exposureTitle";
            this._exposureTitle.Size = new System.Drawing.Size(598, 24);
            this._exposureTitle.TabIndex = 0;
            this._exposureTitle.Text = "曝光模式";
            this._exposureTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _modeTabs
            // 
            this._modeTabs.AutoSize = true;
            this._modeTabs.Controls.Add(this._modeSingle);
            this._modeTabs.Controls.Add(this._modeRepeat);
            this._modeTabs.Controls.Add(this._modeHdr);
            this._modeTabs.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeTabs.Location = new System.Drawing.Point(3, 31);
            this._modeTabs.Name = "_modeTabs";
            this._modeTabs.Size = new System.Drawing.Size(592, 22);
            this._modeTabs.TabIndex = 1;
            this._modeTabs.WrapContents = false;
            // 
            // _modeSingle
            // 
            this._modeSingle.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(58)))), ((int)(((byte)(90)))));
            this._modeSingle.Cursor = System.Windows.Forms.Cursors.Hand;
            this._modeSingle.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._modeSingle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._modeSingle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(241)))));
            this._modeSingle.Location = new System.Drawing.Point(0, 0);
            this._modeSingle.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this._modeSingle.Name = "_modeSingle";
            this._modeSingle.Size = new System.Drawing.Size(96, 28);
            this._modeSingle.TabIndex = 0;
            this._modeSingle.Text = "单曝光";
            this._modeSingle.UseVisualStyleBackColor = false;
            // 
            // _modeRepeat
            // 
            this._modeRepeat.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(58)))), ((int)(((byte)(90)))));
            this._modeRepeat.Cursor = System.Windows.Forms.Cursors.Hand;
            this._modeRepeat.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._modeRepeat.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._modeRepeat.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(241)))));
            this._modeRepeat.Location = new System.Drawing.Point(104, 0);
            this._modeRepeat.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this._modeRepeat.Name = "_modeRepeat";
            this._modeRepeat.Size = new System.Drawing.Size(96, 28);
            this._modeRepeat.TabIndex = 1;
            this._modeRepeat.Text = "重复曝光";
            this._modeRepeat.UseVisualStyleBackColor = false;
            // 
            // _modeHdr
            // 
            this._modeHdr.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(58)))), ((int)(((byte)(90)))));
            this._modeHdr.Cursor = System.Windows.Forms.Cursors.Hand;
            this._modeHdr.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._modeHdr.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._modeHdr.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(241)))));
            this._modeHdr.Location = new System.Drawing.Point(208, 0);
            this._modeHdr.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this._modeHdr.Name = "_modeHdr";
            this._modeHdr.Size = new System.Drawing.Size(96, 28);
            this._modeHdr.TabIndex = 2;
            this._modeHdr.Text = "HDR";
            this._modeHdr.UseVisualStyleBackColor = false;
            // 
            // _modeHost
            // 
            this._modeHost.AutoSize = true;
            this._modeHost.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._modeHost.Controls.Add(this._hdrPanel);
            this._modeHost.Controls.Add(this._repeatPanel);
            this._modeHost.Controls.Add(this._singlePanel);
            this._modeHost.Dock = System.Windows.Forms.DockStyle.Top;
            this._modeHost.Location = new System.Drawing.Point(3, 59);
            this._modeHost.Name = "_modeHost";
            this._modeHost.Size = new System.Drawing.Size(592, 22);
            this._modeHost.TabIndex = 2;
            // 
            // _hdrPanel
            // 
            this._hdrPanel.AutoSize = true;
            this._hdrPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._hdrPanel.Controls.Add(this._hdr);
            this._hdrPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this._hdrPanel.Location = new System.Drawing.Point(0, 119);
            this._hdrPanel.Name = "_hdrPanel";
            this._hdrPanel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this._hdrPanel.Size = new System.Drawing.Size(592, 234);
            this._hdrPanel.TabIndex = 0;
            this._hdrPanel.Visible = false;
            // 
            // _hdr
            // 
            this._hdr.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._hdr.Dock = System.Windows.Forms.DockStyle.Top;
            this._hdr.ForeColor = System.Drawing.Color.Gainsboro;
            this._hdr.Location = new System.Drawing.Point(0, 0);
            this._hdr.Name = "_hdr";
            this._hdr.Size = new System.Drawing.Size(592, 226);
            this._hdr.TabIndex = 0;
            // 
            // _repeatPanel
            // 
            this._repeatPanel.AutoSize = true;
            this._repeatPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._repeatPanel.Controls.Add(this._repeatCount);
            this._repeatPanel.Controls.Add(this._repeatCountLabel);
            this._repeatPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this._repeatPanel.Location = new System.Drawing.Point(0, 56);
            this._repeatPanel.Name = "_repeatPanel";
            this._repeatPanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 12);
            this._repeatPanel.Size = new System.Drawing.Size(592, 63);
            this._repeatPanel.TabIndex = 1;
            this._repeatPanel.Visible = false;
            // 
            // _repeatCount
            // 
            this._repeatCount.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._repeatCount.Dock = System.Windows.Forms.DockStyle.Top;
            this._repeatCount.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._repeatCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._repeatCount.Location = new System.Drawing.Point(0, 19);
            this._repeatCount.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this._repeatCount.MinimumSize = new System.Drawing.Size(40, 32);
            this._repeatCount.Name = "_repeatCount";
            this._repeatCount.ReadOnly = true;
            this._repeatCount.Size = new System.Drawing.Size(592, 32);
            this._repeatCount.TabIndex = 0;
            // 
            // _repeatCountLabel
            // 
            this._repeatCountLabel.AutoSize = true;
            this._repeatCountLabel.Dock = System.Windows.Forms.DockStyle.Top;
            this._repeatCountLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._repeatCountLabel.Location = new System.Drawing.Point(0, 4);
            this._repeatCountLabel.Margin = new System.Windows.Forms.Padding(0);
            this._repeatCountLabel.Name = "_repeatCountLabel";
            this._repeatCountLabel.Size = new System.Drawing.Size(97, 15);
            this._repeatCountLabel.TabIndex = 1;
            this._repeatCountLabel.Text = "重复曝光次数";
            this._repeatCountLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _singlePanel
            // 
            this._singlePanel.AutoSize = true;
            this._singlePanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._singlePanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(38)))), ((int)(((byte)(54)))));
            this._singlePanel.Controls.Add(this._singleHint);
            this._singlePanel.Dock = System.Windows.Forms.DockStyle.Top;
            this._singlePanel.Location = new System.Drawing.Point(0, 0);
            this._singlePanel.MinimumSize = new System.Drawing.Size(0, 56);
            this._singlePanel.Name = "_singlePanel";
            this._singlePanel.Padding = new System.Windows.Forms.Padding(12);
            this._singlePanel.Size = new System.Drawing.Size(592, 56);
            this._singlePanel.TabIndex = 2;
            // 
            // _singleHint
            // 
            this._singleHint.AutoSize = true;
            this._singleHint.Dock = System.Windows.Forms.DockStyle.Top;
            this._singleHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._singleHint.Location = new System.Drawing.Point(12, 12);
            this._singleHint.Name = "_singleHint";
            this._singleHint.Size = new System.Drawing.Size(202, 15);
            this._singleHint.TabIndex = 0;
            this._singleHint.Text = "当前模式使用基础曝光参数。";
            this._singleHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _modeHint
            // 
            this._modeHint.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._modeHint.Location = new System.Drawing.Point(11, 568);
            this._modeHint.Name = "_modeHint";
            this._modeHint.Size = new System.Drawing.Size(618, 28);
            this._modeHint.TabIndex = 4;
            this._modeHint.Text = "切换曝光模式可以查看对应参数区域，不执行设备操作。";
            this._modeHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // KwmCaptureControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(42)))), ((int)(((byte)(61)))));
            this.Controls.Add(this._layout);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "KwmCaptureControl";
            this.Size = new System.Drawing.Size(640, 720);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._basicCard.ResumeLayout(false);
            this._basicCard.PerformLayout();
            this._basicLayout.ResumeLayout(false);
            this._basicLayout.PerformLayout();
            this._displayCard.ResumeLayout(false);
            this._displayCard.PerformLayout();
            this._displayLayout.ResumeLayout(false);
            this._displayLayout.PerformLayout();
            this._depthRangeHost.ResumeLayout(false);
            this._depthRangeHost.PerformLayout();
            this._exposureCard.ResumeLayout(false);
            this._exposureCard.PerformLayout();
            this._exposureLayout.ResumeLayout(false);
            this._exposureLayout.PerformLayout();
            this._modeTabs.ResumeLayout(false);
            this._modeHost.ResumeLayout(false);
            this._modeHost.PerformLayout();
            this._hdrPanel.ResumeLayout(false);
            this._hdrPanel.PerformLayout();
            this._repeatPanel.ResumeLayout(false);
            this._repeatPanel.PerformLayout();
            this._singlePanel.ResumeLayout(false);
            this._singlePanel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}