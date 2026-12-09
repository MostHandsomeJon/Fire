using System;
using System.Drawing;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>使用 Windows GDI+ 位图验证真实二维绘图器，不创建 VTK 对象。</summary>
    internal static class UvViewerChecks
    {
        #region 测试入口

        /// <summary>执行固定四项显示检查。</summary>
        /// <returns>全部通过返回 0，任一失败返回 1。</returns>
        internal static int Run()
        {
            try
            {
                Check("viewport", Viewport);
                Check("fixed chart pixels", ChartPixels);
                Check("mesh option pixels", MeshOption);
                Check("small canvas and graphics state", SmallCanvas);
                Console.WriteLine("Offline UV viewer checks: 4 / 4");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        #endregion

        #region 固定检查

        /// <summary>宽、高画布都保持居中的正方形；过小区域明确为空。</summary>
        private static void Viewport()
        {
            Require(UvAtlasPainter.GetViewport(new Rectangle(0, 0, 400, 300)) ==
                new RectangleF(82, 32, 236, 236), "wide viewport");
            Require(UvAtlasPainter.GetViewport(new Rectangle(10, 20, 300, 400)) ==
                new RectangleF(42, 102, 236, 236), "tall viewport");
            Require(UvAtlasPainter.GetViewport(new Rectangle(0, 0, 40, 50)).IsEmpty, "small viewport");
        }

        /// <summary>六个区域的内部像素确实着色，区域间隔保持背景或网格颜色。</summary>
        private static void ChartPixels()
        {
            using (var bitmap = new Bitmap(400, 400))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var bounds = new Rectangle(0, 0, 400, 400);
                var preview = SyntheticUvPreview.CreateCube();
                UvAtlasPainter.Draw(graphics, bounds, preview, false, false);
                var area = UvAtlasPainter.GetViewport(bounds);
                // 固定示例各区域取内部、非边缘像素，避免抗锯齿误差。
                for (int chart = 0; chart < preview.ChartCount; chart++)
                {
                    var uv = preview.CornerCoordinates[chart * 6];
                    int x = (int)(area.Left + (uv.U + .1) * area.Width);
                    int y = (int)(area.Bottom - (uv.V + .12) * area.Height);
                    Require(bitmap.GetPixel(x, y).ToArgb() == FireflyTheme.SelectionBack.ToArgb(),
                        "chart fill " + chart);
                }
                Require(bitmap.GetPixel(5, 5).ToArgb() == FireflyTheme.ReferenceCanvasBack.ToArgb(), "background");
                int gapX = (int)(area.Left + .33 * area.Width);
                int gapY = (int)(area.Bottom - .35 * area.Height);
                Require(bitmap.GetPixel(gapX, gapY).ToArgb() != FireflyTheme.SelectionBack.ToArgb(), "chart gap");
            }
        }

        /// <summary>切换三角网格选项会改变真实绘制像素，但不改变背景。</summary>
        private static void MeshOption()
        {
            using (var withMesh = new Bitmap(400, 400))
            using (var withoutMesh = new Bitmap(400, 400))
            using (var a = Graphics.FromImage(withMesh))
            using (var b = Graphics.FromImage(withoutMesh))
            {
                var bounds = new Rectangle(0, 0, 400, 400);
                var preview = SyntheticUvPreview.CreateCube();
                UvAtlasPainter.Draw(a, bounds, preview, true, false);
                UvAtlasPainter.Draw(b, bounds, preview, false, false);
                int changed = 0;
                for (int y = 0; y < 400; y++)
                    for (int x = 0; x < 400; x++)
                        if (withMesh.GetPixel(x, y).ToArgb() != withoutMesh.GetPixel(x, y).ToArgb()) changed++;
                Require(changed > 0, "mesh toggle changes pixels");
                Require(withMesh.GetPixel(5, 5).ToArgb() == withoutMesh.GetPixel(5, 5).ToArgb(), "background unchanged");
            }
        }

        /// <summary>空间不足时不绘制图集且恢复调用方剪裁状态。</summary>
        private static void SmallCanvas()
        {
            using (var bitmap = new Bitmap(64, 64))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Magenta);
                graphics.SetClip(new Rectangle(8, 8, 30, 30));
                var before = graphics.ClipBounds;
                UvAtlasPainter.Draw(graphics, new Rectangle(0, 0, 40, 40), SyntheticUvPreview.CreateCube(), true, true);
                Require(graphics.ClipBounds == before, "clip restored");
                Require(bitmap.GetPixel(0, 0).ToArgb() == Color.Magenta.ToArgb(), "outside clip untouched");
                Require(bitmap.GetPixel(16, 16).ToArgb() == FireflyTheme.ReferenceCanvasBack.ToArgb(), "small canvas background");
            }
        }

        #endregion

        #region 辅助方法

        /// <summary>执行单组检查并输出通过标记。</summary>
        /// <param name="name">检查名称。</param>
        /// <param name="check">待执行检查。</param>
        private static void Check(string name, Action check)
        {
            check();
            Console.WriteLine("PASS " + name);
        }

        /// <summary>条件不满足时抛出带检查名称的异常。</summary>
        /// <param name="condition">实际条件。</param>
        /// <param name="name">检查名称。</param>
        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
        }

        #endregion
    }
}
