using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>文件线框图标的共享 GDI+ 绘制实现。FileIcon 控件和按钮图标共用此处。</summary>
    public static class FileIconPainter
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
                float pad = Math.Max(1f, width);
                float x = bounds.Left + pad;
                float y = bounds.Top + pad;
                float w = Math.Max(1f, bounds.Width - pad * 2f);
                float h = Math.Max(1f, bounds.Height - pad * 2f);
                float fold = Math.Min(w * 0.35f, h * 0.35f);

                using (Pen pen = new Pen(color, width))
                using (GraphicsPath path = new GraphicsPath())
                {
                    pen.LineJoin = LineJoin.Round;
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;

                    path.StartFigure();
                    path.AddLine(x, y, x + w - fold, y);
                    path.AddLine(x + w - fold, y, x + w, y + fold);
                    path.AddLine(x + w, y + fold, x + w, y + h);
                    path.AddLine(x + w, y + h, x, y + h);
                    path.AddLine(x, y + h, x, y);
                    path.CloseFigure();
                    graphics.DrawPath(pen, path);

                    graphics.DrawLine(pen, x + w - fold, y, x + w - fold, y + fold);
                    graphics.DrawLine(pen, x + w - fold, y + fold, x + w, y + fold);

                    float lineLeft = x + w * 0.22f;
                    float lineRight = x + w * 0.78f;
                    float line1Y = y + h * 0.55f;
                    float line2Y = y + h * 0.72f;
                    graphics.DrawLine(pen, lineLeft, line1Y, lineRight, line1Y);
                    graphics.DrawLine(pen, lineLeft, line2Y, lineRight * 0.85f, line2Y);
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
    }
}
