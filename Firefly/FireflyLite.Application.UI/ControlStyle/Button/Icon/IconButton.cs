using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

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
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
            Size = new Size(228, 54);
            MinimumSize = new Size(48, 32);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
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
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 1 || bounds.Height <= 1)
            {
                return;
            }
            // 右下各收 1px，避免边框画到客户区外。
            bounds.Width -= 1;
            bounds.Height -= 1;

            Color backColor;
            Color borderColor;
            Color textColor;
            GetCurrentPalette(out backColor, out borderColor, out textColor);

            using (GraphicsPath path = CreateRoundRectangle(bounds, _cornerRadius))
            using (SolidBrush brush = new SolidBrush(backColor))
            {
                graphics.FillPath(brush, path);
                if (_borderThickness > 0f)
                {
                    Color finalBorder = Focused && ShowFocusCues && Enabled ? _focusBorderColor : borderColor;
                    using (Pen pen = new Pen(finalBorder, _borderThickness))
                    {
                        pen.Alignment = PenAlignment.Inset;
                        graphics.DrawPath(pen, path);
                    }
                }
            }

            DrawContent(graphics, bounds, textColor);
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

            backColor = pressed ? _normalPressedBackColor : (_mouseOver ? _normalHoverBackColor : _normalBackColor);
            borderColor = _mouseOver ? _normalHoverBorderColor : _normalBorderColor;
            textColor = ForeColor;
        }

        /// <summary>
        /// 按对齐方式摆放图标和文字。有图标时文字固定在图标右侧。
        /// </summary>
        private void DrawContent(Graphics graphics, Rectangle bounds, Color textColor)
        {
            // 1、上下布局单独处理：图标在上，文字在下，各自居中。
            if (_iconLayout == IconButtonLayout.Vertical)
            {
                DrawVerticalContent(graphics, bounds, textColor);
                return;
            }

            // 2、横排布局：图标在左，文字在右。
            string text = Text ?? String.Empty;
            bool hasText = text.Length > 0;
            bool hasIcon = _icon != null;
            int iconSize = hasIcon ? Math.Min(_iconSize, Math.Max(8, bounds.Height - 12)) : 0;
            int gap = hasIcon && hasText ? _iconTextGap : 0;

            Size measured = Size.Empty;
            if (hasText)
            {
                measured = TextRenderer.MeasureText(graphics, text, Font,
                    new Size(Math.Max(1, bounds.Width - 24), Math.Max(1, bounds.Height)),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }

            int maxTextWidth = Math.Max(0, bounds.Width - iconSize - gap - 24);
            int textWidth = hasText ? Math.Min(measured.Width, maxTextWidth) : 0;
            int textHeight = hasText ? Math.Min(measured.Height, bounds.Height) : 0;
            int groupWidth = iconSize + gap + textWidth;
            int groupHeight = Math.Max(iconSize, textHeight);

            int groupX = GetHorizontalStart(bounds, groupWidth);
            int groupY = GetVerticalStart(bounds, groupHeight);

            if (hasIcon)
            {
                Rectangle iconBounds = new Rectangle(groupX, groupY + (groupHeight - iconSize) / 2, iconSize, iconSize);
                DrawIcon(graphics, iconBounds, textColor);
            }

            if (hasText)
            {
                Rectangle textBounds;
                TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                                        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

                if (hasIcon)
                {
                    textBounds = new Rectangle(groupX + iconSize + gap, groupY, textWidth, groupHeight);
                    flags |= TextFormatFlags.Left;
                }
                else
                {
                    textBounds = new Rectangle(bounds.Left + 12, bounds.Top + 2, Math.Max(0, bounds.Width - 24), Math.Max(0, bounds.Height - 4));
                    if (IsHorizontalLeft(_contentAlignment))
                    {
                        flags |= TextFormatFlags.Left;
                    }
                    else if (IsHorizontalRight(_contentAlignment))
                    {
                        flags |= TextFormatFlags.Right;
                    }
                    else
                    {
                        flags |= TextFormatFlags.HorizontalCenter;
                    }

                    flags &= ~TextFormatFlags.VerticalCenter;
                    if (IsVerticalTop(_contentAlignment))
                    {
                        flags |= TextFormatFlags.Top;
                    }
                    else if (IsVerticalBottom(_contentAlignment))
                    {
                        flags |= TextFormatFlags.Bottom;
                    }
                    else
                    {
                        flags |= TextFormatFlags.VerticalCenter;
                    }
                }

                TextRenderer.DrawText(graphics, text, Font, textBounds, textColor, flags);
            }
        }

        /// <summary>
        /// 上下布局：图标在上，文字在下，两者整体按对齐方式放置。水平方向始终居中。
        /// </summary>
        private void DrawVerticalContent(Graphics graphics, Rectangle bounds, Color textColor)
        {
            // 1、先量文字。宽度不超过按钮宽度减两侧 8px，超出的部分用省略号。
            string text = Text ?? String.Empty;
            bool hasText = text.Length > 0;
            bool hasIcon = _icon != null;

            Size measured = Size.Empty;
            if (hasText)
            {
                measured = TextRenderer.MeasureText(graphics, text, Font,
                    new Size(Math.Max(1, bounds.Width - 16), Math.Max(1, bounds.Height)),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            int textHeight = hasText ? Math.Min(measured.Height, bounds.Height) : 0;

            // 2、算图标边长。上下都要留出文字和间距，剩余高度不够时取最小 8px。
            int gap = hasIcon && hasText ? _iconTextGap : 0;
            int available = bounds.Height - 12 - textHeight - gap;
            int iconSize = hasIcon ? Math.Min(_iconSize, Math.Max(8, available)) : 0;

            // 3、整组高度 = 图标 + 间距 + 文字，按对齐方式放在按钮里。
            int groupHeight = iconSize + gap + textHeight;
            int groupTop = GetVerticalStart(bounds, groupHeight);
            int centreX = bounds.Left + bounds.Width / 2;

            // 4、图标水平居中画在组的顶部。
            if (hasIcon)
            {
                Rectangle iconBounds = new Rectangle(centreX - iconSize / 2, groupTop, iconSize, iconSize);
                DrawIcon(graphics, iconBounds, textColor);
            }

            // 5、文字水平居中画在图标下方，宽度取按钮内边距之内的整行。
            if (hasText)
            {
                Rectangle textBounds = new Rectangle(bounds.Left + 8, groupTop + iconSize + gap, bounds.Width - 16, textHeight);
                TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.HorizontalCenter |
                                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                                        TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(graphics, text, Font, textBounds, textColor, flags);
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
        /// 内容组的左边。左右对齐留 14px，否则水平居中。
        /// </summary>
        private int GetHorizontalStart(Rectangle bounds, int width)
        {
            if (IsHorizontalLeft(_contentAlignment))
            {
                return bounds.Left + 14;
            }
            if (IsHorizontalRight(_contentAlignment))
            {
                return bounds.Right - 14 - width;
            }
            return bounds.Left + (bounds.Width - width) / 2;
        }

        /// <summary>
        /// 内容组的上边。上下对齐留 6px，否则垂直居中。
        /// </summary>
        private int GetVerticalStart(Rectangle bounds, int height)
        {
            if (IsVerticalTop(_contentAlignment))
            {
                return bounds.Top + 6;
            }
            if (IsVerticalBottom(_contentAlignment))
            {
                return bounds.Bottom - 6 - height;
            }
            return bounds.Top + (bounds.Height - height) / 2;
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
