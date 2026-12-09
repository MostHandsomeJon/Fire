using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定二维图形的等比例对比绘制器，不处理真实曲面。</summary>
    internal static class ShapeComparisonPainter
    {
        #region 绘制入口

        /// <summary>在左右两块画布使用相同显示比例绘制参考及对比形状。</summary>
        /// <param name="graphics">宿主绘图对象。</param>
        /// <param name="bounds">当前画布范围。</param>
        /// <param name="sample">固定示例。</param>
        internal static void Draw(Graphics graphics, Rectangle bounds, SyntheticShapeComparison sample)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (sample == null) throw new ArgumentNullException(nameof(sample));
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            // 1、统一背景并保护宿主绘图状态；小画布仅绘制背景。
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SetClip(bounds, CombineMode.Intersect);
                using (var background = new SolidBrush(FireflyTheme.ReferenceCanvasBack))
                    graphics.FillRectangle(background, bounds);
                float half = bounds.Width / 2f;
                float scale = Math.Min((half - 24) / 3.5f, (bounds.Height - 64) / 1.5f);
                if (scale <= 0) return;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                // 2、两块区域共用尺度及对称原点，镜像、压缩不会被自动缩放掩盖。
                float baseline = bounds.Top + bounds.Height * .75f;
                var left = new PointF(bounds.Left + half / 2, baseline);
                var right = new PointF(bounds.Left + half * 1.5f, baseline);
                using (var divider = new Pen(FireflyTheme.ReferenceGridMajor))
                using (var caption = new SolidBrush(FireflyTheme.Text))
                {
                    graphics.DrawLine(divider, bounds.Left + half, bounds.Top, bounds.Left + half, bounds.Bottom);
                    graphics.DrawString("参考", FireflyTheme.UiFont, caption, bounds.Left + 8, bounds.Top + 8);
                    graphics.DrawString(sample.Name, FireflyTheme.UiFont, caption, bounds.Left + half + 8, bounds.Top + 8);
                }
                DrawShape(graphics, sample.Reference, left, scale, false);
                DrawShape(graphics, sample.Example, right, scale, sample.IsDegenerate);
            }
            finally { graphics.Restore(state); }
        }

        #endregion

        #region 固定形状绘制

        /// <summary>绘制固定三角形轮廓，退化图形仅画边。</summary>
        /// <param name="graphics">宿主绘图对象。</param>
        /// <param name="points">三个固定角点。</param>
        /// <param name="origin">屏幕原点。</param>
        /// <param name="scale">两块画布共用的显示比例。</param>
        /// <param name="degenerate">是否为零面积示例。</param>
        private static void DrawShape(Graphics graphics, IReadOnlyList<Vec3> points,
            PointF origin, float scale, bool degenerate)
        {
            var screen = new PointF[3];
            for (int i = 0; i < screen.Length; i++)
                screen[i] = new PointF(origin.X + (float)points[i].X * scale,
                    origin.Y - (float)points[i].Y * scale);

            // 使用主题填充及明确的边线；退化时没有面积填充。
            using (var fill = new SolidBrush(FireflyTheme.SelectionBack))
            using (var outline = new Pen(FireflyTheme.PrimaryButtonBorder, 2f))
            {
                if (!degenerate) graphics.FillPolygon(fill, screen);
                graphics.DrawPolygon(outline, screen);
            }
        }

        #endregion
    }
}
