using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 图标按钮外观类型。与图标来源无关。
    /// </summary>
    public enum IconButtonVariant
    {
        /// <summary>
        /// 次要操作：新建、保存、设置、拍照。
        /// </summary>
        Secondary = 0,

        /// <summary>
        /// 强调操作：连接设备、开始打标。
        /// </summary>
        Accent = 1,

        /// <summary>
        /// 危险操作：停止打标。
        /// </summary>
        Danger = 2
    }

    /// <summary>
    /// 图标和文字的排列方式。Horizontal 为图标在左、文字在右；Vertical 为图标在上、文字在下。
    /// </summary>
    public enum IconButtonLayout
    {
        /// <summary>
        /// 图标在左，文字在右。默认值，工具栏按钮用。
        /// </summary>
        Horizontal = 0,

        /// <summary>
        /// 图标在上，文字在下。图案选择按钮用。
        /// </summary>
        Vertical = 1
    }

    /// <summary>
    /// 带图标的深色工业风按钮。外观、交互与图标来源解耦。
    /// IconImage 用于位图；IconKind 用于少量内置矢量；Icon 用于注入任意 IButtonIcon。
    /// </summary>
    [DefaultEvent("Click")]
    [DefaultProperty("Text")]
    public class IconButton : Control
    {
        /// <summary>
        /// 鼠标是否在按钮上。用于切换悬停色。
        /// </summary>
        private bool _mouseOver;

        /// <summary>
        /// 鼠标左键是否按在按钮上。
        /// </summary>
        private bool _mousePressed;

        /// <summary>
        /// 空格或回车是否按住。用于按下态和松键触发 Click。
        /// </summary>
        private bool _keyPressed;

        /// <summary>
        /// 创建自绘按钮：双缓冲、可获得焦点，点击只在本类里触发一次。
        /// </summary>
        public IconButton()
        {
            // UserMouse：点击由本类在客户区内抬起时触发，避免系统再发一次 Click。
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable |
                     ControlStyles.UserMouse |
                     ControlStyles.SupportsTransparentBackColor, true);

            // 关闭基类的 StandardClick：点击已由 OnMouseUp 触发一次，否则基类抬起时会再发一次 Click，
            // 每次点击的处理都会执行两遍（比例锁因此表现为单击无效、双击才切换）。
            SetStyle(ControlStyles.StandardClick, false);

            BackColor = Color.Transparent;
            ForeColor = Color.FromArgb(232, 237, 248);
            // 使用共享主题字体，避免每个按钮分别持有一份 GDI 字体。
            Font = FireflyTheme.UiFont;
            Size = new Size(228, 54);
            MinimumSize = new Size(48, 32);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
        }

        private bool _compactTextWhenNarrow;

        /// <summary>可选紧凑绘制：窄于 100 逻辑像素时仅显示已有图标，原始 Text 始终保留。</summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(false)]
        public bool CompactTextWhenNarrow
        {
            get { return _compactTextWhenNarrow; }
            set
            {
                if (_compactTextWhenNarrow == value) return;
                _compactTextWhenNarrow = value;
                Invalidate();
            }
        }

        /// <summary>当前宽度是否允许绘制文字；无图标时不隐藏唯一的操作名称。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsIconTextVisible
        {
            get
            {
                return !_compactTextWhenNarrow || _icon == null ||
                    ClientSize.Width >= Math.Round(100 * DeviceDpi / 96d);
            }
        }

        #region 图标来源（三者互斥）

        /// <summary>
        /// 当前真正用来画的图标。Icon / IconImage / IconKind 都会写到这里。
        /// </summary>
        private IButtonIcon _icon;

        /// <summary>
        /// 自定义图标。设置后会清除 IconImage 和 IconKind。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IButtonIcon Icon
        {
            get
            {
                return _icon;
            }
            set
            {
                _icon = value;
                _iconImage = null;
                _iconKind = ButtonIconKind.None;
                Invalidate();
            }
        }

        /// <summary>
        /// PNG/JPG。生命周期由调用方管理。
        /// </summary>
        private Image _iconImage;

        /// <summary>
        /// 位图图标。设置后会清除 IconKind，并按 TintIconImage 包装成 BitmapButtonIcon。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [Description("PNG/JPG 位图图标。设置后会清除 Icon 和 IconKind。")]
        [DefaultValue(null)]
        public Image IconImage
        {
            get
            {
                return _iconImage;
            }
            set
            {
                _iconImage = value;
                _iconKind = ButtonIconKind.None;
                _icon = value == null ? null : new BitmapButtonIcon(value, _tintIconImage);
                Invalidate();
            }
        }

        /// <summary>
        /// 单色位图是否染成当前图标色。彩色图应为 false。
        /// </summary>
        private bool _tintIconImage = true;

        /// <summary>
        /// 是否将单色位图按当前图标颜色染色。彩色图片请设为 false。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(true)]
        public bool TintIconImage
        {
            get
            {
                return _tintIconImage;
            }
            set
            {
                if (_tintIconImage == value)
                {
                    return;
                }
                _tintIconImage = value;
                if (_iconImage != null)
                {
                    _icon = new BitmapButtonIcon(_iconImage, _tintIconImage);
                }
                Invalidate();
            }
        }

        /// <summary>
        /// 内置矢量种类。None 表示当前不是这条入口。
        /// </summary>
        private ButtonIconKind _iconKind;

        /// <summary>
        /// 内置矢量图标。设置后会清除 IconImage，并从 ButtonIcons 取绘制对象。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(ButtonIconKind.None)]
        public ButtonIconKind IconKind
        {
            get
            {
                return _iconKind;
            }
            set
            {
                _iconKind = value;
                _iconImage = null;
                _icon = ButtonIcons.FromKind(value);
                Invalidate();
            }
        }

        /// <summary>
        /// 旧属性名，等同于 IconImage。新代码不要用。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Obsolete("请使用 IconImage、IconKind 或 Icon。")]
        public Image ButtonIcon
        {
            get
            {
                return IconImage;
            }
            set
            {
                IconImage = value;
            }
        }

        /// <summary>
        /// 图标颜色。Empty 表示跟随当前文字色。
        /// </summary>
        private Color _iconColor = Color.Empty;

        /// <summary>
        /// 图标颜色。Color.Empty 表示跟随当前按钮文字颜色。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [Description("图标颜色。Color.Empty 表示跟随当前按钮文字颜色。")]
        [DefaultValue(typeof(Color), "Empty")]
        public Color IconColor
        {
            get
            {
                return _iconColor;
            }
            set
            {
                _iconColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 图标边长，最小 8。
        /// </summary>
        private int _iconSize = 18;

        /// <summary>
        /// 图标边长。小于 8 时按 8 处理。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(18)]
        public int IconSize
        {
            get
            {
                return _iconSize;
            }
            set
            {
                _iconSize = Math.Max(8, value);
                Invalidate();
            }
        }

        /// <summary>
        /// 图标与文字的间距。
        /// </summary>
        private int _iconTextGap = 10;

        /// <summary>
        /// 图标和文字之间的间距。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(10)]
        public int IconTextGap
        {
            get
            {
                return _iconTextGap;
            }
            set
            {
                _iconTextGap = Math.Max(0, value);
                Invalidate();
            }
        }

        /// <summary>
        /// 图标与文字的排列方式。默认横排，图标在左。
        /// </summary>
        private IconButtonLayout _iconLayout = IconButtonLayout.Horizontal;

        /// <summary>
        /// 图标与文字的排列方式。Vertical 时图标在上、文字在下，并在水平方向居中。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(IconButtonLayout.Horizontal)]
        public IconButtonLayout IconLayout
        {
            get
            {
                return _iconLayout;
            }
            set
            {
                _iconLayout = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 矢量图标描边宽度。
        /// </summary>
        private float _iconStrokeWidth = 1.5f;

        /// <summary>
        /// 矢量图标描边宽度。小于 1 时按 1 处理。
        /// </summary>
        [Category("图标按钮 - 图标")]
        [DefaultValue(1.5f)]
        public float IconStrokeWidth
        {
            get
            {
                return _iconStrokeWidth;
            }
            set
            {
                _iconStrokeWidth = Math.Max(1f, value);
                Invalidate();
            }
        }

        #endregion

        #region 外观

        /// <summary>
        /// Secondary / Accent / Danger。决定用哪一套颜色。
        /// </summary>
        private IconButtonVariant _variant = IconButtonVariant.Secondary;

        /// <summary>
        /// 按钮类型。只影响配色，不影响图标来源。
        /// </summary>
        [Category("图标按钮")]
        [DefaultValue(IconButtonVariant.Secondary)]
        public IconButtonVariant Variant
        {
            get
            {
                return _variant;
            }
            set
            {
                _variant = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 圆角半径。0 为直角。
        /// </summary>
        private int _cornerRadius = 4;

        /// <summary>
        /// 圆角半径。小于 0 时按 0 处理。
        /// </summary>
        [Category("图标按钮")]
        [DefaultValue(4)]
        public int CornerRadius
        {
            get
            {
                return _cornerRadius;
            }
            set
            {
                _cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        /// <summary>
        /// 边框线宽。0 表示不画边框。
        /// </summary>
        private float _borderThickness = 1f;

        /// <summary>
        /// 边框线宽。
        /// </summary>
        [Category("图标按钮")]
        [DefaultValue(1f)]
        public float BorderThickness
        {
            get
            {
                return _borderThickness;
            }
            set
            {
                _borderThickness = Math.Max(0f, value);
                Invalidate();
            }
        }

        /// <summary>
        /// 图标和文字在按钮内的对齐方式。
        /// </summary>
        private ContentAlignment _contentAlignment = ContentAlignment.MiddleCenter;

        /// <summary>
        /// 内容对齐。有图标时文字跟在图标右侧。
        /// </summary>
        [Category("图标按钮")]
        [DefaultValue(ContentAlignment.MiddleCenter)]
        public ContentAlignment ContentAlignment
        {
            get
            {
                return _contentAlignment;
            }
            set
            {
                _contentAlignment = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 文字颜色。Secondary 直接使用；Accent / Danger 用各自的文字色。
        /// </summary>
        [Category("图标按钮")]
        public Color TextColor
        {
            get
            {
                return ForeColor;
            }
            set
            {
                ForeColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 按钮文字。赋值后立即重绘。
        /// </summary>
        public override string Text
        {
            get
            {
                return base.Text;
            }
            set
            {
                base.Text = value;
                Invalidate();
            }
        }

        #endregion

        /// <summary>横向逻辑内边距，绘制时随 DPI 缩放并限制在客户区内。</summary>
        private int _horizontalContentPadding = 12;

        /// <summary>96 DPI 下左右内容留白；紧凑工具栏可独立设为较小值。</summary>
        [Category("图标按钮")]
        [DefaultValue(12)]
        public int HorizontalContentPadding
        {
            get { return _horizontalContentPadding; }
            set { _horizontalContentPadding = Math.Max(0, value); Invalidate(); }
        }

        /// <summary>纵向逻辑内边距。</summary>
        private int _verticalContentPadding = 6;

        /// <summary>96 DPI 下上下内容留白。</summary>
        [Category("图标按钮")]
        [DefaultValue(6)]
        public int VerticalContentPadding
        {
            get { return _verticalContentPadding; }
            set { _verticalContentPadding = Math.Max(0, value); Invalidate(); }
        }

        /// <summary>次要按钮的持久选中状态，由宿主决定，不自动切换业务状态。</summary>
        private bool _selected;

        /// <summary>次要按钮选中时显示主题选中色；不改变 Click 及其他类型语义。</summary>
        [Category("图标按钮")]
        [DefaultValue(false)]
        public bool Selected
        {
            get { return _selected; }
            set { if (_selected == value) return; _selected = value; Invalidate(); }
        }

        #region 颜色

        /// <summary>
        /// Secondary 常态背景。
        /// </summary>
        private Color _normalBackColor = Color.FromArgb(47, 52, 78);

        /// <summary>
        /// Secondary 常态背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color NormalBackColor
        {
            get
            {
                return _normalBackColor;
            }
            set
            {
                _normalBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Secondary 常态边框。
        /// </summary>
        private Color _normalBorderColor = Color.FromArgb(70, 72, 99);

        /// <summary>
        /// Secondary 常态边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color NormalBorderColor
        {
            get
            {
                return _normalBorderColor;
            }
            set
            {
                _normalBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Secondary 悬停背景。
        /// </summary>
        private Color _normalHoverBackColor = Color.FromArgb(55, 62, 91);

        /// <summary>
        /// Secondary 悬停背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color NormalHoverBackColor
        {
            get
            {
                return _normalHoverBackColor;
            }
            set
            {
                _normalHoverBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Secondary 悬停边框。
        /// </summary>
        private Color _normalHoverBorderColor = Color.FromArgb(112, 130, 166);

        /// <summary>
        /// Secondary 悬停边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color NormalHoverBorderColor
        {
            get
            {
                return _normalHoverBorderColor;
            }
            set
            {
                _normalHoverBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Secondary 按下背景。
        /// </summary>
        private Color _normalPressedBackColor = Color.FromArgb(37, 43, 66);

        /// <summary>
        /// Secondary 按下背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color NormalPressedBackColor
        {
            get
            {
                return _normalPressedBackColor;
            }
            set
            {
                _normalPressedBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Accent 常态背景。
        /// </summary>
        private Color _accentBackColor = Color.FromArgb(36, 71, 93);

        /// <summary>
        /// Accent 常态背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color AccentBackColor
        {
            get
            {
                return _accentBackColor;
            }
            set
            {
                _accentBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Accent 常态边框。
        /// </summary>
        private Color _accentBorderColor = Color.FromArgb(48, 111, 133);

        /// <summary>
        /// Accent 常态边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color AccentBorderColor
        {
            get
            {
                return _accentBorderColor;
            }
            set
            {
                _accentBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Accent 悬停背景。
        /// </summary>
        private Color _accentHoverBackColor = Color.FromArgb(43, 86, 111);

        /// <summary>
        /// Accent 悬停背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color AccentHoverBackColor
        {
            get
            {
                return _accentHoverBackColor;
            }
            set
            {
                _accentHoverBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Accent 悬停边框。
        /// </summary>
        private Color _accentHoverBorderColor = Color.FromArgb(73, 160, 184);

        /// <summary>
        /// Accent 悬停边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color AccentHoverBorderColor
        {
            get
            {
                return _accentHoverBorderColor;
            }
            set
            {
                _accentHoverBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Accent 按下背景。
        /// </summary>
        private Color _accentPressedBackColor = Color.FromArgb(28, 57, 76);

        /// <summary>
        /// Accent 按下背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color AccentPressedBackColor
        {
            get
            {
                return _accentPressedBackColor;
            }
            set
            {
                _accentPressedBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Danger 常态背景。
        /// </summary>
        private Color _dangerBackColor = Color.FromArgb(61, 48, 73);

        /// <summary>
        /// Danger 常态背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DangerBackColor
        {
            get
            {
                return _dangerBackColor;
            }
            set
            {
                _dangerBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Danger 常态边框。
        /// </summary>
        private Color _dangerBorderColor = Color.FromArgb(112, 73, 99);

        /// <summary>
        /// Danger 常态边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DangerBorderColor
        {
            get
            {
                return _dangerBorderColor;
            }
            set
            {
                _dangerBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Danger 悬停背景。
        /// </summary>
        private Color _dangerHoverBackColor = Color.FromArgb(77, 57, 83);

        /// <summary>
        /// Danger 悬停背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DangerHoverBackColor
        {
            get
            {
                return _dangerHoverBackColor;
            }
            set
            {
                _dangerHoverBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Danger 悬停边框。
        /// </summary>
        private Color _dangerHoverBorderColor = Color.FromArgb(157, 100, 132);

        /// <summary>
        /// Danger 悬停边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DangerHoverBorderColor
        {
            get
            {
                return _dangerHoverBorderColor;
            }
            set
            {
                _dangerHoverBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Danger 按下背景。
        /// </summary>
        private Color _dangerPressedBackColor = Color.FromArgb(49, 38, 59);

        /// <summary>
        /// Danger 按下背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DangerPressedBackColor
        {
            get
            {
                return _dangerPressedBackColor;
            }
            set
            {
                _dangerPressedBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Accent 文字色。
        /// </summary>
        private Color _accentTextColor = Color.FromArgb(125, 218, 241);

        /// <summary>
        /// Accent 文字色。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color AccentTextColor
        {
            get
            {
                return _accentTextColor;
            }
            set
            {
                _accentTextColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Danger 文字色。
        /// </summary>
        private Color _dangerTextColor = Color.FromArgb(239, 166, 181);

        /// <summary>
        /// Danger 文字色。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DangerTextColor
        {
            get
            {
                return _dangerTextColor;
            }
            set
            {
                _dangerTextColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 禁用背景。
        /// </summary>
        private Color _disabledBackColor = Color.FromArgb(43, 46, 66);

        /// <summary>
        /// 禁用背景。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DisabledBackColor
        {
            get
            {
                return _disabledBackColor;
            }
            set
            {
                _disabledBackColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 禁用边框。
        /// </summary>
        private Color _disabledBorderColor = Color.FromArgb(64, 67, 88);

        /// <summary>
        /// 禁用边框。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DisabledBorderColor
        {
            get
            {
                return _disabledBorderColor;
            }
            set
            {
                _disabledBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 禁用文字色。
        /// </summary>
        private Color _disabledTextColor = Color.FromArgb(119, 126, 150);

        /// <summary>
        /// 禁用文字色。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color DisabledTextColor
        {
            get
            {
                return _disabledTextColor;
            }
            set
            {
                _disabledTextColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 获得焦点时的边框色。
        /// </summary>
        private Color _focusBorderColor = Color.FromArgb(91, 181, 218);

        /// <summary>
        /// 获得焦点且显示焦点提示时使用的边框色。
        /// </summary>
        [Category("图标按钮 - 颜色")]
        public Color FocusBorderColor
        {
            get
            {
                return _focusBorderColor;
            }
            set
            {
                _focusBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// NormalBorderColor 的别名，方便按通用名称设置。
        /// </summary>
        [Browsable(false)]
        public Color BorderColor
        {
            get
            {
                return NormalBorderColor;
            }
            set
            {
                NormalBorderColor = value;
            }
        }

        /// <summary>
        /// NormalBackColor 的别名，方便按通用名称设置。
        /// </summary>
        [Browsable(false)]
        public Color ButtonBackColor
        {
            get
            {
                return NormalBackColor;
            }
            set
            {
                NormalBackColor = value;
            }
        }

        #endregion

        /// <summary>
        /// 画圆角背景、边框，再画图标和文字。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 1 || bounds.Height <= 1)
                return;

            // 1、保留原画布状态；右下收一像素，边框留在客户区内。
            bounds.Width -= 1;
            bounds.Height -= 1;
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                Color backColor, borderColor, textColor;
                GetCurrentPalette(out backColor, out borderColor, out textColor);

                // 2、圆角和边框使用逻辑尺寸，按绘制 DPI 缩放后限制在当前矩形内。
                int radius = ScaleLogical(_cornerRadius, graphics.DpiX,
                    Math.Min(bounds.Width, bounds.Height) / 2);
                float thickness = Math.Min(Math.Min(bounds.Width, bounds.Height),
                    _borderThickness * Math.Max(1f, graphics.DpiX / 96f));
                using (GraphicsPath path = CreateRoundRectangle(bounds, radius))
                using (SolidBrush brush = new SolidBrush(backColor))
                {
                    graphics.FillPath(brush, path);
                    if (thickness > 0f)
                    {
                        Color finalBorder = Focused && ShowFocusCues && Enabled ? _focusBorderColor : borderColor;
                        using (Pen pen = new Pen(finalBorder, thickness))
                        {
                            pen.Alignment = PenAlignment.Inset;
                            graphics.DrawPath(pen, path);
                        }
                    }
                }

                // 3、内容另行限制布局，避免缩小窗口时图标或文字越界。
                DrawContent(graphics, bounds, textColor);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        /// <summary>
        /// 按禁用、类型、悬停、按下选出背景、边框和文字色。
        /// </summary>
        private void GetCurrentPalette(out Color backColor, out Color borderColor, out Color textColor)
        {
            bool pressed = _mousePressed || _keyPressed;
            if (!Enabled)
            {
                backColor = _disabledBackColor;
                borderColor = _disabledBorderColor;
                textColor = _disabledTextColor;
                return;
            }

            if (_variant == IconButtonVariant.Accent)
            {
                backColor = pressed ? _accentPressedBackColor : (_mouseOver ? _accentHoverBackColor : _accentBackColor);
                borderColor = _mouseOver ? _accentHoverBorderColor : _accentBorderColor;
                textColor = _accentTextColor;
                return;
            }

            if (_variant == IconButtonVariant.Danger)
            {
                backColor = pressed ? _dangerPressedBackColor : (_mouseOver ? _dangerHoverBackColor : _dangerBackColor);
                borderColor = _mouseOver ? _dangerHoverBorderColor : _dangerBorderColor;
                textColor = _dangerTextColor;
                return;
            }

            // 选中属于持久外观；禁用和实际按下态的优先级仍然更高。
            if (_selected && !pressed)
            {
                backColor = FireflyTheme.SelectionBack;
                borderColor = _mouseOver ? _normalHoverBorderColor : _focusBorderColor;
                textColor = FireflyTheme.SelectionText;
                return;
            }
            backColor = pressed ? _normalPressedBackColor : (_mouseOver ? _normalHoverBackColor : _normalBackColor);
            borderColor = _mouseOver ? _normalHoverBorderColor : _normalBorderColor;
            textColor = ForeColor;
        }

        /// <summary>逻辑尺寸转换为当前绘制像素，并在转换前限制到可用范围。</summary>
        private static int ScaleLogical(int value, float dpi, int maximum)
        {
            return (int)Math.Min(Math.Max(0, maximum),
                Math.Round(Math.Max(0, value) * (double)Math.Max(1f, dpi / 96f)));
        }

        /// <summary>统一处理横排、竖排及纯图标、纯文字，所有内容均限制在内区。</summary>
        private void DrawContent(Graphics graphics, Rectangle bounds, Color textColor)
        {
            // 1、先确定可用内区；极窄或极矮控件仍保留至少一个可绘制像素。
            int px = ScaleLogical(_horizontalContentPadding, graphics.DpiX, (bounds.Width - 1) / 2);
            int py = ScaleLogical(_verticalContentPadding, graphics.DpiY, (bounds.Height - 1) / 2);
            Rectangle inner = Rectangle.Inflate(bounds, -px, -py);
            if (inner.Width <= 0 || inner.Height <= 0)
                return;

            // 2、按当前 DPI 计算图标和间距，再根据实际空间收缩。
            bool vertical = _iconLayout == IconButtonLayout.Vertical;
            // 紧凑模式只影响绘制，不修改 Text、辅助访问名称或原有点击事件。
            string text = IsIconTextVisible ? (Text ?? String.Empty) : String.Empty;
            bool hasText = text.Length > 0;
            int iconSize = _icon == null ? 0 :
                ScaleLogical(_iconSize, graphics.DpiX, Math.Min(inner.Width, inner.Height));
            int gap = iconSize > 0 && hasText ?
                ScaleLogical(_iconTextGap, graphics.DpiX, vertical ? inner.Height : inner.Width) : 0;

            // 3、测量文字；优先保证图标不超出，剩余空间显示单行文字。
            TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
            Size measured = hasText ? TextRenderer.MeasureText(graphics, text, Font,
                inner.Size, flags) : Size.Empty;
            int available = Math.Max(0, (vertical ? inner.Height : inner.Width) - iconSize);
            gap = Math.Min(gap, Math.Max(0, available - 1));
            int textWidth = hasText ? Math.Min(measured.Width, vertical ? inner.Width : Math.Max(0, available - gap)) : 0;
            int textHeight = hasText ? Math.Min(measured.Height, vertical ? Math.Max(0, available - gap) : inner.Height) : 0;
            if (textWidth <= 0 || textHeight <= 0)
            {
                textWidth = textHeight = gap = 0;
            }

            // 4、按内容组整体对齐，确保图标矩形和文字矩形位于同一内区。
            int groupWidth = vertical ? Math.Max(iconSize, textWidth) : iconSize + gap + textWidth;
            int groupHeight = vertical ? iconSize + gap + textHeight : Math.Max(iconSize, textHeight);
            int x = IsHorizontalLeft(_contentAlignment) ? inner.Left :
                (IsHorizontalRight(_contentAlignment) ? inner.Right - groupWidth : inner.Left + (inner.Width - groupWidth) / 2);
            int y = IsVerticalTop(_contentAlignment) ? inner.Top :
                (IsVerticalBottom(_contentAlignment) ? inner.Bottom - groupHeight : inner.Top + (inner.Height - groupHeight) / 2);

            // 5、图标接口继续复用原有实现；无剩余空间时跳过文字而不是传入负矩形。
            if (iconSize > 0)
            {
                Rectangle iconBounds = vertical
                    ? new Rectangle(x + (groupWidth - iconSize) / 2, y, iconSize, iconSize)
                    : new Rectangle(x, y + (groupHeight - iconSize) / 2, iconSize, iconSize);
                DrawIcon(graphics, iconBounds, textColor);
            }
            if (textWidth > 0 && textHeight > 0)
            {
                Rectangle textBounds = vertical
                    ? new Rectangle(x + (groupWidth - textWidth) / 2, y + iconSize + gap, textWidth, textHeight)
                    : new Rectangle(x + iconSize + gap, y + (groupHeight - textHeight) / 2, textWidth, textHeight);
                TextRenderer.DrawText(graphics, text, Font, textBounds, textColor,
                    flags | (vertical ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
            }
        }

        /// <summary>
        /// 在给定矩形里画图标。颜色优先用 IconColor，未设置时跟随文字色。
        /// </summary>
        private void DrawIcon(Graphics graphics, Rectangle iconBounds, Color textColor)
        {
            // 1、图标颜色：IconColor 未设置时跟随文字色。
            Color iconColor = _iconColor.IsEmpty ? textColor : _iconColor;
            float dpiScale = Math.Max(1f, graphics.DpiX / 96f);
            ButtonIconRenderContext context = new ButtonIconRenderContext(iconColor, Enabled, dpiScale, _iconStrokeWidth);

            // 2、保存画布状态，画完还原，避免图标的裁剪或变换影响文字。
            GraphicsState iconState = graphics.Save();
            try
            {
                _icon.Draw(graphics, iconBounds, context);
            }
            finally
            {
                graphics.Restore(iconState);
            }
        }

        /// <summary>
        /// 对齐值是否靠左。
        /// </summary>
        private static bool IsHorizontalLeft(ContentAlignment value)
        {
            return value == ContentAlignment.TopLeft || value == ContentAlignment.MiddleLeft || value == ContentAlignment.BottomLeft;
        }

        /// <summary>
        /// 对齐值是否靠右。
        /// </summary>
        private static bool IsHorizontalRight(ContentAlignment value)
        {
            return value == ContentAlignment.TopRight || value == ContentAlignment.MiddleRight || value == ContentAlignment.BottomRight;
        }

        /// <summary>
        /// 对齐值是否靠上。
        /// </summary>
        private static bool IsVerticalTop(ContentAlignment value)
        {
            return value == ContentAlignment.TopLeft || value == ContentAlignment.TopCenter || value == ContentAlignment.TopRight;
        }

        /// <summary>
        /// 对齐值是否靠下。
        /// </summary>
        private static bool IsVerticalBottom(ContentAlignment value)
        {
            return value == ContentAlignment.BottomLeft || value == ContentAlignment.BottomCenter || value == ContentAlignment.BottomRight;
        }

        /// <summary>
        /// 生成圆角矩形路径。半径为 0 时退回普通矩形。
        /// </summary>
        private static GraphicsPath CreateRoundRectangle(Rectangle rectangle, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(rectangle);
                return path;
            }

            int diameter = Math.Min(radius * 2, Math.Min(rectangle.Width, rectangle.Height));
            Rectangle arc = new Rectangle(rectangle.X, rectangle.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = rectangle.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rectangle.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rectangle.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// 鼠标进入：进入悬停态。
        /// </summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            _mouseOver = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        /// <summary>
        /// 鼠标离开：取消悬停和按下。
        /// </summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            _mouseOver = false;
            _mousePressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        /// <summary>
        /// 左键按下：取得焦点并进入按下态。
        /// </summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Enabled && e.Button == MouseButtons.Left)
            {
                Focus();
                Capture = true;
                _mousePressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        /// <summary>
        /// 左键抬起：仍在客户区内才触发一次 Click。
        /// </summary>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool shouldClick = _mousePressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            _mousePressed = false;
            Capture = false;
            Invalidate();
            base.OnMouseUp(e);
            if (shouldClick && Enabled)
            {
                OnClick(EventArgs.Empty);
            }
        }

        /// <summary>
        /// 捕获被系统抢走时取消按下态。
        /// </summary>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && _mousePressed)
            {
                _mousePressed = false;
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        /// <summary>
        /// 空格或回车按下：进入按下态，并拦住按键以免窗体再处理。
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && !e.Handled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                _keyPressed = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                Invalidate();
            }
            base.OnKeyDown(e);
        }

        /// <summary>
        /// 空格或回车抬起：触发一次 Click。
        /// </summary>
        protected override void OnKeyUp(KeyEventArgs e)
        {
            bool shouldClick = _keyPressed && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter);
            _keyPressed = false;
            Invalidate();
            base.OnKeyUp(e);
            if (shouldClick && Enabled)
            {
                OnClick(EventArgs.Empty);
            }
        }

        /// <summary>
        /// 禁用时清掉按下状态，避免重新启用后还停在按下色。
        /// </summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
                _mousePressed = false;
                _keyPressed = false;
            }
            Invalidate();
            base.OnEnabledChanged(e);
        }

        /// <summary>
        /// 字体变化后重绘文字。
        /// </summary>
        protected override void OnFontChanged(EventArgs e)
        {
            Invalidate();
            base.OnFontChanged(e);
        }

        /// <summary>
        /// 文字色变化后重绘。Secondary 的文字直接用 ForeColor。
        /// </summary>
        protected override void OnForeColorChanged(EventArgs e)
        {
            Invalidate();
            base.OnForeColorChanged(e);
        }

        /// <summary>
        /// 获得焦点后重绘边框。
        /// </summary>
        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        /// <summary>
        /// 失去焦点时取消键盘按下态。
        /// </summary>
        protected override void OnLostFocus(EventArgs e)
        {
            _keyPressed = false;
            Invalidate();
            base.OnLostFocus(e);
        }
    }
}
