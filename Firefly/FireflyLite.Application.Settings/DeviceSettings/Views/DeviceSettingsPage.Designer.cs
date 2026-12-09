namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    partial class DeviceSettingsPage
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
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            this._toolbarDivider = new System.Windows.Forms.Panel();
            this._refreshButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._issueSplit = new System.Windows.Forms.SplitContainer();
            this._mainSplit = new System.Windows.Forms.SplitContainer();
            this._listSection = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel();
            this._tree = new FireflyLite.Application.UI.ControlStyle.OutlineTreeView();
            this._detailHost = new FireflyLite.Application.UI.ControlStyle.ContentPanel();
            this._emptyLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._contentSection = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel();
            this._resourceDivider = new System.Windows.Forms.Panel();
            this._resourceDividerLine = new System.Windows.Forms.Panel();
            this._resourceBar = new System.Windows.Forms.Panel();
            this._resourceTabs = new System.Windows.Forms.FlowLayoutPanel();
            this._navDevice = new System.Windows.Forms.Button();
            this._navLine1 = new System.Windows.Forms.Panel();
            this._navCapture = new System.Windows.Forms.Button();
            this._navLine2 = new System.Windows.Forms.Panel();
            this._navIntrinsic = new System.Windows.Forms.Button();
            this._navLine3 = new System.Windows.Forms.Panel();
            this._navExtrinsic = new System.Windows.Forms.Button();
            this._navLine4 = new System.Windows.Forms.Panel();
            this._navCorrection = new System.Windows.Forms.Button();
            this._header = new FireflyLite.Application.UI.ControlStyle.ContentPanel();
            this._statusLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._cancelButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._saveButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._deleteDeviceButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._editDeviceButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._addDeviceButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._issueHost = new System.Windows.Forms.Panel();
            this._issueGrid = new FireflyLite.Application.UI.ControlStyle.DataTableGrid();
            this._colIssueDevice = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this._colIssueResource = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this._colIssueField = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this._colIssueMessage = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this._noIssueLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._collapseIssues = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._expandIssues = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            ((System.ComponentModel.ISupportInitialize)(this._issueSplit)).BeginInit();
            this._issueSplit.Panel1.SuspendLayout();
            this._issueSplit.Panel2.SuspendLayout();
            this._issueSplit.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._mainSplit)).BeginInit();
            this._mainSplit.Panel1.SuspendLayout();
            this._mainSplit.Panel2.SuspendLayout();
            this._mainSplit.SuspendLayout();
            this._listSection.ContentPanel.SuspendLayout();
            this._detailHost.SuspendLayout();
            this._resourceDivider.SuspendLayout();
            this._resourceBar.SuspendLayout();
            this._resourceTabs.SuspendLayout();
            this._header.SuspendLayout();
            this._issueHost.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._issueGrid)).BeginInit();
            this.SuspendLayout();
            // 
            // _toolbarDivider
            // 
            this._toolbarDivider.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(90)))), ((int)(((byte)(96)))), ((int)(((byte)(120)))));
            this._toolbarDivider.Dock = System.Windows.Forms.DockStyle.Top;
            this._toolbarDivider.Location = new System.Drawing.Point(0, 0);
            this._toolbarDivider.Name = "_toolbarDivider";
            this._toolbarDivider.Size = new System.Drawing.Size(1040, 1);
            this._toolbarDivider.TabIndex = 4;
            // 
            // _refreshButton
            // 
            this._refreshButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._refreshButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._refreshButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._refreshButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._refreshButton.Location = new System.Drawing.Point(678, 9);
            this._refreshButton.Name = "_refreshButton";
            this._refreshButton.Size = new System.Drawing.Size(80, 28);
            this._refreshButton.TabIndex = 0;
            this._refreshButton.Text = "刷新";
            this._refreshButton.UseVisualStyleBackColor = true;
            // 
            // _issueSplit
            // 
            this._issueSplit.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._issueSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            this._issueSplit.Location = new System.Drawing.Point(0, 1);
            this._issueSplit.Name = "_issueSplit";
            this._issueSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // _issueSplit.Panel1
            // 
            this._issueSplit.Panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._issueSplit.Panel1.Controls.Add(this._mainSplit);
            this._issueSplit.Panel1MinSize = 220;
            // 
            // _issueSplit.Panel2
            // 
            this._issueSplit.Panel2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._issueSplit.Panel2.Controls.Add(this._issueHost);
            this._issueSplit.Panel2MinSize = 72;
            this._issueSplit.Size = new System.Drawing.Size(1040, 755);
            this._issueSplit.SplitterDistance = 572;
            this._issueSplit.TabIndex = 1;
            // 
            // _mainSplit
            // 
            this._mainSplit.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._mainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            this._mainSplit.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this._mainSplit.Location = new System.Drawing.Point(0, 0);
            this._mainSplit.Name = "_mainSplit";
            // 
            // _mainSplit.Panel1
            // 
            this._mainSplit.Panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._mainSplit.Panel1.Controls.Add(this._listSection);
            this._mainSplit.Panel1.Padding = new System.Windows.Forms.Padding(8, 8, 0, 8);
            this._mainSplit.Panel1MinSize = 168;
            // 
            // _mainSplit.Panel2
            // 
            this._mainSplit.Panel2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._mainSplit.Panel2.Controls.Add(this._detailHost);
            this._mainSplit.Panel2MinSize = 480;
            this._mainSplit.Size = new System.Drawing.Size(1040, 572);
            this._mainSplit.SplitterDistance = 190;
            this._mainSplit.TabIndex = 0;
            // 
            // _listSection
            // 
            this._listSection.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._listSection.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._listSection.ContentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._listSection.ContentPadding = new System.Windows.Forms.Padding(4);
            // 
            // _listSection.ContentPanel
            // 
            this._listSection.ContentPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._listSection.ContentPanel.Controls.Add(this._tree);
            this._listSection.ContentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._listSection.ContentPanel.Location = new System.Drawing.Point(0, 36);
            this._listSection.ContentPanel.Margin = new System.Windows.Forms.Padding(0);
            this._listSection.ContentPanel.Name = "ContentPanel";
            this._listSection.ContentPanel.Padding = new System.Windows.Forms.Padding(4);
            this._listSection.ContentPanel.Size = new System.Drawing.Size(180, 518);
            this._listSection.ContentPanel.TabIndex = 1;
            this._listSection.Dock = System.Windows.Forms.DockStyle.Fill;
            this._listSection.HeaderBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._listSection.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._listSection.IconKind = FireflyLite.Application.UI.ControlStyle.SectionIconKind.None;
            this._listSection.Location = new System.Drawing.Point(8, 8);
            this._listSection.Name = "_listSection";
            this._listSection.Padding = new System.Windows.Forms.Padding(1);
            this._listSection.Size = new System.Drawing.Size(182, 556);
            this._listSection.TabIndex = 0;
            this._listSection.Title = "设备列表";
            this._listSection.TitleFont = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            // 
            // _tree
            // 
            this._tree.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._tree.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._tree.Dock = System.Windows.Forms.DockStyle.Fill;
            this._tree.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._tree.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._tree.FullRowSelect = true;
            this._tree.HideSelection = false;
            this._tree.ItemHeight = 28;
            this._tree.Location = new System.Drawing.Point(4, 4);
            this._tree.Name = "_tree";
            this._tree.ShowLines = false;
            this._tree.Size = new System.Drawing.Size(172, 510);
            this._tree.TabIndex = 0;
            // 
            // _detailHost
            // 
            this._detailHost.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._detailHost.Controls.Add(this._emptyLabel);
            this._detailHost.Controls.Add(this._contentSection);
            this._detailHost.Controls.Add(this._resourceDivider);
            this._detailHost.Controls.Add(this._resourceBar);
            this._detailHost.Controls.Add(this._header);
            this._detailHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._detailHost.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._detailHost.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._detailHost.Location = new System.Drawing.Point(0, 0);
            this._detailHost.Name = "_detailHost";
            this._detailHost.Size = new System.Drawing.Size(846, 572);
            this._detailHost.TabIndex = 0;
            // 
            // _emptyLabel
            // 
            this._emptyLabel.AutoSize = true;
            this._emptyLabel.BackColor = System.Drawing.Color.Transparent;
            this._emptyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._emptyLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._emptyLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._emptyLabel.Location = new System.Drawing.Point(0, 154);
            this._emptyLabel.Name = "_emptyLabel";
            this._emptyLabel.Size = new System.Drawing.Size(81, 20);
            this._emptyLabel.TabIndex = 0;
            this._emptyLabel.Text = "正在读取…";
            this._emptyLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this._emptyLabel.Visible = false;
            // 
            // _contentSection
            // 
            this._contentSection.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._contentSection.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._contentSection.ContentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._contentSection.ContentPadding = new System.Windows.Forms.Padding(8);
            // 
            // _contentSection.ContentPanel
            // 
            this._contentSection.ContentPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._contentSection.ContentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contentSection.ContentPanel.Location = new System.Drawing.Point(0, 36);
            this._contentSection.ContentPanel.Margin = new System.Windows.Forms.Padding(0);
            this._contentSection.ContentPanel.Name = "ContentPanel";
            this._contentSection.ContentPanel.Padding = new System.Windows.Forms.Padding(8);
            this._contentSection.ContentPanel.Size = new System.Drawing.Size(844, 380);
            this._contentSection.ContentPanel.TabIndex = 1;
            this._contentSection.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contentSection.HeaderBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._contentSection.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._contentSection.IconKind = FireflyLite.Application.UI.ControlStyle.SectionIconKind.None;
            this._contentSection.Location = new System.Drawing.Point(0, 154);
            this._contentSection.Name = "_contentSection";
            this._contentSection.Padding = new System.Windows.Forms.Padding(1);
            this._contentSection.Size = new System.Drawing.Size(846, 418);
            this._contentSection.TabIndex = 1;
            this._contentSection.Title = "资源内容";
            this._contentSection.TitleFont = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            // 
            // _resourceDivider
            // 
            this._resourceDivider.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._resourceDivider.Controls.Add(this._resourceDividerLine);
            this._resourceDivider.Dock = System.Windows.Forms.DockStyle.Top;
            this._resourceDivider.Location = new System.Drawing.Point(0, 142);
            this._resourceDivider.Name = "_resourceDivider";
            this._resourceDivider.Size = new System.Drawing.Size(846, 12);
            this._resourceDivider.TabIndex = 4;
            // 
            // _resourceDividerLine
            // 
            this._resourceDividerLine.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(90)))), ((int)(((byte)(96)))), ((int)(((byte)(120)))));
            this._resourceDividerLine.Dock = System.Windows.Forms.DockStyle.Top;
            this._resourceDividerLine.Location = new System.Drawing.Point(0, 0);
            this._resourceDividerLine.Name = "_resourceDividerLine";
            this._resourceDividerLine.Size = new System.Drawing.Size(846, 1);
            this._resourceDividerLine.TabIndex = 0;
            // 
            // _resourceBar
            // 
            this._resourceBar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(42)))), ((int)(((byte)(61)))));
            this._resourceBar.Controls.Add(this._resourceTabs);
            this._resourceBar.Dock = System.Windows.Forms.DockStyle.Top;
            this._resourceBar.Location = new System.Drawing.Point(0, 46);
            this._resourceBar.Name = "_resourceBar";
            this._resourceBar.Padding = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this._resourceBar.Size = new System.Drawing.Size(846, 96);
            this._resourceBar.TabIndex = 2;
            // 
            // _resourceTabs
            // 
            this._resourceTabs.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._resourceTabs.Controls.Add(this._navDevice);
            this._resourceTabs.Controls.Add(this._navLine1);
            this._resourceTabs.Controls.Add(this._navCapture);
            this._resourceTabs.Controls.Add(this._navLine2);
            this._resourceTabs.Controls.Add(this._navIntrinsic);
            this._resourceTabs.Controls.Add(this._navLine3);
            this._resourceTabs.Controls.Add(this._navExtrinsic);
            this._resourceTabs.Controls.Add(this._navLine4);
            this._resourceTabs.Controls.Add(this._navCorrection);
            this._resourceTabs.Dock = System.Windows.Forms.DockStyle.Top;
            this._resourceTabs.Location = new System.Drawing.Point(0, 0);
            this._resourceTabs.Name = "_resourceTabs";
            this._resourceTabs.Size = new System.Drawing.Size(846, 36);
            this._resourceTabs.TabIndex = 3;
            this._resourceTabs.WrapContents = false;
            // 
            // _navDevice
            // 
            this._navDevice.FlatAppearance.BorderSize = 0;
            this._navDevice.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._navDevice.ForeColor = System.Drawing.Color.Gainsboro;
            this._navDevice.Location = new System.Drawing.Point(0, 4);
            this._navDevice.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this._navDevice.Name = "_navDevice";
            this._navDevice.Size = new System.Drawing.Size(86, 28);
            this._navDevice.TabIndex = 0;
            this._navDevice.Text = "设备文件";
            // 
            // _navLine1
            // 
            this._navLine1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(90)))), ((int)(((byte)(96)))), ((int)(((byte)(120)))));
            this._navLine1.Location = new System.Drawing.Point(94, 10);
            this._navLine1.Margin = new System.Windows.Forms.Padding(8, 10, 8, 0);
            this._navLine1.Name = "_navLine1";
            this._navLine1.Size = new System.Drawing.Size(1, 16);
            this._navLine1.TabIndex = 1;
            // 
            // _navCapture
            // 
            this._navCapture.FlatAppearance.BorderSize = 0;
            this._navCapture.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._navCapture.ForeColor = System.Drawing.Color.Gainsboro;
            this._navCapture.Location = new System.Drawing.Point(103, 4);
            this._navCapture.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this._navCapture.Name = "_navCapture";
            this._navCapture.Size = new System.Drawing.Size(86, 28);
            this._navCapture.TabIndex = 2;
            this._navCapture.Text = "采集参数";
            // 
            // _navLine2
            // 
            this._navLine2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(90)))), ((int)(((byte)(96)))), ((int)(((byte)(120)))));
            this._navLine2.Location = new System.Drawing.Point(197, 10);
            this._navLine2.Margin = new System.Windows.Forms.Padding(8, 10, 8, 0);
            this._navLine2.Name = "_navLine2";
            this._navLine2.Size = new System.Drawing.Size(1, 16);
            this._navLine2.TabIndex = 3;
            // 
            // _navIntrinsic
            // 
            this._navIntrinsic.FlatAppearance.BorderSize = 0;
            this._navIntrinsic.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._navIntrinsic.ForeColor = System.Drawing.Color.Gainsboro;
            this._navIntrinsic.Location = new System.Drawing.Point(206, 4);
            this._navIntrinsic.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this._navIntrinsic.Name = "_navIntrinsic";
            this._navIntrinsic.Size = new System.Drawing.Size(86, 28);
            this._navIntrinsic.TabIndex = 4;
            this._navIntrinsic.Text = "内参标定";
            // 
            // _navLine3
            // 
            this._navLine3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(90)))), ((int)(((byte)(96)))), ((int)(((byte)(120)))));
            this._navLine3.Location = new System.Drawing.Point(300, 10);
            this._navLine3.Margin = new System.Windows.Forms.Padding(8, 10, 8, 0);
            this._navLine3.Name = "_navLine3";
            this._navLine3.Size = new System.Drawing.Size(1, 16);
            this._navLine3.TabIndex = 5;
            // 
            // _navExtrinsic
            // 
            this._navExtrinsic.FlatAppearance.BorderSize = 0;
            this._navExtrinsic.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._navExtrinsic.ForeColor = System.Drawing.Color.Gainsboro;
            this._navExtrinsic.Location = new System.Drawing.Point(309, 4);
            this._navExtrinsic.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this._navExtrinsic.Name = "_navExtrinsic";
            this._navExtrinsic.Size = new System.Drawing.Size(86, 28);
            this._navExtrinsic.TabIndex = 6;
            this._navExtrinsic.Text = "外参标定";
            // 
            // _navLine4
            // 
            this._navLine4.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(90)))), ((int)(((byte)(96)))), ((int)(((byte)(120)))));
            this._navLine4.Location = new System.Drawing.Point(403, 10);
            this._navLine4.Margin = new System.Windows.Forms.Padding(8, 10, 8, 0);
            this._navLine4.Name = "_navLine4";
            this._navLine4.Size = new System.Drawing.Size(1, 16);
            this._navLine4.TabIndex = 7;
            // 
            // _navCorrection
            // 
            this._navCorrection.FlatAppearance.BorderSize = 0;
            this._navCorrection.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._navCorrection.ForeColor = System.Drawing.Color.Gainsboro;
            this._navCorrection.Location = new System.Drawing.Point(412, 4);
            this._navCorrection.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this._navCorrection.Name = "_navCorrection";
            this._navCorrection.Size = new System.Drawing.Size(86, 28);
            this._navCorrection.TabIndex = 8;
            this._navCorrection.Text = "校正文件";
            // 
            // _header
            // 
            this._header.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._header.Controls.Add(this._statusLabel);
            this._header.Controls.Add(this._cancelButton);
            this._header.Controls.Add(this._saveButton);
            this._header.Controls.Add(this._refreshButton);
            this._header.Controls.Add(this._deleteDeviceButton);
            this._header.Controls.Add(this._editDeviceButton);
            this._header.Controls.Add(this._addDeviceButton);
            this._header.Dock = System.Windows.Forms.DockStyle.Top;
            this._header.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._header.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._header.Location = new System.Drawing.Point(0, 0);
            this._header.Name = "_header";
            this._header.Size = new System.Drawing.Size(846, 46);
            this._header.TabIndex = 5;
            // 
            // _statusLabel
            // 
            this._statusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._statusLabel.AutoEllipsis = true;
            this._statusLabel.AutoSize = true;
            this._statusLabel.BackColor = System.Drawing.Color.Transparent;
            this._statusLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._statusLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._statusLabel.Location = new System.Drawing.Point(8, 12);
            this._statusLabel.Name = "_statusLabel";
            this._statusLabel.Size = new System.Drawing.Size(141, 20);
            this._statusLabel.TabIndex = 0;
            this._statusLabel.Text = "当前相机 · 装配通过";
            this._statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _cancelButton
            // 
            this._cancelButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._cancelButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._cancelButton.Enabled = false;
            this._cancelButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._cancelButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._cancelButton.Location = new System.Drawing.Point(764, 9);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(80, 28);
            this._cancelButton.TabIndex = 8;
            this._cancelButton.Text = "取消";
            this._cancelButton.UseVisualStyleBackColor = false;
            // 
            // _saveButton
            // 
            this._saveButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._saveButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._saveButton.Enabled = false;
            this._saveButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._saveButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._saveButton.Location = new System.Drawing.Point(678, 9);
            this._saveButton.Name = "_saveButton";
            this._saveButton.Size = new System.Drawing.Size(80, 28);
            this._saveButton.TabIndex = 7;
            this._saveButton.Text = "保存";
            this._saveButton.UseVisualStyleBackColor = false;
            // 
            // _deleteDeviceButton
            // 
            this._deleteDeviceButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._deleteDeviceButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._deleteDeviceButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._deleteDeviceButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._deleteDeviceButton.Location = new System.Drawing.Point(592, 10);
            this._deleteDeviceButton.Name = "_deleteDeviceButton";
            this._deleteDeviceButton.Size = new System.Drawing.Size(80, 28);
            this._deleteDeviceButton.TabIndex = 6;
            this._deleteDeviceButton.Text = "删除设备";
            this._deleteDeviceButton.UseVisualStyleBackColor = false;
            // 
            // _editDeviceButton
            // 
            this._editDeviceButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._editDeviceButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._editDeviceButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._editDeviceButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._editDeviceButton.Location = new System.Drawing.Point(509, 10);
            this._editDeviceButton.Name = "_editDeviceButton";
            this._editDeviceButton.Size = new System.Drawing.Size(80, 28);
            this._editDeviceButton.TabIndex = 3;
            this._editDeviceButton.Text = "编辑设备";
            this._editDeviceButton.UseVisualStyleBackColor = false;
            // 
            // _addDeviceButton
            // 
            this._addDeviceButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._addDeviceButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._addDeviceButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._addDeviceButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._addDeviceButton.Location = new System.Drawing.Point(423, 9);
            this._addDeviceButton.Name = "_addDeviceButton";
            this._addDeviceButton.Size = new System.Drawing.Size(80, 28);
            this._addDeviceButton.TabIndex = 5;
            this._addDeviceButton.Text = "添加设备";
            this._addDeviceButton.UseVisualStyleBackColor = false;
            // 
            // _issueHost
            // 
            this._issueHost.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._issueHost.Controls.Add(this._issueGrid);
            this._issueHost.Controls.Add(this._noIssueLabel);
            this._issueHost.Controls.Add(this._collapseIssues);
            this._issueHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._issueHost.Location = new System.Drawing.Point(0, 0);
            this._issueHost.Name = "_issueHost";
            this._issueHost.Size = new System.Drawing.Size(1040, 179);
            this._issueHost.TabIndex = 0;
            // 
            // _issueGrid
            // 
            this._issueGrid.AllowUserToAddRows = false;
            this._issueGrid.AllowUserToDeleteRows = false;
            this._issueGrid.AllowUserToResizeRows = false;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(50)))), ((int)(((byte)(78)))));
            dataGridViewCellStyle1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(120)))), ((int)(((byte)(192)))));
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.White;
            this._issueGrid.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            this._issueGrid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this._issueGrid.BackgroundColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._issueGrid.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(58)))), ((int)(((byte)(90)))));
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(241)))));
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(58)))), ((int)(((byte)(90)))));
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(241)))));
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this._issueGrid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            this._issueGrid.ColumnHeadersHeight = 32;
            this._issueGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this._issueGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this._colIssueDevice,
            this._colIssueResource,
            this._colIssueField,
            this._colIssueMessage});
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            dataGridViewCellStyle3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            dataGridViewCellStyle3.Padding = new System.Windows.Forms.Padding(4, 2, 4, 2);
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(120)))), ((int)(((byte)(192)))));
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.White;
            dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this._issueGrid.DefaultCellStyle = dataGridViewCellStyle3;
            this._issueGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this._issueGrid.EnableHeadersVisualStyles = false;
            this._issueGrid.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._issueGrid.GridColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._issueGrid.Location = new System.Drawing.Point(0, 28);
            this._issueGrid.MultiSelect = false;
            this._issueGrid.Name = "_issueGrid";
            this._issueGrid.ReadOnly = true;
            this._issueGrid.RowHeadersVisible = false;
            this._issueGrid.RowHeadersWidth = 51;
            this._issueGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this._issueGrid.Size = new System.Drawing.Size(1040, 151);
            this._issueGrid.TabIndex = 0;
            // 
            // _colIssueDevice
            // 
            this._colIssueDevice.HeaderText = "设备";
            this._colIssueDevice.MinimumWidth = 6;
            this._colIssueDevice.Name = "_colIssueDevice";
            this._colIssueDevice.ReadOnly = true;
            this._colIssueDevice.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // _colIssueResource
            // 
            this._colIssueResource.HeaderText = "资源";
            this._colIssueResource.MinimumWidth = 6;
            this._colIssueResource.Name = "_colIssueResource";
            this._colIssueResource.ReadOnly = true;
            this._colIssueResource.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // _colIssueField
            // 
            this._colIssueField.HeaderText = "字段";
            this._colIssueField.MinimumWidth = 6;
            this._colIssueField.Name = "_colIssueField";
            this._colIssueField.ReadOnly = true;
            this._colIssueField.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // _colIssueMessage
            // 
            this._colIssueMessage.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this._colIssueMessage.HeaderText = "说明";
            this._colIssueMessage.MinimumWidth = 6;
            this._colIssueMessage.Name = "_colIssueMessage";
            this._colIssueMessage.ReadOnly = true;
            this._colIssueMessage.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // _noIssueLabel
            // 
            this._noIssueLabel.AutoSize = true;
            this._noIssueLabel.BackColor = System.Drawing.Color.Transparent;
            this._noIssueLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._noIssueLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._noIssueLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._noIssueLabel.Location = new System.Drawing.Point(0, 28);
            this._noIssueLabel.Name = "_noIssueLabel";
            this._noIssueLabel.Size = new System.Drawing.Size(114, 20);
            this._noIssueLabel.TabIndex = 1;
            this._noIssueLabel.Text = "当前配置未记录装配问题。";
            this._noIssueLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this._noIssueLabel.Visible = false;
            // 
            // _collapseIssues
            // 
            this._collapseIssues.Cursor = System.Windows.Forms.Cursors.Hand;
            this._collapseIssues.Dock = System.Windows.Forms.DockStyle.Top;
            this._collapseIssues.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._collapseIssues.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._collapseIssues.Location = new System.Drawing.Point(0, 0);
            this._collapseIssues.Name = "_collapseIssues";
            this._collapseIssues.Size = new System.Drawing.Size(1040, 28);
            this._collapseIssues.TabIndex = 2;
            this._collapseIssues.Text = "收起";
            this._collapseIssues.UseVisualStyleBackColor = false;
            // 
            // _expandIssues
            // 
            this._expandIssues.Cursor = System.Windows.Forms.Cursors.Hand;
            this._expandIssues.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._expandIssues.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._expandIssues.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._expandIssues.Location = new System.Drawing.Point(0, 756);
            this._expandIssues.Name = "_expandIssues";
            this._expandIssues.Size = new System.Drawing.Size(1040, 28);
            this._expandIssues.TabIndex = 2;
            this._expandIssues.Text = "配置诊断 · 暂无记录";
            this._expandIssues.UseVisualStyleBackColor = false;
            this._expandIssues.Visible = false;
            // 
            // DeviceSettingsPage
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.Controls.Add(this._issueSplit);
            this.Controls.Add(this._expandIssues);
            this.Controls.Add(this._toolbarDivider);
            this.Name = "DeviceSettingsPage";
            this.Size = new System.Drawing.Size(1040, 784);
            this._issueSplit.Panel1.ResumeLayout(false);
            this._issueSplit.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._issueSplit)).EndInit();
            this._issueSplit.ResumeLayout(false);
            this._mainSplit.Panel1.ResumeLayout(false);
            this._mainSplit.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._mainSplit)).EndInit();
            this._mainSplit.ResumeLayout(false);
            this._listSection.ContentPanel.ResumeLayout(false);
            this._detailHost.ResumeLayout(false);
            this._detailHost.PerformLayout();
            this._resourceDivider.ResumeLayout(false);
            this._resourceBar.ResumeLayout(false);
            this._resourceTabs.ResumeLayout(false);
            this._header.ResumeLayout(false);
            this._header.PerformLayout();
            this._issueHost.ResumeLayout(false);
            this._issueHost.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._issueGrid)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel _toolbarDivider;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _refreshButton;
        private System.Windows.Forms.SplitContainer _issueSplit;
        private System.Windows.Forms.SplitContainer _mainSplit;
        private FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel _listSection;
        private FireflyLite.Application.UI.ControlStyle.OutlineTreeView _tree;
        private FireflyLite.Application.UI.ControlStyle.ContentPanel _detailHost;
        private FireflyLite.Application.UI.ControlStyle.ContentPanel _header;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _addDeviceButton;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _editDeviceButton;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _deleteDeviceButton;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _saveButton;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _cancelButton;
        private FireflyLite.Application.UI.ControlStyle.BodyLabel _statusLabel;
        private FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel _contentSection;
        private System.Windows.Forms.Panel _resourceDivider;
        private System.Windows.Forms.Panel _resourceDividerLine;
        private System.Windows.Forms.Panel _resourceBar;
        private System.Windows.Forms.FlowLayoutPanel _resourceTabs;
        private System.Windows.Forms.Button _navDevice;
        private System.Windows.Forms.Panel _navLine1;
        private System.Windows.Forms.Button _navCapture;
        private System.Windows.Forms.Panel _navLine2;
        private System.Windows.Forms.Button _navIntrinsic;
        private System.Windows.Forms.Panel _navLine3;
        private System.Windows.Forms.Button _navExtrinsic;
        private System.Windows.Forms.Panel _navLine4;
        private System.Windows.Forms.Button _navCorrection;
        private System.Windows.Forms.Panel _issueHost;
        private FireflyLite.Application.UI.ControlStyle.DataTableGrid _issueGrid;
        private System.Windows.Forms.DataGridViewTextBoxColumn _colIssueDevice;
        private System.Windows.Forms.DataGridViewTextBoxColumn _colIssueResource;
        private System.Windows.Forms.DataGridViewTextBoxColumn _colIssueField;
        private System.Windows.Forms.DataGridViewTextBoxColumn _colIssueMessage;
        private FireflyLite.Application.UI.ControlStyle.MutedLabel _noIssueLabel;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _collapseIssues;
        private FireflyLite.Application.UI.ControlStyle.SecondaryButton _expandIssues;
        private UI.ControlStyle.MutedLabel _emptyLabel;
    }
}
