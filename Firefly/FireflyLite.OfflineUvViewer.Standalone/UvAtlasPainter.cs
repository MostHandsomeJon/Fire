using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定合成 UV 图集的普通二维绘制器，不接收外部模型或设备数据。</summary>
    internal static class UvAtlasPainter
    {
        #region 显示布局

        /// <summary>画布四周留白的逻辑像素数量。</summary>
        private const int Margin = 32;

        /// <summary>计算居中的正方形显示区域，保持 U、V 屏幕比例相同。</summary>
        /// <param name="bounds">可用画布矩形。</param>
        /// <returns>有效区域，空间不足时返回空矩形。</returns>
        internal static RectangleF GetViewport(Rectangle bounds)
        {
            int side = Math.Min(bounds.Width, bounds.Height) - Margin * 2;
            if (side <= 0) return RectangleF.Empty;
            return new RectangleF(bounds.X + (bounds.Width - side) / 2f,
                bounds.Y + (bounds.Height - side) / 2f, side, side);
        }

        /// <summary>将固定示例 UV 转成画布像素位置；V 向上，屏幕 Y 向下。</summary>
        /// <param name="uv">归一化显示坐标。</param>
        /// <param name="viewport">正方形画布区域。</param>
        /// <returns>仅用于二维显示的屏幕点。</returns>
        private static PointF ToScreen(UvPreviewCoordinate uv, RectangleF viewport)
        {
            return new PointF(viewport.Left + (float)uv.U * viewport.Width,
                viewport.Bottom - (float)uv.V * viewport.Height);
        }

        /// <summary>获得固定示例区域的四个屏幕角点；绘制和鼠标检查共用此数据。</summary>
        /// <param name="preview">内置固定示例。</param>
        /// <param name="chart">区域编号。</param>
        /// <param name="area">显示区域。</param>
        /// <returns>固定四边形的屏幕角点。</returns>
        private static PointF[] GetPolygon(SyntheticUvPreview preview, int chart, RectangleF area)
        {
            int k = chart * 6;
            return new[] { ToScreen(preview.CornerCoordinates[k], area),
                ToScreen(preview.CornerCoordinates[k + 1], area),
                ToScreen(preview.CornerCoordinates[k + 2], area),
                ToScreen(preview.CornerCoordinates[k + 5], area) };
        }

        #endregion

        #region 固定区域鼠标检查

        /// <summary>检查固定图集的屏幕点击位置；不返回模型坐标。</summary>
        /// <param name="bounds">当前画布。</param>
        /// <param name="preview">内置固定示例。</param>
        /// <param name="point">鼠标像素位置。</param>
        /// <returns>命中区域编号，空白或无有效视口时为 -1。</returns>
        internal static int HitTest(Rectangle bounds, SyntheticUvPreview preview, Point point)
        {
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            RectangleF area = GetViewport(bounds);
            if (area.IsEmpty || !bounds.Contains(point)) return -1;
            // 仅检查六个固定图集的显示轮廓；不从屏幕反算三维位置。
            for (int chart = preview.ChartCount - 1; chart >= 0; chart--)
                using (var path = new GraphicsPath())
                {
                    path.AddPolygon(GetPolygon(preview, chart, area));
                    if (path.IsVisible(point)) return chart;
                }
            return -1;
        }

        #endregion

        #region 图集绘制

        /// <summary>绘制固定示例的图集区域、网格及编号，统一复用公共主题颜色。</summary>
        /// <param name="graphics">调用方拥有的绘图对象。</param>
        /// <param name="bounds">当前可见画布矩形。</param>
        /// <param name="preview">内置合成模型预览快照。</param>
        /// <param name="showMesh">是否绘制三角面边线。</param>
        /// <param name="showLabels">是否显示区域编号。</param>
        /// <param name="showChecker">是否显示与固定立方体共用的棋盘样式。</param>
        /// <param name="selectedChart">选中区域编号，-1 为未选中。</param>
        /// <exception cref="ArgumentNullException">绘图对象或示例为空。</exception>
        internal static void Draw(Graphics graphics, Rectangle bounds, SyntheticUvPreview preview,
            bool showMesh, bool showLabels, bool showChecker = false, int selectedChart = -1)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            // 1、保存调用方绘图状态；所有 GDI 资源由本方法释放，不释放共享字体。
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SetClip(bounds, CombineMode.Intersect);
                using (var background = new SolidBrush(FireflyTheme.ReferenceCanvasBack))
                    graphics.FillRectangle(background, bounds);
                RectangleF area = GetViewport(bounds);
                if (area.IsEmpty) return;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                // 2、先绘制归一化网格与边界，再按原始面顺序绘制固定区域。
                using (var grid = new Pen(FireflyTheme.ReferenceGridMinor))
                using (var outline = new Pen(FireflyTheme.InputBorder))
                using (var fill = new SolidBrush(FireflyTheme.SelectionBack))
                using (var text = new SolidBrush(FireflyTheme.Text))
                using (var minorText = new SolidBrush(FireflyTheme.ReferenceGridLabel))
                using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    for (int i = 1; i < 10; i++)
                    {
                        float offset = area.Width * i / 10f;
                        graphics.DrawLine(grid, area.Left + offset, area.Top, area.Left + offset, area.Bottom);
                        graphics.DrawLine(grid, area.Left, area.Top + offset, area.Right, area.Top + offset);
                    }
                    graphics.DrawRectangle(outline, area.X, area.Y, area.Width, area.Height);
                    for (int chart = 0; chart < preview.ChartCount; chart++)
                    {
                        // 固定立方体每区两个三角面；使用其现有角点数据，不计算真实曲面映射。
                        var polygon = GetPolygon(preview, chart, area);
                        PointF a = polygon[0], b = polygon[1], c = polygon[2], d = polygon[3];
                        graphics.FillPolygon(fill, polygon);
                        if (showChecker) FixedChartPainter.Draw(graphics, chart, a, b, d);
                        graphics.DrawPolygon(outline, polygon);
                        if (showMesh) graphics.DrawLine(outline, a, c);
                        if (showLabels)
                        {
                            var labelArea = RectangleF.FromLTRB(a.X, c.Y, c.X, a.Y);
                            graphics.DrawString("区域 " + chart, FireflyTheme.UiFont, text, labelArea, center);
                        }
                    }

                    // 3、最后叠加选中边框，不改变纹理及内部网格颜色。
                    if (selectedChart >= 0 && selectedChart < preview.ChartCount)
                        using (var highlight = new Pen(FireflyTheme.PrimaryButtonBorder, 3f))
                            graphics.DrawPolygon(highlight, GetPolygon(preview, selectedChart, area));

                    // 4、仅标注归一化坐标轴，绝不以毫米或其他物理单位标记。
                    graphics.DrawString("0", FireflyTheme.UiFont, minorText, area.Left - 12, area.Bottom + 2);
                    graphics.DrawString("U = 1", FireflyTheme.UiFont, minorText, area.Right - 36, area.Bottom + 2);
                    graphics.DrawString("V = 1", FireflyTheme.UiFont, minorText, area.Left, area.Top - 24);
                }
            }
            finally
            {
                // 即使绘制异常，也恢复宿主的剪裁及抗锯齿状态。
                graphics.Restore(state);
            }
        }

        #endregion
    }
}
