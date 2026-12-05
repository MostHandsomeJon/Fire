using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Shell.Views
{
    partial class ShellForm
    {
        private IContainer components = null;

        /// <summary>
        /// 当前业务页容器。
        /// </summary>
        private Panel _pageHost;

        /// <summary>
        /// 标题栏日期时间。样式对齐火星人 lblDateTime。
        /// </summary>
        private Label lblDateTime;

        /// <summary>
        /// 标题栏软件运行状态。Name 不要设成语言键；由 Presenter 动态赋值。
        /// </summary>
        private Label lblRunStatus;

        /// <summary>
        /// 每秒刷新标题栏时间。
        /// </summary>
        private Timer dateTimeTimer;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._pageHost = new System.Windows.Forms.Panel();
            this.lblDateTime = new System.Windows.Forms.Label();
            this.lblRunStatus = new System.Windows.Forms.Label();
            this.dateTimeTimer = new System.Windows.Forms.Timer(this.components);
            this.titleBar.SuspendLayout();
            this.titleButtonHost.SuspendLayout();
            this.contentHost.SuspendLayout();
            this.SuspendLayout();
            // 
            // titleBar
            // 
            this.titleBar.Controls.Add(this.lblRunStatus);
            this.titleBar.Controls.Add(this.lblDateTime);
            this.titleBar.Margin = new System.Windows.Forms.Padding(0);
            this.titleBar.Size = new System.Drawing.Size(1920, 72);
            this.titleBar.Controls.SetChildIndex(this.titleSeparator, 0);
            this.titleBar.Controls.SetChildIndex(this.lblDateTime, 0);
            this.titleBar.Controls.SetChildIndex(this.lblRunStatus, 0);
            this.titleBar.Controls.SetChildIndex(this.titleButtonHost, 0);
            // 
            // titleButtonHost
            // 
            this.titleButtonHost.Location = new System.Drawing.Point(1581, 0);
            this.titleButtonHost.Margin = new System.Windows.Forms.Padding(4);
            this.titleButtonHost.Size = new System.Drawing.Size(339, 71);
            // 
            // languageButton
            // 
            this.languageButton.Dock = System.Windows.Forms.DockStyle.Left;
            this.languageButton.FlatAppearance.BorderSize = 0;
            this.languageButton.Size = new System.Drawing.Size(60, 71);
            // 
            // minButton
            // 
            this.minButton.FlatAppearance.BorderSize = 0;
            this.minButton.Location = new System.Drawing.Point(60, 4);
            this.minButton.Size = new System.Drawing.Size(93, 67);
            // 
            // maxButton
            // 
            this.maxButton.FlatAppearance.BorderSize = 0;
            this.maxButton.Location = new System.Drawing.Point(153, 0);
            this.maxButton.Size = new System.Drawing.Size(93, 76);
            // 
            // closeButton
            // 
            this.closeButton.FlatAppearance.BorderSize = 0;
            this.closeButton.Location = new System.Drawing.Point(246, 3);
            this.closeButton.Size = new System.Drawing.Size(93, 70);
            // 
            // titleSeparator
            // 
            this.titleSeparator.Size = new System.Drawing.Size(1920, 1);
            // 
            // contentHost
            // 
            this.contentHost.Controls.Add(this._pageHost);
            this.contentHost.Margin = new System.Windows.Forms.Padding(0);
            this.contentHost.Size = new System.Drawing.Size(1920, 989);
            // 
            // _pageHost
            // 
            this._pageHost.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._pageHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pageHost.Location = new System.Drawing.Point(0, 0);
            this._pageHost.Margin = new System.Windows.Forms.Padding(0);
            this._pageHost.Name = "_pageHost";
            this._pageHost.Size = new System.Drawing.Size(1920, 989);
            this._pageHost.TabIndex = 1;
            // 
            // lblDateTime
            // 
            this.lblDateTime.AutoSize = true;
            this.lblDateTime.BackColor = System.Drawing.Color.Transparent;
            this.lblDateTime.Font = new System.Drawing.Font("Microsoft YaHei UI", 17F);
            this.lblDateTime.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.lblDateTime.Location = new System.Drawing.Point(483, 17);
            this.lblDateTime.Name = "lblDateTime";
            this.lblDateTime.Size = new System.Drawing.Size(304, 38);
            this.lblDateTime.TabIndex = 1;
            this.lblDateTime.Text = "2026-01-01 00:00:00";
            // 
            // lblRunStatus
            // 
            this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top;
            this.lblRunStatus.BackColor = System.Drawing.Color.Transparent;
            this.lblRunStatus.Font = new System.Drawing.Font("Microsoft YaHei UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblRunStatus.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(204)))), ((int)(((byte)(113)))));
            this.lblRunStatus.Location = new System.Drawing.Point(1187, 21);
            this.lblRunStatus.Name = "lblRunStatus";
            this.lblRunStatus.Size = new System.Drawing.Size(200, 32);
            this.lblRunStatus.TabIndex = 2;
            this.lblRunStatus.Text = "待机就绪";
            this.lblRunStatus.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // dateTimeTimer
            // 
            this.dateTimeTimer.Enabled = true;
            this.dateTimeTimer.Interval = 1000;
            this.dateTimeTimer.Tick += new System.EventHandler(this.DateTimeTimer_Tick);
            // 
            // ShellForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1920, 1061);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.MinimumSize = new System.Drawing.Size(1280, 720);
            this.Name = "ShellForm";
            this.ShowMaximizeButton = true;
            this.ShowMinimizeButton = true;
            this.Text = "萤火智能3D贴面打标机";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.titleBar.ResumeLayout(false);
            this.titleBar.PerformLayout();
            this.titleButtonHost.ResumeLayout(false);
            this.contentHost.ResumeLayout(false);
            this.ResumeLayout(false);

        }
    }
}
