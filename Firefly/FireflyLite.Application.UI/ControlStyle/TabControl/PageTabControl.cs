using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 分页页签。自绘页签与外围区域，盖住系统默认的白底/白边。
    /// </summary>
    public class PageTabControl : TabControl
    {
        private const int WmPaint = 0x000F;
        private const int WmEraseBkgnd = 0x0014;

        public PageTabControl()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            SizeMode = TabSizeMode.Fixed;
            ItemSize = new Size(120, 28);
            Appearance = TabAppearance.Normal;
            DrawMode = TabDrawMode.OwnerDrawFixed;
            DrawItem += OnDrawItem;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }

        /// <summary>
        /// 自绘每个页签按钮。
        /// </summary>
        private void OnDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= TabCount)
            {
                return;
            }

            var selected = e.Index == SelectedIndex;
            var back = selected
                ? Color.FromArgb(54, 58, 90)
                : FireflyTheme.ContentBack;

            using (var brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            TextRenderer.DrawText(
                e.Graphics,
                TabPages[e.Index].Text ?? string.Empty,
                Font,
                e.Bounds,
                FireflyTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        /// <summary>
        /// 拦截擦背景，避免 Tab 内容区外围先刷系统白边。
        /// </summary>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmEraseBkgnd)
            {
                m.Result = (IntPtr)1;
                return;
            }

            base.WndProc(ref m);
            if (m.Msg == WmPaint && !DesignMode)
            {
                PaintChrome();
            }
        }

        /// <summary>
        /// 覆盖 Tab 头部空白带，以及 DisplayRectangle 外围一圈系统白边。
        /// </summary>
        private void PaintChrome()
        {
            using (var g = CreateGraphics())
            using (var brush = new SolidBrush(FireflyTheme.ContentBack))
            {
                // 没有可见页签时，原生 TabControl 会绘制大块系统白底。
                // 整块空内容统一为公共背景；有页签时仍使用既有绘制逻辑。
                if (TabCount == 0)
                {
                    g.FillRectangle(brush, ClientRectangle);
                    return;
                }

                // 1、页签条整行（含页签右侧空白）刷成深色。
                var headerHeight = Math.Max(0, DisplayRectangle.Top);
                if (headerHeight > 0)
                {
                    g.FillRectangle(brush, 0, 0, Width, headerHeight);
                }

                // 2、再画一遍页签，避免被上面的填充盖掉。
                for (var i = 0; i < TabCount; i++)
                {
                    var bounds = GetTabRect(i);
                    var selected = i == SelectedIndex;
                    var back = selected
                        ? Color.FromArgb(54, 58, 90)
                        : FireflyTheme.ContentBack;
                    using (var tabBrush = new SolidBrush(back))
                    {
                        g.FillRectangle(tabBrush, bounds);
                    }

                    TextRenderer.DrawText(
                        g,
                        TabPages[i].Text ?? string.Empty,
                        Font,
                        bounds,
                        FireflyTheme.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                // 3、用实心条盖住内容区外围系统白框（比画笔描边更稳）。
                Rectangle page = DisplayRectangle;
                if (page.Width <= 0 || page.Height <= 0)
                {
                    return;
                }

                int left = Math.Max(0, page.Left);
                int top = Math.Max(0, page.Top);
                int right = Math.Min(Width, page.Right);
                int bottom = Math.Min(Height, page.Bottom);
                // 左
                if (left > 0)
                {
                    g.FillRectangle(brush, 0, top, left, bottom - top);
                }

                // 右
                if (right < Width)
                {
                    g.FillRectangle(brush, right, top, Width - right, bottom - top);
                }

                // 上（页签与内容之间的缝）
                if (top > headerHeight)
                {
                    g.FillRectangle(brush, 0, headerHeight, Width, top - headerHeight);
                }

                // 下
                if (bottom < Height)
                {
                    g.FillRectangle(brush, 0, bottom, Width, Height - bottom);
                }
            }
        }
    }
}
