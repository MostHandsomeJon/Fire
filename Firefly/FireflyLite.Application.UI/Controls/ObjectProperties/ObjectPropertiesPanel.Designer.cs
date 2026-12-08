namespace FireflyLite.Application.UI.Controls
{
    using FireflyLite.Application.UI.ControlStyle;
    using FireflyLite.Application.UI.Theming;

    partial class ObjectPropertiesPanel
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>属性栏独占的大标题字体；与全局共享字体区分，随本控件释放。</summary>
        private System.Drawing.Font _ownedTitleFont;
        /// <summary>属性栏独占的基本信息卡片标题字体。</summary>
        private System.Drawing.Font _ownedBasicHeaderFont;
        /// <summary>防止重复 Dispose 时再次释放本控件拥有的页签、组件和字体。</summary>
        private bool _ownedResourcesDisposed;
        private System.Windows.Forms.Panel _header;
        /// <summary>普通对象名称标题，完整文字由本面板的显示提示提供。</summary>
        private FireflyLite.Application.UI.ControlStyle.BodyLabel _title;
        /// <summary>普通标题和固定说明的独占提示组件，由本面板容器释放。</summary>
        private System.Windows.Forms.ToolTip _headerTip;
        /// <summary>对象类别的只读显示标签，不参与选择或属性处理。</summary>
        private System.Windows.Forms.Label _typeBadge;
        private FireflyLite.Application.UI.ControlStyle.PageTabControl _tabControl;
        private System.Windows.Forms.Panel _propertyHost;
        /// <summary>工程编辑器连续属性区；独立公共属性栏仍支持原页签模式。</summary>
        private System.Windows.Forms.Panel _stackViewport, _stackPosition, _stackTransform, _stackSpecific, _stackBasic;
        private System.Windows.Forms.TableLayoutPanel _stackBody;
        private System.Windows.Forms.Label _stackSpecificTitle, _stackTransformTitle;
        private ResponsiveToolPanel _stackTransformTools;
        private SecondaryButton _stackMove, _stackRotate, _stackScale, _stackMirror, _stackSkew;
        private EmptyStateControl _emptyState;
        /// <summary>离线属性面板只读反馈，完整文字由面板独占提示组件提供。</summary>
        private System.Windows.Forms.Label _offlineStatus;
        private System.Windows.Forms.TabPage _basicTab;
        private System.Windows.Forms.TabPage _transformTab;
        private System.Windows.Forms.TabPage _specificTab;
        /// <summary>专属属性滚动区与独立内容面板，底部取消按钮不参与滚动。</summary>
        private System.Windows.Forms.Panel _specificViewport;
        private System.Windows.Forms.Panel _specificBody;
        /// <summary>专属属性页的公共次要操作按钮；仅负责显示和转发取消请求。</summary>
        private System.Windows.Forms.Button _specificCancel;
        private RectangleCornersControl _rectangleCorners;
        private ArcPropertiesControl _arcProperties;
        private PrimitiveDetailsControl _primitiveDetails;
        private TextPropertiesControl _textProperties;
        private BarcodePropertiesControl _barcodeProperties;
        private ImagePropertiesControl _imageProperties;
        private System.Windows.Forms.TabPage _hatchTab;
        private System.Windows.Forms.TabPage _projectionTab;
        private System.Windows.Forms.TabPage _laserTab;
        /// <summary>基本信息的独立滚动视口和固定操作行，避免折叠或滚动隐藏应用/取消。</summary>
        private System.Windows.Forms.Panel _basicViewport;
        private System.Windows.Forms.TableLayoutPanel _basicActions;
        private FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel _basicCard;
        private System.Windows.Forms.TableLayoutPanel _basicBody;
        private System.Windows.Forms.Label _basicHeader;
        private FireflyLite.Application.UI.ControlStyle.MutedLabel _nameLabel;
        private FireflyLite.Application.UI.ControlStyle.InputTextBox _nameBox;
        private FireflyLite.Application.UI.ControlStyle.FlatCheckBox _showBox;
        private FireflyLite.Application.UI.ControlStyle.FlatCheckBox _simulateBox;
        /// <summary>基本信息页的公共主操作按钮。</summary>
        private System.Windows.Forms.Button _basicApplyButton;
        /// <summary>基本信息页的公共次要操作按钮。</summary>
        private System.Windows.Forms.Button _basicCancelButton;
        private FireflyLite.Application.UI.Controls.PositionAndDimensionsControl _position;
        private FireflyLite.Application.UI.Controls.Hatch.HatchControl _hatch;
        private FireflyLite.Application.UI.Controls.ProjectionWrap.ProjectionWrapControl _projection;
        private FireflyLite.Application.UI.ControlStyle.MutedLabel _laserHint;

        /// <summary>释放属性栏拥有的控件和字体，不释放应用级共享主题资源。</summary>
        /// <param name="disposing">是否正在显式释放托管资源；为 false 时仅交由基类处理。</param>
        protected override void Dispose(bool disposing)
        {
            // 1、只在首次显式释放时执行本控件的资源清理。
            //    重复调用仍遵循 WinForms 基类的释放契约，不重复处理独占资源。
            if (!disposing || _ownedResourcesDisposed)
            {
                base.Dispose(disposing);
                return;
            }
            _ownedResourcesDisposed = true;

            try
            {
                // 先解除普通标题的显示事件，再清理提示容器，避免释放期间发生回调。
                DetachHeaderPresentation();
                DetachStackedLayout();
                // 2、能力切换时移出 TabControl 的页签不再属于其子控件树。
                //    属性栏仍拥有这些页签，必须显式释放；仍附着的页签由基类负责。
                foreach (var pair in _sectionTabs)
                {
                    if (pair.Value.Parent == null && !pair.Value.IsDisposed)
                        pair.Value.Dispose();
                }
                // 提示由组件容器独占管理；清空引用后仅释放一次。
                var ownedComponents = components;
                components = null;
                ownedComponents?.Dispose();
            }
            finally
            {
                try
                {
                    // 3、先让基类释放仍附着的子控件，确保它们不再使用自有标题字体。
                    base.Dispose(disposing);
                }
                finally
                {
                    // 4、仅释放本属性栏创建的两份字体，并清空所有权引用。
                    //    FireflyTheme.UiFont 由应用共享，不能在单个属性栏关闭时释放。
                    _ownedTitleFont?.Dispose();
                    _ownedTitleFont = null;
                    _ownedBasicHeaderFont?.Dispose();
                    _ownedBasicHeaderFont = null;
                }
            }
        }

        #region 组件设计器生成的代码

        /// <summary>创建属性栏控件并配置布局；公共操作按钮复用现有深色控件。</summary>
        private void InitializeComponent()
        {
            this._offlineStatus = new System.Windows.Forms.Label();
            this._header = new System.Windows.Forms.Panel();
            this._title = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._typeBadge = new System.Windows.Forms.Label();
            this._tabControl = new FireflyLite.Application.UI.ControlStyle.PageTabControl();
            this._propertyHost = new System.Windows.Forms.Panel();
            this._stackViewport = new System.Windows.Forms.Panel();
            this._stackPosition = new System.Windows.Forms.Panel();
            this._stackTransform = new System.Windows.Forms.Panel();
            this._stackSpecific = new System.Windows.Forms.Panel();
            this._stackBasic = new System.Windows.Forms.Panel();
            this._stackBody = new System.Windows.Forms.TableLayoutPanel();
            this._stackSpecificTitle = new System.Windows.Forms.Label();
            this._stackTransformTitle = new System.Windows.Forms.Label();
            this._stackTransformTools = new ResponsiveToolPanel();
            this._stackMove = new SecondaryButton();
            this._stackRotate = new SecondaryButton();
            this._stackScale = new SecondaryButton();
            this._stackMirror = new SecondaryButton();
            this._stackSkew = new SecondaryButton();
            this._emptyState = new EmptyStateControl();
            this._basicTab = new System.Windows.Forms.TabPage();
            this._transformTab = new System.Windows.Forms.TabPage();
            this._specificTab = new System.Windows.Forms.TabPage();
            this._specificViewport = new System.Windows.Forms.Panel();
            this._specificBody = new System.Windows.Forms.Panel();
            // 1、公共次要按钮负责悬停、禁用及边框绘制；保留原有取消事件和布局。
            this._specificCancel = new SecondaryButton();
            this._rectangleCorners = new RectangleCornersControl();
            this._arcProperties = new ArcPropertiesControl();
            this._primitiveDetails = new PrimitiveDetailsControl();
            this._textProperties = new TextPropertiesControl();
            this._barcodeProperties = new BarcodePropertiesControl();
            this._imageProperties = new ImagePropertiesControl();
            this._hatchTab = new System.Windows.Forms.TabPage();
            this._projectionTab = new System.Windows.Forms.TabPage();
            this._laserTab = new System.Windows.Forms.TabPage();
            this._basicViewport = new System.Windows.Forms.Panel();
            this._basicActions = new System.Windows.Forms.TableLayoutPanel();
            this._basicCard = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel();
            this._basicBody = new System.Windows.Forms.TableLayoutPanel();
            this._basicHeader = this._basicCard.TitleLabel;
            this._nameLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._nameBox = new FireflyLite.Application.UI.ControlStyle.InputTextBox();
            this._showBox = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._simulateBox = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            // 2、基本信息使用主、次操作样式，避免深色界面出现系统默认禁用黑字。
            this._basicApplyButton = new PrimaryButton();
            this._basicCancelButton = new SecondaryButton();
            this._position = new FireflyLite.Application.UI.Controls.PositionAndDimensionsControl();
            this._hatch = new FireflyLite.Application.UI.Controls.Hatch.HatchControl();
            this._projection = new FireflyLite.Application.UI.Controls.ProjectionWrap.ProjectionWrapControl();
            this._laserHint = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._header.SuspendLayout();
            this._tabControl.SuspendLayout();
            this._basicTab.SuspendLayout();
            this._transformTab.SuspendLayout();
            this._specificTab.SuspendLayout();
            this._hatchTab.SuspendLayout();
            this._projectionTab.SuspendLayout();
            this._laserTab.SuspendLayout();
            this._basicCard.SuspendLayout();
            this._basicBody.SuspendLayout();
            this.SuspendLayout();
            // 
            // _header
            // 
            // 3、属性栏外壳和页签统一采用公共内容区背景，不影响属性数据或能力配置。
            this._header.BackColor = FireflyTheme.ContentBack;
            this._header.Controls.Add(this._typeBadge);
            this._header.Controls.Add(this._title);
            this._header.Dock = System.Windows.Forms.DockStyle.Top;
            this._header.Location = new System.Drawing.Point(0, 0);
            this._header.Name = "_header";
            this._header.Size = new System.Drawing.Size(460, 42);
            this._header.TabIndex = 1;
            // 
            // _title
            // 
            // 标题固定在类型标签左侧，长名称只省略显示，不改变名称输入值。
            this._title.AutoSize = false;
            this._title.AutoEllipsis = true;
            this._title.TabStop = false;
            this._title.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this._title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 保留原有标题字号与粗体层级；使用显式字段跟踪本控件创建的字体。
            this._ownedTitleFont = new System.Drawing.Font("Microsoft YaHei UI", 10.5F, System.Drawing.FontStyle.Bold);
            this._title.Font = this._ownedTitleFont;
            this._title.Location = new System.Drawing.Point(12, 10);
            this._title.Name = "_title";
            this._title.Size = new System.Drawing.Size(344, 22);
            this._title.TabIndex = 0;
            this._title.Text = "点_7";
            // 
            // _typeBadge
            // 
            this._typeBadge.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._typeBadge.BackColor = FireflyTheme.GridHeaderBack;
            this._typeBadge.ForeColor = FireflyTheme.GridHeaderText;
            // 为多字类型名称预留宽度，右侧始终保留边距。
            this._typeBadge.Location = new System.Drawing.Point(368, 10);
            this._typeBadge.Name = "_typeBadge";
            this._typeBadge.Size = new System.Drawing.Size(80, 22);
            this._typeBadge.AutoEllipsis = true;
            this._typeBadge.TabStop = false;
            this._typeBadge.AccessibleName = "对象类型";
            this._typeBadge.TabIndex = 1;
            this._typeBadge.Text = "点";
            this._typeBadge.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _tabControl
            // 
            this._tabControl.Controls.Add(this._basicTab);
            this._tabControl.Controls.Add(this._transformTab);
            this._tabControl.Controls.Add(this._specificTab);
            this._tabControl.Controls.Add(this._hatchTab);
            this._tabControl.Controls.Add(this._projectionTab);
            this._tabControl.Controls.Add(this._laserTab);
            this._tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this._tabControl.ItemSize = new System.Drawing.Size(76, 28);
            this._tabControl.Location = new System.Drawing.Point(0, 42);
            this._tabControl.Name = "_tabControl";
            this._tabControl.SelectedIndex = 0;
            this._tabControl.Size = new System.Drawing.Size(460, 518);
            this._tabControl.TabIndex = 0;
            // 
            // _basicTab
            // 
            this._basicTab.BackColor = FireflyTheme.ContentBack;
            this._basicTab.AutoScroll = false;
            this._basicViewport.Name = "_basicViewport";
            this._basicViewport.BackColor = FireflyTheme.ContentBack;
            this._basicViewport.Dock = System.Windows.Forms.DockStyle.Fill;
            this._basicViewport.AutoScroll = false;
            this._basicViewport.Controls.Add(this._basicCard);
            // 固定操作行和滚动内容为同级区域，保留原有主、次按钮及事件。
            this._basicActions.Name = "_basicActions";
            this._basicActions.BackColor = FireflyTheme.ContentBack;
            this._basicActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._basicActions.Height = 36;
            this._basicActions.Margin = System.Windows.Forms.Padding.Empty;
            this._basicActions.Padding = new System.Windows.Forms.Padding(0, 3, 0, 0);
            this._basicActions.ColumnCount = 2;
            this._basicActions.RowCount = 1;
            this._basicActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicActions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._basicActions.Controls.Add(this._basicApplyButton, 0, 0);
            this._basicActions.Controls.Add(this._basicCancelButton, 1, 0);
            this._basicTab.Controls.Add(this._basicViewport);
            this._basicTab.Controls.Add(this._basicActions);
            this._basicTab.Location = new System.Drawing.Point(4, 32);
            this._basicTab.Name = "_basicTab";
            this._basicTab.Padding = new System.Windows.Forms.Padding(12);
            this._basicTab.Size = new System.Drawing.Size(452, 482);
            this._basicTab.TabIndex = 0;
            this._basicTab.Text = "属性";
            // 
            // _transformTab
            // 
            this._transformTab.BackColor = FireflyTheme.ContentBack;
            this._transformTab.Controls.Add(this._position);
            this._transformTab.Location = new System.Drawing.Point(4, 32);
            this._transformTab.Name = "_transformTab";
            this._transformTab.Padding = new System.Windows.Forms.Padding(8);
            this._transformTab.Size = new System.Drawing.Size(452, 482);
            this._transformTab.TabIndex = 1;
            this._transformTab.Text = "变换";
            // 
            // _specificTab
            //
            this._specificTab.BackColor = FireflyTheme.ContentBack;
            this._specificTab.AutoScroll = false;
            this._specificTab.Padding = new System.Windows.Forms.Padding(8);
            this._specificTab.Name = "_specificTab";
            this._specificTab.Text = "专属属性";
            // 设计器维护原始控件层级；运行时仅将内容面板接入公共滚动容器。
            this._specificViewport.Name = "_specificViewport";
            this._specificViewport.Dock = System.Windows.Forms.DockStyle.Fill;
            this._specificViewport.BackColor = FireflyTheme.ContentBack;
            this._specificViewport.AutoScroll = false;
            this._specificBody.Name = "_specificBody";
            this._specificBody.BackColor = FireflyTheme.ContentBack;
            this._specificBody.Dock = System.Windows.Forms.DockStyle.Top;
            this._specificBody.Height = 280;
            this._specificBody.AutoScroll = false;
            this._specificBody.Controls.Add(this._imageProperties);
            this._specificBody.Controls.Add(this._barcodeProperties);
            this._specificBody.Controls.Add(this._textProperties);
            this._specificBody.Controls.Add(this._primitiveDetails);
            this._specificBody.Controls.Add(this._arcProperties);
            this._specificBody.Controls.Add(this._rectangleCorners);
            this._specificViewport.Controls.Add(this._specificBody);
            this._specificTab.Controls.Add(this._specificViewport);
            this._specificTab.Controls.Add(this._specificCancel);
            this._specificCancel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._specificCancel.Height = 32;
            // 该按钮的常态、悬停和禁用颜色由公共控件自身绘制。
            this._specificCancel.Name = "_specificCancel";
            this._specificCancel.Text = "取消专属属性修改";
            this._specificCancel.AccessibleName = this._specificCancel.Text;
            this._rectangleCorners.Dock = System.Windows.Forms.DockStyle.Top;
            this._rectangleCorners.Height = 280;
            this._rectangleCorners.Name = "_rectangleCorners";
            this._arcProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._arcProperties.Height = 210;
            this._arcProperties.Name = "_arcProperties";
            this._arcProperties.Visible = false;
            this._primitiveDetails.Dock = System.Windows.Forms.DockStyle.Top;
            this._primitiveDetails.Height = 340;
            this._primitiveDetails.Name = "_primitiveDetails";
            this._primitiveDetails.Visible = false;
            this._textProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._textProperties.Height = 440;
            this._textProperties.Name = "_textProperties";
            this._textProperties.Visible = false;
            this._barcodeProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._barcodeProperties.Height = 460;
            this._barcodeProperties.Name = "_barcodeProperties";
            this._barcodeProperties.Visible = false;
            this._imageProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._imageProperties.Height = 460;
            this._imageProperties.Name = "_imageProperties";
            this._imageProperties.Visible = false;
            //
            // _hatchTab
            // 
            this._hatchTab.BackColor = FireflyTheme.ContentBack;
            this._hatchTab.Controls.Add(this._hatch);
            this._hatchTab.Location = new System.Drawing.Point(4, 32);
            this._hatchTab.Name = "_hatchTab";
            this._hatchTab.Size = new System.Drawing.Size(452, 482);
            this._hatchTab.TabIndex = 2;
            this._hatchTab.Text = "对象处理";
            // 
            // _projectionTab
            // 
            this._projectionTab.BackColor = FireflyTheme.ContentBack;
            this._projectionTab.Controls.Add(this._projection);
            this._projectionTab.Location = new System.Drawing.Point(4, 32);
            this._projectionTab.Name = "_projectionTab";
            this._projectionTab.Size = new System.Drawing.Size(452, 482);
            this._projectionTab.TabIndex = 3;
            this._projectionTab.Text = "曲面贴合";
            // 
            // _laserTab
            // 
            this._laserTab.BackColor = FireflyTheme.ContentBack;
            this._laserTab.Controls.Add(this._laserHint);
            this._laserTab.Location = new System.Drawing.Point(4, 32);
            this._laserTab.Name = "_laserTab";
            this._laserTab.Padding = new System.Windows.Forms.Padding(12);
            this._laserTab.Size = new System.Drawing.Size(452, 482);
            this._laserTab.TabIndex = 4;
            this._laserTab.Text = "激光参数";
            // 
            // _basicCard
            // 
            // 4、基本信息卡片沿用主题的层级底色，标题区与类型标签使用同一组颜色。
            this._basicCard.HeaderBackColor = FireflyTheme.GridHeaderBack;
            this._basicCard.ContentBackColor = FireflyTheme.GridRowAlt;
            this._basicCard.ContentPadding = System.Windows.Forms.Padding.Empty;
            this._basicCard.HeaderHeight = 34;
            this._basicCard.IconKind = SectionIconKind.None;
            this._basicCard.Title = "基本信息";
            this._basicCard.Collapsible = true;
            this._basicCard.ContentPanel.Controls.Add(this._basicBody);
            this._basicCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._basicCard.Location = new System.Drawing.Point(0, 0);
            this._basicCard.Name = "_basicCard";
            this._basicCard.Size = new System.Drawing.Size(428, 140);
            // 两个原有选项及输入框保持合理编辑宽度；窄窗使用公共横向滚动。
            this._basicCard.MinimumSize = new System.Drawing.Size(260, 0);
            this._basicCard.TabIndex = 0;
            // 
            // _basicHeader
            // 
            this._basicHeader.AutoSize = false;
            this._basicHeader.AutoEllipsis = true;
            this._basicHeader.TabStop = false;
            this._basicHeader.BackColor = FireflyTheme.GridHeaderBack;
            // 卡片标题字体同样由本属性栏独占，释放时不影响公共主题字体。
            this._ownedBasicHeaderFont = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._basicHeader.Font = this._ownedBasicHeaderFont;
            this._basicHeader.Padding = new System.Windows.Forms.Padding(4, 0, 0, 0);
            this._basicHeader.TabIndex = 1;
            this._basicHeader.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _basicBody
            // 
            // 基本信息正文与卡片保持同一公共底色，保留现有行列布局。
            this._basicBody.BackColor = FireflyTheme.GridRowAlt;
            this._basicBody.ColumnCount = 2;
            this._basicBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicBody.Controls.Add(this._nameLabel, 0, 0);
            this._basicBody.Controls.Add(this._nameBox, 0, 1);
            this._basicBody.Controls.Add(this._showBox, 0, 2);
            this._basicBody.Controls.Add(this._simulateBox, 1, 2);
             this._basicBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this._basicBody.Location = new System.Drawing.Point(0, 34);
            this._basicBody.Name = "_basicBody";
            this._basicBody.Padding = new System.Windows.Forms.Padding(12, 6, 12, 8);
            this._basicBody.RowCount = 3;
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this._basicBody.Size = new System.Drawing.Size(428, 104);
            this._basicBody.TabIndex = 0;
            this._basicBody.SetColumnSpan(this._nameLabel, 2);
            this._basicBody.SetColumnSpan(this._nameBox, 2);
            // 
            // _nameLabel
            // 
            this._nameLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._nameLabel.AutoSize = true;
            this._nameLabel.Location = new System.Drawing.Point(12, 9);
            this._nameLabel.Margin = new System.Windows.Forms.Padding(0);
            this._nameLabel.Name = "_nameLabel";
            this._nameLabel.Size = new System.Drawing.Size(56, 17);
            this._nameLabel.TabIndex = 0;
            this._nameLabel.Text = "对象名称";
            this._nameLabel.TabStop = false;
            this._nameLabel.AccessibleName = this._nameLabel.Text;
            // 
            // _nameBox
            // 
            this._nameBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this._nameBox.Location = new System.Drawing.Point(12, 30);
            this._nameBox.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this._nameBox.Name = "_nameBox";
            this._nameBox.Size = new System.Drawing.Size(404, 23);
            this._nameBox.TabIndex = 1;
            this._nameBox.Text = "点_7";
            this._nameBox.AccessibleName = this._nameLabel.Text;
            // 
            // _showBox
            // 
            this._showBox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._showBox.AutoSize = true;
            this._showBox.BackColor = System.Drawing.Color.Transparent;
            this._showBox.Checked = true;
            this._showBox.Cursor = System.Windows.Forms.Cursors.Hand;
            this._showBox.Margin = new System.Windows.Forms.Padding(0);
            this._showBox.Name = "_showBox";
            this._showBox.Padding = new System.Windows.Forms.Padding(0);
            this._showBox.TabIndex = 2;
            this._showBox.Text = "显示";
            // 
            // _simulateBox
            // 
            this._simulateBox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._simulateBox.AutoSize = true;
            this._simulateBox.BackColor = System.Drawing.Color.Transparent;
            this._simulateBox.Checked = true;
            this._simulateBox.Cursor = System.Windows.Forms.Cursors.Hand;
            this._simulateBox.Margin = new System.Windows.Forms.Padding(0);
            this._simulateBox.Name = "_simulateBox";
            this._simulateBox.Padding = new System.Windows.Forms.Padding(0);
            this._simulateBox.TabIndex = 3;
            this._simulateBox.Text = "参与模拟演示";
            //
            // _basicApplyButton
            //
            this._basicApplyButton.Dock = System.Windows.Forms.DockStyle.Fill;
            // 该按钮的常态、悬停和禁用颜色由公共控件自身绘制。
            this._basicApplyButton.Name = "_basicApplyButton";
            this._basicApplyButton.TabIndex = 4;
            this._basicApplyButton.Text = "应用";
            this._basicApplyButton.AccessibleName = this._basicApplyButton.Text;
            //
            // _basicCancelButton
            //
            this._basicCancelButton.Dock = System.Windows.Forms.DockStyle.Fill;
            // 该按钮的常态、悬停和禁用颜色由公共控件自身绘制。
            this._basicCancelButton.Name = "_basicCancelButton";
            this._basicCancelButton.TabIndex = 5;
            this._basicCancelButton.Text = "取消";
            this._basicCancelButton.AccessibleName = this._basicCancelButton.Text;
            // 
            // _position
            // 
            this._position.Dock = System.Windows.Forms.DockStyle.Top;
            this._position.HasSize = false;
            this._position.Location = new System.Drawing.Point(8, 8);
            this._position.Name = "_position";
            this._position.Size = new System.Drawing.Size(436, 247);
            this._position.TabIndex = 0;
            // 
            // _hatch
            // 
            this._hatch.Dock = System.Windows.Forms.DockStyle.Fill;
            this._hatch.Location = new System.Drawing.Point(0, 0);
            this._hatch.Name = "_hatch";
            this._hatch.Size = new System.Drawing.Size(452, 482);
            this._hatch.TabIndex = 0;
            // 
            // _projection
            // 
            this._projection.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projection.Location = new System.Drawing.Point(0, 0);
            this._projection.Name = "_projection";
            this._projection.Size = new System.Drawing.Size(452, 482);
            this._projection.TabIndex = 0;
            // 
            // _laserHint
            // 
            this._laserHint.AutoSize = true;
            this._laserHint.Location = new System.Drawing.Point(12, 12);
            this._laserHint.Name = "_laserHint";
            this._laserHint.Size = new System.Drawing.Size(128, 17);
            this._laserHint.TabIndex = 0;
            this._laserHint.Text = "激光参数面板待接入。";
            // 
            // ObjectPropertiesPanel
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = FireflyTheme.ContentBack;
            this._offlineStatus.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._offlineStatus.Height = 48;
            this._offlineStatus.ForeColor = System.Drawing.Color.FromArgb(225, 182, 118);
            // 仅统一离线说明的显示样式，保留原有提示颜色、位置和可见性规则。
            this._offlineStatus.BackColor = FireflyTheme.PrimaryButton;
            this._offlineStatus.AutoSize = false;
            this._offlineStatus.AutoEllipsis = true;
            this._offlineStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this._offlineStatus.Padding = new System.Windows.Forms.Padding(6);
            this._offlineStatus.Name = "_offlineStatus";
            this._offlineStatus.Visible = false;
            // 空提示不占用页签集合；设计器默认保留所有示例属性页。
            this._propertyHost.Name = "_propertyHost";
            this._propertyHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._propertyHost.BackColor = FireflyTheme.ContentBack;
            this._emptyState.Name = "_emptyState";
            this._emptyState.Dock = System.Windows.Forms.DockStyle.Fill;
            this._emptyState.Heading = "未选择对象";
            this._emptyState.Detail = "请在对象列表或二维画布中选择需要编辑的对象。";
            this._emptyState.Visible = false;
            this._propertyHost.Controls.Add(this._emptyState);
            this._propertyHost.Controls.Add(this._tabControl);
            // 参考图连续区域结构在 Designer 中声明，运行时迁移原有编辑器。
            this._stackViewport.Name = "_stackViewport";
            this._stackViewport.Dock = System.Windows.Forms.DockStyle.Fill;
            this._stackViewport.BackColor = FireflyTheme.ContentBack;
            this._stackViewport.Visible = false;
            this._stackBody.Name = "_stackBody";
            this._stackBody.Dock = System.Windows.Forms.DockStyle.Top;
            this._stackBody.BackColor = FireflyTheme.ContentBack;
            this._stackBody.Margin = System.Windows.Forms.Padding.Empty;
            this._stackBody.ColumnCount = 1;
            this._stackBody.RowCount = 4;
            this._stackBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._stackBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this._stackPosition.Name = "_stackPosition";
            this._stackPosition.BackColor = FireflyTheme.ContentBack;
            this._stackPosition.Dock = System.Windows.Forms.DockStyle.Fill;
            this._stackPosition.Margin = System.Windows.Forms.Padding.Empty;
            this._stackBody.Controls.Add(this._stackPosition, 0, 0);
            this._stackBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this._stackTransform.Name = "_stackTransform";
            this._stackTransform.BackColor = FireflyTheme.ContentBack;
            this._stackTransform.Dock = System.Windows.Forms.DockStyle.Fill;
            this._stackTransform.Margin = System.Windows.Forms.Padding.Empty;
            this._stackBody.Controls.Add(this._stackTransform, 0, 1);
            this._stackBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this._stackSpecific.Name = "_stackSpecific";
            this._stackSpecific.BackColor = FireflyTheme.ContentBack;
            this._stackSpecific.Dock = System.Windows.Forms.DockStyle.Fill;
            this._stackSpecific.Margin = System.Windows.Forms.Padding.Empty;
            this._stackBody.Controls.Add(this._stackSpecific, 0, 2);
            this._stackBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this._stackBasic.Name = "_stackBasic";
            this._stackBasic.BackColor = FireflyTheme.ContentBack;
            this._stackBasic.Dock = System.Windows.Forms.DockStyle.Fill;
            this._stackBasic.Margin = System.Windows.Forms.Padding.Empty;
            this._stackBody.Controls.Add(this._stackBasic, 0, 3);
            this._stackSpecificTitle.Name = "_stackSpecificTitle";
            this._stackSpecificTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this._stackSpecificTitle.Height = 28;
            this._stackSpecificTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this._stackSpecificTitle.Padding = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this._stackSpecificTitle.BackColor = FireflyTheme.GridHeaderBack;
            this._stackSpecificTitle.ForeColor = FireflyTheme.Text;
            this._stackSpecificTitle.Text = "专属属性";
            this._stackTransformTitle.Name = "_stackTransformTitle";
            this._stackTransformTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this._stackTransformTitle.Height = 28;
            this._stackTransformTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this._stackTransformTitle.Padding = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this._stackTransformTitle.BackColor = FireflyTheme.GridHeaderBack;
            this._stackTransformTitle.ForeColor = FireflyTheme.Text;
            this._stackTransformTitle.Text = "几何变换";
            this._stackTransformTools.Name = "_stackTransformTools";
            this._stackTransformTools.Dock = System.Windows.Forms.DockStyle.Fill;
            this._stackTransformTools.CompactIcons = true;
            this._stackTransformTools.AutoSize = false;
            this._stackTransformTools.WrapContents = false;
            this._stackMove.Name = "_stackMove";
            this._stackMove.Text = "移动";
            this._stackMove.AccessibleName = "移动";
            this._stackMove.AccessibleDescription = "打开二维几何变换窗口，确认应用后修改对象";
            this._stackMove.ToolbarIcon = ButtonIconKind.Translate;
            this._stackMove.Size = new System.Drawing.Size(28, 28);
            this._stackMove.Margin = new System.Windows.Forms.Padding(2);
            this._stackMove.Enabled = false;
            this._stackTransformTools.Controls.Add(this._stackMove);
            this._stackRotate.Name = "_stackRotate";
            this._stackRotate.Text = "旋转";
            this._stackRotate.AccessibleName = "旋转";
            this._stackRotate.AccessibleDescription = "打开二维几何变换窗口，确认应用后修改对象";
            this._stackRotate.ToolbarIcon = ButtonIconKind.Rotate;
            this._stackRotate.Size = new System.Drawing.Size(28, 28);
            this._stackRotate.Margin = new System.Windows.Forms.Padding(2);
            this._stackRotate.Enabled = false;
            this._stackTransformTools.Controls.Add(this._stackRotate);
            this._stackScale.Name = "_stackScale";
            this._stackScale.Text = "缩放";
            this._stackScale.AccessibleName = "缩放";
            this._stackScale.AccessibleDescription = "打开二维几何变换窗口，确认应用后修改对象";
            this._stackScale.ToolbarIcon = ButtonIconKind.Scale;
            this._stackScale.Size = new System.Drawing.Size(28, 28);
            this._stackScale.Margin = new System.Windows.Forms.Padding(2);
            this._stackScale.Enabled = false;
            this._stackTransformTools.Controls.Add(this._stackScale);
            this._stackMirror.Name = "_stackMirror";
            this._stackMirror.Text = "镜像";
            this._stackMirror.AccessibleName = "镜像";
            this._stackMirror.AccessibleDescription = "打开二维几何变换窗口，确认应用后修改对象";
            this._stackMirror.ToolbarIcon = ButtonIconKind.Mirror;
            this._stackMirror.Size = new System.Drawing.Size(28, 28);
            this._stackMirror.Margin = new System.Windows.Forms.Padding(2);
            this._stackMirror.Enabled = false;
            this._stackTransformTools.Controls.Add(this._stackMirror);
            this._stackSkew.Name = "_stackSkew";
            this._stackSkew.Text = "倾斜";
            this._stackSkew.AccessibleName = "倾斜";
            this._stackSkew.AccessibleDescription = "打开二维几何变换窗口，确认应用后修改对象";
            this._stackSkew.ToolbarIcon = ButtonIconKind.Skew;
            this._stackSkew.Size = new System.Drawing.Size(28, 28);
            this._stackSkew.Margin = new System.Windows.Forms.Padding(2);
            this._stackSkew.Enabled = false;
            this._stackTransformTools.Controls.Add(this._stackSkew);
            this._stackTransform.Controls.Add(this._stackTransformTools);
            this._stackTransform.Controls.Add(this._stackTransformTitle);
            this._stackViewport.Controls.Add(this._stackBody);
            this._propertyHost.Controls.Add(this._stackViewport);
            this.Controls.Add(this._propertyHost);
            this.Controls.Add(this._offlineStatus);
            this.Controls.Add(this._header);
            // 5、外壳使用共享字体；保留原有局部标题字号层级和布局尺寸。
            this.Font = FireflyTheme.UiFont;
            this.ForeColor = FireflyTheme.Text;
            this.Name = "ObjectPropertiesPanel";
            this.Size = new System.Drawing.Size(460, 560);
            // 普通标题及固定说明就绪后，初始化完整文字提示。
            InitializeHeaderPresentation();
            this._header.ResumeLayout(false);
            this._header.PerformLayout();
            this._tabControl.ResumeLayout(false);
            this._basicTab.ResumeLayout(false);
            this._transformTab.ResumeLayout(false);
            this._specificTab.ResumeLayout(false);
            this._hatchTab.ResumeLayout(false);
            this._projectionTab.ResumeLayout(false);
            this._laserTab.ResumeLayout(false);
            this._laserTab.PerformLayout();
            this._basicCard.ResumeLayout(false);
            this._basicBody.ResumeLayout(false);
            this._basicBody.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        /// <summary>获取当前属性面板独占的只读说明标签，不包含任何可编辑控件。</summary>
        /// <returns>用于统一注册、同步及解绑的标签数组。</returns>
        private System.Windows.Forms.Label[] GetHeaderPresentationLabels()
        {
            // 固定标签范围，避免不同生命周期阶段遗漏某个标签。
            return new System.Windows.Forms.Label[] { _title, _typeBadge, _basicHeader, _nameLabel, _offlineStatus };
        }

        /// <summary>为普通名称标题、类别标签和说明文字提供一致的完整文字反馈。</summary>
        private void InitializeHeaderPresentation()
        {
            // 1、提示由当前面板的组件容器管理，不重复创建或注册。
            if (_headerTip != null) return;
            if (components == null) components = new System.ComponentModel.Container();
            _headerTip = new System.Windows.Forms.ToolTip(components);

            // 2、名称标题、类别及离线状态采用稳定的辅助访问名称，实际内容通过说明提供。
            _title.AccessibleName = "对象名称标题";
            _typeBadge.AccessibleName = "对象类型";
            // 离线反馈保留稳定名称，变化的状态文字通过完整说明呈现。
            _offlineStatus.AccessibleName = "离线属性状态";
            foreach (var label in GetHeaderPresentationLabels())
            {
                // 3、仅统一只读说明的呈现属性，不访问对象数据及输入控件。
                label.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
                label.TabStop = false;
                label.TextChanged += OnHeaderPresentationChanged;
                OnHeaderPresentationChanged(label, System.EventArgs.Empty);
            }
        }

        /// <summary>同步发生变化的只读标签原文，空文字同时清除旧反馈。</summary>
        /// <param name="sender">触发文字变化的显示标签。</param>
        /// <param name="e">原生文字变化事件参数。</param>
        private void OnHeaderPresentationChanged(object sender, System.EventArgs e)
        {
            // 1、关闭期间不再访问提示组件，并排除非当前面板的标签。
            if (_headerTip == null || _ownedResourcesDisposed || IsDisposed || Disposing) return;
            var label = sender as System.Windows.Forms.Label;
            if (label == null || label.IsDisposed ||
                System.Array.IndexOf(GetHeaderPresentationLabels(), label) < 0) return;

            // 2、完整原文独立于可见区域的省略显示，不重新布局或修改输入内容。
            string message = label.Text;
            _headerTip.SetToolTip(label, message);
            label.AccessibleDescription = message;

            // 3、说明标签的名称随显示文字更新；标题、类别及离线状态保留稳定名称。
            if (ReferenceEquals(label, _basicHeader) || ReferenceEquals(label, _nameLabel))
                label.AccessibleName = message;
        }

        /// <summary>解除所有只读说明的监听并清理反馈引用，容器负责实际释放。</summary>
        private void DetachHeaderPresentation()
        {
            // 1、未初始化或已经清理的组件不重复访问。
            if (_headerTip == null) return;
            foreach (var label in GetHeaderPresentationLabels())
            {
                label.TextChanged -= OnHeaderPresentationChanged;
                // 2、先移除标签上的完整反馈，再由容器释放提示资源。
                if (label.IsDisposed) continue;
                _headerTip.SetToolTip(label, string.Empty);
                label.AccessibleDescription = string.Empty;
            }
            _headerTip = null;
        }
    }
}
