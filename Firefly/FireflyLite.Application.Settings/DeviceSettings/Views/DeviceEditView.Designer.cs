namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    partial class DeviceEditView
    {
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理正在使用的资源。
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this._tabs = new FireflyLite.Application.UI.ControlStyle.PageTabControl();
            this._tabDevice = new System.Windows.Forms.TabPage();
            this._devicePreview = new System.Windows.Forms.Panel();
            this._deviceBar = new System.Windows.Forms.Panel();
            this._devicePath = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._deviceImport = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._tabCapture = new System.Windows.Forms.TabPage();
            this._capturePreview = new System.Windows.Forms.Panel();
            this._captureBar = new System.Windows.Forms.Panel();
            this._capturePath = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._captureImport = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._tabIntrinsic = new System.Windows.Forms.TabPage();
            this._intrinsicPreview = new System.Windows.Forms.Panel();
            this._intrinsicBar = new System.Windows.Forms.Panel();
            this._intrinsicPath = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._intrinsicImport = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._tabExtrinsic = new System.Windows.Forms.TabPage();
            this._extrinsicPreview = new System.Windows.Forms.Panel();
            this._extrinsicBar = new System.Windows.Forms.Panel();
            this._extrinsicPath = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._extrinsicImport = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._tabCorrection = new System.Windows.Forms.TabPage();
            this._correctionPreview = new System.Windows.Forms.Panel();
            this._correctionBar = new System.Windows.Forms.Panel();
            this._correctionPath = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._correctionImport = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._actions = new System.Windows.Forms.FlowLayoutPanel();
            this._save = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._cancel = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._tabs.SuspendLayout();
            this._tabDevice.SuspendLayout();
            this._deviceBar.SuspendLayout();
            this._tabCapture.SuspendLayout();
            this._captureBar.SuspendLayout();
            this._tabIntrinsic.SuspendLayout();
            this._intrinsicBar.SuspendLayout();
            this._tabExtrinsic.SuspendLayout();
            this._extrinsicBar.SuspendLayout();
            this._tabCorrection.SuspendLayout();
            this._correctionBar.SuspendLayout();
            this._actions.SuspendLayout();
            this.SuspendLayout();
            // 
            // _tabs
            // 
            this._tabs.Controls.Add(this._tabDevice);
            this._tabs.Controls.Add(this._tabCapture);
            this._tabs.Controls.Add(this._tabIntrinsic);
            this._tabs.Controls.Add(this._tabExtrinsic);
            this._tabs.Controls.Add(this._tabCorrection);
            this._tabs.Dock = System.Windows.Forms.DockStyle.Fill;
            this._tabs.Location = new System.Drawing.Point(0, 0);
            this._tabs.Name = "_tabs";
            this._tabs.SelectedIndex = 0;
            this._tabs.Size = new System.Drawing.Size(880, 552);
            this._tabs.TabIndex = 0;
            // 
            // _tabDevice
            // 
            this._tabDevice.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabDevice.Controls.Add(this._devicePreview);
            this._tabDevice.Controls.Add(this._deviceBar);
            this._tabDevice.Location = new System.Drawing.Point(4, 26);
            this._tabDevice.Name = "_tabDevice";
            this._tabDevice.Padding = new System.Windows.Forms.Padding(12);
            this._tabDevice.Size = new System.Drawing.Size(872, 522);
            this._tabDevice.TabIndex = 0;
            this._tabDevice.Text = "设备文件";
            // 
            // _devicePreview
            // 
            this._devicePreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this._devicePreview.Location = new System.Drawing.Point(12, 52);
            this._devicePreview.Name = "_devicePreview";
            this._devicePreview.Size = new System.Drawing.Size(848, 458);
            this._devicePreview.TabIndex = 0;
            // 
            // _deviceBar
            // 
            this._deviceBar.Controls.Add(this._devicePath);
            this._deviceBar.Controls.Add(this._deviceImport);
            this._deviceBar.Dock = System.Windows.Forms.DockStyle.Top;
            this._deviceBar.Location = new System.Drawing.Point(12, 12);
            this._deviceBar.Name = "_deviceBar";
            this._deviceBar.Size = new System.Drawing.Size(848, 40);
            this._deviceBar.TabIndex = 1;
            // 
            // _devicePath
            // 
            this._devicePath.Dock = System.Windows.Forms.DockStyle.Fill;
            this._devicePath.Location = new System.Drawing.Point(0, 0);
            this._devicePath.Name = "_devicePath";
            this._devicePath.ReadOnly = true;
            this._devicePath.Size = new System.Drawing.Size(740, 40);
            this._devicePath.TabIndex = 0;
            // 
            // _deviceImport
            // 
            this._deviceImport.Dock = System.Windows.Forms.DockStyle.Right;
            this._deviceImport.Location = new System.Drawing.Point(740, 0);
            this._deviceImport.Name = "_deviceImport";
            this._deviceImport.Size = new System.Drawing.Size(108, 40);
            this._deviceImport.TabIndex = 1;
            this._deviceImport.Text = "导入文件…";
            // 
            // _tabCapture
            // 
            this._tabCapture.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabCapture.Controls.Add(this._capturePreview);
            this._tabCapture.Controls.Add(this._captureBar);
            this._tabCapture.Location = new System.Drawing.Point(4, 26);
            this._tabCapture.Name = "_tabCapture";
            this._tabCapture.Padding = new System.Windows.Forms.Padding(12);
            this._tabCapture.Size = new System.Drawing.Size(872, 522);
            this._tabCapture.TabIndex = 1;
            this._tabCapture.Text = "采集参数";
            // 
            // _capturePreview
            // 
            this._capturePreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this._capturePreview.Location = new System.Drawing.Point(12, 52);
            this._capturePreview.Name = "_capturePreview";
            this._capturePreview.Size = new System.Drawing.Size(848, 458);
            this._capturePreview.TabIndex = 0;
            // 
            // _captureBar
            // 
            this._captureBar.Controls.Add(this._capturePath);
            this._captureBar.Controls.Add(this._captureImport);
            this._captureBar.Dock = System.Windows.Forms.DockStyle.Top;
            this._captureBar.Location = new System.Drawing.Point(12, 12);
            this._captureBar.Name = "_captureBar";
            this._captureBar.Size = new System.Drawing.Size(848, 40);
            this._captureBar.TabIndex = 1;
            // 
            // _capturePath
            // 
            this._capturePath.Dock = System.Windows.Forms.DockStyle.Fill;
            this._capturePath.Name = "_capturePath";
            this._capturePath.ReadOnly = true;
            this._capturePath.TabIndex = 0;
            // 
            // _captureImport
            // 
            this._captureImport.Dock = System.Windows.Forms.DockStyle.Right;
            this._captureImport.Name = "_captureImport";
            this._captureImport.Size = new System.Drawing.Size(108, 40);
            this._captureImport.TabIndex = 1;
            this._captureImport.Text = "导入文件…";
            // 
            // _tabIntrinsic
            // 
            this._tabIntrinsic.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabIntrinsic.Controls.Add(this._intrinsicPreview);
            this._tabIntrinsic.Controls.Add(this._intrinsicBar);
            this._tabIntrinsic.Location = new System.Drawing.Point(4, 26);
            this._tabIntrinsic.Name = "_tabIntrinsic";
            this._tabIntrinsic.Padding = new System.Windows.Forms.Padding(12);
            this._tabIntrinsic.Size = new System.Drawing.Size(872, 522);
            this._tabIntrinsic.TabIndex = 2;
            this._tabIntrinsic.Text = "内参标定";
            // 
            // _intrinsicPreview
            // 
            this._intrinsicPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this._intrinsicPreview.Name = "_intrinsicPreview";
            this._intrinsicPreview.TabIndex = 0;
            // 
            // _intrinsicBar
            // 
            this._intrinsicBar.Controls.Add(this._intrinsicPath);
            this._intrinsicBar.Controls.Add(this._intrinsicImport);
            this._intrinsicBar.Dock = System.Windows.Forms.DockStyle.Top;
            this._intrinsicBar.Name = "_intrinsicBar";
            this._intrinsicBar.Size = new System.Drawing.Size(848, 40);
            this._intrinsicBar.TabIndex = 1;
            // 
            // _intrinsicPath
            // 
            this._intrinsicPath.Dock = System.Windows.Forms.DockStyle.Fill;
            this._intrinsicPath.Name = "_intrinsicPath";
            this._intrinsicPath.ReadOnly = true;
            this._intrinsicPath.TabIndex = 0;
            // 
            // _intrinsicImport
            // 
            this._intrinsicImport.Dock = System.Windows.Forms.DockStyle.Right;
            this._intrinsicImport.Name = "_intrinsicImport";
            this._intrinsicImport.Size = new System.Drawing.Size(108, 40);
            this._intrinsicImport.TabIndex = 1;
            this._intrinsicImport.Text = "导入文件…";
            // 
            // _tabExtrinsic
            // 
            this._tabExtrinsic.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabExtrinsic.Controls.Add(this._extrinsicPreview);
            this._tabExtrinsic.Controls.Add(this._extrinsicBar);
            this._tabExtrinsic.Location = new System.Drawing.Point(4, 26);
            this._tabExtrinsic.Name = "_tabExtrinsic";
            this._tabExtrinsic.Padding = new System.Windows.Forms.Padding(12);
            this._tabExtrinsic.Size = new System.Drawing.Size(872, 522);
            this._tabExtrinsic.TabIndex = 3;
            this._tabExtrinsic.Text = "外参标定";
            // 
            // _extrinsicPreview
            // 
            this._extrinsicPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this._extrinsicPreview.Name = "_extrinsicPreview";
            this._extrinsicPreview.TabIndex = 0;
            // 
            // _extrinsicBar
            // 
            this._extrinsicBar.Controls.Add(this._extrinsicPath);
            this._extrinsicBar.Controls.Add(this._extrinsicImport);
            this._extrinsicBar.Dock = System.Windows.Forms.DockStyle.Top;
            this._extrinsicBar.Name = "_extrinsicBar";
            this._extrinsicBar.Size = new System.Drawing.Size(848, 40);
            this._extrinsicBar.TabIndex = 1;
            // 
            // _extrinsicPath
            // 
            this._extrinsicPath.Dock = System.Windows.Forms.DockStyle.Fill;
            this._extrinsicPath.Name = "_extrinsicPath";
            this._extrinsicPath.ReadOnly = true;
            this._extrinsicPath.TabIndex = 0;
            // 
            // _extrinsicImport
            // 
            this._extrinsicImport.Dock = System.Windows.Forms.DockStyle.Right;
            this._extrinsicImport.Name = "_extrinsicImport";
            this._extrinsicImport.Size = new System.Drawing.Size(108, 40);
            this._extrinsicImport.TabIndex = 1;
            this._extrinsicImport.Text = "导入文件…";
            // 
            // _tabCorrection
            // 
            this._tabCorrection.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabCorrection.Controls.Add(this._correctionPreview);
            this._tabCorrection.Controls.Add(this._correctionBar);
            this._tabCorrection.Location = new System.Drawing.Point(4, 26);
            this._tabCorrection.Name = "_tabCorrection";
            this._tabCorrection.Padding = new System.Windows.Forms.Padding(12);
            this._tabCorrection.Size = new System.Drawing.Size(872, 522);
            this._tabCorrection.TabIndex = 4;
            this._tabCorrection.Text = "校正文件";
            // 
            // _correctionPreview
            // 
            this._correctionPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this._correctionPreview.Name = "_correctionPreview";
            this._correctionPreview.TabIndex = 0;
            // 
            // _correctionBar
            // 
            this._correctionBar.Controls.Add(this._correctionPath);
            this._correctionBar.Controls.Add(this._correctionImport);
            this._correctionBar.Dock = System.Windows.Forms.DockStyle.Top;
            this._correctionBar.Name = "_correctionBar";
            this._correctionBar.Size = new System.Drawing.Size(848, 40);
            this._correctionBar.TabIndex = 1;
            // 
            // _correctionPath
            // 
            this._correctionPath.Dock = System.Windows.Forms.DockStyle.Fill;
            this._correctionPath.Name = "_correctionPath";
            this._correctionPath.ReadOnly = true;
            this._correctionPath.TabIndex = 0;
            // 
            // _correctionImport
            // 
            this._correctionImport.Dock = System.Windows.Forms.DockStyle.Right;
            this._correctionImport.Name = "_correctionImport";
            this._correctionImport.Size = new System.Drawing.Size(108, 40);
            this._correctionImport.TabIndex = 1;
            this._correctionImport.Text = "导入文件…";
            // 
            // _actions
            // 
            this._actions.Controls.Add(this._cancel);
            this._actions.Controls.Add(this._save);
            this._actions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._actions.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this._actions.Location = new System.Drawing.Point(0, 552);
            this._actions.Name = "_actions";
            this._actions.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this._actions.Size = new System.Drawing.Size(880, 48);
            this._actions.TabIndex = 1;
            // 
            // _save
            // 
            this._save.Name = "_save";
            this._save.Size = new System.Drawing.Size(88, 32);
            this._save.TabIndex = 0;
            this._save.Text = "保存";
            // 
            // _cancel
            // 
            this._cancel.Name = "_cancel";
            this._cancel.Size = new System.Drawing.Size(88, 32);
            this._cancel.TabIndex = 1;
            this._cancel.Text = "取消";
            // 
            // DeviceEditView
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._tabs);
            this.Controls.Add(this._actions);
            this.Name = "DeviceEditView";
            this.Size = new System.Drawing.Size(880, 600);
            this._tabs.ResumeLayout(false);
            this._tabDevice.ResumeLayout(false);
            this._deviceBar.ResumeLayout(false);
            this._tabCapture.ResumeLayout(false);
            this._captureBar.ResumeLayout(false);
            this._tabIntrinsic.ResumeLayout(false);
            this._intrinsicBar.ResumeLayout(false);
            this._tabExtrinsic.ResumeLayout(false);
            this._extrinsicBar.ResumeLayout(false);
            this._tabCorrection.ResumeLayout(false);
            this._correctionBar.ResumeLayout(false);
            this._actions.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private FireflyLite.Application.UI.ControlStyle.PageTabControl _tabs;
        private System.Windows.Forms.TabPage _tabDevice;
        private System.Windows.Forms.Panel _devicePreview;
        private System.Windows.Forms.Panel _deviceBar;
        private FireflyLite.Application.UI.ControlStyle.RoundedTextBox _devicePath;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _deviceImport;
        private System.Windows.Forms.TabPage _tabCapture;
        private System.Windows.Forms.Panel _capturePreview;
        private System.Windows.Forms.Panel _captureBar;
        private FireflyLite.Application.UI.ControlStyle.RoundedTextBox _capturePath;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _captureImport;
        private System.Windows.Forms.TabPage _tabIntrinsic;
        private System.Windows.Forms.Panel _intrinsicPreview;
        private System.Windows.Forms.Panel _intrinsicBar;
        private FireflyLite.Application.UI.ControlStyle.RoundedTextBox _intrinsicPath;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _intrinsicImport;
        private System.Windows.Forms.TabPage _tabExtrinsic;
        private System.Windows.Forms.Panel _extrinsicPreview;
        private System.Windows.Forms.Panel _extrinsicBar;
        private FireflyLite.Application.UI.ControlStyle.RoundedTextBox _extrinsicPath;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _extrinsicImport;
        private System.Windows.Forms.TabPage _tabCorrection;
        private System.Windows.Forms.Panel _correctionPreview;
        private System.Windows.Forms.Panel _correctionBar;
        private FireflyLite.Application.UI.ControlStyle.RoundedTextBox _correctionPath;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _correctionImport;
        private System.Windows.Forms.FlowLayoutPanel _actions;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _save;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _cancel;
    }
}
