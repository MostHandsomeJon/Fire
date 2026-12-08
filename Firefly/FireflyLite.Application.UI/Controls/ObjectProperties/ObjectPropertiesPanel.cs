using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using SectionPanel = FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel;
using FireflyLite.Application.UI.Controls.Hatch;
using FireflyLite.Application.UI.Controls.ProjectionWrap;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 对象属性栏。顶部是对象名称和类型标签，下面是页签：
    /// 属性（基本信息）、变换（位置与尺寸）、对象处理（填充）、曲面贴合（投影）、激光参数。
    /// 显示哪些页签由 <see cref="Profile"/>（对象能力）决定，页签里的内容复用已有的属性面板。
    /// 只负责组装和显示，不认识具体对象，也不转发各面板的数据和事件：
    /// 选中对象的代码拿到 <see cref="PositionPanel"/>、<see cref="HatchPanel"/>、<see cref="ProjectionPanel"/>，
    /// 各自装入数据、各自订阅事件即可。设计页面里五个页签都保留，方便排版。
    /// </summary>
    [ToolboxItem(true)]
    public partial class ObjectPropertiesPanel : UserControl
    {
        /// <summary>
        /// 页签和它对应的属性分组，按显示顺序排列。
        /// </summary>
        private readonly List<KeyValuePair<ObjectPropertySections, TabPage>> _sectionTabs =
            new List<KeyValuePair<ObjectPropertySections, TabPage>>();

        private ObjectPropertyProfile _profile;

        /// <summary>当前独占属性栏的绑定器；不作为设计器序列化数据。</summary>
        private object _bindingOwner;

        /// <summary>
        /// 正在由代码写入基本信息。这段时间不当成用户编辑。
        /// </summary>
        private bool _updating;

        /// <summary>专属页运行时使用的公共滚动宿主；设计时保留原始容器。</summary>
        private FlatScrollHost _specificScrollHost;

        /// <summary>基本信息页共用的滚动宿主；底部操作行始终独立。</summary>
        private FlatScrollHost _basicScrollHost;
        private FlatScrollHost _positionScrollHost;
        private FlatScrollHost _stackScrollHost;
        private bool _stackedOfflineLayout;
        private bool _updatingStackLayout;
        private bool _offlineBasicEditing;
        private ObjectPropertySections _stackSelected;

        /// <summary>运行时连续侧栏分区；独立属性页继续使用原设计器布局。</summary>
        private SectionPanel _positionSection,_transformSection,_specificSection;

        /// <summary>连续属性区五个图标共用的普通参考预览请求。</summary>
        public event Action<TransformKind> ReferenceTransformRequested;

        /// <summary>由宿主统一维护两处变换入口的可用状态。</summary>
        public void SetReferenceTransformAvailable(bool available)
        {
            SetReferenceTransformAvailable(kind=>available);
        }

        /// <summary>按每种变换能力设置右侧入口，与顶部工具栏使用同一宿主判定。</summary>
        public void SetReferenceTransformAvailable(Func<TransformKind,bool> available)
        {
            if(available==null)throw new ArgumentNullException(nameof(available));
            _stackMove.Enabled=available(TransformKind.Move);
            _stackRotate.Enabled=available(TransformKind.Rotate);
            _stackScale.Enabled=available(TransformKind.Scale);
            _stackMirror.Enabled=available(TransformKind.Mirror);
            _stackSkew.Enabled=available(TransformKind.Skew);
        }

        /// <summary>初始化属性分组及显示事件；运行时默认没有选中对象。</summary>
        public ObjectPropertiesPanel()
        {
            InitializeComponent();

            _sectionTabs.Add(new KeyValuePair<ObjectPropertySections, TabPage>(ObjectPropertySections.Basic, _basicTab));
            _sectionTabs.Add(new KeyValuePair<ObjectPropertySections, TabPage>(ObjectPropertySections.PositionAndSize, _transformTab));
            _sectionTabs.Add(new KeyValuePair<ObjectPropertySections, TabPage>(ObjectPropertySections.Specific, _specificTab));
            _sectionTabs.Add(new KeyValuePair<ObjectPropertySections, TabPage>(ObjectPropertySections.Hatch, _hatchTab));
            _sectionTabs.Add(new KeyValuePair<ObjectPropertySections, TabPage>(ObjectPropertySections.Projection, _projectionTab));
            _sectionTabs.Add(new KeyValuePair<ObjectPropertySections, TabPage>(ObjectPropertySections.Laser, _laserTab));

            _nameBox.TextChanged += OnBasicInfoEdited;
            _showBox.CheckedChanged += OnBasicInfoEdited;
            _simulateBox.CheckedChanged += OnBasicInfoEdited;
            _basicApplyButton.Click += (sender, args) => BasicApplyRequested?.Invoke(this, EventArgs.Empty);
            _basicCancelButton.Click += (sender, args) => BasicCancelRequested?.Invoke(this, EventArgs.Empty);
            _specificCancel.Click += (sender, args) => SpecificCancelRequested?.Invoke(this, EventArgs.Empty);
            ConfigureOfflineBasicEditing(false);

            // 设计器保留示例页签供排版；实际运行时立即清理默认示例状态，
            // 不依赖宿主先绑定对象或等待控件 Load 事件。
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode)
            {
                // 仅运行时接入单编辑器页；设计器仍编辑原始控件布局，避免序列化父级被改写。
                _basicScrollHost = FlatScrollHost.AdoptFixed(_basicViewport, _basicCard);
                UpdateBasicContentLayout();
                _positionScrollHost = FlatScrollHost.AdoptFixed(_transformTab, _position);
                _specificScrollHost = FlatScrollHost.AdoptFixed(_specificViewport, _specificBody);
                ConfigureSpecificEditing(true, false);
                _nameBox.Text = string.Empty;
                ApplyProfile();
            }
        }

        /// <summary>一次性启用普通工程连续属性布局，不重建原有编辑器和绑定器。</summary>
        public void UseStackedOfflineLayout()
        {
            if (_stackedOfflineLayout || _positionScrollHost == null || IsDisposed || Disposing) return;
            // 1、迁移现有视口和操作区，继续使用原编辑器、事件及公共滚动条。
            _stackedOfflineLayout = true;
            // 连续侧栏使用紧凑布局；独立公共属性页维持原设计器样式。
            _position.UseCompactLayout();
            UseCompactBasicLayout();
            _rectangleCorners.UseCompactLayout();
            _arcProperties.UseCompactLayout();
            _primitiveDetails.UseCompactLayout();
            _textProperties.UseCompactLayout();
            _barcodeProperties.UseCompactLayout();
            _imageProperties.UseCompactLayout();
            ConfigureStackEditorWidths();
            // 五个图标只转发显示请求，宿主拥有所选对象的只读快照。
            _stackMove.Click += (s, e) => ReferenceTransformRequested?.Invoke(TransformKind.Move);
            _stackRotate.Click += (s, e) => ReferenceTransformRequested?.Invoke(TransformKind.Rotate);
            _stackScale.Click += (s, e) => ReferenceTransformRequested?.Invoke(TransformKind.Scale);
            _stackMirror.Click += (s, e) => ReferenceTransformRequested?.Invoke(TransformKind.Mirror);
            _stackSkew.Click += (s, e) => ReferenceTransformRequested?.Invoke(TransformKind.Skew);
            // 2、三块新增折叠区复用公共分区容器；原输入、滚动宿主和工具栏保持原实例。
            _position.UseExternalSectionTitle();
            _positionSection=CreateStackSection(_stackPosition,"位置与尺寸 (mm)");
            _positionSection.ContentPanel.Controls.Add(_positionScrollHost);
            _transformSection=CreateStackSection(_stackTransform,"几何变换");
            _transformSection.ContentPanel.Controls.Add(_stackTransformTools);
            _specificSection=CreateStackSection(_stackSpecific,"专属属性");
            _specificSection.ContentPanel.Controls.Add(_specificViewport);
            ApplyStackSectionTheme(_basicCard);
            // 旧标题由公共分区接管；保持宿主原标签引用，避免重复标题及悬空控件。
            _stackTransformTitle.Dispose();
            _stackSpecificTitle.Dispose();
            _stackTransformTitle=_transformSection.TitleLabel;
            _stackSpecificTitle=_specificSection.TitleLabel;

            // 3、专属取消与基本信息操作行仍独立于可折叠正文，不改变原事件语义。
            _stackSpecific.Controls.Add(_specificCancel);
            _specificCancel.BringToFront();
            _stackBasic.Controls.Add(_basicViewport);
            _stackBasic.Controls.Add(_basicActions);
            _basicActions.SuspendLayout();
            try
            {
                _basicActions.SetCellPosition(_basicCancelButton,new TableLayoutPanelCellPosition(0,0));
                _basicActions.SetCellPosition(_basicApplyButton,new TableLayoutPanelCellPosition(1,0));
            }
            finally{_basicActions.ResumeLayout(true);}
            _stackScrollHost = FlatScrollHost.AdoptFixed(_stackViewport, _stackBody);
            // 2、自然高度变化时统一重新测量，避免切换对象后残留旧滚动范围。
            _position.SizeChanged += OnStackContentSizeChanged;
            _basicCard.SizeChanged += OnStackContentSizeChanged;
            _basicCard.CollapsedChanged += OnStackContentSizeChanged;
            _specificBody.SizeChanged += OnStackContentSizeChanged;
            // 角度模式在绑定原稿时变化高度，按已登记的专属能力重新测量外层。
            _arcProperties.SizeChanged += OnSpecificEditorSizeChanged;
            ApplyProfile();
        }

        /// <summary>创建共用主题的可折叠分区，不订阅或修改任何对象编辑数据。</summary>
        /// <param name="parent">连续布局中的原有分组容器。</param>
        /// <param name="title">分组标题。</param>
        private SectionPanel CreateStackSection(Panel parent,string title)
        {
            var section=new SectionPanel
            {
                Title=title,HeaderHeight=28,IconKind=SectionIconKind.None,
                ContentPadding=Padding.Empty,Collapsible=true,Dock=DockStyle.Top
            };
            ApplyStackSectionTheme(section);
            parent.Controls.Add(section);
            section.CollapsedChanged+=OnStackContentSizeChanged;
            return section;
        }

        /// <summary>连续侧栏统一标题字体、边框及背景；共享字体由主题管理，分区不拥有其生命周期。</summary>
        private static void ApplyStackSectionTheme(SectionPanel section)
        {
            section.HeaderBackColor=FireflyTheme.GridHeaderBack;
            section.ContentBackColor=FireflyTheme.ContentBack;
            section.BorderColor=FireflyTheme.Border;
            section.TitleFont=FireflyTheme.SectionTitleFont;
        }

        /// <summary>声明连续侧栏编辑器最小显示宽度，使用原设计宽度而非强行压缩多列输入。</summary>
        private void ConfigureStackEditorWidths()
        {
            // 1、保留已有最小高度及更严格的最小宽度，避免影响固定高度测量。
            Control[] editors={_rectangleCorners,_arcProperties,_primitiveDetails,
                _textProperties,_barcodeProperties,_imageProperties};
            int[] designWidths={320,350,420,420,420,420};
            for(int i=0;i<editors.Length;i++)
            {
                var editor=editors[i];
                editor.MinimumSize=new System.Drawing.Size(
                    Math.Max(editor.MinimumSize.Width,designWidths[i]),editor.MinimumSize.Height);
            }
            // 2、重新测量当前专属编辑器，外层滚动宿主统一承担宽度不足。
            UpdateSpecificContentLayout();
        }

        /// <summary>按正文高度更新展开尺寸；收起时只更新保存的自然高度，不强制展开。</summary>
        private static int MeasureStackSection(SectionPanel section,int contentHeight)
        {
            section.ExpandedHeight=section.HeaderHeight+section.Padding.Vertical+
                section.ContentPanel.Padding.Vertical+contentHeight;
            return section.Height;
        }

        /// <summary>共享普通二维属性页的紧凑行规则，不处理任何编辑内容。</summary>
        /// <param name="layout">已由设计器配置的属性页布局。</param>
        internal static void CompactPropertyRows(TableLayoutPanel layout)
        {
            layout.SuspendLayout();
            try
            {
                // 1、只缩短标准 32 像素行；零高隐藏行、预览及长表格不变。
                layout.Padding=new Padding(4);
                foreach(RowStyle row in layout.RowStyles)
                    if(row.SizeType==SizeType.Absolute&&row.Height==32F)row.Height=30F;
                // 2、标准行每侧收紧一像素，保留输入框原有可用高度及键盘焦点。
                foreach(Control control in layout.Controls)
                {
                    int index=layout.GetRow(control);
                    if(index<0||index>=layout.RowStyles.Count||layout.RowStyles[index].Height!=30F)continue;
                    var margin=control.Margin;
                    control.Margin=new Padding(margin.Left,Math.Min(2,margin.Top),
                        margin.Right,Math.Min(2,margin.Bottom));
                }
            }
            finally{layout.ResumeLayout(true);}
        }

        /// <summary>基本信息改为名称同行、显示选项同行的两行布局，复用输入及操作按钮。</summary>
        private void UseCompactBasicLayout()
        {
            _basicBody.SuspendLayout();
            try
            {
                // 1、原控件不重建、不重新绑定；先解除跨列，再移动至明确的单元格。
                _basicBody.SetColumnSpan(_nameLabel,1);
                _basicBody.SetColumnSpan(_nameBox,1);
                _basicBody.SetCellPosition(_nameLabel,new TableLayoutPanelCellPosition(0,0));
                _basicBody.SetCellPosition(_nameBox,new TableLayoutPanelCellPosition(1,0));
                _basicBody.SetCellPosition(_showBox,new TableLayoutPanelCellPosition(0,1));
                _basicBody.SetCellPosition(_simulateBox,new TableLayoutPanelCellPosition(1,1));
                // 2、名称编辑区占较宽一列，原有最小宽度计算继续保护完整选项。
                _basicBody.ColumnStyles[0].Width=35;
                _basicBody.ColumnStyles[1].Width=65;
                _basicBody.RowCount=2;
                _basicBody.RowStyles.Clear();
                _basicBody.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
                _basicBody.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
                _basicBody.Padding=new Padding(8,4,8,4);
                _nameBox.Margin=new Padding(0,2,0,3);
                _basicCard.HeaderHeight=28;
            }
            finally{_basicBody.ResumeLayout(true);}
            // 3、沿用原折叠高度、固定底部操作区及外层滚动测量。
            UpdateBasicContentLayout();
        }

        /// <summary>当前是否使用普通工程连续属性布局。</summary>
        [Browsable(false)]
        public bool UsesStackedOfflineLayout => _stackedOfflineLayout;

        /// <summary>内容尺寸变化只刷新布局，不产生对象编辑。</summary>
        private void OnStackContentSizeChanged(object sender, EventArgs e)
        {
            UpdateStackedLayout();
        }

        /// <summary>释放连续布局拥有的事件；控件由原属性栏负责释放。</summary>
        private void DetachStackedLayout()
        {
            if (!_stackedOfflineLayout) return;
            _position.SizeChanged -= OnStackContentSizeChanged;
            _basicCard.SizeChanged -= OnStackContentSizeChanged;
            _basicCard.CollapsedChanged -= OnStackContentSizeChanged;
            _specificBody.SizeChanged -= OnStackContentSizeChanged;
            _arcProperties.SizeChanged -= OnSpecificEditorSizeChanged;
            if(_positionSection!=null)_positionSection.CollapsedChanged-=OnStackContentSizeChanged;
            if(_transformSection!=null)_transformSection.CollapsedChanged-=OnStackContentSizeChanged;
            if(_specificSection!=null)_specificSection.CollapsedChanged-=OnStackContentSizeChanged;
        }

        /// <summary>按当前对象能力和原控件实际高度分配连续属性区域。</summary>
        private void UpdateStackedLayout()
        {
            if (!_stackedOfflineLayout || _positionSection==null || _transformSection==null ||
                _specificSection==null || _updatingStackLayout || IsDisposed || Disposing) return;
            _updatingStackLayout = true;
            try
            {
                // 1、能力来自对象描述，不使用隐藏父级传递的 Visible 判断。
                bool position = _profile != null && _profile.Has(ObjectPropertySections.PositionAndSize);
                bool specific = _profile != null && _profile.Has(ObjectPropertySections.Specific);
                bool basic = _profile != null && _profile.Has(ObjectPropertySections.Basic);
                // 展开自然高度持续跟随编辑器，折叠时正文不占外层滚动范围。
                int[] heights = {
                    position ? MeasureStackSection(_positionSection,_position.Height) : 0,
                    position ? MeasureStackSection(_transformSection,38) : 0,
                    specific ? MeasureStackSection(_specificSection,_specificBody.Height)+_specificCancel.Height : 0,
                    basic ? _basicCard.Height + (_offlineBasicEditing ? _basicActions.Height : 0) : 0
                };
                // 2、外层负责连续纵向滚动；原有内层视口保留字段宽度保护。
                _stackBody.SuspendLayout();
                try
                {
                    _stackPosition.Visible = position;
                    _stackTransform.Visible = position;
                    _stackSpecific.Visible = specific;
                    _stackBasic.Visible = basic;
                    int total = 0;
                    for (int i = 0; i < heights.Length; i++)
                    {
                        _stackBody.RowStyles[i].Height = heights[i];
                        total += heights[i];
                    }
                    _specificSection.Title = (_profile == null ? string.Empty : _profile.TypeCaption) + "属性";
                    // 外层统一容纳展开区最小宽度；折叠后仅保留标题和仍可用的操作行宽度。
                    // 窄窗口用公共横向滚动，不挤压输入框或在折叠区保留无意义的横向范围。
                    int positionWidth=position?(_positionSection.Collapsed?200:
                        _position.MinimumSize.Width+_positionSection.Padding.Horizontal):0;
                    int transformWidth=position?200:0;
                    int specificWidth=specific?(_specificSection.Collapsed?200:
                        Math.Max(200,_specificBody.MinimumSize.Width+_specificSection.Padding.Horizontal)):0;
                    int basicWidth=basic?(_basicCard.Collapsed?200:_basicCard.MinimumSize.Width):0;
                    int minimum=Math.Max(Math.Max(positionWidth,transformWidth),Math.Max(specificWidth,basicWidth));
                    _stackBody.MinimumSize = new System.Drawing.Size(minimum, 0);
                    _stackBody.Height = Math.Max(1, total);
                }
                finally { _stackBody.ResumeLayout(true); }
                _stackScrollHost?.UpdateScroll();
            }
            finally { _updatingStackLayout = false; }
        }

        /// <summary>
        /// 当前对象的属性能力。为 null 表示没有选中对象，不显示任何页签。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ObjectPropertyProfile Profile
        {
            get
            {
                return _profile;
            }
            set
            {
                // 1、能力描述没有换就不用重排。
                if (ReferenceEquals(_profile, value))
                {
                    return;
                }

                // 2、记下新能力，按它重排页签。
                _profile = value;
                ApplyProfile();

                // 3、通知外面，方便它按新能力装入各面板的数据。
                if (ProfileChanged != null)
                {
                    ProfileChanged(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// 对象名称，保存在「属性」页签的输入框里；存在 Profile 时同步显示在顶部。
        /// 空选择时标题始终显示「未选择对象」，不以暂存名称推断选择身份。
        /// 代码赋值不触发 <see cref="BasicInfoChanged"/>。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ObjectName
        {
            get
            {
                return _nameBox.Text;
            }
            set
            {
                _updating = true;
                try
                {
                    _nameBox.Text = value ?? string.Empty;
                    UpdateHeaderTitle();
                }
                finally
                {
                    _updating = false;
                }
            }
        }

        /// <summary>
        /// 对象是否显示。代码赋值不触发 <see cref="BasicInfoChanged"/>。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ShowObject
        {
            get
            {
                return _showBox.Checked;
            }
            set
            {
                _updating = true;
                try
                {
                    _showBox.Checked = value;
                }
                finally
                {
                    _updating = false;
                }
            }
        }

        /// <summary>
        /// 对象是否参与模拟演示。代码赋值不触发 <see cref="BasicInfoChanged"/>。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ParticipateInSimulation
        {
            get
            {
                return _simulateBox.Checked;
            }
            set
            {
                _updating = true;
                try
                {
                    _simulateBox.Checked = value;
                }
                finally
                {
                    _updating = false;
                }
            }
        }

        /// <summary>
        /// 位置与尺寸面板（「变换」页签）。数据和事件直接用它自己的。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public PositionAndDimensionsControl PositionPanel
        {
            get { return _position; }
        }

        /// <summary>
        /// 填充面板（「对象处理」页签）。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public HatchControl HatchPanel
        {
            get { return _hatch; }
        }

        /// <summary>
        /// 曲面投影面板（「曲面贴合」页签）。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ProjectionWrapControl ProjectionPanel
        {
            get { return _projection; }
        }

        /// <summary>
        /// 对象能力换了，页签已经重新组装。
        /// </summary>
        [Category("行为")]
        public event EventHandler ProfileChanged;

        /// <summary>
        /// 用户改了对象名称、显示或参与模拟演示。代码赋值不触发。
        /// </summary>
        [Category("行为")]
        public event EventHandler BasicInfoChanged;

        /// <summary>
        /// 某个页签当前是否显示。
        /// </summary>
        public bool IsShown(ObjectPropertySections section)
        {
            TabPage page = PageOf(section);
            return page != null && _tabControl.TabPages.Contains(page);
        }

        /// <summary>
        /// 切到某个页签。该页签没有显示时什么都不做，返回 false。
        /// </summary>
        public bool SelectSection(ObjectPropertySections section)
        {
            if (!IsShown(section))
            {
                return false;
            }

            _tabControl.SelectedTab = PageOf(section);
            if (_stackedOfflineLayout)
            {
                _stackSelected = section;
                // 原 SelectSection 接口在连续布局中定位分组，而非隐藏其他分组。
                Control target = section == ObjectPropertySections.PositionAndSize ? _stackPosition :
                    section == ObjectPropertySections.Specific ? _stackSpecific :
                    section == ObjectPropertySections.Basic ? _stackBasic : null;
                // 显式定位某分组时先展开，使定位不会停留在不可编辑的标题上。
                if(section==ObjectPropertySections.PositionAndSize)_positionSection.Collapsed=false;
                else if(section==ObjectPropertySections.Specific)_specificSection.Collapsed=false;
                else if(section==ObjectPropertySections.Basic)_basicCard.Collapsed=false;
                if (target != null) _stackScrollHost?.ScrollToContentChild(target);
            }
            return true;
        }

        /// <summary>
        /// 当前选中的页签。没有页签时为 None。
        /// </summary>
        [Browsable(false)]
        public ObjectPropertySections SelectedSection
        {
            get
            {
                if (_stackedOfflineLayout) return _stackSelected;
                foreach (KeyValuePair<ObjectPropertySections, TabPage> pair in _sectionTabs)
                {
                    if (ReferenceEquals(pair.Value, _tabControl.SelectedTab))
                    {
                        return pair.Key;
                    }
                }

                return ObjectPropertySections.None;
            }
        }

        /// <summary>离线基本信息提交请求。</summary>
        public event EventHandler BasicApplyRequested;

        /// <summary>离线基本信息取消请求。</summary>
        public event EventHandler BasicCancelRequested;

        /// <summary>切换通用离线绑定模式，旧绑定保持原有布局。</summary>
        /// <param name="enabled">是否启用显式基本信息编辑。</param>
        public void ConfigureOfflineBasicEditing(bool enabled)
        {
            // 1、只切换显式编辑模式所需的原有操作；旧模式不占用空白底栏。
            _offlineBasicEditing = enabled;
            _basicActions.Visible = enabled;
            _basicApplyButton.Visible = enabled;
            _basicCancelButton.Visible = enabled;
            _simulateBox.Enabled = !enabled;
            // 2、操作区已经与正文分离，不再按模式改写正文行数或折叠状态。
            UpdateBasicContentLayout();
        }

        /// <summary>按真实正文行、公共控件首选宽度和边距同步基本信息滚动尺寸。</summary>
        private void UpdateBasicContentLayout()
        {
            if (IsDisposed || Disposing || _basicCard == null || _basicBody == null) return;

            // 1、两列复选框以较宽项为基准，防止窄侧栏截断标签；只扩大内容，
            //    不扩大整个属性面板，公共滚动宿主负责超出视口的部分。
            int optionWidth = Math.Max(
                _showBox.GetPreferredSize(System.Drawing.Size.Empty).Width + _showBox.Margin.Horizontal,
                _simulateBox.GetPreferredSize(System.Drawing.Size.Empty).Width + _simulateBox.Margin.Horizontal);
            // 紧凑模式左列较窄，分别按实际列占比计算文字所需宽度。
            int contentWidth=2*optionWidth;
            if(_stackedOfflineLayout)
            {
                int left=Math.Max(_nameLabel.GetPreferredSize(System.Drawing.Size.Empty).Width,
                    _showBox.GetPreferredSize(System.Drawing.Size.Empty).Width+_showBox.Margin.Horizontal);
                int right=Math.Max(120,_simulateBox.GetPreferredSize(System.Drawing.Size.Empty).Width+_simulateBox.Margin.Horizontal);
                contentWidth=(int)Math.Ceiling(Math.Max(left/0.35,right/0.65));
            }
            int minimumWidth = Math.Max(260, contentWidth + _basicBody.Padding.Horizontal +
                _basicCard.Padding.Horizontal + _basicCard.ContentPanel.Padding.Horizontal);
            var minimum = new System.Drawing.Size(minimumWidth, 0);
            if (_basicCard.MinimumSize != minimum) _basicCard.MinimumSize = minimum;

            // 2、由实际固定行高得到展开所需高度，不把固定操作栏计入卡片。
            int height = _basicCard.HeaderHeight + _basicCard.Padding.Vertical +
                _basicCard.ContentPanel.Padding.Vertical + _basicBody.Padding.Vertical;
            foreach (RowStyle style in _basicBody.RowStyles)
                if (style.SizeType == SizeType.Absolute) height += (int)Math.Ceiling(style.Height);
            _basicCard.ExpandedHeight = height;
            _basicScrollHost?.UpdateScroll();
            UpdateStackedLayout();
        }

        /// <summary>复用现有矩形圆角控件。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public RectangleCornersControl RectangleCornersPanel => _rectangleCorners;

        /// <summary>圆与椭圆的角度属性控件。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ArcPropertiesControl ArcPanel => _arcProperties;

        /// <summary>取消当前专属属性页的未提交输入。</summary>
        public event EventHandler SpecificCancelRequested;

        /// <summary>已登记的专属编辑器能力；尺寸变化不从隐藏父级推断选择。</summary>
        private bool[] _activeSpecific=new bool[6];
        private bool _updatingSpecificLayout;

        /// <summary>仅在角度编辑器实际参与显示时，按当前能力重新测量专属区。</summary>
        private void OnSpecificEditorSizeChanged(object sender,EventArgs e)
        {
            if(IsDisposed||Disposing||!_activeSpecific[1])return;
            UpdateSpecificContentLayout();
        }

        /// <summary>切换实际专属编辑控件，不根据继承 Visible 状态判断模型能力。</summary>
        /// <param name="rectangle">是否显示矩形圆角。</param>
        /// <param name="arc">是否显示角度属性。</param>
        public void ConfigureSpecificEditing(bool rectangle, bool arc, bool primitive = false, bool text = false, bool barcode = false, bool image = false)
        {
            // 1、明确使用调用方传入的能力状态，不读取隐藏页签继承得到的 Visible。
            //    原编辑器实例和已有事件连接保持不变。
            _activeSpecific=new[]{rectangle,arc,primitive,text,barcode,image};
            UpdateSpecificContentLayout();
        }

        /// <summary>按登记的能力和当前自然高度测量，避免圆与椭圆切换残留空白。</summary>
        private void UpdateSpecificContentLayout()
        {
            if(_updatingSpecificLayout)return;
            _updatingSpecificLayout=true;
            var editors = new Control[] { _rectangleCorners, _arcProperties, _primitiveDetails,
                _textProperties, _barcodeProperties, _imageProperties };
            var active=_activeSpecific;
            _specificBody.SuspendLayout();
            try
            {
                int height = _specificBody.Padding.Vertical;
                int minWidth = 0;
                for (int i = 0; i < editors.Length; i++)
                {
                    editors[i].Visible = active[i];
                    if (!active[i]) continue;
                    height += editors[i].Height;
                    minWidth = Math.Max(minWidth, editors[i].MinimumSize.Width);
                }

                // 2、内容高度仅包含启用编辑器，切换至较短内容时范围自动收缩。
                //    最小宽度采用原编辑器声明值；不臆造或修改其内部字段布局。
                _specificBody.MinimumSize = new System.Drawing.Size(minWidth, 0);
                _specificBody.Height = Math.Max(1, height);
                _specificCancel.Enabled = Array.Exists(active,value=>value);
            }
            finally
            {
                _specificBody.ResumeLayout(true);
                _updatingSpecificLayout=false;
            }

            // 3、隐藏页签不会强制显示；再次进入时宿主按当前内容重新同步。
            _specificScrollHost?.UpdateScroll();
            UpdateStackedLayout();
        }

        /// <summary>直线、曲线、多边形及螺旋线专属属性表。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public PrimitiveDetailsControl PrimitiveDetailsPanel => _primitiveDetails;

        /// <summary>统一文字专属属性编辑器。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TextPropertiesControl TextPanel => _textProperties;

        /// <summary>统一条码专属属性编辑器。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public BarcodePropertiesControl BarcodePanel => _barcodeProperties;

        /// <summary>统一图片专属属性编辑器。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImagePropertiesControl ImagePanel => _imageProperties;

        /// <summary>确保旧绑定器与统一绑定器不会同时订阅一个属性栏。</summary>
        internal void AcquireBinding(object owner)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(ObjectPropertiesPanel));
            if (_bindingOwner != null) throw new InvalidOperationException("属性栏已经存在绑定器。");
            _bindingOwner = owner;
        }

        /// <summary>只允许所属绑定器释放独占资格。</summary>
        internal void ReleaseBinding(object owner)
        {
            if (ReferenceEquals(_bindingOwner, owner)) _bindingOwner = null;
        }

        /// <summary>显示非阻塞离线编辑错误；空文本隐藏状态区。</summary>
        internal void SetOfflineStatus(string message)
        {
            if (IsDisposed) return;
            _offlineStatus.Text = message ?? string.Empty;
            _offlineStatus.Visible = !string.IsNullOrEmpty(message);
        }

        private TabPage PageOf(ObjectPropertySections section)
        {
            foreach (KeyValuePair<ObjectPropertySections, TabPage> pair in _sectionTabs)
            {
                if (pair.Key == section)
                {
                    return pair.Value;
                }
            }

            return null;
        }

        /// <summary>
        /// 运行时按当前能力组装页签。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!DesignMode)
            {
                ApplyProfile();
            }
        }

        /// <summary>
        /// 按能力重排页签、更新类型标签，并把「有无尺寸」交给位置与尺寸面板。
        /// </summary>
        private void ApplyProfile()
        {
            // 设计页面保留全部页签，只在运行时按能力取舍。
            if (DesignMode)
            {
                return;
            }

            ObjectPropertyProfile profile = _profile;
            TabPage previous = _tabControl.SelectedTab;

            // 1、页签：先全部拿掉，再按固定顺序放回有的。
            _tabControl.SuspendLayout();
            try
            {
                _tabControl.TabPages.Clear();
                if (profile != null)
                {
                    foreach (KeyValuePair<ObjectPropertySections, TabPage> pair in _sectionTabs)
                    {
                        if (profile.Has(pair.Key))
                        {
                            _tabControl.TabPages.Add(pair.Value);
                        }
                    }
                }

                // 2、原来选中的页签还在就保持，否则回到第一个。
                if (previous != null && _tabControl.TabPages.Contains(previous))
                {
                    _tabControl.SelectedTab = previous;
                }
                else if (_tabControl.TabPages.Count > 0)
                {
                    _tabControl.SelectedIndex = 0;
                }
            }
            finally
            {
                _tabControl.ResumeLayout(true);
            }

            // 3、依据正式能力切换空状态，不能以输入框中的暂存名称判断选择。
            _tabControl.Visible = profile != null && !_stackedOfflineLayout;
            _stackViewport.Visible = profile != null && _stackedOfflineLayout;
            _emptyState.Visible = profile == null;
            if (profile == null) _emptyState.BringToFront();
            else if (_stackedOfflineLayout) _stackViewport.BringToFront();

            // 4、类型标签。没有对象或没有类型文字时不显示。
            string caption = profile == null ? string.Empty : profile.TypeCaption;
            _typeBadge.Text = caption;
            _typeBadge.Visible = caption.Length > 0;
            UpdateHeaderTitle();

            // 5、位置与尺寸面板知道对象有没有尺寸。
            if (profile != null)
            {
                _position.HasSize = profile.HasSize;
            }
            if (_stackedOfflineLayout)
            {
                // 对象能力变化后从位置区开始，后续调用可定位其他分组。
                _stackSelected = profile == null ? ObjectPropertySections.None :
                    profile.Has(ObjectPropertySections.PositionAndSize) ? ObjectPropertySections.PositionAndSize : ObjectPropertySections.Basic;
                // 折叠属于当前侧栏的显示状态；清空选择后恢复默认展开，不写入对象或工程。
                if(profile==null&&_positionSection!=null)
                {
                    _positionSection.Collapsed=false;
                    _transformSection.Collapsed=false;
                    _specificSection.Collapsed=false;
                    _basicCard.Collapsed=false;
                }
                UpdateStackedLayout();
                if (profile != null) _stackScrollHost?.ScrollToContentChild(_stackPosition);
            }
        }

        /// <summary>同步属性栏显示标题；空选择提示不写回真实对象名称。</summary>
        private void UpdateHeaderTitle()
        {
            // 未选择对象时只展示提示，不使用设计器示例名称。
            // 选中对象后保留完整名称文字，标题自身负责省略显示；实际输入值不截断。
            _title.Text = _profile == null ? "未选择对象" : _nameBox.Text;
            _title.AccessibleName = _title.Text;
        }

        /// <summary>响应基本信息输入变化，程序化加载不通知外部编辑事件。</summary>
        /// <param name="sender">触发变化的控件。</param>
        /// <param name="e">事件参数。</param>
        private void OnBasicInfoEdited(object sender, EventArgs e)
        {
            if (_updating)
            {
                return;
            }

            // 名称改了，只更新显示标题，不修改属性输入内容。
            UpdateHeaderTitle();

            if (BasicInfoChanged != null)
            {
                BasicInfoChanged(this, EventArgs.Empty);
            }
        }
    }
}
