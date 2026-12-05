using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    [ToolboxItem(false)]
    [DesignerCategory("Code")]
    public sealed class CircleCheckSymbol : Control
    {
        public CircleCheckSymbol()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            BackColor = Color.Transparent;
        }

        private int Pixels(int logical) => Math.Max(1, (int)Math.Round(logical * DeviceDpi / 96.0));
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var owner = Parent as CircleCheckGlyph;
            var state = owner?.CheckState ?? CheckState.Unchecked;

            // 1、去掉 Padding 后的可绘制区域。
            Rectangle area = Rectangle.FromLTRB(Padding.Left, Padding.Top,
                Width - Padding.Right, Height - Padding.Bottom);

            // 2、圆的直径取 21 逻辑像素，同时不超过区域短边减 2，给边框和焦点框留出一点空间。
            int diameter = Math.Min(Pixels(21), Math.Min(area.Width, area.Height) - 2);

            // 区域太小无法画出有效的圆时直接返回。
            if (diameter < 3)
            {
                return;
            }

            // 3、将圆心对齐到可绘制区域的中央。
            int x = area.Left + (area.Width - diameter) / 2;
            int y = area.Top + (area.Height - diameter) / 2;
            Rectangle circle = new Rectangle(x, y, diameter, diameter);

            Graphics g = e.Graphics;

            // 保存绘图状态，结束时恢复，避免影响后续绘制。
            GraphicsState saved = g.Save();

            // 开启抗锯齿，让圆形和线条边缘更平滑。
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (state == CheckState.Unchecked)
            {
                // 4、未选中：只画一个灰色空心圆环。禁用时改用系统灰色文字色。
                using (Pen pen = new Pen(Enabled ? Color.FromArgb(99, 102, 115) : SystemColors.GrayText, Pixels(1)))
                {
                    g.DrawEllipse(pen, circle);
                }
            }
            else
            {
                // 5、选中或半选：先填充一个浅色实心圆，禁用时使用灰色。
                using (SolidBrush brush = new SolidBrush(Enabled ? Color.FromArgb(239, 239, 237) : SystemColors.GrayText))
                {
                    g.FillEllipse(brush, circle);
                }

                // 6、在实心圆上画深色的标记线，线宽随直径按比例变化。
                using (Pen pen = new Pen(Color.FromArgb(30, 32, 38), diameter * 0.105f))
                {
                    pen.LineJoin = LineJoin.Round;

                    if (state == CheckState.Indeterminate)
                    {
                        // 半选：画一条水平短横线。
                        g.DrawLine(pen, x + diameter * .25f, y + diameter * .5f, x + diameter * .75f, y + diameter * .5f);
                    }
                    else
                    {
                        // 选中：画一个对勾（两段折线）。
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + diameter * .23f, y + diameter * .52f),
                            new PointF(x + diameter * .43f, y + diameter * .71f),
                            new PointF(x + diameter * .78f, y + diameter * .31f)
                        });
                    }
                }
            }

            // 恢复绘图状态。
            g.Restore(saved);

            if (owner != null && owner.DisplayFocusCue)
                ControlPaint.DrawFocusRectangle(g, area, ForeColor, owner.BackColor);
        }
    }
}