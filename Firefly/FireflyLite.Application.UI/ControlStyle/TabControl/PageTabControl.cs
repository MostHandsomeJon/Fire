using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 公共深色页签。保留原生 TabControl 的页面集合、设计器、选择事件及键盘导航；
    /// OwnerDraw 只负责页签外观，外围补绘不覆盖页面内容。
    /// </summary>
    public class PageTabControl : TabControl
    {
        private const int WmPaint = 0x000F;
        private const int WmEraseBkgnd = 0x0014;
        private int _hoverIndex = -1;
        private bool _themeDefaultPages = true;

        /// <summary>创建公共页签，保留现有默认尺寸及原生选择语义。</summary>
        public PageTabControl()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            SizeMode = TabSizeMode.Fixed;
            ItemSize = new Size(120, 28);
            Appearance = TabAppearance.Normal;
            DrawMode = TabDrawMode.OwnerDrawFixed;
            DrawItem += DrawTabHeader;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }

        /// <summary>新加入的默认系统背景页是否采用公共深色背景；显式业务颜色保持不变。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(true)]
        public bool ThemeDefaultPages
        {
            get { return _themeDefaultPages; }
            set
            {
                if (_themeDefaultPages == value) return;
                _themeDefaultPages = value;
                if (value)
                    foreach (TabPage page in TabPages) ApplyPageTheme(page);
                Invalidate();
            }
        }

        /// <summary>仅替换系统默认页底色，不递归覆盖业务控件或显式指定的颜色。</summary>
        private void ApplyPageTheme(TabPage page)
        {
            if (!_themeDefaultPages || page == null) return;
            if (page.BackColor == SystemColors.Control || page.BackColor == SystemColors.Window ||
                page.BackColor == Color.Transparent)
            {
                page.UseVisualStyleBackColor = false;
                page.BackColor = FireflyTheme.ContentBack;
            }
        }

        /// <summary>原生页签加入时统一默认主题，包含 Designer 新建页与动态属性页。</summary>
        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            ApplyPageTheme(e.Control as TabPage);
            _hoverIndex = -1;
            Invalidate();
        }

        /// <summary>移除页面后清除旧索引，防止动态页签重建时悬停反馈串页。</summary>
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            _hoverIndex = -1;
            Invalidate();
        }

        /// <summary>统一解析页签状态；禁用优先，选中与普通悬停分开处理。</summary>
        protected Color ResolveTabBackground(int index)
        {
            if (!Enabled) return FireflyTheme.TabDisabledBack;
            if (index == SelectedIndex) return FireflyTheme.TabSelectedBack;
            if (index == _hoverIndex) return FireflyTheme.TabHoverBack;
            return FireflyTheme.ContentBack;
        }

        /// <summary>原生 OwnerDraw 入口，复用完整页签绘制方法。</summary>
        private void DrawTabHeader(object sender, DrawItemEventArgs e)
        {
            PaintTabHeader(e.Graphics, e.Index, e.Bounds);
        }

        /// <summary>绘制指定真实页签矩形的公共主题背景、文字及选中强调线。</summary>
        /// <param name="graphics">当前控件绘图上下文。</param>
        /// <param name="index">原生页签索引。</param>
        /// <param name="bounds">实际页签矩形。</param>
        private void PaintTabHeader(Graphics graphics, int index, Rectangle bounds)
        {
            if (index < 0 || index >= TabCount || bounds.Width <= 0 || bounds.Height <= 0) return;

            // 1、先画完整状态背景，原生控件继续负责页签位置及命中范围。
            bool selected = index == SelectedIndex;
            using (var brush = new SolidBrush(ResolveTabBackground(index)))
                graphics.FillRectangle(brush, bounds);

            // 2、选中强调线按当前 DPI 缩放，并放在靠页面的一侧。
            if (selected && Enabled)
            {
                int thickness = Math.Max(1, (int)Math.Round(2d * graphics.DpiX / 96d));
                Rectangle accent = bounds;
                switch (Alignment)
                {
                    case TabAlignment.Bottom:
                        accent.Height = Math.Min(thickness, accent.Height); break;
                    case TabAlignment.Left:
                        accent.Width = Math.Min(thickness, accent.Width);
                        accent.X = bounds.Right - accent.Width; break;
                    case TabAlignment.Right:
                        accent.Width = Math.Min(thickness, accent.Width); break;
                    default:
                        accent.Height = Math.Min(thickness, accent.Height);
                        accent.Y = bounds.Bottom - accent.Height; break;
                }
                using (var brush = new SolidBrush(FireflyTheme.TabAccent))
                    graphics.FillRectangle(brush, accent);
            }

            // 3、文字不越过页签边界；焦点仅在原生键盘焦点提示有效时绘制。
            int inset = Math.Min(Math.Max(0, (bounds.Width - 1) / 2),
                Math.Max(1, (int)Math.Round(6d * graphics.DpiX / 96d)));
            Rectangle textBounds = Rectangle.Inflate(bounds, -inset, 0);
            Color text = !Enabled ? FireflyTheme.MutedText : selected ? FireflyTheme.TabAccent : ForeColor;
            TextRenderer.DrawText(graphics, TabPages[index].Text ?? string.Empty, Font, textBounds, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (selected && Enabled && Focused && ShowFocusCues && bounds.Width > 6 && bounds.Height > 6)
            {
                Rectangle focus = Rectangle.Inflate(bounds, -3, -3);
                using (var pen = new Pen(FireflyTheme.TabAccent) { DashStyle = DashStyle.Dot })
                    graphics.DrawRectangle(pen, focus);
            }
        }

        /// <summary>原生鼠标命中仅用于外观反馈，不改变选中页或触发业务。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = -1;
            if (Enabled)
                for (int i = 0; i < TabCount; i++)
                    if (GetTabRect(i).Contains(e.Location)) { index = i; break; }
            if (_hoverIndex == index) return;
            _hoverIndex = index;
            Invalidate();
        }

        /// <summary>鼠标离开时恢复普通页签外观。</summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        /// <summary>选中变化保留原生事件，再刷新旧页与新页的外观。</summary>
        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        /// <summary>禁用时取消悬停，不改变当前选择。</summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) _hoverIndex = -1;
            Invalidate();
        }

        /// <summary>键盘焦点进入页签后刷新视觉反馈。</summary>
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        /// <summary>失去焦点后清除焦点提示。</summary>
        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        /// <summary>保留原生消息处理；仅补绘实际外围，不重复覆盖 OwnerDraw 页签。</summary>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmEraseBkgnd)
            {
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == WmPaint && IsHandleCreated && !IsDisposed)
            {
                using (var graphics = CreateGraphics())
                    PaintChrome(graphics);
            }
        }

        /// <summary>深色填充外围及空页签，不覆盖页面矩形和原生页签头。</summary>
        protected void PaintChrome(Graphics graphics)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            using (var brush = new SolidBrush(FireflyTheme.ContentBack))
            {
                // 无页时整个客户区均属于外壳，避免原生白底。
                if (TabCount == 0)
                {
                    graphics.FillRectangle(brush, ClientRectangle);
                    return;
                }

                // 有页时仅绘制剩余区域，保留各方向原生布局和页面子控件。
                using (var chrome = new Region(ClientRectangle))
                {
                    chrome.Exclude(DisplayRectangle);
                    for (int i = 0; i < TabCount; i++)
                        chrome.Exclude(GetTabRect(i));
                    graphics.FillRegion(brush, chrome);
                }
            }

            // 2、原生 OwnerDraw 的 e.Bounds 可能不包含完整系统边缘。
            //    所有页签完整可见时，以真实 GetTabRect 覆盖残留亮边。
            //    溢出时保留原生滚动按钮及 OwnerDraw，不在其上补绘。
            for (int i = 0; i < TabCount; i++)
                if (!ClientRectangle.Contains(GetTabRect(i))) return;

            var state = graphics.Save();
            try
            {
                // 3、仅限页签头，不覆盖页面内容；最后绘制选中项保证其强调线完整。
                graphics.SetClip(DisplayRectangle, CombineMode.Exclude);
                for (int i = 0; i < TabCount; i++)
                    if (i != SelectedIndex) PaintTabHeader(graphics, i, GetTabRect(i));
                if (SelectedIndex >= 0) PaintTabHeader(graphics, SelectedIndex, GetTabRect(SelectedIndex));
            }
            finally { graphics.Restore(state); }
        }
    }
}
