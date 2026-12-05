namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    partial class DeviceEditDialog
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
            this.titleBar.SuspendLayout();
            this.titleButtonHost.SuspendLayout();
            this.contentHost.SuspendLayout();
            this.SuspendLayout();
            // 
            // titleBar
            // 
            this.titleBar.Font = new System.Drawing.Font("Microsoft YaHei UI", 18F, System.Drawing.FontStyle.Bold);
            this.titleBar.Size = new System.Drawing.Size(960, 50);
            // 
            // titleButtonHost
            // 
            this.titleButtonHost.Location = new System.Drawing.Point(780, 0);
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
            this.titleSeparator.Size = new System.Drawing.Size(960, 1);
            // 
            // contentHost
            // 
            this.contentHost.Location = new System.Drawing.Point(0, 50);
            this.contentHost.Size = new System.Drawing.Size(960, 670);
            // 
            // DeviceEditDialog
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(960, 720);
            this.MinimumSize = new System.Drawing.Size(880, 640);
            this.Name = "DeviceEditDialog";
            this.ShowMaximizeButton = false;
            this.ShowMinimizeButton = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "添加相机";
            this.TitleBarHeight = 50;
            this.titleBar.ResumeLayout(false);
            this.titleButtonHost.ResumeLayout(false);
            this.contentHost.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
