using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>内置立方体的两个固定轴测示意视图；非 VTK 渲染器、非通用纹理映射。</summary>
    internal static class CubePreviewPainter
    {
        #region 固定视图

        /// <summary>将无量纲内置立方体顶点投影至固定屏幕示意图。</summary>
        /// <param name="point">合成顶点。</param>
        /// <param name="area">普通显示区域。</param>
        /// <param name="opposite">是否使用另一组固定视图。</param>
        /// <returns>屏幕像素位置。</returns>
        private static PointF Project(Vec3 point, RectangleF area, bool opposite)
        {
            double sign = opposite ? -1 : 1;
            double x = point.X - .5, y = point.Y - .5, z = point.Z - .5;
            float scale = area.Width * .44f;
            return new PointF(area.Left + area.Width / 2 + (float)(sign * (x - y)) * scale,
                area.Top + area.Height / 2 + (float)(sign * ((x + y) * .5 - z)) * scale);
        }

        #endregion

        #region 绘制

        /// <summary>绘制固定立方体的三个可见面，另一预设展示其余三个面。</summary>
        /// <param name="graphics">调用方拥有的绘图对象。</param>
        /// <param name="bounds">画布范围。</param>
        /// <param name="preview">仅限内置固定合成快照。</param>
        /// <param name="opposite">切换另一组固定视图。</param>
        /// <param name="showMesh">是否显示对角线。</param>
        /// <param name="showLabels">是否显示区域编号。</param>
        /// <param name="showChecker">是否显示共享棋盘样式。</param>
        internal static void Draw(Graphics graphics, Rectangle bounds, SyntheticUvPreview preview,
            bool opposite, bool showMesh, bool showLabels, bool showChecker)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            // 1、按当前画布剪裁，空间不足时只清除背景。
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SetClip(bounds, CombineMode.Intersect);
                using (var background = new SolidBrush(FireflyTheme.ReferenceCanvasBack))
                    graphics.FillRectangle(background, bounds);
                var area = UvAtlasPainter.GetViewport(bounds);
                if (area.IsEmpty) return;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                // 2、固定示例的两组可见面互补；不执行任意网格的遮挡分析。
                int[] visible = opposite ? new[] { 0, 2, 5 } : new[] { 1, 3, 4 };
                using (var fill = new SolidBrush(FireflyTheme.SelectionBack))
                using (var outline = new Pen(FireflyTheme.InputBorder))
                using (var text = new SolidBrush(FireflyTheme.Text))
                using (var center = new StringFormat { Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center })
                {
                    foreach (int chart in visible)
                    {
                        // 每个固定区域由两个三角面组成，和二维区域使用同一份编号。
                        int face = chart * 2;
                        var first = preview.Mesh.Faces[face];
                        var second = preview.Mesh.Faces[face + 1];
                        PointF a = Project(preview.Mesh.Vertices[first.A], area, opposite);
                        PointF b = Project(preview.Mesh.Vertices[first.B], area, opposite);
                        PointF c = Project(preview.Mesh.Vertices[first.C], area, opposite);
                        PointF d = Project(preview.Mesh.Vertices[second.C], area, opposite);
                        var polygon = new[] { a, b, c, d };
                        if (showChecker) FixedChartPainter.Draw(graphics, chart, a, b, d);
                        else graphics.FillPolygon(fill, polygon);
                        graphics.DrawPolygon(outline, polygon);
                        if (showMesh) graphics.DrawLine(outline, a, c);
                        if (showLabels)
                        {
                            var middle = new PointF((a.X + c.X) / 2, (a.Y + c.Y) / 2);
                            graphics.DrawString("区域 " + chart, FireflyTheme.UiFont, text, middle, center);
                        }
                    }
                }
            }
            finally
            {
                // 3、无论绘制成功或失败，均恢复宿主绘图状态。
                graphics.Restore(state);
            }
        }

        #endregion
    }
}
