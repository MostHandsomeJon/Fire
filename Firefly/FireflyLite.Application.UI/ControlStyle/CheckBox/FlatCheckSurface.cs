using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// <see cref="FlatCheckBox"/> 内部负责绘制的子控件，铺满整个复选框：画方框、对勾和文字。
    /// 单独做成子控件，是因为在 VS 里打开 FlatCheckBox 自己的设计页面时，只有子控件的内容能显示出来，
    /// 根控件自己的 OnPaint 画的东西在设计页面里看不到（与 <see cref="CircleCheckSymbol"/> 的做法一致）。
    /// 勾选状态、文字、字体、前景色都取自父控件；悬停与按下外观由本控件自己记录。
    /// 方框占位（96 DPI 下 11 像素）、文字起点、焦点虚线框和颜色与原来的 FlatCheckBox 完全一致。
    /// </summary>
    [ToolboxItem(false)]
    [DesignerCategory("Code")]
    public sealed class FlatCheckSurface : Control
    {
        /// <summary>
        /// 96 DPI 下方框边长，与系统 Flat 样式一致。
        /// </summary>
        internal const int BoxSize96 = 11;

        /// <summary>
        /// 96 DPI 下文字相对控件左边的起点。与应用实际使用的 GDI 文字渲染
        /// （Program 里 SetCompatibleTextRenderingDefault(false)）下系统 Flat 复选框的文字位置逐像素对过。
        /// </summary>
        internal const int TextOffset96 = 17;

        // 未勾选、可用。
        private static readonly Color UncheckedFill = Color.FromArgb(34, 35, 55);
        private static readonly Color UncheckedBorder = Color.FromArgb(126, 134, 166);
        private static readonly Color UncheckedHoverBorder = Color.FromArgb(170, 182, 214);
        private static readonly Color UncheckedPressedFill = Color.FromArgb(26, 27, 42);

        // 已勾选、可用。填充和边框沿用图标按钮 Accent 的青色系。
        private static readonly Color CheckedFill = Color.FromArgb(48, 111, 133);
        private static readonly Color CheckedBorder = Color.FromArgb(73, 160, 184);
        private static readonly Color CheckedHoverFill = Color.FromArgb(58, 130, 156);
        private static readonly Color CheckedHoverBorder = Color.FromArgb(120, 206, 228);
        private static readonly Color CheckedPressedFill = Color.FromArgb(36, 88, 108);
        private static readonly Color CheckMark = Color.FromArgb(255, 255, 255);

        // 禁用。边框与填充都变暗，已勾选的仍保留对勾，和未勾选能分开。
        private static readonly Color DisabledUncheckedFill = Color.FromArgb(36, 38, 60);
        private static readonly Color DisabledCheckedFill = Color.FromArgb(48, 50, 68);
        private static readonly Color DisabledBorder = Color.FromArgb(78, 84, 112);
        private static readonly Color DisabledCheckMark = Color.FromArgb(110, 114, 130);

        /// <summary>
        /// 禁用文字颜色。比正常前景暗，在深色底上仍能读出。
        /// </summary>
        private static readonly Color DisabledText = Color.FromArgb(120, 124, 140);

        /// <summary>
        /// 鼠标是否停在控件上。
        /// </summary>
        private bool _hover;

        /// <summary>
        /// 鼠标左键是否按在控件上。
        /// </summary>
        private bool _pressed;

        public FlatCheckSurface()
        {
            // 自己绘制（UserPaint）、双缓冲、尺寸变化重绘；允许透明底色，透明时画出父控件背景。
            // 本控件不接收键盘焦点，焦点在父控件上。
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            BackColor = Color.Transparent;

            // 读屏软件只看父控件，不单独暴露这个装饰性的子控件。
            AccessibleRole = AccessibleRole.None;
        }

        /// <summary>
        /// 当前 DPI 相对 96 的倍数。
        /// </summary>
        private float DpiScale
        {
            get { return DeviceDpi / 96f; }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            // 1、先让基类处理，再记下悬停并重画方框。
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            // 1、离开时同时清掉按下状态，避免按住后拖出去再回来仍显示按下。
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            // 1、本控件不接收焦点，按下时把焦点交给父复选框，键盘操作才能接着用。
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();

                if (Parent != null)
                {
                    Parent.Focus();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            // 1、松开后恢复外观。
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            // 1、禁用时不再保留悬停和按下状态。
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _hover = false;
                _pressed = false;
            }

            Invalidate();
        }

        protected override void OnChangeUICues(UICuesEventArgs e)
        {
            // 1、按下 Alt 后助记符下划线的显示状态变了，需要重画文字。
            base.OnChangeUICues(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 1、背景由 OnPaintBackground 画过（透明时取父控件背景），这里只画方框、文字和焦点框。
            FlatCheckBox owner = Parent as FlatCheckBox;
            CheckState state = owner != null ? owner.CheckState : CheckState.Unchecked;
            string text = owner != null ? owner.Text : Text;
            bool useMnemonic = owner == null || owner.UseMnemonic;

            Graphics g = e.Graphics;
            float scale = DpiScale;
            int boxSize = ScaleSize(BoxSize96, scale);
            int textLeft = ScaleSize(TextOffset96, scale);

            // 2、方框在左侧，垂直居中；与系统 Flat 样式的位置一致。
            Rectangle box = new Rectangle(0, (ClientSize.Height - boxSize) / 2, boxSize, boxSize);
            PaintGlyph(g, box, scale, state, Enabled, _hover, _pressed);

            // 3、文字。背景色传 Transparent：只画字，不在文字区域填色。
            // 若传一个不透明色，文字后面会被填上一块矩形，父控件背景和这个色不一样时就会露出“方框”。
            Rectangle textArea = new Rectangle(textLeft, 0, Math.Max(0, ClientSize.Width - textLeft), ClientSize.Height);
            TextFormatFlags flags = GetTextFlags(useMnemonic, ShowKeyboardCues, true);
            TextRenderer.DrawText(g, text, Font, textArea, Enabled ? ForeColor : DisabledText, Color.Transparent, flags);

            // 4、键盘焦点虚线框，围住文字。
            if (owner != null && owner.DisplayFocusCue && !string.IsNullOrEmpty(text))
            {
                Size textSize = TextRenderer.MeasureText(g, text, Font, new Size(int.MaxValue, int.MaxValue), flags);
                int height = Math.Min(ClientSize.Height, textSize.Height + 2);
                Rectangle focus = new Rectangle(
                    textLeft - 1,
                    (ClientSize.Height - height) / 2,
                    Math.Min(ClientSize.Width - textLeft + 1, textSize.Width + 2),
                    height);
                ControlPaint.DrawFocusRectangle(g, focus, ForeColor, EffectiveBackColor());
            }

            // 5、最后触发 Paint 事件，订阅者可以在上面再画东西。
            base.OnPaint(e);
        }

        /// <summary>
        /// 文字绘制选项：左对齐、垂直居中、不加额外边距，与系统 Flat 复选框一致。
        /// 按 UseMnemonic 与键盘提示状态决定是否显示 &amp; 前缀的下划线。
        /// </summary>
        /// <param name="useMnemonic">是否把 &amp; 当作助记符前缀。</param>
        /// <param name="showKeyboardCues">是否显示助记符下划线。</param>
        /// <param name="ellipsis">文字放不下时是否用省略号；量尺寸时不需要。</param>
        internal static TextFormatFlags GetTextFlags(bool useMnemonic, bool showKeyboardCues, bool ellipsis)
        {
            // 1、基本排版。
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            if (ellipsis)
            {
                flags |= TextFormatFlags.EndEllipsis;
            }

            // 2、助记符前缀。
            if (!useMnemonic)
            {
                flags |= TextFormatFlags.NoPrefix;
            }
            else if (!showKeyboardCues)
            {
                flags |= TextFormatFlags.HidePrefix;
            }

            return flags;
        }

        /// <summary>
        /// 焦点框的底色。背景透明时取最近一个不透明父控件的背景色。
        /// </summary>
        private Color EffectiveBackColor()
        {
            Control control = this;
            while (control != null)
            {
                if (control.BackColor.A == 255)
                {
                    return control.BackColor;
                }

                control = control.Parent;
            }

            return SystemColors.Control;
        }

        /// <summary>
        /// 按倍数缩放一个像素尺寸，至少为 1。
        /// </summary>
        internal static int ScaleSize(int value, float scale)
        {
            return Math.Max(1, (int)Math.Round(value * scale));
        }

        /// <summary>
        /// 画方框和对勾。独立成静态方法，便于在不同 DPI 倍数下单独检查对勾是否被裁切。
        /// </summary>
        /// <param name="g">画布。</param>
        /// <param name="box">方框范围，边长应为正方形。</param>
        /// <param name="scale">相对 96 DPI 的倍数，决定线宽。</param>
        /// <param name="state">勾选状态。</param>
        /// <param name="enabled">是否可用。</param>
        /// <param name="hover">鼠标是否停在上面。</param>
        /// <param name="pressed">鼠标左键是否按下。</param>
        internal static void PaintGlyph(Graphics g, Rectangle box, float scale, CheckState state, bool enabled, bool hover, bool pressed)
        {
            // 1、按状态选颜色。
            bool marked = state != CheckState.Unchecked;
            Color fill;
            Color border;
            Color mark;
            if (!enabled)
            {
                fill = marked ? DisabledCheckedFill : DisabledUncheckedFill;
                border = DisabledBorder;
                mark = DisabledCheckMark;
            }
            else if (marked)
            {
                fill = pressed ? CheckedPressedFill : (hover ? CheckedHoverFill : CheckedFill);
                border = hover ? CheckedHoverBorder : CheckedBorder;
                mark = CheckMark;
            }
            else
            {
                fill = pressed ? UncheckedPressedFill : UncheckedFill;
                border = hover ? UncheckedHoverBorder : UncheckedBorder;
                mark = CheckMark;
            }

            SmoothingMode oldMode = g.SmoothingMode;
            PixelOffsetMode oldOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            try
            {
                // 2、圆角方框：边框线落在方框内侧，不超出 box。
                float lineWidth = Math.Max(1f, scale);
                float inset = lineWidth / 2f;
                RectangleF outline = new RectangleF(
                    box.X + inset, box.Y + inset, box.Width - lineWidth, box.Height - lineWidth);
                float radius = Math.Max(1.5f, 2f * scale);
                using (GraphicsPath path = RoundedRectangle(outline, radius))
                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(border, lineWidth))
                {
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }

                // 3、对勾（或三态的横线）。坐标按方框边长等比缩放，起止点离边框至少 2/11 边长，圆头线端也不会出界。
                float unit = box.Width / 11f;
                float markWidth = Math.Max(1.5f, 1.7f * unit);
                using (Pen pen = new Pen(mark, markWidth))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;

                    if (state == CheckState.Checked)
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(box.X + 2.6f * unit, box.Y + 5.6f * unit),
                            new PointF(box.X + 4.6f * unit, box.Y + 7.6f * unit),
                            new PointF(box.X + 8.4f * unit, box.Y + 3.4f * unit)
                        });
                    }
                    else if (state == CheckState.Indeterminate)
                    {
                        g.DrawLine(pen,
                            box.X + 3f * unit, box.Y + 5.5f * unit,
                            box.X + 8f * unit, box.Y + 5.5f * unit);
                    }
                }
            }
            finally
            {
                g.SmoothingMode = oldMode;
                g.PixelOffsetMode = oldOffset;
            }
        }

        /// <summary>
        /// 生成圆角矩形路径。圆角半径不超过短边的一半。
        /// </summary>
        private static GraphicsPath RoundedRectangle(RectangleF rect, float radius)
        {
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            float d = r * 2f;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
