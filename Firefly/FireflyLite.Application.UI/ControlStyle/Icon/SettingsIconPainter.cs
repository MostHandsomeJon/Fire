using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>设置/齿轮图标的共享 GDI+ 绘制实现。SettingsIcon 控件和按钮图标共用此处。</summary>
    public static class SettingsIconPainter
    {
        public static void Draw(Graphics graphics, Rectangle bounds, Color color, float strokeWidth)
        {
            if (graphics == null || bounds.Width <= 2 || bounds.Height <= 2) return;

            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                float width = Math.Max(1f, strokeWidth);
                float pad = Math.Max(1.5f, width);
                float size = Math.Min(bounds.Width, bounds.Height) - pad * 2f;
                if (size < 4f) return;

                float cx = bounds.Left + bounds.Width / 2f;
                float cy = bounds.Top + bounds.Height / 2f;
                float outerR = size / 2f;
                float innerR = outerR * 0.38f;
                float hubR = outerR * 0.22f;
                float toothOut = outerR * 0.92f;
                float toothIn = outerR * 0.62f;

                using (Pen pen = new Pen(color, width))
                using (GraphicsPath gear = new GraphicsPath())
                {
                    pen.LineJoin = LineJoin.Round;
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;

                    graphics.DrawEllipse(pen, cx - outerR, cy - outerR, outerR * 2f, outerR * 2f);

                    const int teeth = 6;
                    for (int i = 0; i < teeth; i++)
                    {
                        double a0 = (Math.PI * 2d * i) / teeth - Math.PI / 2d;
                        double a1 = a0 + Math.PI / teeth;
                        double a2 = a0 + (Math.PI * 2d) / teeth;

                        PointF p0 = Polar(cx, cy, toothOut, a0);
                        PointF p1 = Polar(cx, cy, toothOut, a0 + Math.PI / (teeth * 3));
                        PointF p2 = Polar(cx, cy, toothIn, a1 - Math.PI / (teeth * 4));
                        PointF p3 = Polar(cx, cy, toothIn, a1 + Math.PI / (teeth * 4));
                        PointF p4 = Polar(cx, cy, toothOut, a2 - Math.PI / (teeth * 3));

                        if (i == 0) gear.AddLine(p0, p1);
                        else gear.AddLine(gear.GetLastPoint(), p1);
                        gear.AddLine(p1, p2);
                        gear.AddLine(p2, p3);
                        gear.AddLine(p3, p4);
                    }
                    gear.CloseFigure();
                    graphics.DrawPath(pen, gear);

                    graphics.DrawEllipse(pen, cx - hubR, cy - hubR, hubR * 2f, hubR * 2f);
                    graphics.DrawEllipse(pen, cx - innerR, cy - innerR, innerR * 2f, innerR * 2f);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        public static void Draw(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            Color color = context == null ? Color.White : context.Color;
            float stroke = context == null ? 1.5f : context.StrokeWidth;
            Draw(graphics, bounds, color, stroke);
        }

        private static PointF Polar(float cx, float cy, float radius, double angle)
        {
            return new PointF(
                cx + (float)(Math.Cos(angle) * radius),
                cy + (float)(Math.Sin(angle) * radius));
        }
    }
}
