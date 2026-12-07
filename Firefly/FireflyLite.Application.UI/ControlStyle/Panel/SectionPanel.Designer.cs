namespace FireflyLite.Application.UI.ControlStyle.Panel
{
    partial class SectionPanel
    {
        private System.ComponentModel.IContainer components = null;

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
            this._rootLayout = new System.Windows.Forms.Panel();
            this._contentPanel = new System.Windows.Forms.Panel();
            this._headerPanel = new System.Windows.Forms.Panel();
            this._headerLayout = new System.Windows.Forms.TableLayoutPanel();
            this._iconHost = new System.Windows.Forms.Panel();
            this._fileIcon = new FireflyLite.Application.UI.ControlStyle.FileIcon();
            this._settingsIcon = new FireflyLite.Application.UI.ControlStyle.SettingsIcon();
            this._titleLabel = new System.Windows.Forms.Label();
            this._toggle = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._headerLine = new System.Windows.Forms.Panel();
            this._rootLayout.SuspendLayout();
            this._headerPanel.SuspendLayout();
            this._headerLayout.SuspendLayout();
            this._iconHost.SuspendLayout();
            this.SuspendLayout();
            // 
            // _rootLayout
            // 
            this._rootLayout.Controls.Add(this._contentPanel);
            this._rootLayout.Controls.Add(this._headerPanel);
            this._rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rootLayout.Location = new System.Drawing.Point(1, 1);
            this._rootLayout.Margin = new System.Windows.Forms.Padding(0);
            this._rootLayout.Name = "_rootLayout";
            this._rootLayout.Size = new System.Drawing.Size(318, 198);
            this._rootLayout.TabIndex = 0;
            // 
            // _contentPanel
            // 
            this._contentPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._contentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contentPanel.Location = new System.Drawing.Point(0, 36);
            this._contentPanel.Margin = new System.Windows.Forms.Padding(0);
            this._contentPanel.Name = "_contentPanel";
            this._contentPanel.Padding = new System.Windows.Forms.Padding(8);
            this._contentPanel.Size = new System.Drawing.Size(318, 162);
            this._contentPanel.TabIndex = 1;
            // 
            // _headerPanel
            // 
            this._headerPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._headerPanel.Controls.Add(this._headerLayout);
            this._headerPanel.Controls.Add(this._headerLine);
            this._headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this._headerPanel.Location = new System.Drawing.Point(0, 0);
            this._headerPanel.Margin = new System.Windows.Forms.Padding(0);
            this._headerPanel.Name = "_headerPanel";
            this._headerPanel.Size = new System.Drawing.Size(318, 36);
            this._headerPanel.TabIndex = 0;
            // 
            // _headerLayout
            // 
            this._headerLayout.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._headerLayout.ColumnCount = 3;
            this._headerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this._headerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._headerLayout.Controls.Add(this._iconHost, 0, 0);
            this._headerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this._headerLayout.Controls.Add(this._titleLabel, 1, 0);
            this._headerLayout.Controls.Add(this._toggle, 2, 0);
            this._headerLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._headerLayout.Location = new System.Drawing.Point(0, 0);
            this._headerLayout.Margin = new System.Windows.Forms.Padding(0);
            this._headerLayout.Name = "_headerLayout";
            this._headerLayout.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this._headerLayout.RowCount = 1;
            this._headerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._headerLayout.Size = new System.Drawing.Size(318, 35);
            this._headerLayout.TabIndex = 0;
            // 
            // _iconHost
            // 
            this._iconHost.BackColor = System.Drawing.Color.Transparent;
            this._iconHost.Controls.Add(this._fileIcon);
            this._iconHost.Controls.Add(this._settingsIcon);
            this._iconHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._iconHost.Location = new System.Drawing.Point(8, 0);
            this._iconHost.Margin = new System.Windows.Forms.Padding(0);
            this._iconHost.Name = "_iconHost";
            this._iconHost.Size = new System.Drawing.Size(28, 35);
            this._iconHost.TabIndex = 0;
            // 
            // _fileIcon
            // 
            this._fileIcon.BackColor = System.Drawing.Color.Transparent;
            this._fileIcon.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._fileIcon.Location = new System.Drawing.Point(6, 9);
            this._fileIcon.Margin = new System.Windows.Forms.Padding(0);
            this._fileIcon.MinimumSize = new System.Drawing.Size(12, 12);
            this._fileIcon.Name = "_fileIcon";
            this._fileIcon.Size = new System.Drawing.Size(16, 16);
            this._fileIcon.TabIndex = 0;
            // 
            // _settingsIcon
            // 
            this._settingsIcon.BackColor = System.Drawing.Color.Transparent;
            this._settingsIcon.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._settingsIcon.Location = new System.Drawing.Point(6, 9);
            this._settingsIcon.Margin = new System.Windows.Forms.Padding(0);
            this._settingsIcon.MinimumSize = new System.Drawing.Size(12, 12);
            this._settingsIcon.Name = "_settingsIcon";
            this._settingsIcon.Size = new System.Drawing.Size(16, 16);
            this._settingsIcon.TabIndex = 1;
            this._settingsIcon.Visible = false;
            // 
            // _titleLabel
            // 
            this._titleLabel.BackColor = System.Drawing.Color.Transparent;
            this._titleLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._titleLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._titleLabel.Location = new System.Drawing.Point(36, 0);
            this._titleLabel.Margin = new System.Windows.Forms.Padding(0);
            this._titleLabel.Name = "_titleLabel";
            this._titleLabel.Size = new System.Drawing.Size(274, 35);
            this._titleLabel.TabIndex = 1;
            this._titleLabel.Text = "标题";
            this._titleLabel.AutoEllipsis = true;
            this._titleLabel.UseMnemonic = false;
            this._titleLabel.TabStop = false;
            this._titleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _toggle：仅为可选折叠入口，不参与业务验证或提交。
            this._toggle.Name = "_toggle";
            this._toggle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._toggle.Margin = new System.Windows.Forms.Padding(2);
            this._toggle.Text = "▾";
            this._toggle.CausesValidation = false;
            this._toggle.TabStop = false;
            this._toggle.Visible = false;
            // _headerLine
            // 
            this._headerLine.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._headerLine.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._headerLine.Location = new System.Drawing.Point(0, 35);
            this._headerLine.Margin = new System.Windows.Forms.Padding(0);
            this._headerLine.Name = "_headerLine";
            this._headerLine.Size = new System.Drawing.Size(318, 1);
            this._headerLine.TabIndex = 1;
            // 
            // SectionPanel
            // 
            // 关闭按 Font 自动缩放：外层一设粗体标题字号，会把 Header/Padding 整块放大，内容区四周出现空洞。
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this.Controls.Add(this._rootLayout);
            this.Name = "SectionPanel";
            this.Padding = new System.Windows.Forms.Padding(1);
            this.Size = new System.Drawing.Size(320, 200);
            this._rootLayout.ResumeLayout(false);
            this._headerPanel.ResumeLayout(false);
            this._headerLayout.ResumeLayout(false);
            this._iconHost.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel _rootLayout;
        private System.Windows.Forms.Panel _headerPanel;
        private System.Windows.Forms.TableLayoutPanel _headerLayout;
        private System.Windows.Forms.Panel _iconHost;
        private FireflyLite.Application.UI.ControlStyle.FileIcon _fileIcon;
        private FireflyLite.Application.UI.ControlStyle.SettingsIcon _settingsIcon;
        private System.Windows.Forms.Label _titleLabel;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _toggle;
        private System.Windows.Forms.Panel _headerLine;
        private System.Windows.Forms.Panel _contentPanel;
    }
}
