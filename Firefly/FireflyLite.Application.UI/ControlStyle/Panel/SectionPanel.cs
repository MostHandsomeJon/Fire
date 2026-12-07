using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle.Panel
{
    /// <summary>
    /// 通用分区容器：标题栏（可选图标 + 标题）+ 内容区。
    /// 只负责外观与承载；图标种类用 IconKind 在设计器里下拉选择。
    /// 拖到本控件上的子控件会进内容区，不会压在标题下面看不见。
    /// </summary>
    [Designer(typeof(SectionPanelDesigner))]
    public partial class SectionPanel : UserControl
    {
        private Color _borderColor = FireflyTheme.Border;
        private int _headerHeight = 36;
        private bool _fittingRoot;
        private SectionIconKind _iconKind = SectionIconKind.File;
        private Color _iconColor = FireflyTheme.MutedText;
        private int _iconSize = 16;
        private bool _collapsible;
        private bool _collapsed;
        private int _expandedHeight = 200;

        /// <summary>建立原有设计器骨架和可选折叠入口。</summary>
        public SectionPanel()
        {
            InitializeComponent();
            _iconHost.Paint += PaintCameraIcon;
            ApplyBorder();
            ApplyIconKind();
            ApplyIconAppearance();
            _toggle.Click += (sender, args) => Collapsed = !Collapsed;
            RefreshCollapseAppearance();
        }

        /// <summary>
        /// 外框只保留内部骨架；业务控件进 ContentPanel。
        /// </summary>
        protected override Control.ControlCollection CreateControlsInstance()
        {
            return new SectionControlCollection(this);
        }

        /// <summary>
        /// 标题文字。
        /// </summary>
        [Category("分区")]
        [Description("标题栏显示的文字。")]
        [DefaultValue("标题")]
        public string Title
        {
            get { return _titleLabel.Text; }
            set { _titleLabel.Text = value ?? string.Empty; RefreshCollapseAppearance(); }
        }

        /// <summary>
        /// 仅标题文字的字体。不要用控件 Font 冒充标题字号，否则会带着整块布局一起缩放。
        /// </summary>
        [Category("分区")]
        [Description("标题栏文字字体。")]
        public Font TitleFont
        {
            get { return _titleLabel.Font; }
            set
            {
                if (value == null)
                    return;
                _titleLabel.Font = value;
            }
        }

        /// <summary>
        /// 标题左侧图标种类。设计器里下拉选择，例如工程用 File、设备控制用 Settings。
        /// </summary>
        [Category("分区")]
        [Description("标题栏图标：None / File / Settings。")]
        [DefaultValue(SectionIconKind.File)]
        public SectionIconKind IconKind
        {
            get { return _iconKind; }
            set
            {
                if (_iconKind == value)
                    return;
                _iconKind = value;
                ApplyIconKind();
            }
        }

        /// <summary>
        /// 标题图标颜色。
        /// </summary>
        [Category("分区")]
        [Description("标题左侧图标的线条颜色。")]
        public Color IconColor
        {
            get { return _iconColor; }
            set
            {
                _iconColor = value;
                ApplyIconAppearance();
            }
        }

        /// <summary>
        /// 标题图标边长。
        /// </summary>
        [Category("分区")]
        [Description("标题左侧图标尺寸。")]
        [DefaultValue(16)]
        public int IconSize
        {
            get { return _iconSize; }
            set
            {
                int next = value < 12 ? 12 : value;
                if (_iconSize == next)
                    return;
                _iconSize = next;
                ApplyIconAppearance();
                UpdateIconColumnWidth();
            }
        }

        /// <summary>
        /// 标题区域高度。
        /// </summary>
        [Category("分区")]
        [Description("标题区域高度（像素）。")]
        [DefaultValue(36)]
        public int HeaderHeight
        {
            get { return _headerHeight; }
            set
            {
                int next = value == 0 ? 0 : System.Math.Max(24, value);
                if (_headerHeight == next)
                    return;
                _headerHeight = next;
                if (_headerPanel != null)
                {
                    _headerPanel.Visible = next > 0;
                    _headerPanel.Height = next;
                }
                if (_collapsed) Height = CollapsedHeight;
                RefreshCollapseAppearance();
                PerformLayout();
            }
        }

        /// <summary>
        /// 内容区域内边距。
        /// </summary>
        [Category("分区")]
        [Description("内容区域的内边距。")]
        public Padding ContentPadding
        {
            get { return _contentPanel.Padding; }
            set { _contentPanel.Padding = value; }
        }

        /// <summary>
        /// 标题区域背景色。
        /// </summary>
        [Category("分区")]
        [Description("标题区域背景色。")]
        public Color HeaderBackColor
        {
            get { return _headerPanel.BackColor; }
            set
            {
                _headerPanel.BackColor = value;
                _headerLayout.BackColor = value;
            }
        }

        /// <summary>
        /// 内容区域背景色。
        /// </summary>
        [Category("分区")]
        [Description("内容区域背景色。")]
        public Color ContentBackColor
        {
            get { return _contentPanel.BackColor; }
            set { _contentPanel.BackColor = value; }
        }

        /// <summary>
        /// 外边框颜色。
        /// </summary>
        [Category("分区")]
        [Description("面板外边框颜色。")]
        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                ApplyBorder();
            }
        }

        /// <summary>
        /// 内容承载容器。设计器拖控件时也会落到这里。
        /// </summary>
        [Category("分区")]
        [Description("内容承载容器，可放入任意控件。")]
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public System.Windows.Forms.Panel ContentPanel
        {
            get
            {
                return _contentPanel;
            }
        }

        /// <summary>允许标题栏折叠。默认关闭，兼容原有固定分区；适用于 Top 或 None 停靠。</summary>
        [Category("分区")]
        [DefaultValue(false)]
        public bool Collapsible
        {
            get { return _collapsible; }
            set
            {
                if (_collapsible == value) return;
                _collapsible = value;
                if (!value && _collapsed) Collapsed = false;
                RefreshCollapseAppearance();
            }
        }

        /// <summary>运行时折叠状态，不序列化到设计器；折叠不移除或释放内容控件。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Collapsed
        {
            get { return _collapsed; }
            set
            {
                if (_collapsed == value || (value && (!_collapsible || HeaderHeight == 0))) return;
                if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;
                // 1、记录展开高度；状态先于高度和可见性更新，供滚动宿主同步测量。
                if (value) _expandedHeight = Math.Max(CollapsedHeight, Height);
                _collapsed = value;
                SuspendLayout();
                try
                {
                    _contentPanel.Visible = !value;
                    Height = value ? CollapsedHeight : Math.Max(CollapsedHeight, _expandedHeight);
                    RefreshCollapseAppearance();
                }
                finally { ResumeLayout(true); }
                // 2、仅发布视觉状态变化，不调用任何属性提交或取消事件。
                CollapsedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>展开时所需总高度，折叠时更新此值不展开内容。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ExpandedHeight
        {
            get { return _collapsed ? _expandedHeight : Height; }
            set
            {
                _expandedHeight = Math.Max(CollapsedHeight, value);
                if (!_collapsed) Height = _expandedHeight;
            }
        }

        /// <summary>折叠后的标题和边框高度。</summary>
        private int CollapsedHeight => HeaderHeight + Padding.Vertical;

        /// <summary>展开或折叠完成后通知纯显示宿主。</summary>
        public event EventHandler CollapsedChanged;

        /// <summary>复用内部标题供同程序集宿主提供完整文字提示，不创建第二个标题。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal Label TitleLabel => _titleLabel;

        /// <summary>同步折叠按钮、可访问名称及列宽；未启用时不占用标题空间。</summary>
        private void RefreshCollapseAppearance()
        {
            if (_toggle == null || _headerLayout == null) return;
            bool show = _collapsible && HeaderHeight > 0;
            _toggle.Visible = show;
            _toggle.TabStop = show;
            _toggle.Text = _collapsed ? "▸" : "▾";
            _toggle.AccessibleName = (_collapsed ? "展开 " : "折叠 ") + Title;
            _headerLayout.ColumnStyles[2].Width = show ? Math.Max(28, HeaderHeight - 4) : 0;
        }

        /// <summary>应用公共外框颜色。</summary>
        private void ApplyBorder()
        {
            BackColor = _borderColor;
            Padding = new Padding(1);
        }

        /// <summary>绘制已有相机分类图标，保持原有图形语义。</summary>
        private void PaintCameraIcon(object sender, PaintEventArgs e)
        {
            if (_iconKind != SectionIconKind.Camera) return;
            var state = e.Graphics.Save();
            e.Graphics.TranslateTransform((_iconHost.ClientSize.Width - _iconSize) / 2f,
                (_iconHost.ClientSize.Height - _iconSize) / 2f);
            e.Graphics.ScaleTransform(_iconSize / 24f, _iconSize / 24f);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var pen = new Pen(_iconColor, 1.6f))
            {
                e.Graphics.DrawPolygon(pen, new[] { new Point(2, 7), new Point(7, 7),
                    new Point(9, 4), new Point(15, 4), new Point(17, 7), new Point(22, 7),
                    new Point(22, 20), new Point(2, 20) });
                e.Graphics.DrawEllipse(pen, 8, 9, 8, 8);
            }
            e.Graphics.Restore(state);
        }

        /// <summary>切换已有标题分类图标及对应列宽。</summary>
        private void ApplyIconKind()
        {
            bool show = _iconKind != SectionIconKind.None;
            _iconHost.Visible = show;
            _fileIcon.Visible = _iconKind == SectionIconKind.File;
            _iconHost.Invalidate();
            _settingsIcon.Visible = _iconKind == SectionIconKind.Settings;
            UpdateIconColumnWidth();
        }

        /// <summary>同步原有图标尺寸与颜色。</summary>
        private void ApplyIconAppearance()
        {
            Size size = new Size(_iconSize, _iconSize);
            _fileIcon.Size = size;
            _fileIcon.IconColor = _iconColor;
            _settingsIcon.Size = size;
            _iconHost.Invalidate();
            _settingsIcon.IconColor = _iconColor;
        }

        /// <summary>计算原有标题图标列占位。</summary>
        private void UpdateIconColumnWidth()
        {
            if (_iconKind == SectionIconKind.None)
            {
                _headerLayout.ColumnStyles[0].Width = 0F;
                return;
            }

            float col = _iconSize + 12;
            if (col < 28F)
                col = 28F;
            _headerLayout.ColumnStyles[0].Width = col;
        }

        /// <summary>
        /// 外框被拉大时，内部表格必须跟到客户区。
        /// 只靠设计器里的固定 Size，嵌进主界面后内容区会停在约 320×200 的左上角。
        /// </summary>
        public override System.Drawing.Size GetPreferredSize(System.Drawing.Size proposedSize)
        {
            if (_collapsed)
                return new Size(proposedSize.Width > 0 ? proposedSize.Width : Width, CollapsedHeight);
            if (!AutoSize || _contentPanel == null)
                return base.GetPreferredSize(proposedSize);

            int width = System.Math.Max(1, proposedSize.Width - Padding.Horizontal);
            var content = _contentPanel.GetPreferredSize(new System.Drawing.Size(width, 0));
            return new System.Drawing.Size(content.Width + Padding.Horizontal,
                HeaderHeight + content.Height + Padding.Vertical);
        }

        /// <summary>同步内部骨架与客户区，不移动内容中的业务控件。</summary>
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (!_fittingRoot && _rootLayout != null)
            {
                Rectangle area = DisplayRectangle;
                if (_rootLayout.Bounds != area)
                {
                    _fittingRoot = true;
                    try
                    {
                        _rootLayout.SetBounds(area.X, area.Y, area.Width, area.Height);
                        _rootLayout.PerformLayout();
                    }
                    finally
                    {
                        _fittingRoot = false;
                    }
                }
            }
            CenterIcons();
        }

        /// <summary>
        /// 标题 Label 用 MiddleLeft 垂直居中；图标若停在 (0,0) 会明显偏上。
        /// 必须在 OnLayout 里居中：构造/属性赋值时 _iconHost 往往还未完成布局（高度为 0），
        /// 设计器里只靠 Resize 也容易错过，导致图标一直贴顶。
        /// </summary>
        private void CenterIcons()
        {
            if (_iconHost == null)
                return;

            int hostW = _iconHost.ClientSize.Width;
            int hostH = _iconHost.ClientSize.Height;
            if (hostW <= 0 || hostH <= 0)
                return;

            CenterIcon(_fileIcon, hostW, hostH);
            CenterIcon(_settingsIcon, hostW, hostH);
        }

        /// <summary>在标题图标承载区居中定位。</summary>
        private static void CenterIcon(Control icon, int hostW, int hostH)
        {
            if (icon == null)
                return;

            int x = (hostW - icon.Width) / 2;
            int y = (hostH - icon.Height) / 2;
            if (x < 0) x = 0;
            if (y < 0) y = 0;
            if (icon.Left != x || icon.Top != y)
                icon.Location = new Point(x, y);
        }

        /// <summary>
        /// 把业务子控件转到内容区；仅保留 _rootLayout 在外框。
        /// </summary>
        private sealed class SectionControlCollection : Control.ControlCollection
        {
            private readonly SectionPanel _owner;

            public SectionControlCollection(SectionPanel owner)
                : base(owner)
            {
                _owner = owner;
            }

            public override void Add(Control value)
            {
                if (value == null)
                {
                    return;
                }

                // InitializeComponent 会把骨架加到外框；其余一律进内容区。
                if (_owner._contentPanel == null || value == _owner._rootLayout)
                {
                    base.Add(value);
                    return;
                }

                _owner._contentPanel.Controls.Add(value);
            }

            public override void Remove(Control value)
            {
                if (value == null)
                {
                    return;
                }

                if (value == _owner._rootLayout)
                {
                    base.Remove(value);
                    return;
                }

                if (_owner._contentPanel != null && _owner._contentPanel.Controls.Contains(value))
                {
                    _owner._contentPanel.Controls.Remove(value);
                    return;
                }

                base.Remove(value);
            }

            public override void Clear()
            {
                if (_owner._contentPanel != null)
                {
                    _owner._contentPanel.Controls.Clear();
                }
            }
        }
    }
}
