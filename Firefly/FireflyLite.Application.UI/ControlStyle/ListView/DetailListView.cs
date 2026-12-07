using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 公共深色详情列表。保留原生选择、焦点、列宽、数据及图标身份；
    /// 仅在详情模式中自绘表头与单元格，其他视图交还原生绘制。
    /// </summary>
    public class DetailListView : ListView
    {
        private ListViewItem _hovered;

        /// <summary>建立公共列表主题及原生详情视图默认值。</summary>
        public DetailListView()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
            View = View.Details;
            FullRowSelect = true;
            HideSelection = false;
            GridLines = true;
            OwnerDraw = true;
            DoubleBuffered = true;
        }

        /// <summary>解析行背景；禁用优先，选中优先于悬停，普通行按序号交替。</summary>
        protected Color ResolveRowBackground(int index, bool selected, bool hovered)
        {
            if (!Enabled) return FireflyTheme.ListDisabledBack;
            if (selected) return FireflyTheme.SelectionBack;
            if (hovered) return FireflyTheme.ListHoverBack;
            return index % 2 == 0 ? BackColor : FireflyTheme.GridRowAlt;
        }

        /// <summary>不可点击的普通详情表头使用深色主题；可排序表头保留系统绘制与排序提示。</summary>
        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            base.OnDrawColumnHeader(e);
            if (View != View.Details || HeaderStyle == ColumnHeaderStyle.Clickable)
            {
                e.DrawDefault = true;
                return;
            }
            if (e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
            using (var background = new SolidBrush(FireflyTheme.GridHeaderBack))
                e.Graphics.FillRectangle(background, e.Bounds);
            DrawCellText(e.Graphics, e.Header.Text, e.Bounds, e.Header.TextAlign,
                Enabled ? FireflyTheme.GridHeaderText : FireflyTheme.MutedText);
            DrawCellLines(e.Graphics, e.Bounds);
        }

        /// <summary>详情模式由逐单元格负责绘制；其他原生视图不改变行为。</summary>
        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            base.OnDrawItem(e);
            e.DrawDefault = View != View.Details;
        }

        /// <summary>绘制单元格背景、原有小图标、文字、分隔线与键盘焦点提示。</summary>
        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            base.OnDrawSubItem(e);
            if (View != View.Details || CheckBoxes || e.ColumnIndex < 0 || e.ColumnIndex >= Columns.Count)
            {
                e.DrawDefault = true;
                return;
            }

            // 1、第一子项的原生矩形可能扩展到整行，按实际列宽限制绘制区域。
            Rectangle bounds = e.Bounds;
            if (e.ColumnIndex == 0)
                bounds.Width = Math.Min(bounds.Width, Columns[0].Width);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            bool selected = e.Item.Selected && (Focused || !HideSelection) &&
                (FullRowSelect || e.ColumnIndex == 0);
            bool hovered = ReferenceEquals(_hovered, e.Item);
            using (var brush = new SolidBrush(ResolveRowBackground(e.ItemIndex, selected, hovered)))
                e.Graphics.FillRectangle(brush, bounds);

            // 2、沿用原生 ImageList 和图标键，不复制、不释放共享图标。
            Rectangle textBounds = bounds;
            if (e.ColumnIndex == 0 && SmallImageList != null)
            {
                int imageIndex = !string.IsNullOrEmpty(e.Item.ImageKey)
                    ? SmallImageList.Images.IndexOfKey(e.Item.ImageKey) : e.Item.ImageIndex;
                if (imageIndex >= 0 && imageIndex < SmallImageList.Images.Count)
                {
                    int side = Math.Min(SmallImageList.ImageSize.Width, Math.Max(0, bounds.Width - 8));
                    int height = Math.Min(SmallImageList.ImageSize.Height, bounds.Height);
                    if (side > 0 && height > 0)
                    {
                        SmallImageList.Draw(e.Graphics, bounds.Left + 4,
                            bounds.Top + (bounds.Height - height) / 2, side, height, imageIndex);
                        int used = Math.Min(bounds.Width, side + 8);
                        textBounds.X += used;
                        textBounds.Width -= used;
                    }
                }
            }

            // 3、单行文字省略显示，完整内容与原生 ToolTip、Tag 仍由业务宿主管理。
            Color foreground = !Enabled ? FireflyTheme.MutedText :
                selected ? FireflyTheme.SelectionText : ForeColor;
            DrawCellText(e.Graphics, e.SubItem.Text, textBounds, Columns[e.ColumnIndex].TextAlign, foreground);
            if (GridLines) DrawCellLines(e.Graphics, bounds);
            if (Enabled && Focused && ShowFocusCues && e.Item.Focused &&
                bounds.Width > 4 && bounds.Height > 4)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -2, -2),
                    foreground, ResolveRowBackground(e.ItemIndex, selected, hovered));
        }

        /// <summary>绘制带逻辑留白的单行文字；不改变原生列对齐方式。</summary>
        private void DrawCellText(Graphics graphics, string text, Rectangle bounds, HorizontalAlignment alignment, Color color)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            int padding = Math.Min((bounds.Width - 1) / 2, Math.Max(1, (int)Math.Round(4d * graphics.DpiX / 96d)));
            bounds = Rectangle.Inflate(bounds, -padding, 0);
            TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
            flags |= alignment == HorizontalAlignment.Center ? TextFormatFlags.HorizontalCenter :
                alignment == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left;
            TextRenderer.DrawText(graphics, text ?? string.Empty, Font, bounds, color, flags);
        }

        /// <summary>用公共网格线颜色绘制单元格右边及底边，不覆盖邻列。</summary>
        private static void DrawCellLines(Graphics graphics, Rectangle bounds)
        {
            using (var pen = new Pen(FireflyTheme.GridLine))
            {
                graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right - 1, bounds.Bottom - 1);
                graphics.DrawLine(pen, bounds.Right - 1, bounds.Top, bounds.Right - 1, bounds.Bottom - 1);
            }
        }

        /// <summary>悬停只改变绘制状态，不设置 Selected 或 Focused。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var next = Enabled && View == View.Details ? GetItemAt(e.X, e.Y) : null;
            if (ReferenceEquals(next, _hovered)) return;
            _hovered = next;
            Invalidate();
        }

        /// <summary>鼠标离开后恢复原有行背景。</summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = null;
            Invalidate();
        }

        /// <summary>禁用清除悬停反馈，但不修改原生选中项。</summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) _hovered = null;
            Invalidate();
        }

        /// <summary>焦点变化时刷新选中与焦点提示。</summary>
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        /// <summary>失去焦点时保留原生 HideSelection 语义。</summary>
        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }
    }
}
