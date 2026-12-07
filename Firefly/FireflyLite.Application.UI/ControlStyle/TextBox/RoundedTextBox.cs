using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 圆角单行输入框。外壳自绘弧形边框，里面是无边框文本框。
    /// 只负责外观，不包含业务。尺寸、圆角、颜色均可在属性面板调整。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Text")]
    public partial class RoundedTextBox : UserControl
    {
        #region 内部文本框

        /// <summary>
        /// 真正接收输入的文本框。设计器里不加入控件树，避免盖住外壳导致属性改不了。
        /// </summary>
        private readonly TextBox _box;

        /// <summary>
        /// 创建圆角输入框。默认高度 32，可在属性面板改 Size / MinimumSize / MaximumSize。
        /// </summary>
        public RoundedTextBox()
        {
            // 1、双缓冲自绘，圆角边框才不闪。
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            InitializeComponent();
            BackColor = DefaultFill;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
            MinimumSize = new Size(40, 24);

            // 2、内部框不要系统边框，底色跟外壳填充色一致，看起来是同一个圆角框。
            _box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = _fillColor,
                ForeColor = ForeColor,
                Font = Font
            };
            _box.TextChanged += (sender, e) => OnTextChanged(e);
            _box.GotFocus += (sender, e) => Invalidate();
            _box.LostFocus += (sender, e) => Invalidate();

            // 3、设计器里不加入内部框。点下去会选中系统文本框，属性窗口改的不是这个圆角控件。
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                Controls.Add(_box);
            }
        }

        /// <summary>
        /// 输入内容。读写都落到内部文本框。
        /// </summary>
        [Category("数据")]
        [Description("输入框文字。")]
        [Browsable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public override string Text
        {
            get
            {
                return _box == null ? string.Empty : _box.Text;
            }
            set
            {
                if (_box != null)
                {
                    _box.Text = value ?? string.Empty;
                }

                Invalidate();
            }
        }

        /// <summary>
        /// 是否只读。
        /// </summary>
        [Category("行为")]
        [Description("是否禁止编辑。")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get
            {
                return _box.ReadOnly;
            }
            set
            {
                _box.ReadOnly = value;
                Invalidate();
            }
        }

        #endregion

        #region 单位

        /// <summary>
        /// 右侧单位，例如 μs。空则不画。
        /// </summary>
        private string _suffix = string.Empty;

        /// <summary>
        /// 右侧单位文字。
        /// </summary>
        [Category("外观")]
        [Description("右侧单位，例如 μs。空则不显示。")]
        [DefaultValue("")]
        public string Suffix
        {
            get
            {
                return _suffix;
            }
            set
            {
                _suffix = value ?? string.Empty;
                PerformLayout();
                Invalidate();
            }
        }

        /// <summary>
        /// 单位文字的默认颜色。
        /// </summary>
        private static readonly Color DefaultSuffix = FireflyTheme.InputSuffix;

        /// <summary>
        /// 右侧单位文字颜色。
        /// </summary>
        private Color _suffixColor = DefaultSuffix;

        /// <summary>
        /// 右侧单位文字颜色。
        /// </summary>
        [Category("外观")]
        [Description("单位文字颜色。")]
        public Color SuffixColor
        {
            get
            {
                return _suffixColor;
            }
            set
            {
                if (_suffixColor == value)
                {
                    return;
                }

                _suffixColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 颜色没改过就不写进设计器。
        /// </summary>
        private bool ShouldSerializeSuffixColor()
        {
            return _suffixColor != DefaultSuffix;
        }

        /// <summary>
        /// 属性面板里重置单位颜色。
        /// </summary>
        private void ResetSuffixColor()
        {
            SuffixColor = DefaultSuffix;
        }

        #endregion

        #region 圆角

        /// <summary>
        /// 圆角半径，像素。
        /// </summary>
        private int _cornerRadius = 8;

        /// <summary>
        /// 圆角半径（像素）。
        /// </summary>
        [Category("外观")]
        [Description("圆角半径。")]
        [DefaultValue(8)]
        public int CornerRadius
        {
            get
            {
                return _cornerRadius;
            }
            set
            {
                int next = Math.Max(0, value);
                if (_cornerRadius == next)
                {
                    return;
                }

                _cornerRadius = next;
                Invalidate();
            }
        }

        #endregion

        #region 颜色

        /// <summary>
        /// 框内默认底色。
        /// </summary>
        private static readonly Color DefaultFill = FireflyTheme.InputFill;

        /// <summary>
        /// 框内填充色。
        /// </summary>
        private Color _fillColor = DefaultFill;

        /// <summary>
        /// 框内填充色。
        /// </summary>
        [Category("外观")]
        [Description("输入区域底色。")]
        public Color FillColor
        {
            get
            {
                return _fillColor;
            }
            set
            {
                if (_fillColor == value)
                {
                    return;
                }

                _fillColor = value;
                if (_box != null)
                {
                    _box.BackColor = value;
                }

                Invalidate();
            }
        }

        /// <summary>
        /// 填充色没改过就不写进设计器。
        /// </summary>
        private bool ShouldSerializeFillColor()
        {
            return _fillColor != DefaultFill;
        }

        /// <summary>
        /// 属性面板里重置填充色。
        /// </summary>
        private void ResetFillColor()
        {
            FillColor = DefaultFill;
        }

        /// <summary>
        /// 未获焦时的默认边框色。
        /// </summary>
        private static readonly Color DefaultBorder = FireflyTheme.InputBorder;

        /// <summary>
        /// 常态边框色。
        /// </summary>
        private Color _borderColor = DefaultBorder;

        /// <summary>
        /// 常态边框色。
        /// </summary>
        [Category("外观")]
        [Description("未获焦时的边框颜色。")]
        public Color BorderColor
        {
            get
            {
                return _borderColor;
            }
            set
            {
                if (_borderColor == value)
                {
                    return;
                }

                _borderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 边框色没改过就不写进设计器。
        /// </summary>
        private bool ShouldSerializeBorderColor()
        {
            return _borderColor != DefaultBorder;
        }

        /// <summary>
        /// 属性面板里重置边框色。
        /// </summary>
        private void ResetBorderColor()
        {
            BorderColor = DefaultBorder;
        }

        /// <summary>
        /// 获焦时的默认边框色。
        /// </summary>
        private static readonly Color DefaultFocusBorder = FireflyTheme.InputFocusBorder;

        /// <summary>
        /// 获焦边框色。
        /// </summary>
        private Color _focusBorderColor = DefaultFocusBorder;

        /// <summary>
        /// 获焦边框色。
        /// </summary>
        [Category("外观")]
        [Description("获焦时的边框颜色。")]
        public Color FocusBorderColor
        {
            get
            {
                return _focusBorderColor;
            }
            set
            {
                if (_focusBorderColor == value)
                {
                    return;
                }

                _focusBorderColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 获焦色没改过就不写进设计器。
        /// </summary>
        private bool ShouldSerializeFocusBorderColor()
        {
            return _focusBorderColor != DefaultFocusBorder;
        }

        /// <summary>
        /// 属性面板里重置获焦边框色。
        /// </summary>
        private void ResetFocusBorderColor()
        {
            FocusBorderColor = DefaultFocusBorder;
        }

        #endregion

        #region 内边距

        /// <summary>
        /// 文字距左边框的像素。
        /// </summary>
        private int _textPadding = 12;

        /// <summary>
        /// 文字左侧内边距。
        /// </summary>
        [Category("布局")]
        [Description("文字距左边框的内边距。")]
        [DefaultValue(12)]
        public int TextPadding
        {
            get
            {
                return _textPadding;
            }
            set
            {
                int next = Math.Max(2, value);
                if (_textPadding == next)
                {
                    return;
                }

                _textPadding = next;
                PerformLayout();
                Invalidate();
            }
        }

        #endregion

        #region 绘制与布局

        /// <summary>
        /// 背景用填充色，避免设计器出现白底方块。
        /// </summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush brush = new SolidBrush(_fillColor))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }
        }

        /// <summary>
        /// 字体变更时同步内部文本框。
        /// </summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_box != null)
            {
                _box.Font = Font;
            }

            PerformLayout();
            Invalidate();
        }

        /// <summary>
        /// 前景色变更时同步内部文本框。
        /// </summary>
        protected override void OnForeColorChanged(EventArgs e)
        {
            base.OnForeColorChanged(e);
            if (_box != null)
            {
                _box.ForeColor = ForeColor;
            }

            Invalidate();
        }

        /// <summary>
        /// 把内部文本框放进圆角区域内，右侧给单位留空。
        /// </summary>
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_box == null)
            {
                return;
            }

            // 1、单位占右侧，文字区从内边距开始，高度在框内垂直居中。
            Rectangle text = TextArea();
            int y = Math.Max(0, (ClientSize.Height - _box.PreferredHeight) / 2);
            _box.SetBounds(text.Left, y, text.Width, _box.PreferredHeight);
        }

        /// <summary>单位矩形最多使用可用宽度的一半，避免长单位完全占据输入区域。</summary>
        private Rectangle SuffixArea()
        {
            int right = Math.Min(4, ClientSize.Width);
            int width = string.IsNullOrEmpty(_suffix) ? 0 :
                Math.Min(TextRenderer.MeasureText(_suffix, Font).Width + 8, Math.Max(0, (ClientSize.Width - right) / 2));
            return new Rectangle(ClientSize.Width - right - width, 0, width, ClientSize.Height);
        }

        /// <summary>设计时和运行时共用同一文字区域，禁止输入内容覆盖单位。</summary>
        private Rectangle TextArea()
        {
            Rectangle suffix = SuffixArea();
            int left = Math.Min(_textPadding, Math.Max(0, ClientSize.Width - 1));
            int right = Math.Max(left, suffix.Left - Math.Min(4, suffix.Left));
            return new Rectangle(left, 0, right - left, ClientSize.Height);
        }

        /// <summary>启用状态改变后刷新外壳，保持只读和禁用反馈。</summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        /// <summary>
        /// 画圆角底和边框，以及右侧单位。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

            // 1、获焦用高亮边框，否则用常态边框。
            Color border = !Enabled || (_box != null && _box.ReadOnly) ? FireflyTheme.InputDisabledBorder :
                (_box != null && _box.Focused ? _focusBorderColor : _borderColor);
            using (GraphicsPath path = CreatePath(bounds, _cornerRadius))
            using (SolidBrush fill = new SolidBrush(_fillColor))
            using (Pen pen = new Pen(border))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }

            // 2、单位画在右侧，不占用输入文字。
            if (!string.IsNullOrEmpty(_suffix))
            {
                Rectangle suffix = SuffixArea();
                if (suffix.Width > 0)
                    TextRenderer.DrawText(e.Graphics, _suffix, Font, suffix,
                        Enabled ? _suffixColor : FireflyTheme.MutedText,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // 3、设计器没有内部文本框；运行时内部框还没铺开时也直接画字，避免只剩空圆角框。
            bool boxReady = _box != null && _box.Parent != null;
            if (!boxReady)
            {
                Rectangle text = TextArea();
                if (text.Width > 0)
                    TextRenderer.DrawText(e.Graphics, Text, Font, text, Enabled ? ForeColor : FireflyTheme.MutedText,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        /// <summary>
        /// 圆角路径。调用方负责释放。
        /// </summary>
        internal static GraphicsPath CreatePath(Rectangle bounds, int radius)
        {
            // 限制半径后再求直径，避免极端设计器属性值溢出。
            radius = Math.Min(Math.Max(0, radius), Math.Min(bounds.Width, bounds.Height) / 2);
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            // 1、四个角各一段 90 度圆弧，然后闭合。
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        #endregion
    }
}
