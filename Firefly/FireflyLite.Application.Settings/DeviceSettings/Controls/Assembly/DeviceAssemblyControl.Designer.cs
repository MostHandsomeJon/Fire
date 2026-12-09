using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class DeviceAssemblyControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _basicCard;
        private TableLayoutPanel _basicLayout;
        private Label _basicTitle;
        private Label _configPathLabel;
        private RoundedTextBox _configPath;
        private SecondaryButton _browseConfig;
        private Label _plyPathLabel;
        private RoundedTextBox _plyPath;
        private SecondaryButton _browsePly;
        private Label _stlPathLabel;
        private RoundedTextBox _stlPath;
        private SecondaryButton _browseStl;
        private Panel _cameraCard;
        private TableLayoutPanel _cameraLayout;
        private Label _cameraTitle;
        private DataTableGrid _cameras;
        private DataGridViewTextBoxColumn _colCamera;
        private DataGridViewTextBoxColumn _colCapture;
        private DataGridViewTextBoxColumn _colIntrinsic;
        private DataGridViewTextBoxColumn _colExtrinsic;
        private Panel _galvoCard;
        private TableLayoutPanel _galvoLayout;
        private Label _galvoTitle;
        private DataTableGrid _galvos;
        private DataGridViewTextBoxColumn _colGalvoDevice;
        private DataGridViewTextBoxColumn _colGalvoConfig;
        private DataGridViewTextBoxColumn _colGalvoCorrection;
        private TextBox _summary;

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._pageTitle = new Label();
            this._basicCard = new Panel();
            this._basicLayout = new TableLayoutPanel();
            this._basicTitle = new Label();
            this._configPathLabel = new Label();
            this._configPath = new RoundedTextBox();
            this._browseConfig = new SecondaryButton();
            this._plyPathLabel = new Label();
            this._plyPath = new RoundedTextBox();
            this._browsePly = new SecondaryButton();
            this._stlPathLabel = new Label();
            this._stlPath = new RoundedTextBox();
            this._browseStl = new SecondaryButton();
            this._cameraCard = new Panel();
            this._cameraLayout = new TableLayoutPanel();
            this._cameraTitle = new Label();
            this._cameras = new DataTableGrid();
            this._colCamera = new DataGridViewTextBoxColumn();
            this._colCapture = new DataGridViewTextBoxColumn();
            this._colIntrinsic = new DataGridViewTextBoxColumn();
            this._colExtrinsic = new DataGridViewTextBoxColumn();
            this._galvoCard = new Panel();
            this._galvoLayout = new TableLayoutPanel();
            this._galvoTitle = new Label();
            this._galvos = new DataTableGrid();
            this._colGalvoDevice = new DataGridViewTextBoxColumn();
            this._colGalvoConfig = new DataGridViewTextBoxColumn();
            this._colGalvoCorrection = new DataGridViewTextBoxColumn();
            this._summary = new TextBox();
            this._layout.SuspendLayout();
            this._basicCard.SuspendLayout();
            this._basicLayout.SuspendLayout();
            this._cameraCard.SuspendLayout();
            this._cameraLayout.SuspendLayout();
            this._galvoCard.SuspendLayout();
            this._galvoLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._cameras)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._galvos)).BeginInit();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._basicCard, 0, 1);
            this._layout.Controls.Add(this._cameraCard, 0, 2);
            this._layout.Controls.Add(this._galvoCard, 0, 3);
            this._layout.Controls.Add(this._summary, 0, 4);
            this._layout.Dock = DockStyle.Top;
            this._layout.Name = "_layout";
            this._layout.Padding = new Padding(0, 4, 0, 8);
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 汇总内容包含多项统计，保留可滚动的多行只读区域。
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
            // 
            // _pageTitle
            // 
            this._pageTitle.Dock = DockStyle.Fill;
            this._pageTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            this._pageTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Text = "全局设备装配";
            this._pageTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _basicCard
            // 
            this._basicCard.AutoSize = true;
            this._basicCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._basicCard.BackColor = Color.FromArgb(42, 44, 70);
            this._basicCard.BorderStyle = BorderStyle.FixedSingle;
            this._basicCard.Controls.Add(this._basicLayout);
            this._basicCard.Dock = DockStyle.Top;
            this._basicCard.Margin = new Padding(0, 0, 0, 8);
            this._basicCard.Name = "_basicCard";
            this._basicCard.Padding = new Padding(10, 8, 10, 8);
            // 
            // _basicLayout：三行路径，右侧各一个浏览按钮。
            // 
            this._basicLayout.AutoSize = true;
            this._basicLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._basicLayout.ColumnCount = 3;
            this._basicLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            this._basicLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._basicLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
            this._basicLayout.Controls.Add(this._basicTitle, 0, 0);
            this._basicLayout.SetColumnSpan(this._basicTitle, 3);
            this._basicLayout.Controls.Add(this._configPathLabel, 0, 1);
            this._basicLayout.Controls.Add(this._configPath, 1, 1);
            this._basicLayout.Controls.Add(this._browseConfig, 2, 1);
            this._basicLayout.Controls.Add(this._plyPathLabel, 0, 2);
            this._basicLayout.Controls.Add(this._plyPath, 1, 2);
            this._basicLayout.Controls.Add(this._browsePly, 2, 2);
            this._basicLayout.Controls.Add(this._stlPathLabel, 0, 3);
            this._basicLayout.Controls.Add(this._stlPath, 1, 3);
            this._basicLayout.Controls.Add(this._browseStl, 2, 3);
            this._basicLayout.Dock = DockStyle.Top;
            this._basicLayout.Name = "_basicLayout";
            this._basicLayout.RowCount = 4;
            this._basicLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._basicLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._basicLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 
            // _basicTitle
            // 
            this._basicTitle.AutoSize = true;
            this._basicTitle.Dock = DockStyle.Fill;
            this._basicTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._basicTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._basicTitle.Margin = new Padding(0, 0, 0, 4);
            this._basicTitle.Name = "_basicTitle";
            this._basicTitle.Text = "基础配置";
            this._basicTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _configPathLabel
            // 
            this._configPathLabel.Dock = DockStyle.Fill;
            this._configPathLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._configPathLabel.Margin = new Padding(0, 0, 8, 0);
            this._configPathLabel.Name = "_configPathLabel";
            this._configPathLabel.Text = "配置文件";
            this._configPathLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _configPath
            // 
            this._configPath.Dock = DockStyle.Fill;
            this._configPath.Margin = new Padding(0, 2, 8, 2);
            this._configPath.MinimumSize = new Size(40, 32);
            this._configPath.Name = "_configPath";
            this._configPath.ReadOnly = true;
            // 
            // _browseConfig
            // 
            this._browseConfig.Dock = DockStyle.Fill;
            this._browseConfig.Margin = new Padding(0, 2, 0, 2);
            this._browseConfig.Name = "_browseConfig";
            this._browseConfig.Size = new Size(36, 28);
            this._browseConfig.Text = "…";
            // 
            // _plyPathLabel
            // 
            this._plyPathLabel.Dock = DockStyle.Fill;
            this._plyPathLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._plyPathLabel.Margin = new Padding(0, 0, 8, 0);
            this._plyPathLabel.Name = "_plyPathLabel";
            this._plyPathLabel.Text = "点云输出";
            this._plyPathLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _plyPath
            // 
            this._plyPath.Dock = DockStyle.Fill;
            this._plyPath.Margin = new Padding(0, 2, 8, 2);
            this._plyPath.MinimumSize = new Size(40, 32);
            this._plyPath.Name = "_plyPath";
            this._plyPath.ReadOnly = true;
            // 
            // _browsePly
            // 
            this._browsePly.Dock = DockStyle.Fill;
            this._browsePly.Margin = new Padding(0, 2, 0, 2);
            this._browsePly.Name = "_browsePly";
            this._browsePly.Size = new Size(36, 28);
            this._browsePly.Text = "…";
            // 
            // _stlPathLabel
            // 
            this._stlPathLabel.Dock = DockStyle.Fill;
            this._stlPathLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._stlPathLabel.Margin = new Padding(0, 0, 8, 0);
            this._stlPathLabel.Name = "_stlPathLabel";
            this._stlPathLabel.Text = "网格输出";
            this._stlPathLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _stlPath
            // 
            this._stlPath.Dock = DockStyle.Fill;
            this._stlPath.Margin = new Padding(0, 2, 8, 2);
            this._stlPath.MinimumSize = new Size(40, 32);
            this._stlPath.Name = "_stlPath";
            this._stlPath.ReadOnly = true;
            // 
            // _browseStl
            // 
            this._browseStl.Dock = DockStyle.Fill;
            this._browseStl.Margin = new Padding(0, 2, 0, 2);
            this._browseStl.Name = "_browseStl";
            this._browseStl.Size = new Size(36, 28);
            this._browseStl.Text = "…";
            // 
            // _cameraCard
            // 
            this._cameraCard.AutoSize = true;
            this._cameraCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._cameraCard.BackColor = Color.FromArgb(42, 44, 70);
            this._cameraCard.BorderStyle = BorderStyle.FixedSingle;
            this._cameraCard.Controls.Add(this._cameraLayout);
            this._cameraCard.Dock = DockStyle.Top;
            this._cameraCard.Margin = new Padding(0, 0, 0, 8);
            this._cameraCard.Name = "_cameraCard";
            this._cameraCard.Padding = new Padding(10, 8, 10, 8);
            // 
            // _cameraLayout
            // 
            this._cameraLayout.AutoSize = true;
            this._cameraLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._cameraLayout.ColumnCount = 1;
            this._cameraLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._cameraLayout.Controls.Add(this._cameraTitle, 0, 0);
            this._cameraLayout.Controls.Add(this._cameras, 0, 1);
            this._cameraLayout.Dock = DockStyle.Top;
            this._cameraLayout.Name = "_cameraLayout";
            this._cameraLayout.RowCount = 2;
            this._cameraLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._cameraLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120F));
            // 
            // _cameraTitle
            // 
            this._cameraTitle.AutoSize = true;
            this._cameraTitle.Dock = DockStyle.Fill;
            this._cameraTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._cameraTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._cameraTitle.Margin = new Padding(0, 0, 0, 4);
            this._cameraTitle.Name = "_cameraTitle";
            this._cameraTitle.Text = "相机装配列表";
            this._cameraTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _cameras
            // 
            this._cameras.AllowUserToAddRows = false;
            this._cameras.Columns.AddRange(new DataGridViewColumn[] {
                this._colCamera,
                this._colCapture,
                this._colIntrinsic,
                this._colExtrinsic});
            this._cameras.Dock = DockStyle.Fill;
            this._cameras.Margin = new Padding(0, 4, 0, 0);
            this._cameras.Name = "_cameras";
            this._cameras.ReadOnly = true;
            this._cameras.ScrollBars = ScrollBars.None;
            // 
            // _colCamera
            // 
            this._colCamera.HeaderText = "相机";
            this._colCamera.Name = "Camera";
            // 
            // _colCapture
            // 
            this._colCapture.HeaderText = "采集参数";
            this._colCapture.Name = "Capture";
            // 
            // _colIntrinsic
            // 
            this._colIntrinsic.HeaderText = "内参";
            this._colIntrinsic.Name = "Intrinsic";
            // 
            // _colExtrinsic
            // 
            this._colExtrinsic.HeaderText = "外参";
            this._colExtrinsic.Name = "Extrinsic";
            // 
            // _galvoCard
            // 
            this._galvoCard.AutoSize = true;
            this._galvoCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._galvoCard.BackColor = Color.FromArgb(42, 44, 70);
            this._galvoCard.BorderStyle = BorderStyle.FixedSingle;
            this._galvoCard.Controls.Add(this._galvoLayout);
            this._galvoCard.Dock = DockStyle.Top;
            this._galvoCard.Margin = new Padding(0, 0, 0, 8);
            this._galvoCard.Name = "_galvoCard";
            this._galvoCard.Padding = new Padding(10, 8, 10, 8);
            // 
            // _galvoLayout
            // 
            this._galvoLayout.AutoSize = true;
            this._galvoLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._galvoLayout.ColumnCount = 1;
            this._galvoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._galvoLayout.Controls.Add(this._galvoTitle, 0, 0);
            this._galvoLayout.Controls.Add(this._galvos, 0, 1);
            this._galvoLayout.Dock = DockStyle.Top;
            this._galvoLayout.Name = "_galvoLayout";
            this._galvoLayout.RowCount = 2;
            this._galvoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._galvoLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            // 
            // _galvoTitle
            // 
            this._galvoTitle.AutoSize = true;
            this._galvoTitle.Dock = DockStyle.Fill;
            this._galvoTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._galvoTitle.ForeColor = Color.FromArgb(238, 238, 238);
            this._galvoTitle.Margin = new Padding(0, 0, 0, 4);
            this._galvoTitle.Name = "_galvoTitle";
            this._galvoTitle.Text = "振镜装配列表";
            this._galvoTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _galvos
            // 
            this._galvos.AllowUserToAddRows = false;
            this._galvos.Columns.AddRange(new DataGridViewColumn[] {
                this._colGalvoDevice,
                this._colGalvoConfig,
                this._colGalvoCorrection});
            this._galvos.Dock = DockStyle.Fill;
            this._galvos.Margin = new Padding(0, 4, 0, 0);
            this._galvos.Name = "_galvos";
            this._galvos.ReadOnly = true;
            this._galvos.ScrollBars = ScrollBars.None;
            // 
            // _colGalvoDevice
            // 
            this._colGalvoDevice.HeaderText = "设备";
            this._colGalvoDevice.Name = "Device";
            // 
            // _colGalvoConfig
            // 
            this._colGalvoConfig.HeaderText = "设备配置";
            this._colGalvoConfig.Name = "Config";
            // 
            // _colGalvoCorrection
            // 
            this._colGalvoCorrection.HeaderText = "校正文件";
            this._colGalvoCorrection.Name = "Correction";
            // 
            // _summary
            // 
            this._summary.Dock = DockStyle.Fill;
            this._summary.ForeColor = Color.FromArgb(160, 165, 180);
            this._summary.Name = "_summary";
            this._summary.Multiline = true;
            this._summary.ReadOnly = true;
            this._summary.WordWrap = true;
            this._summary.ScrollBars = ScrollBars.Vertical;
            this._summary.BorderStyle = BorderStyle.None;
            this._summary.BackColor = Color.FromArgb(39, 42, 61);
            this._summary.TabStop = false;
            // 
            // DeviceAssemblyControl
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = Color.FromArgb(39, 42, 61);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "DeviceAssemblyControl";
            this.Size = new Size(720, 520);
            ((System.ComponentModel.ISupportInitialize)(this._galvos)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._cameras)).EndInit();
            this._galvoLayout.ResumeLayout(false);
            this._galvoLayout.PerformLayout();
            this._galvoCard.ResumeLayout(false);
            this._galvoCard.PerformLayout();
            this._cameraLayout.ResumeLayout(false);
            this._cameraLayout.PerformLayout();
            this._cameraCard.ResumeLayout(false);
            this._cameraCard.PerformLayout();
            this._basicLayout.ResumeLayout(false);
            this._basicLayout.PerformLayout();
            this._basicCard.ResumeLayout(false);
            this._basicCard.PerformLayout();
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
