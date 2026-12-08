namespace FireflyLite.Application.Main.Views
{
    partial class MainView
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>普通工程区域独占的完整摘要及路径提示。</summary>
        private System.Windows.Forms.ToolTip _projectTips;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                // 先释放预览拥有的离线图片，再由基类释放子控件。
                ReleaseCameraPreview();
                DetachProjectPresentation();
                // 解除运行时布局通知，避免释放过程中再次调整分割距离。
                this.Load -= OnSideSplitLayoutChanged;
                if (this._split != null)
                {
                    this._split.SizeChanged -= OnSideSplitLayoutChanged;
                    this._split.DpiChangedAfterParent -= OnSideSplitLayoutChanged;
                }
                if (this._sideScrollHost != null)
                    this._sideScrollHost.SizeChanged -= OnSideSplitLayoutChanged;
                if (this._sideLayout != null)
                    this._sideLayout.Layout -= OnSideContentLayoutChanged;
                components.Dispose();
                components = null;
                _projectTips = null;
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._projectTips = new System.Windows.Forms.ToolTip(this.components);
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainView));
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._split = new System.Windows.Forms.SplitContainer();
            this.previewWorkspace = new System.Windows.Forms.Panel();
            this.viewportFrame = new System.Windows.Forms.Panel();
            this.vtkHost = new System.Windows.Forms.Panel();
            this.previewInfo = new System.Windows.Forms.Label();
            this.viewPad = new System.Windows.Forms.TableLayoutPanel();
            this.viewCaption = new System.Windows.Forms.Label();
            this.viewLeft = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.viewTop = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.viewRight = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.viewFront = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.viewDefault = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.viewBack = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.vtkPlaceholder = new System.Windows.Forms.Label();
            this.previewStatus = new System.Windows.Forms.Panel();
            this.previewCoordinates = new System.Windows.Forms.Label();
            this.previewHeader = new System.Windows.Forms.Panel();
            this.previewToolbar = new System.Windows.Forms.FlowLayoutPanel();
            this.previewZoomIn = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.previewZoomOut = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.previewDisplayMode = new FireflyLite.Application.UI.ControlStyle.DarkComboBox();
            this.previewViewMode = new FireflyLite.Application.UI.ControlStyle.DarkComboBox();
            this.previewFitSelection = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.previewFitAll = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.previewMove = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.previewSelect = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.previewTitle = new System.Windows.Forms.Label();
            this._sideScrollHost = new System.Windows.Forms.Panel();
            this._sideLayout = new System.Windows.Forms.TableLayoutPanel();
            this._statusLine = new FireflyLite.Application.UI.ControlStyle.Panel.StatusLinePanel();
            this._sideLine1 = new System.Windows.Forms.Panel();
            this._sideLine2 = new System.Windows.Forms.Panel();
            this._sideLine3 = new System.Windows.Forms.Panel();
            this._devicePanel = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel();
            this.deviceActionsLayout = new System.Windows.Forms.TableLayoutPanel();
            this.deviceConnectionLabel = new System.Windows.Forms.Label();
            this.markingActionsLabel = new System.Windows.Forms.Label();
            this.newProjectButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this._settingsButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.connectButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.disconnectButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.captureButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this._editProjectButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.startMarkButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.stopMarkButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this._projectPanel = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this._projectActions = new System.Windows.Forms.TableLayoutPanel();
            this.darkComboBox1 = new FireflyLite.Application.UI.ControlStyle.DarkComboBox();
            this.iconButton1 = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.projectNameCaption = new System.Windows.Forms.Label();
            this.projectNameValue = new System.Windows.Forms.Label();
            this.projectPathCaption = new System.Windows.Forms.Label();
            this.projectPathValue = new System.Windows.Forms.Label();
            this.currentProjectCaption = new System.Windows.Forms.Label();
            this.currentProjectValue = new System.Windows.Forms.Label();
            this.modelSourceCaption = new System.Windows.Forms.Label();
            this.modelSourceValue = new System.Windows.Forms.Label();
            this.workpieceSizeCaption = new System.Windows.Forms.Label();
            this.workpieceSizeValue = new System.Windows.Forms.Label();
            this.objectCountCaption = new System.Windows.Forms.Label();
            this.objectCountValue = new System.Windows.Forms.Label();
            this.projectStatusValue = new System.Windows.Forms.Label();
            this.sectionPanel1 = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel();
            this._empty = new System.Windows.Forms.Label();
            this._image = new System.Windows.Forms.PictureBox();
            this._status = new System.Windows.Forms.Label();
            this.resolutionLabel = new System.Windows.Forms.Label();
            this.cameraTools = new System.Windows.Forms.TableLayoutPanel();
            this.brightnessButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.depthButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.heightButton = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this._expand = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this._bottonPanel = new System.Windows.Forms.Panel();
            this.runLog = new System.Windows.Forms.Label();
            this._bottomTopLine = new System.Windows.Forms.Panel();
            this._layout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._split)).BeginInit();
            this._split.Panel1.SuspendLayout();
            this._split.Panel2.SuspendLayout();
            this._split.SuspendLayout();
            this.previewWorkspace.SuspendLayout();
            this.viewportFrame.SuspendLayout();
            this.vtkHost.SuspendLayout();
            this.viewPad.SuspendLayout();
            this.previewStatus.SuspendLayout();
            this.previewHeader.SuspendLayout();
            this.previewToolbar.SuspendLayout();
            this._sideScrollHost.SuspendLayout();
            this._sideLayout.SuspendLayout();
            this._devicePanel.ContentPanel.SuspendLayout();
            this.deviceActionsLayout.SuspendLayout();
            this._projectPanel.ContentPanel.SuspendLayout();
            this.tableLayoutPanel1.SuspendLayout();
            this._projectActions.SuspendLayout();
            this.sectionPanel1.ContentPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._image)).BeginInit();
            this._status.SuspendLayout();
            this.cameraTools.SuspendLayout();
            this._bottonPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._split, 0, 0);
            this._layout.Controls.Add(this._bottonPanel, 0, 1);
            this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._layout.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Margin = new System.Windows.Forms.Padding(0);
            this._layout.Name = "_layout";
            this._layout.RowCount = 2;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this._layout.Size = new System.Drawing.Size(1920, 989);
            this._layout.TabIndex = 0;
            // 
            // _split
            // 
            this._split.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.Divider;
            this._split.Dock = System.Windows.Forms.DockStyle.Fill;
            this._split.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            this._split.Location = new System.Drawing.Point(0, 0);
            this._split.Margin = new System.Windows.Forms.Padding(0);
            this._split.Name = "_split";
            // 
            // _split.Panel1
            // 
            this._split.Panel1.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._split.Panel1.Controls.Add(this.previewWorkspace);
            this._split.Panel1MinSize = 360;
            // 
            // _split.Panel2
            // 
            this._split.Panel2.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._split.Panel2.Controls.Add(this._sideScrollHost);
            this._split.Panel2MinSize = 360;
            this._split.Size = new System.Drawing.Size(1920, 957);
            // 设计基线右栏宽度 436 = 1920 - 1480 - 4，与运行时逻辑尺寸一致。
            this._split.SplitterWidth = 4;
            this._split.SplitterDistance = 1480;
            this._split.TabIndex = 0;
            // 
            // previewWorkspace
            // 
            this.previewWorkspace.Controls.Add(this.viewportFrame);
            this.previewWorkspace.Controls.Add(this.previewStatus);
            this.previewWorkspace.Controls.Add(this.previewHeader);
            this.previewWorkspace.Dock = System.Windows.Forms.DockStyle.Fill;
            this.previewWorkspace.Location = new System.Drawing.Point(0, 0);
            this.previewWorkspace.Name = "previewWorkspace";
            this.previewWorkspace.Size = new System.Drawing.Size(1480, 957);
            this.previewWorkspace.TabIndex = 0;
            // 
            // viewportFrame
            // 
            this.viewportFrame.Controls.Add(this.vtkHost);
            this.viewportFrame.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewportFrame.Location = new System.Drawing.Point(0, 54);
            this.viewportFrame.Name = "viewportFrame";
            this.viewportFrame.Padding = new System.Windows.Forms.Padding(8);
            this.viewportFrame.Size = new System.Drawing.Size(1480, 873);
            this.viewportFrame.TabIndex = 0;
            // 
            // vtkHost
            // 
            this.vtkHost.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(43)))), ((int)(((byte)(61)))));
            this.vtkHost.Controls.Add(this.previewInfo);
            this.vtkHost.Controls.Add(this.viewPad);
            this.vtkHost.Controls.Add(this.vtkPlaceholder);
            this.vtkHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.vtkHost.Location = new System.Drawing.Point(8, 8);
            this.vtkHost.Name = "vtkHost";
            this.vtkHost.Size = new System.Drawing.Size(1464, 857);
            this.vtkHost.TabIndex = 0;
            // 
            // previewInfo
            // 
            this.previewInfo.AutoSize = true;
            this.previewInfo.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.previewInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(163)))), ((int)(((byte)(178)))), ((int)(((byte)(201)))));
            this.previewInfo.Location = new System.Drawing.Point(16, 16);
            this.previewInfo.Name = "previewInfo";
            this.previewInfo.Size = new System.Drawing.Size(160, 60);
            this.previewInfo.TabIndex = 1;
            this.previewInfo.Text = "参考工件\r\n显示：点云 / 单位 mm\r\n0 个设计对象";
            // 
            // viewPad
            // 
            this.viewPad.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.viewPad.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(38)))), ((int)(((byte)(58)))));
            this.viewPad.ColumnCount = 3;
            this.viewPad.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.viewPad.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.viewPad.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.viewPad.Controls.Add(this.viewCaption, 0, 0);
            this.viewPad.Controls.Add(this.viewLeft, 0, 1);
            this.viewPad.Controls.Add(this.viewTop, 1, 1);
            this.viewPad.Controls.Add(this.viewRight, 2, 1);
            this.viewPad.Controls.Add(this.viewFront, 0, 2);
            this.viewPad.Controls.Add(this.viewDefault, 1, 2);
            this.viewPad.Controls.Add(this.viewBack, 2, 2);
            this.viewPad.Location = new System.Drawing.Point(1268, 14);
            this.viewPad.Name = "viewPad";
            this.viewPad.RowCount = 3;
            this.viewPad.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.viewPad.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 37F));
            this.viewPad.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 37F));
            this.viewPad.Size = new System.Drawing.Size(180, 106);
            this.viewPad.TabIndex = 2;
            // 
            // viewCaption
            // 
            this.viewPad.SetColumnSpan(this.viewCaption, 3);
            this.viewCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewCaption.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(163)))), ((int)(((byte)(178)))), ((int)(((byte)(201)))));
            this.viewCaption.Location = new System.Drawing.Point(3, 0);
            this.viewCaption.Name = "viewCaption";
            this.viewCaption.Size = new System.Drawing.Size(174, 22);
            this.viewCaption.TabIndex = 0;
            this.viewCaption.Text = "视角";
            this.viewCaption.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // viewLeft
            // 
            this.viewLeft.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.viewLeft.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.viewLeft.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.viewLeft.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.viewLeft.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.viewLeft.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.viewLeft.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.viewLeft.BackColor = System.Drawing.Color.Transparent;
            this.viewLeft.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewLeft.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewLeft.Cursor = System.Windows.Forms.Cursors.Hand;
            this.viewLeft.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.viewLeft.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.viewLeft.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.viewLeft.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.viewLeft.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.viewLeft.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.viewLeft.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.viewLeft.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.viewLeft.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.viewLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewLeft.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.viewLeft.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.viewLeft.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.viewLeft.IconColor = System.Drawing.Color.Empty;
            this.viewLeft.Location = new System.Drawing.Point(3, 25);
            this.viewLeft.MinimumSize = new System.Drawing.Size(48, 32);
            this.viewLeft.Name = "viewLeft";
            this.viewLeft.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewLeft.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewLeft.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.viewLeft.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.viewLeft.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.viewLeft.Padding = new System.Windows.Forms.Padding(2);
            this.viewLeft.Size = new System.Drawing.Size(54, 32);
            this.viewLeft.TabIndex = 1;
            this.viewLeft.Text = "左";
            this.viewLeft.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // viewTop
            // 
            this.viewTop.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.viewTop.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.viewTop.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.viewTop.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.viewTop.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.viewTop.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.viewTop.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.viewTop.BackColor = System.Drawing.Color.Transparent;
            this.viewTop.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewTop.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewTop.Cursor = System.Windows.Forms.Cursors.Hand;
            this.viewTop.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.viewTop.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.viewTop.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.viewTop.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.viewTop.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.viewTop.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.viewTop.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.viewTop.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.viewTop.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.viewTop.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewTop.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.viewTop.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.viewTop.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.viewTop.IconColor = System.Drawing.Color.Empty;
            this.viewTop.Location = new System.Drawing.Point(63, 25);
            this.viewTop.MinimumSize = new System.Drawing.Size(48, 32);
            this.viewTop.Name = "viewTop";
            this.viewTop.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewTop.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewTop.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.viewTop.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.viewTop.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.viewTop.Padding = new System.Windows.Forms.Padding(2);
            this.viewTop.Size = new System.Drawing.Size(54, 32);
            this.viewTop.TabIndex = 2;
            this.viewTop.Text = "顶";
            this.viewTop.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // viewRight
            // 
            this.viewRight.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.viewRight.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.viewRight.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.viewRight.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.viewRight.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.viewRight.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.viewRight.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.viewRight.BackColor = System.Drawing.Color.Transparent;
            this.viewRight.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewRight.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewRight.Cursor = System.Windows.Forms.Cursors.Hand;
            this.viewRight.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.viewRight.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.viewRight.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.viewRight.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.viewRight.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.viewRight.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.viewRight.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.viewRight.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.viewRight.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.viewRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewRight.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.viewRight.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.viewRight.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.viewRight.IconColor = System.Drawing.Color.Empty;
            this.viewRight.Location = new System.Drawing.Point(123, 25);
            this.viewRight.MinimumSize = new System.Drawing.Size(48, 32);
            this.viewRight.Name = "viewRight";
            this.viewRight.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewRight.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewRight.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.viewRight.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.viewRight.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.viewRight.Padding = new System.Windows.Forms.Padding(2);
            this.viewRight.Size = new System.Drawing.Size(54, 32);
            this.viewRight.TabIndex = 3;
            this.viewRight.Text = "右";
            this.viewRight.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // viewFront
            // 
            this.viewFront.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.viewFront.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.viewFront.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.viewFront.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.viewFront.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.viewFront.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.viewFront.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.viewFront.BackColor = System.Drawing.Color.Transparent;
            this.viewFront.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewFront.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewFront.Cursor = System.Windows.Forms.Cursors.Hand;
            this.viewFront.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.viewFront.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.viewFront.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.viewFront.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.viewFront.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.viewFront.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.viewFront.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.viewFront.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.viewFront.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.viewFront.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewFront.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.viewFront.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.viewFront.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.viewFront.IconColor = System.Drawing.Color.Empty;
            this.viewFront.Location = new System.Drawing.Point(3, 62);
            this.viewFront.MinimumSize = new System.Drawing.Size(48, 32);
            this.viewFront.Name = "viewFront";
            this.viewFront.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewFront.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewFront.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.viewFront.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.viewFront.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.viewFront.Padding = new System.Windows.Forms.Padding(2);
            this.viewFront.Size = new System.Drawing.Size(54, 41);
            this.viewFront.TabIndex = 4;
            this.viewFront.Text = "前";
            this.viewFront.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // viewDefault
            // 
            this.viewDefault.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.viewDefault.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.viewDefault.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.viewDefault.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.viewDefault.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.viewDefault.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.viewDefault.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.viewDefault.BackColor = System.Drawing.Color.Transparent;
            this.viewDefault.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewDefault.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewDefault.Cursor = System.Windows.Forms.Cursors.Hand;
            this.viewDefault.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.viewDefault.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.viewDefault.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.viewDefault.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.viewDefault.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.viewDefault.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.viewDefault.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.viewDefault.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.viewDefault.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.viewDefault.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewDefault.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.viewDefault.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.viewDefault.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.viewDefault.IconColor = System.Drawing.Color.Empty;
            this.viewDefault.Location = new System.Drawing.Point(63, 62);
            this.viewDefault.MinimumSize = new System.Drawing.Size(48, 32);
            this.viewDefault.Name = "viewDefault";
            this.viewDefault.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewDefault.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewDefault.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.viewDefault.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.viewDefault.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.viewDefault.Padding = new System.Windows.Forms.Padding(2);
            this.viewDefault.Size = new System.Drawing.Size(54, 41);
            this.viewDefault.TabIndex = 5;
            this.viewDefault.Text = "⊙";
            this.viewDefault.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // viewBack
            // 
            this.viewBack.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.viewBack.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.viewBack.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.viewBack.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.viewBack.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.viewBack.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.viewBack.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.viewBack.BackColor = System.Drawing.Color.Transparent;
            this.viewBack.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewBack.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewBack.Cursor = System.Windows.Forms.Cursors.Hand;
            this.viewBack.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.viewBack.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.viewBack.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.viewBack.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.viewBack.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.viewBack.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.viewBack.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.viewBack.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.viewBack.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.viewBack.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewBack.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.viewBack.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.viewBack.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.viewBack.IconColor = System.Drawing.Color.Empty;
            this.viewBack.Location = new System.Drawing.Point(123, 62);
            this.viewBack.MinimumSize = new System.Drawing.Size(48, 32);
            this.viewBack.Name = "viewBack";
            this.viewBack.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.viewBack.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.viewBack.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.viewBack.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.viewBack.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.viewBack.Padding = new System.Windows.Forms.Padding(2);
            this.viewBack.Size = new System.Drawing.Size(54, 41);
            this.viewBack.TabIndex = 6;
            this.viewBack.Text = "后";
            this.viewBack.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // vtkPlaceholder
            // 
            this.vtkPlaceholder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.vtkPlaceholder.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(163)))), ((int)(((byte)(178)))), ((int)(((byte)(201)))));
            this.vtkPlaceholder.Location = new System.Drawing.Point(0, 0);
            this.vtkPlaceholder.Name = "vtkPlaceholder";
            this.vtkPlaceholder.Size = new System.Drawing.Size(1464, 857);
            this.vtkPlaceholder.TabIndex = 0;
            this.vtkPlaceholder.Text = "VTK 显示区";
            this.vtkPlaceholder.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // previewStatus
            // 
            this.previewStatus.Controls.Add(this.previewCoordinates);
            this.previewStatus.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.previewStatus.Location = new System.Drawing.Point(0, 927);
            this.previewStatus.Name = "previewStatus";
            this.previewStatus.Size = new System.Drawing.Size(1480, 30);
            this.previewStatus.TabIndex = 1;
            // 
            // previewCoordinates
            // 
            this.previewCoordinates.Dock = System.Windows.Forms.DockStyle.Left;
            this.previewCoordinates.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(163)))), ((int)(((byte)(178)))), ((int)(((byte)(201)))));
            this.previewCoordinates.Location = new System.Drawing.Point(0, 0);
            this.previewCoordinates.Name = "previewCoordinates";
            this.previewCoordinates.Size = new System.Drawing.Size(265, 30);
            this.previewCoordinates.TabIndex = 0;
            this.previewCoordinates.Text = "X: —   Y: —   选中对象：无";
            this.previewCoordinates.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // previewHeader
            // 
            this.previewHeader.Controls.Add(this.previewToolbar);
            this.previewHeader.Controls.Add(this.previewTitle);
            this.previewHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.previewHeader.Location = new System.Drawing.Point(0, 0);
            this.previewHeader.Name = "previewHeader";
            this.previewHeader.Size = new System.Drawing.Size(1480, 54);
            this.previewHeader.TabIndex = 2;
            // 
            // previewToolbar
            // 
            this.previewToolbar.AutoScroll = true;
            this.previewToolbar.Controls.Add(this.previewZoomIn);
            this.previewToolbar.Controls.Add(this.previewZoomOut);
            this.previewToolbar.Controls.Add(this.previewDisplayMode);
            this.previewToolbar.Controls.Add(this.previewViewMode);
            this.previewToolbar.Controls.Add(this.previewFitSelection);
            this.previewToolbar.Controls.Add(this.previewFitAll);
            this.previewToolbar.Controls.Add(this.previewMove);
            this.previewToolbar.Controls.Add(this.previewSelect);
            this.previewToolbar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.previewToolbar.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.previewToolbar.Location = new System.Drawing.Point(150, 0);
            this.previewToolbar.Name = "previewToolbar";
            this.previewToolbar.Padding = new System.Windows.Forms.Padding(6);
            this.previewToolbar.Size = new System.Drawing.Size(1330, 54);
            this.previewToolbar.TabIndex = 2;
            this.previewToolbar.WrapContents = false;
            // 
            // previewZoomIn
            // 
            this.previewZoomIn.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.previewZoomIn.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.previewZoomIn.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.previewZoomIn.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.previewZoomIn.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.previewZoomIn.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.previewZoomIn.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.previewZoomIn.BackColor = System.Drawing.Color.Transparent;
            this.previewZoomIn.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewZoomIn.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewZoomIn.Cursor = System.Windows.Forms.Cursors.Hand;
            this.previewZoomIn.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.previewZoomIn.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.previewZoomIn.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.previewZoomIn.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.previewZoomIn.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.previewZoomIn.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.previewZoomIn.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.previewZoomIn.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.previewZoomIn.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.previewZoomIn.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.previewZoomIn.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.previewZoomIn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewZoomIn.IconColor = System.Drawing.Color.Empty;
            this.previewZoomIn.Location = new System.Drawing.Point(1267, 9);
            this.previewZoomIn.MinimumSize = new System.Drawing.Size(48, 32);
            this.previewZoomIn.Name = "previewZoomIn";
            this.previewZoomIn.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewZoomIn.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewZoomIn.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.previewZoomIn.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.previewZoomIn.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.previewZoomIn.Size = new System.Drawing.Size(48, 36);
            this.previewZoomIn.TabIndex = 8;
            this.previewZoomIn.Text = "+";
            this.previewZoomIn.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // previewZoomOut
            // 
            this.previewZoomOut.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.previewZoomOut.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.previewZoomOut.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.previewZoomOut.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.previewZoomOut.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.previewZoomOut.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.previewZoomOut.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.previewZoomOut.BackColor = System.Drawing.Color.Transparent;
            this.previewZoomOut.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewZoomOut.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewZoomOut.Cursor = System.Windows.Forms.Cursors.Hand;
            this.previewZoomOut.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.previewZoomOut.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.previewZoomOut.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.previewZoomOut.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.previewZoomOut.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.previewZoomOut.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.previewZoomOut.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.previewZoomOut.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.previewZoomOut.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.previewZoomOut.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.previewZoomOut.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.previewZoomOut.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewZoomOut.IconColor = System.Drawing.Color.Empty;
            this.previewZoomOut.Location = new System.Drawing.Point(1213, 9);
            this.previewZoomOut.MinimumSize = new System.Drawing.Size(48, 32);
            this.previewZoomOut.Name = "previewZoomOut";
            this.previewZoomOut.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewZoomOut.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewZoomOut.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.previewZoomOut.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.previewZoomOut.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.previewZoomOut.Size = new System.Drawing.Size(48, 36);
            this.previewZoomOut.TabIndex = 7;
            this.previewZoomOut.Text = "−";
            this.previewZoomOut.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // previewDisplayMode
            // 
            this.previewDisplayMode.ArrowColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(242)))));
            this.previewDisplayMode.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.previewDisplayMode.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this.previewDisplayMode.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(80)))), ((int)(((byte)(180)))), ((int)(((byte)(222)))));
            this.previewDisplayMode.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewDisplayMode.HoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(153)))), ((int)(((byte)(184)))));
            this.previewDisplayMode.ItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.previewDisplayMode.Location = new System.Drawing.Point(1099, 9);
            this.previewDisplayMode.MinimumSize = new System.Drawing.Size(80, 32);
            this.previewDisplayMode.Name = "previewDisplayMode";
            this.previewDisplayMode.Padding = new System.Windows.Forms.Padding(1);
            this.previewDisplayMode.PlaceholderColor = System.Drawing.Color.FromArgb(((int)(((byte)(193)))), ((int)(((byte)(202)))), ((int)(((byte)(221)))));
            this.previewDisplayMode.PlaceholderText = "点云";
            this.previewDisplayMode.SelectedItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(71)))), ((int)(((byte)(98)))));
            this.previewDisplayMode.SelectedItemForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this.previewDisplayMode.Size = new System.Drawing.Size(108, 36);
            this.previewDisplayMode.TabIndex = 6;
            this.previewDisplayMode.TabStop = false;
            // 
            // previewViewMode
            // 
            this.previewViewMode.ArrowColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(242)))));
            this.previewViewMode.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.previewViewMode.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this.previewViewMode.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(80)))), ((int)(((byte)(180)))), ((int)(((byte)(222)))));
            this.previewViewMode.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewViewMode.HoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(153)))), ((int)(((byte)(184)))));
            this.previewViewMode.ItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.previewViewMode.Location = new System.Drawing.Point(955, 9);
            this.previewViewMode.MinimumSize = new System.Drawing.Size(80, 32);
            this.previewViewMode.Name = "previewViewMode";
            this.previewViewMode.Padding = new System.Windows.Forms.Padding(1);
            this.previewViewMode.PlaceholderColor = System.Drawing.Color.FromArgb(((int)(((byte)(193)))), ((int)(((byte)(202)))), ((int)(((byte)(221)))));
            this.previewViewMode.PlaceholderText = "右视图";
            this.previewViewMode.SelectedItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(71)))), ((int)(((byte)(98)))));
            this.previewViewMode.SelectedItemForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this.previewViewMode.Size = new System.Drawing.Size(138, 36);
            this.previewViewMode.TabIndex = 5;
            this.previewViewMode.TabStop = false;
            // 
            // previewFitSelection
            // 
            this.previewFitSelection.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.previewFitSelection.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.previewFitSelection.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.previewFitSelection.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.previewFitSelection.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.previewFitSelection.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.previewFitSelection.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.previewFitSelection.BackColor = System.Drawing.Color.Transparent;
            this.previewFitSelection.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewFitSelection.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewFitSelection.Cursor = System.Windows.Forms.Cursors.Hand;
            this.previewFitSelection.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.previewFitSelection.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.previewFitSelection.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.previewFitSelection.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.previewFitSelection.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.previewFitSelection.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.previewFitSelection.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.previewFitSelection.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.previewFitSelection.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.previewFitSelection.Enabled = false;
            this.previewFitSelection.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.previewFitSelection.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.previewFitSelection.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewFitSelection.IconColor = System.Drawing.Color.Empty;
            this.previewFitSelection.Location = new System.Drawing.Point(841, 9);
            this.previewFitSelection.MinimumSize = new System.Drawing.Size(48, 32);
            this.previewFitSelection.Name = "previewFitSelection";
            this.previewFitSelection.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewFitSelection.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewFitSelection.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.previewFitSelection.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.previewFitSelection.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.previewFitSelection.Size = new System.Drawing.Size(108, 36);
            this.previewFitSelection.TabIndex = 4;
            this.previewFitSelection.Text = "适应选中";
            this.previewFitSelection.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // previewFitAll
            // 
            this.previewFitAll.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.previewFitAll.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.previewFitAll.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.previewFitAll.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.previewFitAll.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.previewFitAll.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.previewFitAll.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.previewFitAll.BackColor = System.Drawing.Color.Transparent;
            this.previewFitAll.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewFitAll.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewFitAll.Cursor = System.Windows.Forms.Cursors.Hand;
            this.previewFitAll.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.previewFitAll.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.previewFitAll.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.previewFitAll.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.previewFitAll.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.previewFitAll.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.previewFitAll.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.previewFitAll.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.previewFitAll.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.previewFitAll.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.previewFitAll.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.previewFitAll.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewFitAll.IconColor = System.Drawing.Color.Empty;
            this.previewFitAll.Location = new System.Drawing.Point(727, 9);
            this.previewFitAll.MinimumSize = new System.Drawing.Size(48, 32);
            this.previewFitAll.Name = "previewFitAll";
            this.previewFitAll.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewFitAll.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewFitAll.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.previewFitAll.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.previewFitAll.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.previewFitAll.Size = new System.Drawing.Size(108, 36);
            this.previewFitAll.TabIndex = 3;
            this.previewFitAll.Text = "适应全图";
            this.previewFitAll.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // previewMove
            // 
            this.previewMove.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.previewMove.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.previewMove.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.previewMove.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.previewMove.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.previewMove.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.previewMove.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.previewMove.BackColor = System.Drawing.Color.Transparent;
            this.previewMove.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewMove.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewMove.Cursor = System.Windows.Forms.Cursors.Hand;
            this.previewMove.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.previewMove.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.previewMove.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.previewMove.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.previewMove.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.previewMove.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.previewMove.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.previewMove.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.previewMove.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.previewMove.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.previewMove.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.previewMove.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewMove.IconColor = System.Drawing.Color.Empty;
            this.previewMove.Location = new System.Drawing.Point(645, 9);
            this.previewMove.MinimumSize = new System.Drawing.Size(48, 32);
            this.previewMove.Name = "previewMove";
            this.previewMove.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewMove.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewMove.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.previewMove.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.previewMove.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.previewMove.Size = new System.Drawing.Size(76, 36);
            this.previewMove.TabIndex = 2;
            this.previewMove.Text = "移动";
            this.previewMove.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewMove.Variant = FireflyLite.Application.UI.ControlStyle.IconButtonVariant.Accent;
            // 
            // previewSelect
            // 
            this.previewSelect.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.previewSelect.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.previewSelect.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.previewSelect.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.previewSelect.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.previewSelect.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.previewSelect.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.previewSelect.BackColor = System.Drawing.Color.Transparent;
            this.previewSelect.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewSelect.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewSelect.Cursor = System.Windows.Forms.Cursors.Hand;
            this.previewSelect.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.previewSelect.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.previewSelect.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.previewSelect.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.previewSelect.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.previewSelect.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.previewSelect.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.previewSelect.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.previewSelect.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.previewSelect.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.previewSelect.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.previewSelect.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewSelect.IconColor = System.Drawing.Color.Empty;
            this.previewSelect.Location = new System.Drawing.Point(563, 9);
            this.previewSelect.MinimumSize = new System.Drawing.Size(48, 32);
            this.previewSelect.Name = "previewSelect";
            this.previewSelect.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.previewSelect.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.previewSelect.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.previewSelect.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.previewSelect.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.previewSelect.Size = new System.Drawing.Size(76, 36);
            this.previewSelect.TabIndex = 1;
            this.previewSelect.Text = "选择";
            this.previewSelect.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // previewTitle
            // 
            this.previewTitle.Dock = System.Windows.Forms.DockStyle.Left;
            this.previewTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.previewTitle.Location = new System.Drawing.Point(0, 0);
            this.previewTitle.Name = "previewTitle";
            this.previewTitle.Padding = new System.Windows.Forms.Padding(12, 0, 0, 0);
            this.previewTitle.Size = new System.Drawing.Size(150, 54);
            this.previewTitle.TabIndex = 0;
            this.previewTitle.Text = "三维工件预览";
            this.previewTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _sideScrollHost
            //
            // 仅右侧信息区纵向滚动，左侧预览和底栏保持原有位置及层级。
            this._sideScrollHost.AutoScroll = true;
            this._sideScrollHost.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._sideScrollHost.Controls.Add(this._sideLayout);
            this._sideScrollHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sideScrollHost.Location = new System.Drawing.Point(0, 0);
            this._sideScrollHost.Margin = new System.Windows.Forms.Padding(0);
            this._sideScrollHost.Name = "_sideScrollHost";
            this._sideScrollHost.Size = new System.Drawing.Size(436, 957);
            this._sideScrollHost.TabIndex = 0;
            //
            // _sideLayout
            // 
            this._sideLayout.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._sideLayout.ColumnCount = 1;
            this._sideLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._sideLayout.Controls.Add(this._statusLine, 0, 0);
            this._sideLayout.Controls.Add(this._sideLine1, 0, 1);
            this._sideLayout.Controls.Add(this._sideLine2, 0, 3);
            this._sideLayout.Controls.Add(this._sideLine3, 0, 5);
            this._sideLayout.Controls.Add(this._devicePanel, 0, 4);
            this._sideLayout.Controls.Add(this._projectPanel, 0, 2);
            this._sideLayout.Controls.Add(this.sectionPanel1, 0, 6);
            this._sideLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._sideLayout.Location = new System.Drawing.Point(0, 0);
            this._sideLayout.Margin = new System.Windows.Forms.Padding(0);
            this._sideLayout.Name = "_sideLayout";
            this._sideLayout.RowCount = 7;
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 1F));
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 1F));
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 1F));
            this._sideLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._sideLayout.Size = new System.Drawing.Size(436, 957);
            this._sideLayout.TabIndex = 0;
            // 
            // _statusLine
            // 
            this._statusLine.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._statusLine.Dock = System.Windows.Forms.DockStyle.Fill;
            this._statusLine.Font = new System.Drawing.Font("Microsoft YaHei UI", 12F);
            this._statusLine.Location = new System.Drawing.Point(0, 0);
            this._statusLine.Margin = new System.Windows.Forms.Padding(0);
            this._statusLine.Name = "_statusLine";
            this._statusLine.PrimaryStatus = "未连接";
            this._statusLine.PrimaryStatusColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))), ((int)(((byte)(126)))), ((int)(((byte)(34)))));
            this._statusLine.PrimaryStatusFont = new System.Drawing.Font("Microsoft YaHei UI", 12F);
            this._statusLine.SecondaryStatus1 = "相机：离线";
            this._statusLine.SecondaryStatus1Color = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._statusLine.SecondaryStatus1Font = new System.Drawing.Font("Microsoft YaHei UI", 12F);
            this._statusLine.SecondaryStatus2 = "振镜：离线";
            this._statusLine.SecondaryStatus2Color = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._statusLine.SecondaryStatus2Font = new System.Drawing.Font("Microsoft YaHei UI", 12F);
            this._statusLine.Size = new System.Drawing.Size(436, 38);
            this._statusLine.TabIndex = 0;
            // 
            // _sideLine1
            // 
            this._sideLine1.BackColor = System.Drawing.Color.Transparent;
            this._sideLine1.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sideLine1.Location = new System.Drawing.Point(0, 38);
            this._sideLine1.Margin = new System.Windows.Forms.Padding(0);
            this._sideLine1.Name = "_sideLine1";
            this._sideLine1.Size = new System.Drawing.Size(436, 1);
            this._sideLine1.TabIndex = 1;
            // 
            // _sideLine2
            // 
            this._sideLine2.BackColor = System.Drawing.Color.Transparent;
            this._sideLine2.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sideLine2.Location = new System.Drawing.Point(0, 271);
            this._sideLine2.Margin = new System.Windows.Forms.Padding(0);
            this._sideLine2.Name = "_sideLine2";
            this._sideLine2.Size = new System.Drawing.Size(436, 1);
            this._sideLine2.TabIndex = 2;
            // 
            // _sideLine3
            // 
            this._sideLine3.BackColor = System.Drawing.Color.Transparent;
            this._sideLine3.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sideLine3.Location = new System.Drawing.Point(0, 644);
            this._sideLine3.Margin = new System.Windows.Forms.Padding(0);
            this._sideLine3.Name = "_sideLine3";
            this._sideLine3.Size = new System.Drawing.Size(436, 1);
            this._sideLine3.TabIndex = 3;
            // 
            // _devicePanel
            // 
            this._devicePanel.AutoSize = true;
            this._devicePanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._devicePanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._devicePanel.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._devicePanel.ContentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._devicePanel.ContentPadding = new System.Windows.Forms.Padding(14, 12, 14, 16);
            // 
            // _devicePanel.ContentPanel
            // 
            this._devicePanel.ContentPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._devicePanel.ContentPanel.Controls.Add(this.deviceActionsLayout);
            this._devicePanel.ContentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._devicePanel.ContentPanel.Location = new System.Drawing.Point(0, 40);
            this._devicePanel.ContentPanel.Margin = new System.Windows.Forms.Padding(0);
            this._devicePanel.ContentPanel.Name = "ContentPanel";
            this._devicePanel.ContentPanel.Padding = new System.Windows.Forms.Padding(14, 12, 14, 16);
            this._devicePanel.ContentPanel.Size = new System.Drawing.Size(428, 322);
            this._devicePanel.ContentPanel.TabIndex = 1;
            this._devicePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._devicePanel.HeaderBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._devicePanel.HeaderHeight = 40;
            this._devicePanel.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._devicePanel.IconKind = FireflyLite.Application.UI.ControlStyle.SectionIconKind.Settings;
            this._devicePanel.IconSize = 18;
            this._devicePanel.Location = new System.Drawing.Point(3, 276);
            this._devicePanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this._devicePanel.Name = "_devicePanel";
            this._devicePanel.Padding = new System.Windows.Forms.Padding(1);
            this._devicePanel.Size = new System.Drawing.Size(430, 364);
            this._devicePanel.TabIndex = 5;
            this._devicePanel.Title = "设备控制中心";
            this._devicePanel.TitleFont = FireflyLite.Application.UI.Theming.FireflyTheme.SectionTitleFont;
            // 
            // deviceActionsLayout
            // 
            this.deviceActionsLayout.AutoSize = true;
            this.deviceActionsLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.deviceActionsLayout.ColumnCount = 6;
            this.deviceActionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 16.66667F));
            this.deviceActionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 16.66667F));
            this.deviceActionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 16.66667F));
            this.deviceActionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 16.66667F));
            this.deviceActionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 16.66667F));
            this.deviceActionsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 16.66667F));
            this.deviceActionsLayout.Controls.Add(this.deviceConnectionLabel, 0, 0);
            this.deviceActionsLayout.Controls.Add(this.markingActionsLabel, 0, 2);
            this._projectActions.Controls.Add(this.newProjectButton, 0, 0);
            this.deviceActionsLayout.Controls.Add(this._settingsButton, 4, 1);
            this.deviceActionsLayout.Controls.Add(this.connectButton, 0, 1);
            this.deviceActionsLayout.Controls.Add(this.disconnectButton, 2, 1);
            this.deviceActionsLayout.Controls.Add(this.captureButton, 0, 3);
            this._projectActions.Controls.Add(this._editProjectButton, 1, 0);
            this.deviceActionsLayout.Controls.Add(this.startMarkButton, 0, 4);
            this.deviceActionsLayout.Controls.Add(this.stopMarkButton, 3, 4);
            this.deviceActionsLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this.deviceActionsLayout.Location = new System.Drawing.Point(14, 12);
            this.deviceActionsLayout.Name = "deviceActionsLayout";
            this.deviceActionsLayout.RowCount = 5;
            this.deviceActionsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.deviceActionsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.deviceActionsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.deviceActionsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.deviceActionsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 50F));
            this.deviceActionsLayout.Size = new System.Drawing.Size(400, 294);
            this.deviceActionsLayout.TabIndex = 0;
            // 
            // projectActionsLabel
            // 
            // 
            // deviceConnectionLabel
            // 
            this.deviceActionsLayout.SetColumnSpan(this.deviceConnectionLabel, 6);
            this.deviceConnectionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.deviceConnectionLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.deviceConnectionLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this.deviceConnectionLabel.Location = new System.Drawing.Point(3, 76);
            this.deviceConnectionLabel.Margin = new System.Windows.Forms.Padding(3, 0, 3, 8);
            this.deviceConnectionLabel.Name = "deviceConnectionLabel";
            this.deviceConnectionLabel.Size = new System.Drawing.Size(394, 30);
            this.deviceConnectionLabel.TabIndex = 1;
            this.deviceConnectionLabel.Text = "设备管理";
            this.deviceConnectionLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // markingActionsLabel
            // 
            this.deviceActionsLayout.SetColumnSpan(this.markingActionsLabel, 6);
            this.markingActionsLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.markingActionsLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.markingActionsLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this.markingActionsLabel.Location = new System.Drawing.Point(3, 160);
            this.markingActionsLabel.Margin = new System.Windows.Forms.Padding(3, 0, 3, 8);
            this.markingActionsLabel.Name = "markingActionsLabel";
            this.markingActionsLabel.Size = new System.Drawing.Size(394, 30);
            this.markingActionsLabel.TabIndex = 2;
            this.markingActionsLabel.Text = "加工操作";
            this.markingActionsLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // newProjectButton
            // 
            this.newProjectButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.newProjectButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.newProjectButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.newProjectButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.newProjectButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.newProjectButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.newProjectButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.newProjectButton.BackColor = System.Drawing.Color.Transparent;
            this.newProjectButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.newProjectButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.newProjectButton.Margin = new System.Windows.Forms.Padding(0, 3, 3, 3);
            this.newProjectButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.newProjectButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.newProjectButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.newProjectButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.newProjectButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.newProjectButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.newProjectButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.newProjectButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.newProjectButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.newProjectButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.newProjectButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.newProjectButton.CompactTextWhenNarrow = true;
            this.newProjectButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.newProjectButton.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.newProjectButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.newProjectButton.IconColor = System.Drawing.Color.Empty;
            this.newProjectButton.IconImage = ((System.Drawing.Image)(resources.GetObject("newProjectButton.IconImage")));
            this.newProjectButton.Location = new System.Drawing.Point(3, 33);
            this.newProjectButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.newProjectButton.Name = "newProjectButton";
            this.newProjectButton.AccessibleName = "新建工程";
            this.newProjectButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.newProjectButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.newProjectButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.newProjectButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.newProjectButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.newProjectButton.Size = new System.Drawing.Size(126, 40);
            this.newProjectButton.TabIndex = 0;
            this.newProjectButton.Text = "新建工程";
            this.newProjectButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // saveProjectButton
            // 
            // 
            // _settingsButton
            // 
            this._settingsButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this._settingsButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this._settingsButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this._settingsButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this._settingsButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this._settingsButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this._settingsButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this._settingsButton.BackColor = System.Drawing.Color.Transparent;
            this._settingsButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this._settingsButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.deviceActionsLayout.SetColumnSpan(this._settingsButton, 2);
            this._settingsButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._settingsButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this._settingsButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this._settingsButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this._settingsButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this._settingsButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this._settingsButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this._settingsButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this._settingsButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this._settingsButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this._settingsButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._settingsButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this._settingsButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._settingsButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._settingsButton.IconColor = System.Drawing.Color.Empty;
            this._settingsButton.IconImage = ((System.Drawing.Image)(resources.GetObject("_settingsButton.IconImage")));
            this._settingsButton.Location = new System.Drawing.Point(267, 117);
            this._settingsButton.MinimumSize = new System.Drawing.Size(48, 32);
            this._settingsButton.Name = "_settingsButton";
            this._settingsButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this._settingsButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this._settingsButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this._settingsButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this._settingsButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this._settingsButton.Size = new System.Drawing.Size(130, 40);
            this._settingsButton.TabIndex = 2;
            this._settingsButton.Text = "系统设置";
            this._settingsButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // connectButton
            // 
            this.connectButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.connectButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.connectButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.connectButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.connectButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.connectButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.connectButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.connectButton.BackColor = System.Drawing.Color.Transparent;
            this.connectButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.connectButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.deviceActionsLayout.SetColumnSpan(this.connectButton, 2);
            this.connectButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.connectButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.connectButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.connectButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.connectButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.connectButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.connectButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.connectButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.connectButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.connectButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.connectButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.connectButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.connectButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.connectButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.connectButton.IconColor = System.Drawing.Color.Empty;
            this.connectButton.IconImage = ((System.Drawing.Image)(resources.GetObject("connectButton.IconImage")));
            this.connectButton.Location = new System.Drawing.Point(3, 117);
            this.connectButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.connectButton.Name = "connectButton";
            this.connectButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.connectButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.connectButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.connectButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.connectButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.connectButton.Size = new System.Drawing.Size(126, 40);
            this.connectButton.TabIndex = 3;
            this.connectButton.Text = "连接设备";
            this.connectButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.connectButton.Variant = FireflyLite.Application.UI.ControlStyle.IconButtonVariant.Accent;
            // 
            // disconnectButton
            // 
            this.disconnectButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.disconnectButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.disconnectButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.disconnectButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.disconnectButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.disconnectButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.disconnectButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.disconnectButton.BackColor = System.Drawing.Color.Transparent;
            this.disconnectButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.disconnectButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.deviceActionsLayout.SetColumnSpan(this.disconnectButton, 2);
            this.disconnectButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.disconnectButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.disconnectButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.disconnectButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.disconnectButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.disconnectButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.disconnectButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.disconnectButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.disconnectButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.disconnectButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.disconnectButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.disconnectButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.disconnectButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.disconnectButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.disconnectButton.IconColor = System.Drawing.Color.Empty;
            this.disconnectButton.IconImage = ((System.Drawing.Image)(resources.GetObject("disconnectButton.IconImage")));
            this.disconnectButton.Location = new System.Drawing.Point(135, 117);
            this.disconnectButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.disconnectButton.Name = "disconnectButton";
            this.disconnectButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.disconnectButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.disconnectButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.disconnectButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.disconnectButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.disconnectButton.Size = new System.Drawing.Size(126, 40);
            this.disconnectButton.TabIndex = 4;
            this.disconnectButton.Text = "断开设备";
            this.disconnectButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // captureButton
            // 
            this.captureButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.captureButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.captureButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.captureButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.captureButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.captureButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.captureButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.captureButton.BackColor = System.Drawing.Color.Transparent;
            this.captureButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.captureButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.deviceActionsLayout.SetColumnSpan(this.captureButton, 6);
            this.captureButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.captureButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.captureButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.captureButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.captureButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.captureButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.captureButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.captureButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.captureButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.captureButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.captureButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.captureButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.captureButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.captureButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.captureButton.IconColor = System.Drawing.Color.Empty;
            this.captureButton.IconImage = ((System.Drawing.Image)(resources.GetObject("captureButton.IconImage")));
            this.captureButton.Location = new System.Drawing.Point(3, 201);
            this.captureButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.captureButton.Name = "captureButton";
            this.captureButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.captureButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.captureButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.captureButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.captureButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.captureButton.Size = new System.Drawing.Size(394, 40);
            this.captureButton.TabIndex = 5;
            this.captureButton.Text = "拍照";
            this.captureButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // _editProjectButton
            // 
            this._editProjectButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this._editProjectButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this._editProjectButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this._editProjectButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this._editProjectButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this._editProjectButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this._editProjectButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this._editProjectButton.BackColor = System.Drawing.Color.Transparent;
            this._editProjectButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this._editProjectButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this._editProjectButton.Margin = new System.Windows.Forms.Padding(3, 3, 0, 3);
            this._editProjectButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._editProjectButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this._editProjectButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this._editProjectButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this._editProjectButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this._editProjectButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this._editProjectButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this._editProjectButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this._editProjectButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this._editProjectButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this._editProjectButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._editProjectButton.CompactTextWhenNarrow = true;
            this._editProjectButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this._editProjectButton.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this._editProjectButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._editProjectButton.IconColor = System.Drawing.Color.Empty;
            this._editProjectButton.IconImage = ((System.Drawing.Image)(resources.GetObject("_editProjectButton.IconImage")));
            this._editProjectButton.Location = new System.Drawing.Point(267, 33);
            this._editProjectButton.MinimumSize = new System.Drawing.Size(48, 32);
            this._editProjectButton.Name = "_editProjectButton";
            this._editProjectButton.AccessibleName = "编辑工程";
            this._editProjectButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this._editProjectButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this._editProjectButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this._editProjectButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this._editProjectButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this._editProjectButton.Size = new System.Drawing.Size(130, 40);
            this._editProjectButton.TabIndex = 1;
            this._editProjectButton.Text = "编辑工程";
            this._editProjectButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // startMarkButton
            // 
            this.startMarkButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.startMarkButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.startMarkButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.startMarkButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.startMarkButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.startMarkButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.startMarkButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.startMarkButton.BackColor = System.Drawing.Color.Transparent;
            this.startMarkButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.startMarkButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.deviceActionsLayout.SetColumnSpan(this.startMarkButton, 3);
            this.startMarkButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.startMarkButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.startMarkButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.startMarkButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.startMarkButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.startMarkButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.startMarkButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.startMarkButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.startMarkButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.startMarkButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.startMarkButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.startMarkButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.startMarkButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.startMarkButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.startMarkButton.IconColor = System.Drawing.Color.Empty;
            this.startMarkButton.IconImage = ((System.Drawing.Image)(resources.GetObject("startMarkButton.IconImage")));
            this.startMarkButton.Location = new System.Drawing.Point(3, 255);
            this.startMarkButton.Margin = new System.Windows.Forms.Padding(3, 11, 3, 3);
            this.startMarkButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.startMarkButton.Name = "startMarkButton";
            this.startMarkButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.startMarkButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.startMarkButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.startMarkButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.startMarkButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.startMarkButton.Size = new System.Drawing.Size(192, 36);
            this.startMarkButton.TabIndex = 8;
            this.startMarkButton.Text = "开始打标";
            this.startMarkButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.startMarkButton.Variant = FireflyLite.Application.UI.ControlStyle.IconButtonVariant.Accent;
            // 
            // stopMarkButton
            // 
            this.stopMarkButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.stopMarkButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.stopMarkButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.stopMarkButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.stopMarkButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.stopMarkButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.stopMarkButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.stopMarkButton.BackColor = System.Drawing.Color.Transparent;
            this.stopMarkButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.stopMarkButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.deviceActionsLayout.SetColumnSpan(this.stopMarkButton, 3);
            this.stopMarkButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.stopMarkButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.stopMarkButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.stopMarkButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.stopMarkButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.stopMarkButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.stopMarkButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.stopMarkButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.stopMarkButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.stopMarkButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.stopMarkButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.stopMarkButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.stopMarkButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.stopMarkButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.stopMarkButton.IconColor = System.Drawing.Color.Empty;
            this.stopMarkButton.IconImage = ((System.Drawing.Image)(resources.GetObject("stopMarkButton.IconImage")));
            this.stopMarkButton.Location = new System.Drawing.Point(201, 255);
            this.stopMarkButton.Margin = new System.Windows.Forms.Padding(3, 11, 3, 3);
            this.stopMarkButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.stopMarkButton.Name = "stopMarkButton";
            this.stopMarkButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.stopMarkButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.stopMarkButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.stopMarkButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.stopMarkButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.stopMarkButton.Size = new System.Drawing.Size(196, 36);
            this.stopMarkButton.TabIndex = 9;
            this.stopMarkButton.Text = "停止打标";
            this.stopMarkButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.stopMarkButton.Variant = FireflyLite.Application.UI.ControlStyle.IconButtonVariant.Danger;
            // 
            // _projectPanel
            // 
            this._projectPanel.AutoSize = true;
            this._projectPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._projectPanel.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.Border;
            this._projectPanel.BorderColor = FireflyLite.Application.UI.Theming.FireflyTheme.Border;
            this._projectPanel.ContentBackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._projectPanel.ContentPadding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            // 
            // _projectPanel.ContentPanel
            // 
            this._projectPanel.ContentPanel.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._projectPanel.ContentPanel.Controls.Add(this.tableLayoutPanel1);
            this._projectPanel.ContentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectPanel.ContentPanel.Location = new System.Drawing.Point(0, 40);
            this._projectPanel.ContentPanel.Margin = new System.Windows.Forms.Padding(0);
            this._projectPanel.ContentPanel.Name = "ContentPanel";
            this._projectPanel.ContentPanel.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._projectPanel.ContentPanel.Size = new System.Drawing.Size(428, 238);
            this._projectPanel.ContentPanel.TabIndex = 1;
            this._projectPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectPanel.HeaderBackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._projectPanel.HeaderHeight = 40;
            this._projectPanel.IconColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this._projectPanel.IconSize = 18;
            this._projectPanel.Location = new System.Drawing.Point(3, 43);
            this._projectPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this._projectPanel.Name = "_projectPanel";
            this._projectPanel.Padding = new System.Windows.Forms.Padding(1);
            this._projectPanel.Size = new System.Drawing.Size(430, 280);
            this._projectPanel.TabIndex = 6;
            this._projectPanel.Title = "当前工程";
            // 标题字体由公共主题持有，仅用于标题，不触发整块内容字体缩放。
            this._projectPanel.TitleFont = FireflyLite.Application.UI.Theming.FireflyTheme.SectionTitleFont;
            // 
            // tableLayoutPanel1
            // 
            // 普通工程摘要表与分区内容使用同一背景，不改变其他区域及控件层级。
            this.tableLayoutPanel1.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this.tableLayoutPanel1.AutoSize = true;
            this.tableLayoutPanel1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.tableLayoutPanel1.ColumnCount = 3;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 88F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 112F));
            this.tableLayoutPanel1.Controls.Add(this.darkComboBox1, 0, 0);
            this.tableLayoutPanel1.Controls.Add(this.iconButton1, 2, 0);
            this.tableLayoutPanel1.Controls.Add(this.projectNameCaption, 0, 1);
            this.tableLayoutPanel1.Controls.Add(this.projectNameValue, 1, 1);
            this.tableLayoutPanel1.Controls.Add(this.projectPathCaption, 0, 2);
            this.tableLayoutPanel1.Controls.Add(this.projectPathValue, 1, 2);
            this.tableLayoutPanel1.Controls.Add(this.currentProjectCaption, 0, 3);
            this.tableLayoutPanel1.Controls.Add(this.currentProjectValue, 1, 3);
            this.tableLayoutPanel1.Controls.Add(this.modelSourceCaption, 0, 4);
            this.tableLayoutPanel1.Controls.Add(this.modelSourceValue, 1, 4);
            this.tableLayoutPanel1.Controls.Add(this.workpieceSizeCaption, 0, 5);
            this.tableLayoutPanel1.Controls.Add(this.workpieceSizeValue, 1, 5);
            this.tableLayoutPanel1.Controls.Add(this.objectCountCaption, 0, 6);
            this.tableLayoutPanel1.Controls.Add(this.objectCountValue, 1, 6);
            // 独立状态行只展示普通工程反馈，长文本由页面统一提示保留。
            this.projectStatusValue.AutoSize = false;
            this.projectStatusValue.AutoEllipsis = true;
            this.projectStatusValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.projectStatusValue.Margin = new System.Windows.Forms.Padding(0);
            this.projectStatusValue.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this.projectStatusValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.projectStatusValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.projectStatusValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.projectStatusValue.AccessibleName = "工程状态";
            this.projectStatusValue.Text = "暂未加载工程";
            this.tableLayoutPanel1.Controls.Add(this.projectStatusValue, 0, 7);
            this.tableLayoutPanel1.SetColumnSpan(this.projectStatusValue, 3);
            // 两个普通编辑入口等宽，不再由摘要列宽间接决定按钮宽度。
            this._projectActions.Name = "_projectActions";
            this._projectActions.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this._projectActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projectActions.Margin = System.Windows.Forms.Padding.Empty;
            this._projectActions.ColumnCount = 2;
            this._projectActions.RowCount = 1;
            this._projectActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._projectActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._projectActions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.Controls.Add(this._projectActions, 0, 8);
            this.tableLayoutPanel1.SetColumnSpan(this._projectActions, 3);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(12, 10);
            this.tableLayoutPanel1.Margin = new System.Windows.Forms.Padding(0);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 9;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(404, 290);
            this.tableLayoutPanel1.TabIndex = 3;
            // 
            // darkComboBox1
            // 
            this.darkComboBox1.ArrowColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(227)))), ((int)(((byte)(242)))));
            this.darkComboBox1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.darkComboBox1.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this.tableLayoutPanel1.SetColumnSpan(this.darkComboBox1, 2);
            this.darkComboBox1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.darkComboBox1.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(80)))), ((int)(((byte)(180)))), ((int)(((byte)(222)))));
            this.darkComboBox1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.darkComboBox1.HoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(136)))), ((int)(((byte)(153)))), ((int)(((byte)(184)))));
            this.darkComboBox1.ItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.darkComboBox1.Location = new System.Drawing.Point(0, 2);
            this.darkComboBox1.Margin = new System.Windows.Forms.Padding(0, 2, 10, 2);
            this.darkComboBox1.MinimumSize = new System.Drawing.Size(80, 32);
            this.darkComboBox1.Name = "darkComboBox1";
            this.darkComboBox1.AccessibleName = "当前工程选择";
            this.darkComboBox1.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.darkComboBox1.PlaceholderColor = System.Drawing.Color.FromArgb(((int)(((byte)(193)))), ((int)(((byte)(202)))), ((int)(((byte)(221)))));
            this.darkComboBox1.PlaceholderText = "暂无工程，请浏览或新建";
            this.darkComboBox1.AutoExpandDropDownWidth = true;
            this.darkComboBox1.SelectedItemBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(71)))), ((int)(((byte)(98)))));
            this.darkComboBox1.SelectedItemForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this.darkComboBox1.Size = new System.Drawing.Size(282, 44);
            this.darkComboBox1.TabIndex = 1;
            this.darkComboBox1.TabStop = false;
            // 
            // iconButton1
            // 
            this.iconButton1.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.iconButton1.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.iconButton1.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.iconButton1.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.iconButton1.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.iconButton1.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.iconButton1.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.iconButton1.BackColor = System.Drawing.Color.Transparent;
            this.iconButton1.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.iconButton1.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.iconButton1.Cursor = System.Windows.Forms.Cursors.Hand;
            this.iconButton1.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.iconButton1.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.iconButton1.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.iconButton1.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.iconButton1.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.iconButton1.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.iconButton1.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.iconButton1.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.iconButton1.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.iconButton1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.iconButton1.CompactTextWhenNarrow = true;
            this.iconButton1.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.iconButton1.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.iconButton1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.iconButton1.IconColor = System.Drawing.Color.Empty;
            this.iconButton1.IconImage = ((System.Drawing.Image)(resources.GetObject("iconButton1.IconImage")));
            this.iconButton1.IconSize = 16;
            this.iconButton1.IconTextGap = 6;
            this.iconButton1.Location = new System.Drawing.Point(292, 2);
            this.iconButton1.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.iconButton1.MinimumSize = new System.Drawing.Size(96, 32);
            this.iconButton1.Name = "iconButton1";
            this.iconButton1.AccessibleName = "浏览工程文件";
            this.iconButton1.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.iconButton1.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.iconButton1.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.iconButton1.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.iconButton1.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.iconButton1.Size = new System.Drawing.Size(112, 44);
            this.iconButton1.TabIndex = 2;
            this.iconButton1.Text = "浏览";
            this.iconButton1.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // projectNameCaption
            // 
            this.projectNameCaption.AutoSize = true;
            this.projectNameCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.projectNameCaption.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.projectNameCaption.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.projectNameCaption.Location = new System.Drawing.Point(0, 48);
            this.projectNameCaption.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.projectNameCaption.Name = "projectNameCaption";
            this.projectNameCaption.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.projectNameCaption.Size = new System.Drawing.Size(80, 28);
            this.projectNameCaption.TabIndex = 3;
            this.projectNameCaption.Text = "工程名称";
            this.projectNameCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // projectNameValue
            // 
            // 摘要长文本不反向拉伸卡片；完整原文由独占提示提供。
            this.projectNameValue.AutoSize = false;
            this.projectNameValue.AutoEllipsis = true;
            this.projectNameValue.TabStop = false;
            this.projectNameValue.AccessibleName = "工程名称";
            this.projectNameValue.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
            this.tableLayoutPanel1.SetColumnSpan(this.projectNameValue, 2);
            this.projectNameValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.projectNameValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.projectNameValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.Text;
            this.projectNameValue.Location = new System.Drawing.Point(88, 48);
            this.projectNameValue.Margin = new System.Windows.Forms.Padding(0);
            this.projectNameValue.Name = "projectNameValue";
            this.projectNameValue.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.projectNameValue.Size = new System.Drawing.Size(316, 28);
            this.projectNameValue.TabIndex = 4;
            this.projectNameValue.Text = "—";
            this.projectNameValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // projectPathCaption
            // 
            this.projectPathCaption.AutoSize = true;
            this.projectPathCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.projectPathCaption.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.projectPathCaption.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.projectPathCaption.Location = new System.Drawing.Point(0, 76);
            this.projectPathCaption.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.projectPathCaption.Name = "projectPathCaption";
            this.projectPathCaption.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.projectPathCaption.Size = new System.Drawing.Size(80, 28);
            this.projectPathCaption.TabIndex = 3;
            this.projectPathCaption.Text = "工程路径";
            this.projectPathCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // projectPathValue
            // 
            // 摘要长文本不反向拉伸卡片；完整原文由独占提示提供。
            this.projectPathValue.AutoSize = false;
            this.projectPathValue.AutoEllipsis = true;
            this.projectPathValue.TabStop = false;
            this.projectPathValue.AccessibleName = "工程路径";
            this.projectPathValue.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
            this.tableLayoutPanel1.SetColumnSpan(this.projectPathValue, 2);
            this.projectPathValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.projectPathValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.projectPathValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.Text;
            this.projectPathValue.Location = new System.Drawing.Point(88, 76);
            this.projectPathValue.Margin = new System.Windows.Forms.Padding(0);
            this.projectPathValue.Name = "projectPathValue";
            this.projectPathValue.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.projectPathValue.Size = new System.Drawing.Size(316, 28);
            this.projectPathValue.TabIndex = 4;
            this.projectPathValue.Text = "—";
            this.projectPathValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // currentProjectCaption
            // 
            this.currentProjectCaption.AutoSize = true;
            this.currentProjectCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.currentProjectCaption.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.currentProjectCaption.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.currentProjectCaption.Location = new System.Drawing.Point(0, 104);
            this.currentProjectCaption.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.currentProjectCaption.Name = "currentProjectCaption";
            this.currentProjectCaption.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.currentProjectCaption.Size = new System.Drawing.Size(80, 28);
            this.currentProjectCaption.TabIndex = 3;
            this.currentProjectCaption.Text = "工件材质";
            this.currentProjectCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // currentProjectValue
            // 
            // 摘要长文本不反向拉伸卡片；完整原文由独占提示提供。
            this.currentProjectValue.AutoSize = false;
            this.currentProjectValue.AutoEllipsis = true;
            this.currentProjectValue.TabStop = false;
            this.currentProjectValue.AccessibleName = "工件材质";
            this.currentProjectValue.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
            this.tableLayoutPanel1.SetColumnSpan(this.currentProjectValue, 2);
            this.currentProjectValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.currentProjectValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.currentProjectValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.Text;
            this.currentProjectValue.Location = new System.Drawing.Point(88, 104);
            this.currentProjectValue.Margin = new System.Windows.Forms.Padding(0);
            this.currentProjectValue.Name = "currentProjectValue";
            this.currentProjectValue.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.currentProjectValue.Size = new System.Drawing.Size(316, 28);
            this.currentProjectValue.TabIndex = 4;
            this.currentProjectValue.Text = "—";
            this.currentProjectValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // modelSourceCaption
            // 
            this.modelSourceCaption.AutoSize = true;
            this.modelSourceCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.modelSourceCaption.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.modelSourceCaption.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.modelSourceCaption.Location = new System.Drawing.Point(0, 132);
            this.modelSourceCaption.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.modelSourceCaption.Name = "modelSourceCaption";
            this.modelSourceCaption.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.modelSourceCaption.Size = new System.Drawing.Size(80, 28);
            this.modelSourceCaption.TabIndex = 5;
            this.modelSourceCaption.Text = "工件颜色";
            this.modelSourceCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // modelSourceValue
            // 
            // 摘要长文本不反向拉伸卡片；完整原文由独占提示提供。
            this.modelSourceValue.AutoSize = false;
            this.modelSourceValue.AutoEllipsis = true;
            this.modelSourceValue.TabStop = false;
            this.modelSourceValue.AccessibleName = "工件颜色";
            this.modelSourceValue.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
            this.tableLayoutPanel1.SetColumnSpan(this.modelSourceValue, 2);
            this.modelSourceValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.modelSourceValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.modelSourceValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.Text;
            this.modelSourceValue.Location = new System.Drawing.Point(88, 132);
            this.modelSourceValue.Margin = new System.Windows.Forms.Padding(0);
            this.modelSourceValue.Name = "modelSourceValue";
            this.modelSourceValue.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.modelSourceValue.Size = new System.Drawing.Size(316, 28);
            this.modelSourceValue.TabIndex = 6;
            this.modelSourceValue.Text = "—";
            this.modelSourceValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // workpieceSizeCaption
            // 
            this.workpieceSizeCaption.AutoSize = true;
            this.workpieceSizeCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.workpieceSizeCaption.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.workpieceSizeCaption.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.workpieceSizeCaption.Location = new System.Drawing.Point(0, 160);
            this.workpieceSizeCaption.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.workpieceSizeCaption.Name = "workpieceSizeCaption";
            this.workpieceSizeCaption.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.workpieceSizeCaption.Size = new System.Drawing.Size(80, 28);
            this.workpieceSizeCaption.TabIndex = 7;
            this.workpieceSizeCaption.Text = "工件尺寸";
            this.workpieceSizeCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // workpieceSizeValue
            // 
            // 摘要长文本不反向拉伸卡片；完整原文由独占提示提供。
            this.workpieceSizeValue.AutoSize = false;
            this.workpieceSizeValue.AutoEllipsis = true;
            this.workpieceSizeValue.TabStop = false;
            this.workpieceSizeValue.AccessibleName = "工件尺寸";
            this.workpieceSizeValue.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
            this.tableLayoutPanel1.SetColumnSpan(this.workpieceSizeValue, 2);
            this.workpieceSizeValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.workpieceSizeValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.workpieceSizeValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.Text;
            this.workpieceSizeValue.Location = new System.Drawing.Point(88, 160);
            this.workpieceSizeValue.Margin = new System.Windows.Forms.Padding(0);
            this.workpieceSizeValue.Name = "workpieceSizeValue";
            this.workpieceSizeValue.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.workpieceSizeValue.Size = new System.Drawing.Size(316, 28);
            this.workpieceSizeValue.TabIndex = 8;
            this.workpieceSizeValue.Text = "—";
            this.workpieceSizeValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // objectCountCaption
            // 
            this.objectCountCaption.AutoSize = true;
            this.objectCountCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.objectCountCaption.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.objectCountCaption.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.MutedText;
            this.objectCountCaption.Location = new System.Drawing.Point(0, 188);
            this.objectCountCaption.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.objectCountCaption.Name = "objectCountCaption";
            this.objectCountCaption.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.objectCountCaption.Size = new System.Drawing.Size(80, 28);
            this.objectCountCaption.TabIndex = 9;
            this.objectCountCaption.Text = "对象数量";
            this.objectCountCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // objectCountValue
            // 
            // 摘要长文本不反向拉伸卡片；完整原文由独占提示提供。
            this.objectCountValue.AutoSize = false;
            this.objectCountValue.AutoEllipsis = true;
            this.objectCountValue.TabStop = false;
            this.objectCountValue.AccessibleName = "对象数量";
            this.objectCountValue.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
            this.tableLayoutPanel1.SetColumnSpan(this.objectCountValue, 2);
            this.objectCountValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.objectCountValue.Font = FireflyLite.Application.UI.Theming.FireflyTheme.UiFont;
            this.objectCountValue.ForeColor = FireflyLite.Application.UI.Theming.FireflyTheme.Text;
            this.objectCountValue.Location = new System.Drawing.Point(88, 188);
            this.objectCountValue.Margin = new System.Windows.Forms.Padding(0);
            this.objectCountValue.Name = "objectCountValue";
            this.objectCountValue.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.objectCountValue.Size = new System.Drawing.Size(316, 28);
            this.objectCountValue.TabIndex = 10;
            this.objectCountValue.Text = "0 个";
            this.objectCountValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // sectionPanel1
            // 
            this.sectionPanel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this.sectionPanel1.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this.sectionPanel1.ContentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.sectionPanel1.ContentPadding = new System.Windows.Forms.Padding(8);
            // 
            // sectionPanel1.ContentPanel
            // 
            this.sectionPanel1.ContentPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.sectionPanel1.ContentPanel.Controls.Add(this._empty);
            this.sectionPanel1.ContentPanel.Controls.Add(this._image);
            this.sectionPanel1.ContentPanel.Controls.Add(this._status);
            this.sectionPanel1.ContentPanel.Controls.Add(this.cameraTools);
            this.sectionPanel1.ContentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sectionPanel1.ContentPanel.Location = new System.Drawing.Point(0, 36);
            this.sectionPanel1.ContentPanel.Margin = new System.Windows.Forms.Padding(0);
            this.sectionPanel1.ContentPanel.Name = "ContentPanel";
            this.sectionPanel1.ContentPanel.Padding = new System.Windows.Forms.Padding(8);
            this.sectionPanel1.ContentPanel.Size = new System.Drawing.Size(428, 268);
            this.sectionPanel1.ContentPanel.TabIndex = 1;
            this.sectionPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sectionPanel1.HeaderBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.sectionPanel1.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this.sectionPanel1.IconKind = FireflyLite.Application.UI.ControlStyle.SectionIconKind.Camera;
            this.sectionPanel1.Location = new System.Drawing.Point(3, 648);
            this.sectionPanel1.Name = "sectionPanel1";
            this.sectionPanel1.Padding = new System.Windows.Forms.Padding(1);
            this.sectionPanel1.Size = new System.Drawing.Size(430, 306);
            this.sectionPanel1.TabIndex = 7;
            this.sectionPanel1.Title = "相机拍照预览";
            this.sectionPanel1.TitleFont = FireflyLite.Application.UI.Theming.FireflyTheme.SectionTitleFont;
            // 
            // _empty
            // 
            this._empty.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(25)))), ((int)(((byte)(36)))));
            this._empty.Dock = System.Windows.Forms.DockStyle.Fill;
            this._empty.Image = ((System.Drawing.Image)(resources.GetObject("_empty.Image")));
            this._empty.Location = new System.Drawing.Point(8, 46);
            this._empty.Name = "_empty";
            this._empty.Size = new System.Drawing.Size(412, 190);
            this._empty.TabIndex = 0;
            this._empty.Text = "\r\n\r\n等待拍照";
            this._empty.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _image
            // 
            this._image.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(25)))), ((int)(((byte)(36)))));
            this._image.Dock = System.Windows.Forms.DockStyle.Fill;
            this._image.Location = new System.Drawing.Point(8, 46);
            this._image.Name = "_image";
            this._image.Size = new System.Drawing.Size(412, 190);
            this._image.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this._image.TabIndex = 1;
            this._image.TabStop = false;
            // 
            // _status
            // 
            this._status.Controls.Add(this.resolutionLabel);
            this._status.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._status.Location = new System.Drawing.Point(8, 236);
            this._status.Name = "_status";
            this._status.Size = new System.Drawing.Size(412, 24);
            this._status.TabIndex = 2;
            this._status.Text = "尚未采集";
            // 
            // resolutionLabel
            // 
            this.resolutionLabel.AutoSize = true;
            this.resolutionLabel.Dock = System.Windows.Forms.DockStyle.Right;
            this.resolutionLabel.Location = new System.Drawing.Point(327, 0);
            this.resolutionLabel.Name = "resolutionLabel";
            this.resolutionLabel.Size = new System.Drawing.Size(85, 20);
            this.resolutionLabel.TabIndex = 0;
            this.resolutionLabel.Text = "分辨率：—";
            // 
            // cameraTools
            // 
            this.cameraTools.ColumnCount = 4;
            this.cameraTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.cameraTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.cameraTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.cameraTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.cameraTools.Controls.Add(this.brightnessButton, 0, 0);
            this.cameraTools.Controls.Add(this.depthButton, 1, 0);
            this.cameraTools.Controls.Add(this.heightButton, 2, 0);
            this.cameraTools.Controls.Add(this._expand, 3, 0);
            this.cameraTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.cameraTools.Location = new System.Drawing.Point(8, 8);
            this.cameraTools.Name = "cameraTools";
            this.cameraTools.RowCount = 1;
            this.cameraTools.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.cameraTools.Size = new System.Drawing.Size(412, 38);
            this.cameraTools.TabIndex = 3;
            // 
            // brightnessButton
            // 
            this.brightnessButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.brightnessButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.brightnessButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.brightnessButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.brightnessButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.brightnessButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.brightnessButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.brightnessButton.BackColor = System.Drawing.Color.Transparent;
            this.brightnessButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.brightnessButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.brightnessButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.brightnessButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.brightnessButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.brightnessButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.brightnessButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.brightnessButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.brightnessButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.brightnessButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.brightnessButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.brightnessButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.brightnessButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.brightnessButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.brightnessButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.brightnessButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.brightnessButton.IconColor = System.Drawing.Color.Empty;
            this.brightnessButton.Location = new System.Drawing.Point(3, 3);
            this.brightnessButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.brightnessButton.Name = "brightnessButton";
            this.brightnessButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.brightnessButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.brightnessButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.brightnessButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.brightnessButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.brightnessButton.Size = new System.Drawing.Size(97, 32);
            this.brightnessButton.TabIndex = 0;
            this.brightnessButton.Text = "亮度图";
            this.brightnessButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.brightnessButton.Variant = FireflyLite.Application.UI.ControlStyle.IconButtonVariant.Accent;
            // 
            // depthButton
            // 
            this.depthButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.depthButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.depthButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.depthButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.depthButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.depthButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.depthButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.depthButton.BackColor = System.Drawing.Color.Transparent;
            this.depthButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.depthButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.depthButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.depthButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.depthButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.depthButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.depthButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.depthButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.depthButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.depthButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.depthButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.depthButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.depthButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.depthButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.depthButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.depthButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.depthButton.IconColor = System.Drawing.Color.Empty;
            this.depthButton.Location = new System.Drawing.Point(106, 3);
            this.depthButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.depthButton.Name = "depthButton";
            this.depthButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.depthButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.depthButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.depthButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.depthButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.depthButton.Size = new System.Drawing.Size(97, 32);
            this.depthButton.TabIndex = 1;
            this.depthButton.Text = "深度图";
            this.depthButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // heightButton
            // 
            this.heightButton.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this.heightButton.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this.heightButton.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this.heightButton.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this.heightButton.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this.heightButton.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this.heightButton.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.heightButton.BackColor = System.Drawing.Color.Transparent;
            this.heightButton.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.heightButton.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.heightButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.heightButton.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this.heightButton.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this.heightButton.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this.heightButton.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this.heightButton.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this.heightButton.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this.heightButton.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this.heightButton.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this.heightButton.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this.heightButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.heightButton.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this.heightButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this.heightButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.heightButton.IconColor = System.Drawing.Color.Empty;
            this.heightButton.Location = new System.Drawing.Point(209, 3);
            this.heightButton.MinimumSize = new System.Drawing.Size(48, 32);
            this.heightButton.Name = "heightButton";
            this.heightButton.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this.heightButton.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this.heightButton.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this.heightButton.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this.heightButton.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this.heightButton.Size = new System.Drawing.Size(97, 32);
            this.heightButton.TabIndex = 2;
            this.heightButton.Text = "高度图";
            this.heightButton.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // _expand
            // 
            this._expand.AccentBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(71)))), ((int)(((byte)(93)))));
            this._expand.AccentBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(111)))), ((int)(((byte)(133)))));
            this._expand.AccentHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(86)))), ((int)(((byte)(111)))));
            this._expand.AccentHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(73)))), ((int)(((byte)(160)))), ((int)(((byte)(184)))));
            this._expand.AccentPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(57)))), ((int)(((byte)(76)))));
            this._expand.AccentTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(125)))), ((int)(((byte)(218)))), ((int)(((byte)(241)))));
            this._expand.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this._expand.BackColor = System.Drawing.Color.Transparent;
            this._expand.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this._expand.ButtonBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this._expand.Cursor = System.Windows.Forms.Cursors.Hand;
            this._expand.DangerBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(61)))), ((int)(((byte)(48)))), ((int)(((byte)(73)))));
            this._expand.DangerBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(73)))), ((int)(((byte)(99)))));
            this._expand.DangerHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(77)))), ((int)(((byte)(57)))), ((int)(((byte)(83)))));
            this._expand.DangerHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(157)))), ((int)(((byte)(100)))), ((int)(((byte)(132)))));
            this._expand.DangerPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(38)))), ((int)(((byte)(59)))));
            this._expand.DangerTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this._expand.DisabledBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(43)))), ((int)(((byte)(46)))), ((int)(((byte)(66)))));
            this._expand.DisabledBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(67)))), ((int)(((byte)(88)))));
            this._expand.DisabledTextColor = System.Drawing.Color.FromArgb(((int)(((byte)(119)))), ((int)(((byte)(126)))), ((int)(((byte)(150)))));
            this._expand.Dock = System.Windows.Forms.DockStyle.Fill;
            this._expand.Enabled = false;
            this._expand.FocusBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(91)))), ((int)(((byte)(181)))), ((int)(((byte)(218)))));
            this._expand.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            this._expand.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._expand.IconColor = System.Drawing.Color.Empty;
            this._expand.Location = new System.Drawing.Point(312, 3);
            this._expand.MinimumSize = new System.Drawing.Size(48, 32);
            this._expand.Name = "_expand";
            this._expand.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this._expand.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(72)))), ((int)(((byte)(99)))));
            this._expand.NormalHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(62)))), ((int)(((byte)(91)))));
            this._expand.NormalHoverBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(112)))), ((int)(((byte)(130)))), ((int)(((byte)(166)))));
            this._expand.NormalPressedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(43)))), ((int)(((byte)(66)))));
            this._expand.Size = new System.Drawing.Size(97, 32);
            this._expand.TabIndex = 3;
            this._expand.Text = "放大";
            this._expand.TextColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            // 
            // _bottonPanel
            // 
            this._bottonPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._bottonPanel.Controls.Add(this.runLog);
            this._bottonPanel.Controls.Add(this._bottomTopLine);
            this._bottonPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._bottonPanel.Location = new System.Drawing.Point(0, 957);
            this._bottonPanel.Margin = new System.Windows.Forms.Padding(0);
            this._bottonPanel.Name = "_bottonPanel";
            this._bottonPanel.Size = new System.Drawing.Size(1920, 32);
            this._bottonPanel.TabIndex = 1;
            // 
            // runLog
            // 
            this.runLog.AutoEllipsis = true;
            this.runLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.runLog.ForeColor = System.Drawing.Color.Gainsboro;
            this.runLog.Location = new System.Drawing.Point(0, 1);
            this.runLog.Name = "runLog";
            this.runLog.Size = new System.Drawing.Size(1920, 31);
            this.runLog.TabIndex = 0;
            this.runLog.Text = "日志：等待操作";
            this.runLog.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _bottomTopLine
            // 
            this._bottomTopLine.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._bottomTopLine.Dock = System.Windows.Forms.DockStyle.Top;
            this._bottomTopLine.Location = new System.Drawing.Point(0, 0);
            this._bottomTopLine.Margin = new System.Windows.Forms.Padding(0);
            this._bottomTopLine.Name = "_bottomTopLine";
            this._bottomTopLine.Size = new System.Drawing.Size(1920, 1);
            this._bottomTopLine.TabIndex = 0;
            // 
            // MainView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = FireflyLite.Application.UI.Theming.FireflyTheme.ContentBack;
            this.Controls.Add(this._layout);
            this.Margin = new System.Windows.Forms.Padding(0);
            this.Name = "MainView";
            this.Size = new System.Drawing.Size(1920, 989);
            this._layout.ResumeLayout(false);
            this._split.Panel1.ResumeLayout(false);
            this._split.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._split)).EndInit();
            this._split.ResumeLayout(false);
            this.previewWorkspace.ResumeLayout(false);
            this.viewportFrame.ResumeLayout(false);
            this.vtkHost.ResumeLayout(false);
            this.vtkHost.PerformLayout();
            this.viewPad.ResumeLayout(false);
            this.previewStatus.ResumeLayout(false);
            this.previewHeader.ResumeLayout(false);
            this.previewToolbar.ResumeLayout(false);
            this._sideScrollHost.ResumeLayout(false);
            this._sideLayout.ResumeLayout(false);
            this._sideLayout.PerformLayout();
            this._devicePanel.ContentPanel.ResumeLayout(false);
            this._devicePanel.ContentPanel.PerformLayout();
            this.deviceActionsLayout.ResumeLayout(false);
            this._projectPanel.ContentPanel.ResumeLayout(false);
            this._projectPanel.ContentPanel.PerformLayout();
            this._projectActions.ResumeLayout(false);
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tableLayoutPanel1.PerformLayout();
            this.sectionPanel1.ContentPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._image)).EndInit();
            this._status.ResumeLayout(false);
            this._status.PerformLayout();
            this.cameraTools.ResumeLayout(false);
            this._bottonPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel _layout;
        private System.Windows.Forms.SplitContainer _split;
        private System.Windows.Forms.Panel previewWorkspace;
        private System.Windows.Forms.FlowLayoutPanel previewToolbar;
        private System.Windows.Forms.Panel viewportFrame;
        private System.Windows.Forms.Panel vtkHost;
        private System.Windows.Forms.TableLayoutPanel viewPad;
        private System.Windows.Forms.Panel previewStatus;
        private System.Windows.Forms.Label previewTitle;
        private System.Windows.Forms.Label previewInfo;
        private System.Windows.Forms.Label vtkPlaceholder;
        private System.Windows.Forms.Label viewCaption;
        private System.Windows.Forms.Label previewCoordinates;
        private System.Windows.Forms.Panel previewHeader;
        private FireflyLite.Application.UI.ControlStyle.IconButton previewSelect;
        private FireflyLite.Application.UI.ControlStyle.IconButton previewMove;
        private FireflyLite.Application.UI.ControlStyle.IconButton previewFitAll;
        private FireflyLite.Application.UI.ControlStyle.IconButton previewFitSelection;
        private FireflyLite.Application.UI.ControlStyle.IconButton previewZoomOut;
        private FireflyLite.Application.UI.ControlStyle.IconButton previewZoomIn;
        private FireflyLite.Application.UI.ControlStyle.IconButton viewLeft;
        private FireflyLite.Application.UI.ControlStyle.IconButton viewTop;
        private FireflyLite.Application.UI.ControlStyle.IconButton viewRight;
        private FireflyLite.Application.UI.ControlStyle.IconButton viewFront;
        private FireflyLite.Application.UI.ControlStyle.IconButton viewDefault;
        private FireflyLite.Application.UI.ControlStyle.IconButton viewBack;
        private FireflyLite.Application.UI.ControlStyle.DarkComboBox previewViewMode;
        private FireflyLite.Application.UI.ControlStyle.DarkComboBox previewDisplayMode;
        private System.Windows.Forms.Panel _bottonPanel;
        private System.Windows.Forms.Label runLog;
        private System.Windows.Forms.Panel _bottomTopLine;
        /// <summary>右侧分区的独立滚动宿主，保留原有内部表格。</summary>
        private System.Windows.Forms.Panel _sideScrollHost;
        private System.Windows.Forms.TableLayoutPanel _sideLayout;
        private UI.ControlStyle.Panel.StatusLinePanel _statusLine;
        private System.Windows.Forms.Panel _sideLine1;
        private System.Windows.Forms.Panel _sideLine2;
        private System.Windows.Forms.Panel _sideLine3;
        private UI.ControlStyle.Panel.SectionPanel _devicePanel;
        private System.Windows.Forms.TableLayoutPanel deviceActionsLayout;
        private System.Windows.Forms.Label deviceConnectionLabel;
        private System.Windows.Forms.Label markingActionsLabel;
        private FireflyLite.Application.UI.ControlStyle.IconButton newProjectButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton _settingsButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton connectButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton disconnectButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton captureButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton _editProjectButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton startMarkButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton stopMarkButton;
        private UI.ControlStyle.Panel.SectionPanel _projectPanel;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        /// <summary>普通工程等宽操作区。</summary>
        private System.Windows.Forms.TableLayoutPanel _projectActions;
        /// <summary>正式工程名称标题及只读值。</summary>
        private System.Windows.Forms.Label projectNameCaption;
        private System.Windows.Forms.Label projectNameValue;
        /// <summary>正式工程路径标题及只读值。</summary>
        private System.Windows.Forms.Label projectPathCaption;
        private System.Windows.Forms.Label projectPathValue;
        private System.Windows.Forms.Label currentProjectCaption;
        private System.Windows.Forms.Label currentProjectValue;
        private System.Windows.Forms.Label modelSourceCaption;
        private System.Windows.Forms.Label modelSourceValue;
        private System.Windows.Forms.Label workpieceSizeCaption;
        private System.Windows.Forms.Label workpieceSizeValue;
        private System.Windows.Forms.Label objectCountCaption;
        private System.Windows.Forms.Label objectCountValue;
        /// <summary>正式工程状态与最近一次普通工程操作反馈；不属于设备状态。</summary>
        private System.Windows.Forms.Label projectStatusValue;
        private UI.ControlStyle.IconButton iconButton1;
        private UI.ControlStyle.DarkComboBox darkComboBox1;
        private UI.ControlStyle.Panel.SectionPanel sectionPanel1;
        private System.Windows.Forms.TableLayoutPanel cameraTools;
        private System.Windows.Forms.PictureBox _image;
        private System.Windows.Forms.Label _empty;
        private System.Windows.Forms.Label resolutionLabel;
        private System.Windows.Forms.Label _status;
        private FireflyLite.Application.UI.ControlStyle.IconButton brightnessButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton depthButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton heightButton;
        private FireflyLite.Application.UI.ControlStyle.IconButton _expand;
    }
}
