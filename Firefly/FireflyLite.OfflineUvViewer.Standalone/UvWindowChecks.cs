using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>
    /// 独立固定示例的 Windows 窗口级检查。使用真实窗体、按钮及绘制控件，
    /// 通过可重复的合成事件验证联动；不接入 VTK、外部模型、工程或设备。
    /// </summary>
    internal static class UvWindowChecks
    {
        #region 测试入口

        /// <summary>在 STA 线程执行五组窗口级检查，失败返回非零退出码。</summary>
        /// <returns>全部通过为 0，否则为 1。</returns>
        internal static int Run()
        {
            try
            {
                Check("window preferences and lifetime", PreferencesAndLifetime);
                Check("window fixed chart event and repaint", ChartEvents);
                Check("window repeated modal analysis", RepeatedAnalysis);
                Check("window toolbar and minimum layout", ResponsiveLayout);
                Check("window repeated render and release", RepeatedRenderAndRelease);
                Console.WriteLine("Offline UV window checks: 5 / 5");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        #endregion

        #region 窗口级检查

        /// <summary>验证真实主窗口恢复、保存、重置、关闭及重新打开后的状态。</summary>
        private static void PreferencesAndLifetime()
        {
            WithDirectory(directory =>
            {
                string path = Path.Combine(directory, "display.preferences");
                var initial = PreviewDisplayPreferences.Defaults()
                    .WithAtlas(false, false, false, true).WithAnalysis(4, true);
                Require(PreviewPreferencesStore.Save(path, initial, out _), "seed preferences");
                string original = File.ReadAllText(path);

                // 1、加载实际文件后建立窗体，断言真实控件而非内部字段。
                var loaded = PreviewPreferencesStore.Load(path, out string message);
                using (var form = new OfflineUvViewerForm(loaded, path, message))
                {
                    ShowWindow(form);
                    var mesh = Find<CheckBox>(form, item => item.Text == "三角网格");
                    var labels = Find<CheckBox>(form, item => item.Text == "区域编号");
                    var checker = Find<CheckBox>(form, item => item.Text == "固定棋盘");
                    var opposite = Find<CheckBox>(form, item => item.Text == "另一固定视图");
                    var atlas = Find<UvAtlasControl>(form, item => true);
                    var cube = Find<CubePreviewControl>(form, item => true);
                    // 主题断言直接检查真实按钮及复选框属性，避免重复样式再次分叉。
                    foreach (string name in new[] { "取消选中", "变形指标演示", "保存显示配置", "恢复默认显示" })
                        RequireThemedButton(Find<Button>(form, item => item.Text == name));
                    Require(mesh.AccessibleName == mesh.Text && mesh.Font.Equals(FireflyTheme.UiFont), "theme option");
                    Require(!mesh.Checked && !labels.Checked && !checker.Checked && opposite.Checked,
                        "restored checkboxes");
                    Require(atlas.Visible && cube.Visible && atlas.IsHandleCreated && cube.IsHandleCreated,
                        "child handles");
                    Require(atlas.ClientSize.Width > 64 && cube.ClientSize.Width > 64 &&
                        atlas.ClientSize.Height > 64 && cube.ClientSize.Height > 64, "usable initial layout");
                    Require(Status(form).Contains("已恢复显示配置") &&
                        Status(form).Contains("未选中"), "initial status");

                    // 2、切换控件及窗口尺寸，直到主动保存之前都不修改磁盘。
                    mesh.Checked = true;
                    form.ClientSize = new Size(800, 480);
                    System.Windows.Forms.Application.DoEvents();
                    Require(File.ReadAllText(path) == original, "no implicit write");
                    Require(atlas.ClientSize.Width > 64 && cube.ClientSize.Width > 64 &&
                        atlas.ClientSize.Height > 64 && cube.ClientSize.Height > 64, "resized layout");
                    Find<Button>(form, item => item.Text == "保存显示配置").PerformClick();
                    var persisted = PreviewPreferencesStore.Load(path, out message);
                    Require(persisted.Mesh && !persisted.Labels && !persisted.Checker && persisted.Opposite &&
                        persisted.SampleIndex == 4 && persisted.AllSamples, "button saves all six preferences");
                    Require(Status(form).Contains("显示配置已保存"), "save status");
                    string saved = File.ReadAllText(path);

                    // 3、重置仅作用于窗口，关闭程序也不能写回未保存的默认值。
                    Find<Button>(form, item => item.Text == "恢复默认显示").PerformClick();
                    Require(mesh.Checked && labels.Checked && checker.Checked && !opposite.Checked,
                        "default checkboxes");
                    Require(Status(form).Contains("尚未保存") && File.ReadAllText(path) == saved,
                        "reset not persisted");
                    form.Close();
                    Require(form.IsDisposed && atlas.IsDisposed && cube.IsDisposed, "form and controls disposed");
                    Require(File.ReadAllText(path) == saved, "close no implicit write");
                }

                // 4、新窗口仍恢复最后一次主动保存的偏好。
                loaded = PreviewPreferencesStore.Load(path, out message);
                using (var reopened = new OfflineUvViewerForm(loaded, path, message))
                {
                    ShowWindow(reopened);
                    Require(Find<CheckBox>(reopened, item => item.Text == "三角网格").Checked &&
                        !Find<CheckBox>(reopened, item => item.Text == "区域编号").Checked &&
                        Find<CheckBox>(reopened, item => item.Text == "另一固定视图").Checked, "reopened preferences");
                    reopened.Close();
                    Require(reopened.IsDisposed, "reopened disposed");
                }
            });
        }

        /// <summary>经实际控件鼠标事件入口验证固定区域双向联动、可见性、重绘和取消。</summary>
        private static void ChartEvents()
        {
            var preferences = PreviewDisplayPreferences.Defaults().WithAtlas(false, false, false, false);
            using (var form = new OfflineUvViewerForm(preferences, null, "独立窗口检查"))
            {
                ShowWindow(form);
                var atlas = Find<UvAtlasControl>(form, item => true);
                var cube = Find<CubePreviewControl>(form, item => true);
                var opposite = Find<CheckBox>(form, item => item.Text == "另一固定视图");
                var clear = Find<Button>(form, item => item.Text == "取消选中");

                // 1、在固定图集的区域 0 内部构造鼠标事件，由真实控件事件处理器提交编号。
                var area = UvAtlasPainter.GetViewport(atlas.ClientRectangle);
                Require(!area.IsEmpty, "atlas area");
                var point = new Point((int)(area.Left + .165 * area.Width),
                    (int)(area.Bottom - .325 * area.Height));
                MouseDown(atlas, MouseButtons.Left, point);
                Require(opposite.Checked && clear.Enabled && Status(form).Contains("选中区域 0"),
                    "atlas selection reveals chart");
                Require(HasHighlight(atlas) && HasHighlight(cube), "actual control bitmap shared highlight");

                // 2、手动切换保留选中区域；不可见时只有二维图集保留高亮。
                opposite.Checked = false;
                Require(Status(form).Contains("当前立方体视图不可见") &&
                    HasHighlight(atlas) && !HasHighlight(cube), "hidden selection");

                // 3、固定立方体正向视图顶部区域 1 的内部位置。
                area = UvAtlasPainter.GetViewport(cube.ClientRectangle);
                Require(!area.IsEmpty, "cube area");
                var top = new Point((int)(area.Left + area.Width * .5),
                    (int)(area.Top + area.Height * .28));
                MouseDown(cube, MouseButtons.Left, top);
                Require(!opposite.Checked && Status(form).Contains("选中区域 1") &&
                    HasHighlight(atlas) && HasHighlight(cube), "cube selection");
                MouseDown(atlas, MouseButtons.Right, new Point(2, 2));
                Require(Status(form).Contains("选中区域 1"), "right click leaves selection");
                clear.PerformClick();
                Require(!clear.Enabled && Status(form).Contains("未选中") &&
                    !HasHighlight(atlas) && !HasHighlight(cube), "clear button");

                // 4、空白和 Esc 同样通过窗口或控件事件入口清除。
                MouseDown(atlas, MouseButtons.Left, point);
                MouseDown(atlas, MouseButtons.Left, new Point(2, 2));
                Require(!clear.Enabled, "blank clears");
                MouseDown(atlas, MouseButtons.Left, point);
                var key = new KeyEventArgs(Keys.Escape);
                RaiseEventEntry(form, "OnKeyDown", key);
                Require(key.Handled && key.SuppressKeyPress && !clear.Enabled &&
                    Status(form).Contains("未选中"), "escape clears");
                form.Close();
                Require(form.IsDisposed, "chart window disposed");
            }
        }

        /// <summary>从主窗口实际按钮重复打开模态分析窗口，验证偏好传回及释放。</summary>
        private static void RepeatedAnalysis()
        {
            WithDirectory(directory =>
            {
                string path = Path.Combine(directory, "display.preferences");
                var preferences = PreviewDisplayPreferences.Defaults().WithAnalysis(4, true);
                using (var form = new OfflineUvViewerForm(preferences, path, "独立窗口检查"))
                {
                    ShowWindow(form);
                    // 1、每轮通过真实按钮进入模态消息循环；验证前一轮传回的状态。
                    RunAnalysisDialog(form, 4, true, 5, false);
                    RunAnalysisDialog(form, 5, false, 2, true);
                    RunAnalysisDialog(form, 2, true, 0, false);
                    Require(!File.Exists(path), "dialog close no implicit write");

                    // 2、父窗口主动保存后读取实际文件，确认最新分析偏好已经传回。
                    Find<Button>(form, item => item.Text == "保存显示配置").PerformClick();
                    var saved = PreviewPreferencesStore.Load(path, out string message);
                    Require(saved.SampleIndex == 0 && !saved.AllSamples && saved.Mesh &&
                        message == "已恢复显示配置", "dialog preferences returned to parent");
                    form.Close();
                    Require(form.IsDisposed, "parent disposed");
                }
            });
        }

        #endregion

        #region 布局及短周期资源检查

        /// <summary>检查主窗口及分析窗口的常规、缩小与最小尺寸；不改变系统 DPI。</summary>
        private static void ResponsiveLayout()
        {
            var preferences = PreviewDisplayPreferences.Defaults();
            using (var main = new OfflineUvViewerForm(preferences, null, "独立布局检查"))
            {
                ShowWindow(main);
                var toolbar = Find<FlowLayoutPanel>(main, item => true);
                var atlas = Find<UvAtlasControl>(main, item => true);
                var cube = Find<CubePreviewControl>(main, item => true);
                // 1、尺寸变化后处理实际布局消息；确认工具栏内全部操作控件未被裁切。
                foreach (var size in new[] { main.Size, new Size(800, 480), main.MinimumSize })
                {
                    main.Size = size;
                    System.Windows.Forms.Application.DoEvents();
                    RequireToolbarLayout(toolbar, main);
                    Require(atlas.Visible && cube.Visible && atlas.ClientSize.Width > 64 &&
                        atlas.ClientSize.Height > 64 && cube.ClientSize.Width > 64 &&
                        cube.ClientSize.Height > 64, "main canvas usable: " + main.Size);
                    Require(!atlas.Bounds.IntersectsWith(cube.Bounds), "main canvases disjoint");
                    Console.WriteLine("LAYOUT main " + main.Size + " toolbar " + toolbar.Size);
                }
                main.Close();
                Require(main.IsDisposed, "layout main disposed");
            }

            // 2、分析窗口作为普通测试窗体展示；模态行为仍由既有第三组检查负责。
            using (var analysis = new ShapeComparisonForm(preferences))
            {
                ShowWindow(analysis);
                var toolbar = Find<FlowLayoutPanel>(analysis, item => true);
                var report = Find<TextBox>(analysis, item => item.AccessibleName == "固定图形指标报告");
                foreach (var size in new[] { analysis.Size, new Size(760, 520), analysis.MinimumSize })
                {
                    analysis.Size = size;
                    System.Windows.Forms.Application.DoEvents();
                    RequireToolbarLayout(toolbar, analysis);
                    Require(report.Visible && report.ClientSize.Width > 64 && report.ClientSize.Height > 48,
                        "report usable: " + analysis.Size);
                    Require(!toolbar.RectangleToScreen(toolbar.ClientRectangle).IntersectsWith(
                        report.RectangleToScreen(report.ClientRectangle)), "toolbar and report disjoint");
                    Console.WriteLine("LAYOUT analysis " + analysis.Size + " toolbar " + toolbar.Size);
                }
                analysis.Close();
                Require(analysis.IsDisposed, "layout analysis disposed");
            }
        }

        /// <summary>检查实际工具栏及全部子控件边界，允许正常换行但不允许重叠。</summary>
        /// <param name="toolbar">实际窗口内的工具栏。</param>
        /// <param name="owner">工具栏所属窗体。</param>
        private static void RequireToolbarLayout(FlowLayoutPanel toolbar, Form owner)
        {
            Require(toolbar.Visible && owner.RectangleToScreen(owner.ClientRectangle).Contains(
                toolbar.RectangleToScreen(toolbar.ClientRectangle)), "toolbar inside window: " + owner.Size);
            for (int i = 0; i < toolbar.Controls.Count; i++)
            {
                Control child = toolbar.Controls[i];
                // Bounds 均处于同一父控件坐标系，不依赖桌面绝对位置或显示器原点。
                Require(child.Visible && child.Width > 0 && child.Height > 0 &&
                    toolbar.ClientRectangle.Contains(child.Bounds),
                    "toolbar control clipped: " + child.Text + " at " + owner.Size);
                for (int j = 0; j < i; j++)
                    Require(!child.Bounds.IntersectsWith(toolbar.Controls[j].Bounds),
                        "toolbar overlap: " + child.Text);
            }
        }

        /// <summary>记录短周期重复创建、绘制、关闭后的资源计数与控件释放结果。</summary>
        private static void RepeatedRenderAndRelease()
        {
            // 1、先预热两轮，避免将首次字体及窗口系统初始化误记为泄漏。
            int originalCount = System.Windows.Forms.Application.OpenForms.Count;
            for (int i = 0; i < 2; i++) RunRenderCycle();
            LogResources("warmup");

            // 2、两批各八轮，逐轮检查窗口、子控件及句柄释放；记录而不设置武断的资源阈值。
            for (int batch = 1; batch <= 2; batch++)
            {
                for (int i = 0; i < 8; i++)
                {
                    RunRenderCycle();
                    Require(System.Windows.Forms.Application.OpenForms.Count == originalCount,
                        "unexpected open form after cycle");
                }
                LogResources("batch" + batch);
            }
        }

        /// <summary>运行一次独立固定示例的窗口显示、实际位图绘制及释放。</summary>
        private static void RunRenderCycle()
        {
            var preferences = PreviewDisplayPreferences.Defaults();
            using (var form = new OfflineUvViewerForm(preferences, null, "短周期资源检查"))
            {
                ShowWindow(form);
                var atlas = Find<UvAtlasControl>(form, item => true);
                var cube = Find<CubePreviewControl>(form, item => true);
                // 1、实际切换普通显示复选项，并使用真实画布进行 GDI+ 位图绘制。
                Find<CheckBox>(form, item => item.Text == "固定棋盘").Checked = false;
                RenderControl(atlas);
                RenderControl(cube);
                form.Close();
                Require(form.IsDisposed && !form.IsHandleCreated && atlas.IsDisposed &&
                    !atlas.IsHandleCreated && cube.IsDisposed && !cube.IsHandleCreated,
                    "main render cycle release");
            }

            using (var form = new ShapeComparisonForm(preferences))
            {
                ShowWindow(form);
                var choices = Find<ComboBox>(form, item => true);
                choices.SelectedIndex = 5;
                var report = Find<TextBox>(form, item => item.AccessibleName == "固定图形指标报告");
                Require(report.Text.Contains("退化：是"), "cycle report");
                form.Close();
                Require(form.IsDisposed && !form.IsHandleCreated &&
                    choices.IsDisposed && !choices.IsHandleCreated &&
                    report.IsDisposed && !report.IsHandleCreated, "analysis cycle release");
            }
            System.Windows.Forms.Application.DoEvents();
        }

        /// <summary>将普通显示控件实际绘制到临时位图并立即释放位图资源。</summary>
        /// <param name="control">固定示例控件。</param>
        private static void RenderControl(Control control)
        {
            Require(control.Width > 0 && control.Height > 0, "render control size");
            using (var bitmap = new Bitmap(control.Width, control.Height))
                control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        }

        /// <summary>记录当前进程句柄、GDI 及 USER 对象数量，供日志对比。</summary>
        /// <param name="stage">计数采样阶段。</param>
        private static void LogResources(string stage)
        {
            using (var process = Process.GetCurrentProcess())
            {
                process.Refresh();
                // GetGuiResources 为 Windows 普通界面资源计数；零值不能证明计数调用有效。
                uint gdi = GetGuiResources(process.Handle, 0);
                uint user = GetGuiResources(process.Handle, 1);
                Console.WriteLine("RESOURCE " + stage + " handles=" + process.HandleCount +
                    " gdi=" + gdi + " user=" + user + " (zero may mean unavailable)");
            }
        }

        /// <summary>读取当前 Windows 进程的 GUI 对象计数，仅用于测试诊断。</summary>
        /// <param name="process">当前进程句柄。</param>
        /// <param name="flags">0 为 GDI 对象，1 为 USER 对象。</param>
        /// <returns>对象数量；零值可能表示无对象或调用失败。</returns>
        [DllImport("user32.dll")]
        private static extern uint GetGuiResources(IntPtr process, uint flags);

        #endregion

        #region 模态窗口与控件辅助

        /// <summary>使用实际分析窗口的控件检查并关闭一次模态对话框。</summary>
        /// <param name="parent">实际父窗口。</param>
        /// <param name="initialIndex">预期恢复的样本。</param>
        /// <param name="initialAll">预期恢复的报告范围。</param>
        /// <param name="nextIndex">本轮修改的样本。</param>
        /// <param name="nextAll">本轮修改的报告范围。</param>
        private static void RunAnalysisDialog(OfflineUvViewerForm parent, int initialIndex,
            bool initialAll, int nextIndex, bool nextAll)
        {
            ShapeComparisonForm opened = null;
            Exception failure = null;
            using (var timer = new Timer { Interval = 25 })
            {
                timer.Tick += (sender, args) =>
                {
                    // 定时器只用于测试进入模态消息循环，不依赖真实鼠标或剪贴板。
                    foreach (Form window in System.Windows.Forms.Application.OpenForms)
                        if (window is ShapeComparisonForm candidate && candidate.Visible)
                        {
                            opened = candidate;
                            break;
                        }
                    if (opened == null) return;
                    timer.Stop();
                    try
                    {
                        var choices = Find<ComboBox>(opened, item => true);
                        var all = Find<CheckBox>(opened, item => item.Text == "汇总全部样本");
                        var report = Find<TextBox>(opened, item => item.AccessibleName == "固定图形指标报告");
                        Require(opened.Modal && opened.IsHandleCreated && choices.SelectedIndex == initialIndex &&
                            all.Checked == initialAll && report.ReadOnly, "dialog initial state");
                        Require(report.Text.Contains(initialAll ? "全部固定样本" : "当前样本"),
                            "restored report scope");
                        choices.SelectedIndex = nextIndex;
                        all.Checked = nextAll;
                        Require(opened.Preferences.SampleIndex == nextIndex &&
                            opened.Preferences.AllSamples == nextAll, "analysis preference changed");
                        Require(report.Text.Contains(nextAll ? "全部固定样本" : "当前样本"),
                            "report updated");
                        Require(report.Text.Contains("[" + (nextIndex + 1).ToString("D2",
                            System.Globalization.CultureInfo.InvariantCulture) + "]"), "selected report");
                        var previous = Find<Button>(opened, item => item.Text == "上一项");
                        var next = Find<Button>(opened, item => item.Text == "下一项");
                        RequireThemedButton(previous);
                        RequireThemedButton(next);
                        RequireThemedButton(Find<Button>(opened, item => item.Text == "复制报告"));
                        Require(all.AccessibleName == all.Text && all.Font.Equals(FireflyTheme.UiFont), "analysis theme option");
                        Require(previous.Enabled == (nextIndex > 0) && next.Enabled == (nextIndex < 5),
                            "navigation boundaries");
                        // 调用实际导航按钮，再返回目标项以验证事件处理而非仅检查数据。
                        if (nextIndex > 0)
                        {
                            previous.PerformClick();
                            Require(choices.SelectedIndex == nextIndex - 1, "previous button event");
                            next.PerformClick();
                        }
                        else
                        {
                            next.PerformClick();
                            Require(choices.SelectedIndex == 1, "next button event");
                            previous.PerformClick();
                        }
                        Require(choices.SelectedIndex == nextIndex, "navigation return");
                    }
                    catch (Exception error) { failure = error; }
                    finally { opened.Close(); }
                };
                timer.Start();
                try { Find<Button>(parent, item => item.Text == "变形指标演示").PerformClick(); }
                finally { timer.Stop(); }
            }
            if (failure != null) throw new InvalidOperationException("analysis dialog check failed", failure);
            Require(opened != null && opened.IsDisposed && parent.Enabled && parent.Visible,
                "modal closed and disposed");
        }

        /// <summary>显示普通测试窗体并处理本线程当前窗口消息。</summary>
        /// <param name="form">待显示的测试窗体。</param>
        private static void ShowWindow(Form form)
        {
            form.Show();
            System.Windows.Forms.Application.DoEvents();
            Require(form.Visible && form.IsHandleCreated, "window shown");
        }

        /// <summary>在实际控件树递归查找唯一符合条件的控件。</summary>
        /// <typeparam name="T">预期控件类型。</typeparam>
        /// <param name="root">控件树根。</param>
        /// <param name="match">匹配条件。</param>
        /// <returns>已找到的控件；缺失时抛出测试错误。</returns>
        private static T Find<T>(Control root, Predicate<T> match) where T : Control
        {
            T result = FindOrNull(root, match);
            if (result == null) throw new InvalidOperationException("Missing control: " + typeof(T).Name);
            return result;
        }

        /// <summary>递归搜索子控件，不读取私有业务字段。</summary>
        /// <typeparam name="T">预期控件类型。</typeparam>
        /// <param name="root">当前控件。</param>
        /// <param name="match">匹配条件。</param>
        /// <returns>匹配控件或 null。</returns>
        private static T FindOrNull<T>(Control root, Predicate<T> match) where T : Control
        {
            if (root is T typed && match(typed)) return typed;
            foreach (Control child in root.Controls)
            {
                T result = FindOrNull(child, match);
                if (result != null) return result;
            }
            return null;
        }

        /// <summary>读取主窗口实际状态标签。</summary>
        /// <param name="form">当前主窗口。</param>
        /// <returns>可见状态文字。</returns>
        private static string Status(Form form) =>
            Find<Label>(form, item => item.Text.StartsWith("固定合成模型 |", StringComparison.Ordinal)).Text;

        /// <summary>调用控件受保护鼠标事件入口，不移动真实系统鼠标。</summary>
        /// <param name="control">固定示例控件。</param>
        /// <param name="button">合成鼠标按键。</param>
        /// <param name="point">控件内固定像素位置。</param>
        private static void MouseDown(Control control, MouseButtons button, Point point) =>
            RaiseEventEntry(control, "OnMouseDown", new MouseEventArgs(button, 1, point.X, point.Y, 0));

        /// <summary>仅在测试中调用实际受保护事件方法，不改写控件内部状态。</summary>
        /// <param name="control">接收事件的真实控件。</param>
        /// <param name="name">受保护事件入口名称。</param>
        /// <param name="args">合成事件参数。</param>
        private static void RaiseEventEntry(Control control, string name, EventArgs args)
        {
            var method = control.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null) throw new InvalidOperationException("Missing event entry: " + name);
            method.Invoke(control, new object[] { args });
        }

        /// <summary>通过实际控件 DrawToBitmap 检查高亮颜色；本组已关闭棋盘与编号。</summary>
        /// <param name="control">普通固定图形显示控件。</param>
        /// <returns>存在明确高亮像素时为 true。</returns>
        private static bool HasHighlight(Control control)
        {
            using (var bitmap = new Bitmap(control.Width, control.Height))
            {
                control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                int target = FireflyTheme.PrimaryButtonBorder.ToArgb();
                int count = 0;
                for (int y = 0; y < bitmap.Height; y++)
                    for (int x = 0; x < bitmap.Width; x++)
                        if (bitmap.GetPixel(x, y).ToArgb() == target && ++count > 20) return true;
                return false;
            }
        }

        #endregion

        #region 通用检查辅助

        /// <summary>验证实际按钮采用统一的公共主题及辅助功能名称。</summary>
        /// <param name="button">已加入实际窗体的普通操作按钮。</param>
        private static void RequireThemedButton(Button button)
        {
            Require(button.FlatStyle == FlatStyle.Flat && !button.UseVisualStyleBackColor &&
                button.Font.Equals(FireflyTheme.UiFont) && button.AccessibleName == button.Text &&
                button.BackColor == FireflyTheme.SecondaryButtonBack &&
                button.ForeColor == FireflyTheme.ActionButtonText &&
                button.FlatAppearance.BorderColor == FireflyTheme.SecondaryButtonBorder &&
                button.FlatAppearance.MouseOverBackColor == FireflyTheme.SecondaryButtonHover &&
                button.FlatAppearance.MouseDownBackColor == FireflyTheme.SecondaryButtonPressed,
                "shared button theme: " + button.Text);
        }


        /// <summary>在独立临时目录内执行检查，不读取真实用户配置。</summary>
        /// <param name="action">待执行的目录检查。</param>
        private static void WithDirectory(Action<string> action)
        {
            string path = Path.Combine(Path.GetTempPath(), "offline-uv-window-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            try { action(path); }
            finally { Directory.Delete(path, true); }
        }

        /// <summary>执行单组检查并在全部断言通过后打印标记。</summary>
        /// <param name="name">检查名称。</param>
        /// <param name="action">检查方法。</param>
        private static void Check(string name, Action action)
        {
            action();
            Console.WriteLine("PASS " + name);
        }

        /// <summary>断言条件，失败时报告对应检查名称。</summary>
        /// <param name="condition">实际条件。</param>
        /// <param name="message">失败说明。</param>
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        #endregion
    }
}
