using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 填充图案图标的共享 GDI+ 绘制实现：单向直线、双向直线、交叉网格、点阵。
    /// 所有图案都在给定矩形内按比例排布，颜色和线宽来自按钮的绘制上下文。
    /// </summary>
    public static class PatternIconPainter
    {
        /// <summary>
        /// 图案在矩形内的左右留白比例。线段从左到右占 8% 到 92%。
        /// </summary>
        private const float Inset = 0.08f;

        /// <summary>
        /// 四条线的纵向位置（占矩形高度的比例）。平均分布，上下留白对称。
        /// </summary>
        private static readonly float[] LineRatios = { 0.2f, 0.4f, 0.6f, 0.8f };

        /// <summary>
        /// 网格和点阵的位置（占矩形宽高的比例）。四条线 / 四列四行。
        /// </summary>
        private static readonly float[] GridRatios = { 0.15f, 0.38f, 0.62f, 0.85f };

        /// <summary>
        /// 单向直线：四条平行线，右端带箭头。
        /// </summary>
        public static void SingleLine(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            // 1、只有箭头朝右，所以只画终点箭头。
            DrawArrowLines(graphics, bounds, context, false);
        }

        /// <summary>
        /// 双向直线：四条平行线，两端都带箭头。
        /// </summary>
        public static void DoubleLine(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            // 1、两端都画箭头。
            DrawArrowLines(graphics, bounds, context, true);
        }

        /// <summary>
        /// 交叉网格：四条水平线和四条竖线交叉，无箭头。
        /// </summary>
        public static void Grid(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            // 1、参数检查。矩形太小时不画，避免除零或负坐标。
            if (!CanDraw(graphics, bounds))
            {
                return;
            }

            Color color = ColorOf(context);
            float width = StrokeOf(context);
            GraphicsState state = graphics.Save();
            try
            {
                // 2、平滑绘制，线段两端平头，与箭头图案保持一致。
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(color, width))
                {
                    pen.StartCap = LineCap.Flat;
                    pen.EndCap = LineCap.Flat;

                    // 3、四条水平线，左右两端各留 Inset。
                    float left = bounds.Left + bounds.Width * Inset;
                    float right = bounds.Left + bounds.Width * (1f - Inset);
                    foreach (float ratio in GridRatios)
                    {
                        float y = bounds.Top + bounds.Height * ratio;
                        graphics.DrawLine(pen, left, y, right, y);
                    }

                    // 4、四条竖线，上下两端各留 Inset。
                    float top = bounds.Top + bounds.Height * Inset;
                    float bottom = bounds.Top + bounds.Height * (1f - Inset);
                    foreach (float ratio in GridRatios)
                    {
                        float x = bounds.Left + bounds.Width * ratio;
                        graphics.DrawLine(pen, x, top, x, bottom);
                    }
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        /// <summary>
        /// 点阵：四行四列圆点，间距均匀。
        /// </summary>
        public static void Dots(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            // 1、参数检查。
            if (!CanDraw(graphics, bounds))
            {
                return;
            }

            // 2、圆点直径随线宽变化，线宽小时也保持可见，最小 2.5px。
            Color color = ColorOf(context);
            float diameter = Math.Max(2.5f, StrokeOf(context) * 2.2f);
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush brush = new SolidBrush(color))
                {
                    // 3、双重循环：每行每列画一个圆点，圆心落在 GridRatios 的位置上。
                    foreach (float yRatio in GridRatios)
                    {
                        float cy = bounds.Top + bounds.Height * yRatio;
                        foreach (float xRatio in GridRatios)
                        {
                            float cx = bounds.Left + bounds.Width * xRatio;
                            graphics.FillEllipse(brush, cx - diameter / 2f, cy - diameter / 2f, diameter, diameter);
                        }
                    }
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        /// <summary>
        /// 画四条水平线，每条线带箭头。bothEnds 为 true 时两端都有箭头。
        /// </summary>
        /// <param name="graphics">目标画布。</param>
        /// <param name="bounds">图标矩形。</param>
        /// <param name="context">颜色和线宽。</param>
        /// <param name="bothEnds">是否两端都有箭头。</param>
        private static void DrawArrowLines(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context, bool bothEnds)
        {
            // 1、参数检查。
            if (!CanDraw(graphics, bounds))
            {
                return;
            }

            Color color = ColorOf(context);
            float width = StrokeOf(context);
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                // 2、箭头大小按线宽缩放。AdjustableArrowCap 的宽高是相对笔宽的倍数。
                using (Pen pen = new Pen(color, width))
                using (AdjustableArrowCap arrow = new AdjustableArrowCap(3.2f, 3.2f, true))
                {
                    pen.StartCap = LineCap.Flat;
                    pen.EndCap = LineCap.Flat;
                    pen.CustomEndCap = arrow;
                    if (bothEnds)
                    {
                        // 3、双向时起点也加同样的箭头。
                        pen.CustomStartCap = arrow;
                    }

                    // 4、线段左右两端各留 Inset，纵向按 LineRatios 分布。
                    float left = bounds.Left + bounds.Width * Inset;
                    float right = bounds.Left + bounds.Width * (1f - Inset);
                    foreach (float ratio in LineRatios)
                    {
                        float y = bounds.Top + bounds.Height * ratio;
                        graphics.DrawLine(pen, left, y, right, y);
                    }
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        /// <summary>
        /// 检查画布和矩形是否可画。太小时不画，避免坐标计算出错。
        /// </summary>
        private static bool CanDraw(Graphics graphics, Rectangle bounds)
        {
            return graphics != null && bounds.Width > 4 && bounds.Height > 4;
        }

        /// <summary>
        /// 取绘制颜色。上下文为空时用白色；禁用时降低不透明度。
        /// </summary>
        private static Color ColorOf(ButtonIconRenderContext context)
        {
            if (context == null)
            {
                return Color.White;
            }

            if (!context.Enabled)
            {
                return Color.FromArgb(110, context.Color);
            }

            return context.Color;
        }

        /// <summary>
        /// 取线宽。上下文为空时用 1.5。
        /// </summary>
        private static float StrokeOf(ButtonIconRenderContext context)
        {
            return context == null ? 1.5f : context.StrokeWidth;
        }
    }
}
