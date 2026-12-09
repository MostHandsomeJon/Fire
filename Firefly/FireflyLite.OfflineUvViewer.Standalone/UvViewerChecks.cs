using System;
using System.Drawing;
using System.IO;
using System.Text;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>使用 Windows GDI+ 位图验证真实二维及固定立方体示意绘图器，不创建 VTK 对象。</summary>
    internal static class UvViewerChecks
    {
        #region 测试入口

        /// <summary>执行固定二十项显示、报告及配置检查。</summary>
        /// <returns>全部通过返回 0，任一失败返回 1。</returns>
        internal static int Run()
        {
            try
            {
                Check("viewport", Viewport);
                Check("fixed chart pixels", ChartPixels);
                Check("mesh option pixels", MeshOption);
                Check("small canvas and graphics state", SmallCanvas);
                Check("atlas checker colors", AtlasCheckerColors);
                Check("complementary cube views", CubeViews);
                Check("cube display options and clip", CubeOptions);
                Check("selection state", SelectionState);
                Check("fixed atlas screen hits", AtlasHits);
                Check("fixed cube screen hits", CubeHits);
                Check("selection highlight and clear", SelectionHighlight);
                Check("shape comparison scale", ShapeScale);
                Check("shape degeneration and clip", ShapeDegeneration);
                Check("shape sample navigation", ShapeNavigation);
                Check("shape report scope", ShapeReportScope);
                Check("shape report invariant and invalid metrics", ShapeReportFormat);
                Check("preference snapshot isolation", PreferenceIsolation);
                Check("preference save replace and load", PreferenceRoundTrip);
                Check("missing and invalid preference fallback", PreferenceFallback);
                Check("preference save failure retains target", PreferenceSaveFailure);
                Console.WriteLine("Offline UV viewer checks: 20 / 20");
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

        #region 固定棋盘及立方体检查

        /// <summary>二维图集实际像素与共享棋盘的深浅主题颜色一致。</summary>
        private static void AtlasCheckerColors()
        {
            using (var bitmap = new Bitmap(400, 400))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var bounds = new Rectangle(0, 0, 400, 400);
                var preview = SyntheticUvPreview.CreateCube();
                UvAtlasPainter.Draw(graphics, bounds, preview, false, false, true);
                var area = UvAtlasPainter.GetViewport(bounds);
                for (int chart = 0; chart < preview.ChartCount; chart++)
                {
                    var uv = preview.CornerCoordinates[chart * 6];
                    int x = (int)(area.Left + (uv.U + .03625) * area.Width);
                    int y = (int)(area.Bottom - (uv.V + .03625) * area.Height);
                    int nextX = (int)(area.Left + (uv.U + .10875) * area.Width);
                    Require(bitmap.GetPixel(x, y).ToArgb() == FixedChartPainter.GetColor(chart, false).ToArgb(),
                        "light chart " + chart);
                    Require(bitmap.GetPixel(nextX, y).ToArgb() == FixedChartPainter.GetColor(chart, true).ToArgb(),
                        "dark chart " + chart);
                }
            }
        }

        /// <summary>两组固定视图实际包含互补区域颜色，背景保持一致。</summary>
        private static void CubeViews()
        {
            using (var first = new Bitmap(400, 400))
            using (var second = new Bitmap(400, 400))
            using (var a = Graphics.FromImage(first))
            using (var b = Graphics.FromImage(second))
            {
                var bounds = new Rectangle(0, 0, 400, 400);
                var preview = SyntheticUvPreview.CreateCube();
                CubePreviewPainter.Draw(a, bounds, preview, false, false, false, true);
                CubePreviewPainter.Draw(b, bounds, preview, true, false, false, true);
                // 以内部精确色像素验证区域出现；边界抗锯齿颜色不参与统计。
                for (int chart = 0; chart < 6; chart++)
                {
                    bool front = chart == 1 || chart == 3 || chart == 4;
                    Color color = FixedChartPainter.GetColor(chart, false);
                    Require(CountColor(front ? first : second, color) > 100, "visible chart " + chart);
                    Require(CountColor(front ? second : first, color) == 0, "hidden chart " + chart);
                }
                Require(first.GetPixel(0, 0).ToArgb() == FireflyTheme.ReferenceCanvasBack.ToArgb(),
                    "cube background");
            }
        }

        /// <summary>关闭棋盘使用普通填充，且立方体绘制恢复剪裁状态。</summary>
        private static void CubeOptions()
        {
            using (var bitmap = new Bitmap(400, 400))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Magenta);
                graphics.SetClip(new Rectangle(10, 10, 380, 380));
                var before = graphics.ClipBounds;
                CubePreviewPainter.Draw(graphics, new Rectangle(0, 0, 400, 400),
                    SyntheticUvPreview.CreateCube(), false, false, false, false);
                Require(graphics.ClipBounds == before, "cube clip restored");
                Require(bitmap.GetPixel(0, 0).ToArgb() == Color.Magenta.ToArgb(), "outside untouched");
                Require(CountColor(bitmap, FireflyTheme.SelectionBack) > 100, "plain fill");
                Require(CountColor(bitmap, FixedChartPainter.GetColor(1, false)) == 0, "checker disabled");
            }
        }

        #endregion

        #region 固定区域选择检查

        /// <summary>状态去重、自动显示、手动切换保留选择及取消选择均有明确规则。</summary>
        private static void SelectionState()
        {
            var state = new FixedChartSelection();
            int events = 0;
            state.Changed += (sender, args) => events++;
            Require(state.SelectedChart == -1 && !state.Opposite, "initial selection");
            state.Select(0);
            Require(state.SelectedChart == 0 && state.Opposite && events == 1, "auto reveal");
            state.Select(0);
            Require(events == 1, "no duplicate event");
            state.SetOpposite(false);
            Require(state.SelectedChart == 0 && !state.Opposite && events == 2, "manual view retains selection");
            state.Select(0);
            Require(state.Opposite && events == 3, "reselect reveals");
            state.Select(-1);
            state.Select(-1);
            Require(state.SelectedChart == -1 && state.Opposite && events == 4, "clear retains view");
            try { state.Select(6); throw new InvalidOperationException("invalid region accepted"); }
            catch (ArgumentOutOfRangeException) { }
            Require(events == 4 && state.SelectedChart == -1, "invalid unchanged");
        }

        /// <summary>固定图集六个内部点均命中正确区域；间隔、外部和小画布返回空白。</summary>
        private static void AtlasHits()
        {
            var preview = SyntheticUvPreview.CreateCube();
            var bounds = new Rectangle(0, 0, 400, 400);
            var area = UvAtlasPainter.GetViewport(bounds);
            for (int chart = 0; chart < 6; chart++)
            {
                var point = new Point((int)(area.Left + (.165 + chart % 3 * .33) * area.Width),
                    (int)(area.Bottom - (.325 + chart / 3 * .33) * area.Height));
                Require(UvAtlasPainter.HitTest(bounds, preview, point) == chart, "atlas hit " + chart);
            }
            Require(UvAtlasPainter.HitTest(bounds, preview, new Point(143, 240)) == -1, "atlas gap");
            Require(UvAtlasPainter.HitTest(bounds, preview, new Point(-1, 5)) == -1, "atlas outside");
            Require(UvAtlasPainter.HitTest(new Rectangle(0, 0, 40, 40), preview, new Point(20, 20)) == -1,
                "atlas small");
        }

        /// <summary>两组固定视图的独立已知内部点返回相应编号，空白不命中。</summary>
        private static void CubeHits()
        {
            var preview = SyntheticUvPreview.CreateCube();
            var bounds = new Rectangle(0, 0, 400, 400);
            var points = new[] { new Point(200, 126), new Point(274, 237), new Point(126, 237) };
            int[] front = { 1, 3, 4 }, back = { 0, 5, 2 };
            for (int i = 0; i < points.Length; i++)
            {
                Require(CubePreviewPainter.HitTest(bounds, preview, false, points[i]) == front[i], "front hit " + i);
                Require(CubePreviewPainter.HitTest(bounds, preview, true, points[i]) == back[i], "back hit " + i);
            }
            Require(CubePreviewPainter.HitTest(bounds, preview, false, new Point(5, 5)) == -1, "cube blank");
            Require(CubePreviewPainter.HitTest(new Rectangle(0, 0, 40, 40), preview, true, new Point(20, 20)) == -1,
                "cube small");
        }

        /// <summary>真实位图验证同一区域的高亮、不可见区域不高亮以及取消后的恢复。</summary>
        private static void SelectionHighlight()
        {
            using (var atlas = new Bitmap(400, 400))
            using (var cube = new Bitmap(400, 400))
            using (var a = Graphics.FromImage(atlas))
            using (var b = Graphics.FromImage(cube))
            {
                var bounds = new Rectangle(0, 0, 400, 400);
                var preview = SyntheticUvPreview.CreateCube();
                var highlight = FireflyTheme.PrimaryButtonBorder;
                // 关闭棋盘、文字、网格，确保精确主题高亮色只来自选中边框。
                UvAtlasPainter.Draw(a, bounds, preview, false, false, false, 1);
                CubePreviewPainter.Draw(b, bounds, preview, false, false, false, false, 1);
                Require(CountColor(atlas, highlight) > 100 && CountColor(cube, highlight) > 100, "shared highlight");
                CubePreviewPainter.Draw(b, bounds, preview, true, false, false, false, 1);
                Require(CountColor(cube, highlight) == 0, "hidden selection no outline");
                UvAtlasPainter.Draw(a, bounds, preview, false, false, false, -1);
                CubePreviewPainter.Draw(b, bounds, preview, false, false, false, false, -1);
                Require(CountColor(atlas, highlight) == 0 && CountColor(cube, highlight) == 0, "cleared");
            }
        }

        #endregion

        #region 固定变形示意绘制检查

        /// <summary>同尺度位图中拉伸样本右侧填充面积大于参考，不以独立适应缩放掩盖差异。</summary>
        private static void ShapeScale()
        {
            using (var bitmap = new Bitmap(800, 400))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var sample = SyntheticShapeComparison.CreateExamples()[1];
                ShapeComparisonPainter.Draw(graphics, new Rectangle(0, 0, 800, 400), sample);
                int left = 0, right = 0;
                int target = FireflyTheme.SelectionBack.ToArgb();
                for (int y = 0; y < 400; y++)
                    for (int x = 0; x < 800; x++)
                        if (bitmap.GetPixel(x, y).ToArgb() == target)
                        {
                            if (x < 400) left++; else right++;
                        }
                Require(left > 100 && right > left * 1.35 && right < left * 1.65, "common scale stretch");
            }
        }

        /// <summary>退化示例右侧无面积填充，并且绘制恢复剪裁。</summary>
        private static void ShapeDegeneration()
        {
            using (var bitmap = new Bitmap(800, 400))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Magenta);
                graphics.SetClip(new Rectangle(5, 5, 790, 390));
                var clip = graphics.ClipBounds;
                ShapeComparisonPainter.Draw(graphics, new Rectangle(0, 0, 800, 400),
                    SyntheticShapeComparison.CreateExamples()[5]);
                Require(graphics.ClipBounds == clip && bitmap.GetPixel(0, 0).ToArgb() == Color.Magenta.ToArgb(),
                    "shape clip restored");
                int left = 0, right = 0;
                int target = FireflyTheme.SelectionBack.ToArgb();
                for (int y = 0; y < 400; y++)
                    for (int x = 0; x < 800; x++)
                        if (bitmap.GetPixel(x, y).ToArgb() == target)
                        {
                            if (x < 400) left++; else right++;
                        }
                Require(left > 100 && right == 0, "degenerate no fill");
            }
        }

        #endregion

        #region 固定样本与报告检查

        /// <summary>样本导航具有固定边界、重复选择去重及独立窗口状态。</summary>
        private static void ShapeNavigation()
        {
            var session = new ShapeComparisonSession();
            var other = new ShapeComparisonSession();
            int notifications = 0;
            session.Changed += (sender, args) => notifications++;
            Require(session.Samples.Count == 6 && session.SelectedIndex == 0 && !session.CanPrevious &&
                session.CanNext, "initial navigation");
            session.Previous();
            session.Select(0);
            Require(notifications == 0, "initial boundary deduplicated");
            session.Next();
            Require(session.SelectedIndex == 1 && session.Current.Name == "横向拉伸" &&
                notifications == 1, "next sample");
            session.Select(5);
            session.Next();
            Require(!session.CanNext && session.Current.IsDegenerate && notifications == 2, "last boundary");
            session.Previous();
            Require(session.Current.IsReversed && notifications == 3, "previous sample");
            try { session.Select(-1); throw new InvalidOperationException("invalid selection accepted"); }
            catch (ArgumentOutOfRangeException) { }
            Require(session.SelectedIndex == 4 && notifications == 3 && other.SelectedIndex == 0,
                "invalid unchanged and independent session");
        }

        /// <summary>当前报告与全部报告使用相同数据且汇总不改变当前样本。</summary>
        private static void ShapeReportScope()
        {
            var session = new ShapeComparisonSession();
            session.Select(1);
            string current = ShapeComparisonReport.Build(session, false);
            Require(current.Contains("[02] 横向拉伸") && current.Contains("面积比例：1.500") &&
                !current.Contains("[01]") && !current.Contains("[03]"), "current scope");
            string all = ShapeComparisonReport.Build(session, true);
            int last = -1;
            for (int i = 0; i < 6; i++)
            {
                int position = all.IndexOf("[" + (i + 1).ToString("D2",
                    System.Globalization.CultureInfo.InvariantCulture) + "] " + session.Samples[i].Name,
                    StringComparison.Ordinal);
                Require(position > last, "fixed report order " + i);
                last = position;
            }
            Require(session.SelectedIndex == 1 && current == ShapeComparisonReport.Build(session, false),
                "report scope does not change selection");
        }

        /// <summary>区域文化不会改变报告小数，退化及反向结果有明确文字。</summary>
        private static void ShapeReportFormat()
        {
            var session = new ShapeComparisonSession();
            var thread = System.Threading.Thread.CurrentThread;
            var original = thread.CurrentCulture;
            try
            {
                thread.CurrentCulture = new System.Globalization.CultureInfo("en-US");
                string first = ShapeComparisonReport.Build(session, true);
                thread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
                Require(first == ShapeComparisonReport.Build(session, true), "invariant report");
                session.Select(4);
                Require(ShapeComparisonReport.Build(session, false).Contains("绕序：反向"), "mirror report");
                session.Select(5);
                string degenerate = ShapeComparisonReport.Build(session, false);
                Require(degenerate.Contains("最大内角差：不可用（退化）") && degenerate.Contains("绕序：不可用") &&
                    degenerate.Contains("退化：是") && degenerate.Contains("非 STL 展开误差"),
                    "degenerate and report boundary");
            }
            finally { thread.CurrentCulture = original; }
        }

        #endregion

        #region 普通显示配置检查

        /// <summary>偏好快照更新保留另一窗口设置，且默认状态独立。</summary>
        private static void PreferenceIsolation()
        {
            var original = PreviewDisplayPreferences.Defaults();
            var updated = original.WithAnalysis(4, true).WithAtlas(false, false, false, true);
            Require(original.Mesh && original.Labels && original.Checker && !original.Opposite &&
                original.SampleIndex == 0 && !original.AllSamples, "defaults unchanged");
            Require(!updated.Mesh && !updated.Labels && !updated.Checker && updated.Opposite &&
                updated.SampleIndex == 4 && updated.AllSamples, "independent update");
            var next = updated.WithAnalysis(2, false);
            Require(!next.Mesh && next.Opposite && next.SampleIndex == 2 && updated.SampleIndex == 4,
                "analysis preserves atlas");
        }

        /// <summary>首次保存、替换旧文件及全部字段恢复使用实际临时目录验证。</summary>
        private static void PreferenceRoundTrip()
        {
            WithPreferenceDirectory(directory =>
            {
                string path = Path.Combine(directory, "display.preferences");
                var original = PreviewDisplayPreferences.Defaults();
                Require(PreviewPreferencesStore.Save(path, original, out _), "first save");
                var changed = original.WithAtlas(false, false, false, true).WithAnalysis(5, true);
                Require(PreviewPreferencesStore.Save(path, changed, out _), "replace");
                var loaded = PreviewPreferencesStore.Load(path, out string message);
                Require(!loaded.Mesh && !loaded.Labels && !loaded.Checker && loaded.Opposite &&
                    loaded.SampleIndex == 5 && loaded.AllSamples && message == "已恢复显示配置", "all fields restored");
                Require(Directory.GetFiles(directory).Length == 1, "temporary removed");
            });
        }

        /// <summary>缺失、截断、非法字段、未知格式及超长配置整体回退且原文件不变。</summary>
        private static void PreferenceFallback()
        {
            WithPreferenceDirectory(directory =>
            {
                string path = Path.Combine(directory, "display.preferences");
                var missing = PreviewPreferencesStore.Load(path, out string message);
                Require(missing.Mesh && missing.SampleIndex == 0 && message.Contains("未保存") &&
                    !File.Exists(path), "missing no implicit write");
                const string good = "FireflyOfflineUvPreferences:1\nMesh=False\nLabels=False\nChecker=False\nOpposite=True\nSampleIndex=5\nAllSamples=True\n";
                foreach (string invalid in new[] { "bad", good.Replace(":1", ":2"),
                    good.Replace("SampleIndex=5", "SampleIndex=6"), good.Replace("Mesh=False", "Mesh=Maybe"),
                    good.Replace("Labels=False\n", ""), good + "Mesh=True\n", new string('x', 4097) })
                {
                    File.WriteAllText(path, invalid, new UTF8Encoding(false));
                    var loaded = PreviewPreferencesStore.Load(path, out message);
                    Require(loaded.Mesh && loaded.Labels && loaded.Checker && !loaded.Opposite &&
                        loaded.SampleIndex == 0 && !loaded.AllSamples && message.Contains("读取失败"), "invalid fallback");
                    Require(File.ReadAllText(path) == invalid, "invalid file unchanged");
                }
                File.WriteAllBytes(path, new byte[] { 0xff, 0xfe, 0xff });
                Require(PreviewPreferencesStore.Load(path, out message).Mesh && message.Contains("读取失败"), "invalid UTF8");
            });
        }

        /// <summary>目标被独占时保存失败，原文件及本次临时文件清理均可检查。</summary>
        private static void PreferenceSaveFailure()
        {
            WithPreferenceDirectory(directory =>
            {
                string path = Path.Combine(directory, "display.preferences");
                Require(PreviewPreferencesStore.Save(path, PreviewDisplayPreferences.Defaults(), out _), "seed");
                string before = File.ReadAllText(path);
                using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    Require(!PreviewPreferencesStore.Save(path,
                        PreviewDisplayPreferences.Defaults().WithAnalysis(3, true), out string message)
                        && message.Contains("保存失败"), "locked save fails");
                Require(File.ReadAllText(path) == before, "old file retained");
                Require(Directory.GetFiles(directory).Length == 1, "failed temporary removed");
            });
        }

        /// <summary>创建独立测试目录并在正常或异常结束后清理，不访问用户真实配置。</summary>
        /// <param name="check">使用测试目录的检查逻辑。</param>
        private static void WithPreferenceDirectory(Action<string> check)
        {
            string directory = Path.Combine(Path.GetTempPath(), "offline-uv-prefs-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try { check(directory); }
            finally { Directory.Delete(directory, true); }
        }

        #endregion

        #region 辅助方法

        /// <summary>统计位图中与指定主题颜色精确一致的像素数。</summary>
        /// <param name="bitmap">普通测试位图。</param>
        /// <param name="color">目标颜色。</param>
        /// <returns>颜色一致的像素数。</returns>
        private static int CountColor(Bitmap bitmap, Color color)
        {
            int count = 0;
            int target = color.ToArgb();
            for (int y = 0; y < bitmap.Height; y++)
                for (int x = 0; x < bitmap.Width; x++)
                    if (bitmap.GetPixel(x, y).ToArgb() == target) count++;
            return count;
        }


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
