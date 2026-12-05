namespace FireflyLite.Application.Settings
{
    partial class SettingsForm
    {
        /// <summary>
        /// 设计器所需的容器。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 此方法的内容用代码编辑器修改。
        /// </summary>
        private void InitializeComponent()
        {
            this._pages = new FireflyLite.Application.UI.ControlStyle.PageTabControl();
            this._tabCamera = new System.Windows.Forms.TabPage();
            this._tabRoi = new System.Windows.Forms.TabPage();
            this._tabOperator = new System.Windows.Forms.TabPage();
            this._tabCalibration = new System.Windows.Forms.TabPage();
            this._tabDevice = new System.Windows.Forms.TabPage();
            this.titleBar.SuspendLayout();
            this.titleButtonHost.SuspendLayout();
            this.contentHost.SuspendLayout();
            this._pages.SuspendLayout();
            this.SuspendLayout();
            // 
            // titleBar
            // 
            this.titleBar.Font = new System.Drawing.Font("Microsoft YaHei UI", 18F, System.Drawing.FontStyle.Bold);
            this.titleBar.Size = new System.Drawing.Size(1040, 50);
            // 
            // titleButtonHost
            // 
            this.titleButtonHost.Location = new System.Drawing.Point(860, 0);
            this.titleButtonHost.Size = new System.Drawing.Size(180, 49);
            // 
            // languageButton
            // 
            this.languageButton.FlatAppearance.BorderSize = 0;
            this.languageButton.Size = new System.Drawing.Size(45, 45);
            this.languageButton.Visible = false;
            // 
            // minButton
            // 
            this.minButton.FlatAppearance.BorderSize = 0;
            this.minButton.Location = new System.Drawing.Point(45, 0);
            this.minButton.Size = new System.Drawing.Size(45, 45);
            // 
            // maxButton
            // 
            this.maxButton.FlatAppearance.BorderSize = 0;
            this.maxButton.Location = new System.Drawing.Point(90, 0);
            this.maxButton.Size = new System.Drawing.Size(45, 45);
            // 
            // closeButton
            // 
            this.closeButton.FlatAppearance.BorderSize = 0;
            this.closeButton.Location = new System.Drawing.Point(135, 0);
            this.closeButton.Size = new System.Drawing.Size(45, 45);
            // 
            // titleSeparator
            // 
            this.titleSeparator.Location = new System.Drawing.Point(0, 49);
            this.titleSeparator.Size = new System.Drawing.Size(1040, 1);
            // 
            // contentHost
            // 
            this.contentHost.Controls.Add(this._pages);
            this.contentHost.Location = new System.Drawing.Point(0, 50);
            this.contentHost.Size = new System.Drawing.Size(1040, 710);
            // 
            // _pages
            // 
            this._pages.Controls.Add(this._tabCamera);
            this._pages.Controls.Add(this._tabRoi);
            this._pages.Controls.Add(this._tabOperator);
            this._pages.Controls.Add(this._tabCalibration);
            this._pages.Controls.Add(this._tabDevice);
            this._pages.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pages.DrawMode = System.Windows.Forms.TabDrawMode.OwnerDrawFixed;
            this._pages.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._pages.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._pages.ItemSize = new System.Drawing.Size(120, 28);
            this._pages.Location = new System.Drawing.Point(0, 0);
            this._pages.Name = "_pages";
            // 默认「设备配置」：前几个页签内容尚未接入，选 0 会首屏一片空白。
            this._pages.SelectedIndex = 4;
            this._pages.Size = new System.Drawing.Size(1040, 710);
            this._pages.SizeMode = System.Windows.Forms.TabSizeMode.Fixed;
            this._pages.TabIndex = 0;
            // 
            // _tabCamera
            // 
            this._tabCamera.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabCamera.Location = new System.Drawing.Point(4, 32);
            this._tabCamera.Name = "_tabCamera";
            this._tabCamera.Padding = new System.Windows.Forms.Padding(3);
            this._tabCamera.Size = new System.Drawing.Size(1032, 674);
            this._tabCamera.TabIndex = 0;
            this._tabCamera.Text = "相机";
            // 
            // _tabRoi
            // 
            this._tabRoi.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabRoi.Location = new System.Drawing.Point(4, 32);
            this._tabRoi.Name = "_tabRoi";
            this._tabRoi.Padding = new System.Windows.Forms.Padding(3);
            this._tabRoi.Size = new System.Drawing.Size(1032, 674);
            this._tabRoi.TabIndex = 1;
            this._tabRoi.Text = "ROI";
            // 
            // _tabOperator
            // 
            this._tabOperator.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabOperator.Location = new System.Drawing.Point(4, 32);
            this._tabOperator.Name = "_tabOperator";
            this._tabOperator.Size = new System.Drawing.Size(1032, 674);
            this._tabOperator.TabIndex = 2;
            this._tabOperator.Text = "基础算子";
            // 
            // _tabCalibration
            // 
            this._tabCalibration.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabCalibration.Location = new System.Drawing.Point(4, 32);
            this._tabCalibration.Name = "_tabCalibration";
            this._tabCalibration.Size = new System.Drawing.Size(1032, 674);
            this._tabCalibration.TabIndex = 3;
            this._tabCalibration.Text = "相机标定";
            // 
            // _tabDevice
            // 
            this._tabDevice.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tabDevice.Location = new System.Drawing.Point(4, 32);
            this._tabDevice.Name = "_tabDevice";
            this._tabDevice.Size = new System.Drawing.Size(1032, 674);
            this._tabDevice.TabIndex = 4;
            this._tabDevice.Text = "设备配置";
            // 
            // SettingsForm
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(1040, 760);
            this.MinimumSize = new System.Drawing.Size(860, 600);
            this.Name = "SettingsForm";
            this.ShowMaximizeButton = true;
            this.ShowMinimizeButton = true;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "系统设置";
            this.TitleBarHeight = 50;
            this.titleBar.ResumeLayout(false);
            this.titleButtonHost.ResumeLayout(false);
            this.contentHost.ResumeLayout(false);
            this._pages.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private FireflyLite.Application.UI.ControlStyle.PageTabControl _pages;
        private System.Windows.Forms.TabPage _tabCamera;
        private System.Windows.Forms.TabPage _tabRoi;
        private System.Windows.Forms.TabPage _tabOperator;
        private System.Windows.Forms.TabPage _tabCalibration;
        private System.Windows.Forms.TabPage _tabDevice;
    }
}
