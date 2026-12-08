using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using FireflyLite.Application.Main.Presenters;
using FireflyLite.Application.Main.Services;
using FireflyLite.Application.ProjectEditor;
using FireflyLite.Model.Project;
using System.Windows.Forms;
using FireflyLite.Application.Main.Views;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.ControlStyle.Panel;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>限定普通工程文档主界面区域，不启动 Shell 或连接任何设备。</summary>
    [TestClass]
    public sealed class MainProjectViewTests
    {
        /// <summary>首次进入无工程时，列表及摘要为空，编辑入口禁用。</summary>
        [TestMethod]
        public void MainProject_InitialEmptySummary()
        {
            using (var view = new MainView())
            {
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                Assert.AreEqual(0, choices.Items.Count);
                Assert.IsNull(view.SelectedProjectPath);
                Assert.IsFalse(Field<Control>(view, "_editProjectButton").Enabled);
                Assert.AreEqual("—", Field<Label>(view, "currentProjectValue").Text);
                Assert.AreEqual("0 个", Field<Label>(view, "objectCountValue").Text);
            }
        }

        /// <summary>同名工程按路径区分；程序刷新不触发用户选择意图。</summary>
        [TestMethod]
        public void MainProject_ChoicesPreservePathIdentityAndSilentRefresh()
        {
            using (var view = new MainView())
            {
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                const string first = @"C:\Examples\A.firefly";
                const string second = @"C:\Examples\B.firefly";
                var entries = new[]
                {
                    new KeyValuePair<string, string>(first, "同名工程"),
                    new KeyValuePair<string, string>(second, "同名工程")
                };
                int events = 0;
                view.SelectProjectRequested += (sender, args) => events++;
                // 1、使用不同路径模拟正式索引，不读取任何外部文件。
                view.SetProjectChoices(entries, second);
                Assert.AreEqual(2, choices.Items.Count);
                Assert.AreEqual(second, view.SelectedProjectPath);
                StringAssert.Contains(choices.Items[0].ToString(), first);
                StringAssert.Contains(choices.Items[1].ToString(), second);
                Assert.AreEqual(0, events);
                // 2、模拟控件已提交选择的回调，仅验证意图转发。
                choices.SelectedIndex = 0;
                Assert.AreEqual(0, events);
                typeof(MainView).GetMethod("OnProjectChoiceCommitted", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(view, new object[] { choices, EventArgs.Empty });
                Assert.AreEqual(1, events);
                Assert.AreEqual(first, view.SelectedProjectPath);
                // 3、模拟宿主取消切换后恢复正式选中项，不再次触发选择。
                view.SetProjectChoices(entries, second);
                Assert.AreEqual(second, view.SelectedProjectPath);
                Assert.AreEqual(1, events);
            }
        }

        /// <summary>真实工程选择框的空列表占位及按长文本扩展能力，不产生伪选择。</summary>
        [TestMethod]
        public void MainProject_ChoicePlaceholderAndExpandedDropDown()
        {
            using (var view = new MainView())
            using (var ordinary = new DarkComboBox())
            {
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                var tips = Field<ToolTip>(view, "_projectTips");
                Assert.AreEqual("暂无工程，请浏览或新建", choices.PlaceholderText);
                Assert.AreEqual(choices.PlaceholderText, tips.GetToolTip(choices));
                Assert.IsTrue(choices.AutoExpandDropDownWidth);
                Assert.IsFalse(ordinary.AutoExpandDropDownWidth, "默认不改变其他公共下拉框行为");
                int intents = 0;
                view.SelectProjectRequested += (sender, args) => intents++;
                string path = @"C:\Examples\" + new string('a', 180) + ".firefly";
                var entries = new[] { new KeyValuePair<string, string>(path, "同名"),
                    new KeyValuePair<string, string>(@"C:\Other\A.firefly", "同名") };
                // 1、恢复已登记条目，但没有正式工程时不选中首项。
                view.SetProjectChoices(entries, null);
                Assert.AreEqual("请选择工程", choices.PlaceholderText);
                Assert.AreEqual(-1, choices.SelectedIndex);
                Assert.AreEqual(2, choices.Items.Count);
                Assert.IsNull(view.SelectedProjectPath);
                // 2、调用实际展开布局计算，长文本只扩大原生弹出列表，不拉伸外壳。
                var fit = typeof(DarkComboBox).GetMethod("FitDropDownSize", BindingFlags.Instance | BindingFlags.NonPublic);
                var native = (ComboBox)choices.Controls[0];
                int shellWidth = choices.Width;
                choices.AutoExpandDropDownWidth = false;
                fit.Invoke(choices, null);
                int baseline = native.DropDownWidth;
                choices.AutoExpandDropDownWidth = true;
                fit.Invoke(choices, null);
                Assert.AreEqual(shellWidth, choices.Width);
                Assert.IsTrue(native.DropDownWidth >= baseline);
                Assert.IsTrue(native.DropDownWidth <= Math.Max(baseline, Screen.FromControl(choices).WorkingArea.Width));
                if (Screen.FromControl(choices).WorkingArea.Width > baseline)
                    Assert.IsTrue(native.DropDownWidth > baseline);
                // 3、恢复空列表，不产生选择意图或伪路径。
                view.SetProjectChoices(new KeyValuePair<string, string>[0], null);
                Assert.AreEqual("暂无工程，请浏览或新建", choices.PlaceholderText);
                Assert.AreEqual(0, choices.Items.Count);
                Assert.AreEqual(0, intents);
            }
        }

        /// <summary>摘要刷新只改变描述区域，不清空已有工程选择列表。</summary>
        [TestMethod]
        public void MainProject_SummaryDoesNotClearChoices()
        {
            using (var view = new MainView())
            {
                const string path = @"C:\Examples\Document.firefly";
                view.SetProjectChoices(new[] { new KeyValuePair<string, string>(path, "示例") }, path);
                view.SetProject("示例", "样品材质", "蓝色", "12 × 8 × 6 mm", 3);
                // 1、正式普通文档描述完整投影到现有标签。
                Assert.AreEqual("样品材质", Field<Label>(view, "currentProjectValue").Text);
                Assert.AreEqual("蓝色", Field<Label>(view, "modelSourceValue").Text);
                Assert.AreEqual("12 × 8 × 6 mm", Field<Label>(view, "workpieceSizeValue").Text);
                Assert.AreEqual("3 个", Field<Label>(view, "objectCountValue").Text);
                Assert.IsTrue(Field<Control>(view, "_editProjectButton").Enabled);
                // 2、摘要变化不重复登记或清空工程索引。
                Assert.AreEqual(1, Field<DarkComboBox>(view, "darkComboBox1").Items.Count);
                Assert.AreEqual(path, view.SelectedProjectPath);
                view.SetProject(null, "—", "—", "—", 0);
                Assert.IsFalse(Field<Control>(view, "_editProjectButton").Enabled);
                Assert.AreEqual(1, Field<DarkComboBox>(view, "darkComboBox1").Items.Count);
            }
        }

        /// <summary>普通工程摘要完整提示、路径身份及独立窗口资源不受显示刷新影响。</summary>
        [TestMethod]
        public void MainProject_SummaryPresentationRetainsFullTextAndPath()
        {
            using (var view = new MainView())
            using (var other = new MainView())
            {
                var value = Field<Label>(view, "currentProjectValue");
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                var tips = Field<ToolTip>(view, "_projectTips");
                Assert.AreNotSame(tips, Field<ToolTip>(other, "_projectTips"));
                Assert.IsTrue(value.AutoEllipsis);
                Assert.IsFalse(value.AutoSize);
                Assert.IsFalse(value.TabStop);
                Assert.AreEqual("工件材质", value.AccessibleName);
                const string path = @"C:\Examples\LongName.firefly";
                int events = 0;
                view.SelectProjectRequested += (sender, args) => events++;
                view.SetProjectChoices(new[] { new KeyValuePair<string, string>(path, "普通工程") }, path);
                string material = "普通描述：" + new string('字', 160);
                view.SetProject("普通工程", material, "蓝色", "—", 2);
                Assert.AreEqual(material, value.Text);
                Assert.AreEqual(material, tips.GetToolTip(value));
                Assert.AreEqual(material, value.AccessibleDescription);
                Assert.AreEqual(path, choices.AccessibleDescription);
                Assert.AreEqual(path, tips.GetToolTip(choices));
                Assert.AreEqual("—", Field<Label>(other, "currentProjectValue").Text);
                Assert.AreEqual(0, events);
                view.SetProjectChoices(new KeyValuePair<string, string>[0], null);
                Assert.IsNull(view.SelectedProjectPath);
                Assert.AreEqual("尚未选择工程", choices.AccessibleDescription);
                Assert.AreEqual(0, events);
            }
        }

        /// <summary>普通工程区域使用公共页面背景与独立分区标题字体，不改变控件父级。</summary>
        [TestMethod]
        public void MainProject_SharedPageThemeAndSectionTitle()
        {
            using (var first = new MainView())
            using (var second = new MainView())
            {
                var section = Field<SectionPanel>(first, "_projectPanel");
                var otherSection = Field<SectionPanel>(second, "_projectPanel");
                var summary = Field<TableLayoutPanel>(first, "tableLayoutPanel1");
                Assert.AreEqual(FireflyTheme.ContentBack, first.BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, Field<TableLayoutPanel>(first, "_layout").BackColor);
                Assert.AreEqual(FireflyTheme.Divider, Field<SplitContainer>(first, "_split").BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, Field<Control>(first, "_sideLayout").BackColor);
                Assert.AreEqual(FireflyTheme.Border, section.BorderColor);
                Assert.AreEqual(FireflyTheme.ContentBack, section.HeaderBackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, section.ContentPanel.BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, summary.BackColor);
                Assert.AreEqual(FireflyTheme.MutedText, section.IconColor);
                Assert.AreSame(FireflyTheme.SectionTitleFont, section.TitleFont);
                Assert.AreSame(section.TitleFont, otherSection.TitleFont);
                Assert.AreSame(section.ContentPanel, summary.Parent);
                Assert.AreEqual(11F, section.TitleFont.SizeInPoints);
                Assert.IsTrue(section.TitleFont.Bold);

                // 页面释放不得释放应用级共享字体；另一个页面仍可读取及绘制标题。
                first.Dispose();
                Assert.AreEqual(11F, otherSection.TitleFont.SizeInPoints);
                Assert.IsTrue(otherSection.TitleFont.Bold);
                Assert.AreEqual("—", Field<Label>(second, "currentProjectValue").Text);
            }
        }

        /// <summary>主界面分割容器按逻辑宽度计算 DPI、合法最小尺寸与不足空间的回退。</summary>
        [TestMethod]
        public void MainProject_SideSplitLogicalWidthAndDpiBounds()
        {
            // 1、使用正式布局计算入口，模拟 96、120、144、192 DPI 的纯尺寸输入。
            var calculate = typeof(MainView).GetMethod("CalculateSideSplitDistance",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(calculate);
            foreach (var pair in new[] { new[] { 96, 1480 }, new[] { 120, 1371 },
                new[] { 144, 1262 }, new[] { 192, 1044 } })
            {
                Assert.AreEqual(pair[1], (int)calculate.Invoke(null,
                    new object[] { 1920, 4, 360, 360, pair[0] }));
            }

            // 2、狭窄窗口必须保证合法左侧最小值；右侧最小值更大时以实际约束优先。
            Assert.AreEqual(360, (int)calculate.Invoke(null, new object[] { 740, 4, 360, 360, 96 }));
            Assert.AreEqual(1416, (int)calculate.Invoke(null, new object[] { 1920, 4, 360, 500, 96 }));
            // 3、临时不足空间不能产生非法分割距离；不写入布局并等待下一次尺寸通知。
            Assert.AreEqual(-1, (int)calculate.Invoke(null, new object[] { 720, 4, 360, 360, 96 }));
            Assert.AreEqual(-1, (int)calculate.Invoke(null, new object[] { 0, 4, 360, 360, 96 }));
        }

        /// <summary>实际 MainView 缩放后保持合法右栏、工程分区控件及统一标题字体。</summary>
        [TestMethod]
        public void MainProject_ActualSideLayoutResizePreservesThemeAndState()
        {
            using (var view = new MainView())
            {
                var split = Field<SplitContainer>(view, "_split");
                var project = Field<SectionPanel>(view, "_projectPanel");
                var device = Field<SectionPanel>(view, "_devicePanel");
                var camera = Field<SectionPanel>(view, "sectionPanel1");
                var summary = Field<TableLayoutPanel>(view, "tableLayoutPanel1");
                var actions = Field<TableLayoutPanel>(view, "_projectActions");
                var status = Field<Label>(view, "projectStatusValue");
                Assert.AreEqual(FireflyTheme.ContentBack, split.Panel1.BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, split.Panel2.BackColor);
                Assert.AreSame(FireflyTheme.SectionTitleFont, project.TitleFont);
                Assert.AreSame(project.TitleFont, device.TitleFont);
                Assert.AreSame(project.TitleFont, camera.TitleFont);

                // 1、仅设置普通离线摘要，尺寸变化不得重新创建控件或修改正式工程数据。
                view.SetProject("布局测试", "材质", "颜色", "—", 2);
                view.SetProjectStatus("工程已加载", false, false);
                foreach (int width in new[] { 1920, 1280, 1600, 1920 })
                {
                    view.Size = new System.Drawing.Size(width, 900);
                    view.PerformLayout();
                    split.PerformLayout();
                    int available = split.ClientSize.Width - split.SplitterWidth;
                    int target = (int)Math.Round(436 * split.DeviceDpi / 96d);
                    Assert.IsTrue(available >= split.Panel1MinSize + split.Panel2MinSize);
                    int expected = Math.Max(split.Panel1MinSize,
                        Math.Min(available - split.Panel2MinSize, available - target));
                    Assert.AreEqual(expected, split.SplitterDistance);

                    // 2、状态行与等宽操作行仍属于原摘要布局，状态不能覆盖按钮行。
                    Assert.AreSame(project.ContentPanel, summary.Parent);
                    Assert.AreSame(summary, status.Parent);
                    Assert.AreSame(summary, actions.Parent);
                    Assert.IsTrue(summary.GetRow(status) < summary.GetRow(actions));
                    Assert.AreEqual("布局测试", Field<Label>(view, "projectNameValue").Text);
                    Assert.AreEqual("工程已加载", status.Text);
                    Assert.IsTrue(Field<Control>(view, "_editProjectButton").Enabled);
                }
            }
        }

        /// <summary>真实主界面缩短高度时保留右栏分区及纵向滚动范围，恢复高度时继续使用原控件。</summary>
        [TestMethod]
        public void MainProject_ShortViewportRetainsScrollableCameraArea()
        {
            using (var view = new MainView())
            {
                var host = Field<Panel>(view, "_sideScrollHost");
                var table = Field<TableLayoutPanel>(view, "_sideLayout");
                var camera = Field<SectionPanel>(view, "sectionPanel1");
                var project = Field<SectionPanel>(view, "_projectPanel");
                var device = Field<SectionPanel>(view, "_devicePanel");
                var image = Field<PictureBox>(view, "_image");
                var empty = Field<Label>(view, "_empty");

                // 1、先缩短页面，执行实际控件布局；所有分区仍属于同一个可滚动宿主。
                view.SetProject("低高度布局", "材质", "颜色", "—", 2);
                view.Size = new System.Drawing.Size(1280, 540);
                view.PerformLayout();
                host.PerformLayout();
                table.PerformLayout();
                Assert.IsTrue(host.AutoScroll);
                Assert.AreSame(host, table.Parent);
                Assert.AreSame(table, camera.Parent);
                Assert.AreSame(table, project.Parent);
                Assert.AreSame(table, device.Parent);
                Assert.AreEqual(FireflyTheme.ContentBack, host.BackColor);
                Assert.IsTrue(table.Height > host.ClientSize.Height);
                Assert.IsTrue(host.AutoScrollMinSize.Height > host.ClientSize.Height);

                // 2、真实分区边界不得重叠，图像占位仍有非零空间，末行处于可滚动内容范围内。
                Assert.IsTrue(project.Bottom <= device.Top);
                Assert.IsTrue(device.Bottom <= camera.Top);
                Assert.IsTrue(camera.Bottom <= table.ClientSize.Height);
                Assert.IsTrue(Math.Max(empty.Height, image.Height) > 0);
                Assert.IsTrue(host.DisplayRectangle.Height >= camera.Bottom);

                // 3、恢复宽裕高度，不重建控件，也不改变正式工程摘要。
                view.Size = new System.Drawing.Size(1600, 1200);
                view.PerformLayout();
                host.PerformLayout();
                table.PerformLayout();
                Assert.AreSame(camera, Field<SectionPanel>(view, "sectionPanel1"));
                Assert.IsTrue(table.Height >= host.ClientSize.Height);
                Assert.AreEqual("低高度布局", Field<Label>(view, "projectNameValue").Text);
            }
        }

        /// <summary>使用合成离线图片验证预览区切换、缺失图片反馈及缩放后的显示状态。</summary>
        [TestMethod]
        public void MainProject_OfflineCameraPreviewSurvivesResize()
        {
            using (var view = new MainView())
            using (var brightness = new System.Drawing.Bitmap(64, 48))
            using (var depth = new System.Drawing.Bitmap(80, 60))
            {
                var picture = Field<PictureBox>(view, "_image");
                var resolution = Field<Label>(view, "resolutionLabel");
                var empty = Field<Label>(view, "_empty");
                var expand = Field<Control>(view, "_expand");

                // 1、只向现有预览接口传入本地合成图片，不创建设备或采集服务。
                view.SetLatestFrame(brightness, depth, null, new DateTime(2026, 1, 1, 10, 0, 0));
                Assert.IsNotNull(picture.Image);
                Assert.AreNotSame(brightness, picture.Image);
                Assert.AreEqual("分辨率：64 × 48", resolution.Text);
                Assert.IsTrue(expand.Enabled);

                // 2、切换已有的离线预览类型，确认缺失帧不会沿用前一种图像。
                Click(view, "depthButton");
                Assert.AreEqual("分辨率：80 × 60", resolution.Text);
                Click(view, "heightButton");
                Assert.IsNull(picture.Image);
                Assert.AreEqual("分辨率：—", resolution.Text);
                Assert.IsFalse(expand.Enabled);
                StringAssert.Contains(empty.Text, "本次采集未提供");

                // 3、窗口高度变化后回到已有图片，保留同一次预览副本及分辨率。
                view.Size = new System.Drawing.Size(1280, 540);
                view.PerformLayout();
                Click(view, "brightnessButton");
                Assert.AreEqual(64, picture.Image.Width);
                Assert.AreEqual(48, picture.Image.Height);
                Assert.IsTrue(expand.Enabled);
            }
        }

        /// <summary>主界面释放后拒绝迟到离线预览，且不释放调用者拥有的原始图片。</summary>
        [TestMethod]
        public void MainProject_DisposedPreviewRejectsLateFrames()
        {
            using (var view = new MainView())
            using (var source = new System.Drawing.Bitmap(64, 48))
            {
                // 1、页面只持有原始图片的副本；保留原图片以验证所有权隔离。
                view.SetLatestFrame(source, null, null, DateTime.Now);
                var picture = Field<PictureBox>(view, "_image");
                Assert.IsNotNull(picture.Image);
                Assert.AreNotSame(source, picture.Image);
                var frames = typeof(MainView).GetField("_frames", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(frames);

                // 2、释放页面应撤销缓存所有权；重复释放不再访问已释放控件。
                view.Dispose();
                Assert.IsNull(frames.GetValue(view));
                view.Dispose();

                // 3、迟到通知应被忽略，不重新分配缓存或处置调用者的原始位图。
                view.SetLatestFrame(source, source, null, DateTime.Now);
                Assert.IsNull(frames.GetValue(view));
                Assert.AreEqual(64, source.Width);
                Assert.AreEqual(48, source.Height);
            }
        }

        /// <summary>真实普通工程按钮等宽分组、紧凑显示保留文字和提示，不触发业务意图。</summary>
        [TestMethod]
        public void MainProject_EqualActionLayoutAndCompactText()
        {
            using (var view = new MainView())
            {
                var actions = Field<TableLayoutPanel>(view, "_projectActions");
                var create = Field<IconButton>(view, "newProjectButton");
                var edit = Field<IconButton>(view, "_editProjectButton");
                var browse = Field<IconButton>(view, "iconButton1");
                var tips = Field<ToolTip>(view, "_projectTips");
                Assert.AreSame(actions, create.Parent);
                Assert.AreSame(actions, edit.Parent);
                Assert.AreSame(Field<TableLayoutPanel>(view, "tableLayoutPanel1"), browse.Parent);
                Assert.AreEqual(50F, actions.ColumnStyles[0].Width);
                Assert.AreEqual(50F, actions.ColumnStyles[1].Width);
                Assert.IsTrue(create.CompactTextWhenNarrow && edit.CompactTextWhenNarrow && browse.CompactTextWhenNarrow);
                Assert.IsNotNull(create.Icon);
                Assert.IsNotNull(edit.Icon);
                int intents = 0;
                view.NewProjectRequested += (sender, args) => intents++;
                view.EditProjectRequested += (sender, args) => intents++;
                view.OpenProjectRequested += (sender, args) => intents++;
                string original = create.Text;
                actions.SuspendLayout();
                try
                {
                    // 使用真实按钮宽度，避免顶层桌面约束影响紧凑状态断言。
                    double scale = create.DeviceDpi / 96d;
                    create.Width = (int)Math.Round(70 * scale);
                    Assert.IsFalse(create.IsIconTextVisible);
                    Assert.AreEqual(original, create.Text);
                    Assert.AreEqual(original, tips.GetToolTip(create));
                    create.Width = (int)Math.Round(160 * scale);
                    Assert.IsTrue(create.IsIconTextVisible);
                    Assert.AreEqual(original, create.Text);
                }
                finally { actions.ResumeLayout(true); }
                Assert.IsFalse(edit.Enabled);
                Assert.AreEqual(0, intents);
                using (var textOnly = new IconButton { Text = "普通按钮", CompactTextWhenNarrow = true, Width = 60 })
                    Assert.IsTrue(textOnly.IsIconTextVisible, "没有图标时不能隐藏唯一文字");
            }
        }

        /// <summary>正式工程名称与路径独立展示，临时选择不会覆盖正式摘要，空值可恢复。</summary>
        [TestMethod]
        public void MainProject_FormalSummaryNamePathAndMissingValues()
        {
            using (var view = new MainView())
            {
                var name = Field<Label>(view, "projectNameValue");
                var path = Field<Label>(view, "projectPathValue");
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                var tips = Field<ToolTip>(view, "_projectTips");
                Assert.AreEqual("—", name.Text);
                Assert.AreEqual("—", path.Text);
                string first = @"C:\Examples\" + new string('a', 180) + ".firefly";
                const string second = @"C:\Examples\B.firefly";
                string title = "正式工程" + new string('字', 100);
                var entries = new[] { new KeyValuePair<string, string>(first, title),
                    new KeyValuePair<string, string>(second, "B") };
                // 1、正式路径只能来自 Presenter 确认，完整原文保留于标签及提示。
                view.SetProjectChoices(entries, first);
                view.SetProject(title, null, " ", null, 0);
                Assert.AreEqual(title, name.Text);
                Assert.AreEqual(first, path.Text);
                Assert.IsTrue(name.AutoEllipsis && path.AutoEllipsis);
                Assert.AreEqual(title, tips.GetToolTip(name));
                Assert.AreEqual(first, tips.GetToolTip(path));
                Assert.AreEqual(first, path.AccessibleDescription);
                Assert.AreEqual("—", Field<Label>(view, "currentProjectValue").Text);
                Assert.AreEqual("—", Field<Label>(view, "modelSourceValue").Text);
                Assert.AreEqual("—", Field<Label>(view, "workpieceSizeValue").Text);
                // 2、临时下拉选择只改变请求目标，不更新正式名称或路径。
                choices.SelectedIndex = 1;
                Assert.AreEqual(second, view.SelectedProjectPath);
                Assert.AreEqual(first, path.Text);
                Assert.AreEqual(title, name.Text);
                // 3、确认切换才更新正式信息；清空摘要仍保留工程索引。
                view.SetProject("B", "样品", "蓝色", "— × 8 × — mm", 2);
                view.SetProjectChoices(entries, second);
                Assert.AreEqual("B", name.Text);
                Assert.AreEqual(second, path.Text);
                Assert.AreEqual("— × 8 × — mm", Field<Label>(view, "workpieceSizeValue").Text);
                view.SetProject(null, "旧材质", "旧颜色", "旧尺寸", 9);
                Assert.AreEqual("—", name.Text);
                Assert.AreEqual("—", path.Text);
                Assert.AreEqual("—", Field<Label>(view, "currentProjectValue").Text);
                Assert.AreEqual("0 个", Field<Label>(view, "objectCountValue").Text);
                Assert.AreEqual(2, choices.Items.Count);
            }
        }

        /// <summary>普通工程状态行保留完整反馈，忙状态及新建候选统一限制现有入口。</summary>
        [TestMethod]
        public void MainProject_StatusFeedbackAndActionAvailability()
        {
            using (var view = new MainView())
            {
                var status = Field<Label>(view, "projectStatusValue");
                var summary = Field<TableLayoutPanel>(view, "tableLayoutPanel1");
                var create = Field<Control>(view, "newProjectButton");
                var browse = Field<Control>(view, "iconButton1");
                var edit = Field<Control>(view, "_editProjectButton");
                var choices = Field<Control>(view, "darkComboBox1");
                var tips = Field<ToolTip>(view, "_projectTips");

                // 1、初始状态及主题复用现有普通工程分区，不建立新的独立面板。
                Assert.AreEqual("暂未加载工程", status.Text);
                Assert.AreSame(summary, status.Parent);
                Assert.AreEqual(3, summary.GetColumnSpan(status));
                Assert.AreEqual(FireflyTheme.ContentBack, status.BackColor);
                Assert.IsTrue(status.AutoEllipsis);
                Assert.IsTrue(create.Enabled && browse.Enabled && choices.Enabled);
                Assert.IsFalse(edit.Enabled);

                // 2、事务期间所有工程入口禁用，摘要刷新不得绕过事务状态。
                view.SetProjectStatus("正在处理工程操作", true, false);
                view.SetProject("正式工程", "材质", "颜色", "—", 1);
                Assert.IsFalse(create.Enabled || browse.Enabled || choices.Enabled || edit.Enabled);
                Assert.AreEqual("正式工程", Field<Label>(view, "projectNameValue").Text);

                // 3、候选未首次保存时只禁用旧工程编辑，允许新建或浏览走原确认流程。
                view.SetProjectStatus("新建工程待保存", false, true);
                Assert.IsTrue(create.Enabled && browse.Enabled && choices.Enabled);
                Assert.IsFalse(edit.Enabled);
                Assert.AreEqual("正式工程", Field<Label>(view, "projectNameValue").Text);

                // 4、结束事务后恢复入口；失败反馈原文可通过提示和辅助访问读取。
                string failure = "工程文件读取失败：" + new string('字', 100);
                view.SetProjectStatus(failure, false, false);
                Assert.IsTrue(edit.Enabled);
                Assert.AreEqual(failure, status.Text);
                Assert.AreEqual(failure, tips.GetToolTip(status));
                Assert.AreEqual(failure, status.AccessibleDescription);
                Assert.AreEqual("正式工程", Field<Label>(view, "projectNameValue").Text);
            }
        }

        /// <summary>真实主界面及编辑窗通过正式 Presenter 完成新建、连续保存和摘要同步。</summary>
        [TestMethod]
        public void MainProject_RealEditorSaveRefreshesMainView()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using (var view = new MainView())
                using (var windows = new OfflineEditorWindows())
                {
                    StartIsolatedPresenter(view, windows);
                    Click(view, "newProjectButton");
                    var editor = windows.Editor;
                    Assert.IsNotNull(editor);
                    StringAssert.Contains(Field<Label>(view, "projectStatusValue").Text, "新建工程待保存");
                    Assert.IsFalse(Field<Control>(view, "_editProjectButton").Enabled);
                    var name = EditorField<TextBox>(editor, "_projectNameInput");
                    var description = EditorField<TextBox[]>(editor, "_workpieceInputs");
                    name.Text = "普通文档 A";
                    description[1].Text = "样品材质";
                    description[2].Text = "蓝色";
                    var target = Path.Combine(directory, "a.firefly");
                    // 1、仅替代系统文件对话框；保存仍执行真实窗口的归档事务及回调。
                    Assert.IsTrue(SaveEditor(editor, target));
                    Assert.AreSame(editor, windows.Editor);
                    Assert.AreEqual(target, view.SelectedProjectPath);
                    Assert.AreEqual("普通文档 A", Field<Label>(view, "projectNameValue").Text);
                    StringAssert.Contains(Field<Label>(view, "projectStatusValue").Text, "已保存工程");
                    Assert.IsTrue(Field<Control>(view, "_editProjectButton").Enabled);
                    Assert.AreEqual(target, Field<Label>(view, "projectPathValue").Text);
                    Assert.AreEqual("样品材质", Field<Label>(view, "currentProjectValue").Text);
                    Assert.AreEqual("蓝色", Field<Label>(view, "modelSourceValue").Text);
                    Assert.IsFalse(editor.HasUnsavedWork);
                    Assert.IsTrue(windows.Session.HasActiveDraft);
                    // 首次保存后同一个窗口继续借用已接管的正式会话，重复编辑只激活。
                    Click(view, "_editProjectButton");
                    Assert.AreSame(editor, windows.Editor);
                    Assert.IsTrue(windows.Session.HasActiveDraft);
                    // 2、第二次保存不重建窗口，主界面立即更新正式摘要。
                    name.Text = "普通文档 A 修订";
                    description[2].Text = "绿色";
                    // 编辑尚未提交时仍显示上一份正式工程。
                    Assert.AreEqual("普通文档 A", Field<Label>(view, "projectNameValue").Text);
                    Assert.AreEqual("蓝色", Field<Label>(view, "modelSourceValue").Text);
                    Assert.IsTrue(SaveEditor(editor, null));
                    Assert.AreEqual("普通文档 A 修订", Field<Label>(view, "projectNameValue").Text);
                    Assert.AreEqual("普通文档 A 修订", Field<DarkComboBox>(view, "darkComboBox1").SelectedItem.ToString());
                    Assert.AreEqual("绿色", Field<Label>(view, "modelSourceValue").Text);
                    Assert.IsTrue(windows.CloseProjectEditor());
                    Click(view, "_editProjectButton");
                    Assert.IsNotNull(windows.Editor);
                    Assert.AreEqual("普通文档 A 修订", EditorField<TextBox>(windows.Editor, "_projectNameInput").Text);
                    Assert.IsFalse(windows.Editor.HasUnsavedWork);
                }
                using (var saved = ProjectSession.OpenSaved(Path.Combine(directory, "a.firefly")))
                    Assert.AreEqual("普通文档 A 修订", saved.Current.Info.Name);
            }
            finally { Directory.Delete(directory, true); }
        }

        /// <summary>真实编辑窗存在未保存描述时，取消切换恢复主界面选中项；明确放弃后可切换。</summary>
        [TestMethod]
        public void MainProject_RealEditorCancelAndDiscardSelection()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using (var view = new MainView())
                using (var windows = new OfflineEditorWindows())
                {
                    StartIsolatedPresenter(view, windows);
                    var first = Path.Combine(directory, "a.firefly");
                    var second = Path.Combine(directory, "b.firefly");
                    Click(view, "newProjectButton");
                    EditorField<TextBox>(windows.Editor, "_projectNameInput").Text = "A";
                    Assert.IsTrue(SaveEditor(windows.Editor, first));
                    Click(view, "newProjectButton");
                    EditorField<TextBox>(windows.Editor, "_projectNameInput").Text = "B";
                    Assert.IsTrue(SaveEditor(windows.Editor, second));
                    var editor = windows.Editor;
                    EditorField<TextBox>(editor, "_projectNameInput").Text = "未保存 B";
                    Assert.IsTrue(editor.HasUnsavedWork);
                    // 1、模拟用户提交下拉选择；真实 Presenter 请求关闭，真实窗体执行确认。
                    windows.AllowDiscard = false;
                    SelectPath(view, first);
                    Assert.AreEqual(second, view.SelectedProjectPath);
                    Assert.AreSame(editor, windows.Editor);
                    Assert.AreEqual("未保存 B", EditorField<TextBox>(editor, "_projectNameInput").Text);
                    // 2、用户明确同意放弃后才释放旧窗体并加载目标归档。
                    windows.AllowDiscard = true;
                    SelectPath(view, first);
                    Assert.AreEqual(first, view.SelectedProjectPath);
                    Assert.IsNull(windows.Editor);
                    Assert.IsTrue(editor.IsDisposed);
                    Click(view, "_editProjectButton");
                    Assert.AreEqual("A", EditorField<TextBox>(windows.Editor, "_projectNameInput").Text);
                }
                using (var saved = ProjectSession.OpenSaved(Path.Combine(directory, "b.firefly")))
                    Assert.AreEqual("B", saved.Current.Info.Name);
            }
            finally { Directory.Delete(directory, true); }
        }

        /// <summary>真实离线 Owner 窗体退出取消时保留正式会话、未保存草稿及归档，明确放弃后正常释放。</summary>
        [TestMethod]
        public void MainProject_OfflineOwnerCloseCancelPreservesFormalDraft()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using (var owner = new Form())
                using (var view = new MainView())
                using (var windows = new OfflineEditorWindows(owner))
                {
                    // 1、仅建立普通 WinForms 测试宿主与实际工程页，不创建完整 Shell 或设备服务。
                    view.Dock = DockStyle.Fill;
                    owner.Controls.Add(view);
                    owner.Show();
                    StartIsolatedPresenter(view, windows);
                    Click(view, "newProjectButton");
                    var editor = windows.Editor;
                    var session = windows.Session;
                    var name = EditorField<TextBox>(editor, "_projectNameInput");
                    var path = Path.Combine(directory, "formal.firefly");
                    name.Text = "正式工程";
                    Assert.IsTrue(SaveEditor(editor, path));
                    byte[] bytes = File.ReadAllBytes(path);
                    name.Text = "未保存修改";
                    Assert.AreSame(owner, editor.Owner);
                    Assert.IsTrue(editor.HasUnsavedWork);

                    // 2、使用真实 Owner.Close()，不是反射调用关闭事件；取消必须保留整个离线宿主。
                    windows.AllowDiscard = false;
                    owner.Close();
                    Assert.IsFalse(owner.IsDisposed);
                    Assert.IsFalse(view.IsDisposed);
                    Assert.IsFalse(editor.IsDisposed);
                    Assert.AreSame(editor, windows.Editor);
                    Assert.AreSame(session, windows.Session);
                    Assert.AreEqual(1, windows.DiscardConfirmations);
                    Assert.IsTrue(session.HasActiveDraft);
                    Assert.AreEqual("未保存修改", name.Text);
                    Assert.AreEqual("正式工程", view.SelectedProjectPath == path
                        ? Field<Label>(view, "projectNameValue").Text : string.Empty);
                    CollectionAssert.AreEqual(bytes, File.ReadAllBytes(path));

                    // 3、明确放弃后重新退出，子窗、主视图及正式会话均应释放，原文件不发生变化。
                    windows.AllowDiscard = true;
                    owner.Close();
                    Assert.IsTrue(owner.IsDisposed);
                    Assert.IsTrue(view.IsDisposed);
                    Assert.IsTrue(editor.IsDisposed);
                    Assert.IsNull(windows.Editor);
                    Assert.AreEqual(2, windows.DiscardConfirmations);
                    Assert.ThrowsException<ObjectDisposedException>(() => { var unused = session.Current; });
                    CollectionAssert.AreEqual(bytes, File.ReadAllBytes(path));
                }
            }
            finally { Directory.Delete(directory, true); }
        }

        /// <summary>真实离线 Owner 退出取消时保留首次保存前候选；确认放弃后释放且不产生工程文件。</summary>
        [TestMethod]
        public void MainProject_OfflineOwnerCloseCancelPreservesNewCandidate()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using (var owner = new Form())
                using (var view = new MainView())
                using (var windows = new OfflineEditorWindows(owner))
                {
                    // 1、使用隔离索引路径；新候选尚未首次保存，不能进入正式列表。
                    var index = Path.Combine(directory, "index.xml");
                    view.Dock = DockStyle.Fill;
                    owner.Controls.Add(view);
                    owner.Show();
                    StartIsolatedPresenter(view, windows, index);
                    Click(view, "newProjectButton");
                    var editor = windows.Editor;
                    var candidate = windows.Session;
                    var name = EditorField<TextBox>(editor, "_projectNameInput");
                    name.Text = "尚未保存的候选";
                    Assert.IsTrue(editor.HasUnsavedWork);
                    Assert.IsNull(candidate.FilePath);

                    // 2、取消 Owner 关闭必须保留真实窗口、候选草稿和空正式摘要。
                    windows.AllowDiscard = false;
                    owner.Close();
                    Assert.IsFalse(owner.IsDisposed);
                    Assert.IsFalse(view.IsDisposed);
                    Assert.AreSame(editor, windows.Editor);
                    Assert.AreSame(candidate, windows.Session);
                    Assert.IsTrue(candidate.HasActiveDraft);
                    Assert.AreEqual("尚未保存的候选", name.Text);
                    Assert.IsNull(view.SelectedProjectPath);
                    Assert.IsFalse(File.Exists(index));
                    Assert.AreEqual(1, windows.DiscardConfirmations);

                    // 3、明确放弃后正常释放，不调用归档保存，也不写索引。
                    windows.AllowDiscard = true;
                    owner.Close();
                    Assert.IsTrue(owner.IsDisposed);
                    Assert.IsTrue(view.IsDisposed);
                    Assert.IsTrue(editor.IsDisposed);
                    Assert.IsNull(windows.Editor);
                    Assert.AreEqual(2, windows.DiscardConfirmations);
                    Assert.ThrowsException<ObjectDisposedException>(() => { var unused = candidate.Current; });
                    Assert.AreEqual(0, Directory.GetFiles(directory).Length);
                }
            }
            finally { Directory.Delete(directory, true); }
        }

        /// <summary>真实主界面与编辑窗完成保存失败恢复、另存及重启索引恢复的离线业务闭环。</summary>
        [TestMethod]
        public void MainProject_ArchiveFailureSaveAsAndIndexRestart()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string index = Path.Combine(directory, "index.xml");
                string first = Path.Combine(directory, "a.firefly");
                string second = Path.Combine(directory, "b.firefly");
                byte[] originalBytes;
                using (var view = new MainView())
                using (var windows = new OfflineEditorWindows())
                {
                    StartIsolatedPresenter(view, windows, index);
                    Click(view, "newProjectButton");
                    var editor = windows.Editor;
                    var name = EditorField<TextBox>(editor, "_projectNameInput");
                    name.Text = "A";
                    var workpiece = EditorField<TextBox[]>(editor, "_workpieceInputs");
                    workpiece[1].Text = "原工件材质";

                    // 1、首次保存目标不存在，失败不得产生正式工程、路径索引或释放编辑草稿。
                    Assert.IsFalse(SaveEditor(editor, Path.Combine(directory, "missing", "a.firefly")));
                    Assert.IsNull(view.SelectedProjectPath);
                    Assert.AreEqual("—", Field<Label>(view, "projectNameValue").Text);
                    Assert.IsFalse(File.Exists(index));
                    Assert.IsTrue(editor.HasUnsavedWork);
                    Assert.IsTrue(windows.Session.HasActiveDraft);
                    Assert.AreSame(editor, windows.Editor);

                    // 2、同一窗口重试成功后才接管正式会话，并提交路径索引。
                    Assert.IsTrue(SaveEditor(editor, first));
                    Assert.AreEqual(first, view.SelectedProjectPath);
                    Assert.AreEqual("A", Field<Label>(view, "projectNameValue").Text);
                    Assert.IsTrue(File.Exists(index));
                    originalBytes = File.ReadAllBytes(first);

                    // 3、另存到当前路径必须拒绝；正式摘要、文件字节及草稿保持原状。
                    name.Text = "B";
                    workpiece[1].Text = "新工件材质";
                    Assert.IsFalse(SaveEditor(editor, first));
                    Assert.AreEqual(first, view.SelectedProjectPath);
                    Assert.AreEqual("A", Field<Label>(view, "projectNameValue").Text);
                    Assert.AreEqual("原工件材质", Field<Label>(view, "currentProjectValue").Text);
                    CollectionAssert.AreEqual(originalBytes, File.ReadAllBytes(first));
                    Assert.IsTrue(editor.HasUnsavedWork);

                    // 4、有效另存成功后路径、摘要、列表同步更新，保留原归档。
                    Assert.IsTrue(SaveEditor(editor, second));
                    Assert.AreEqual(second, view.SelectedProjectPath);
                    Assert.AreEqual(second, Field<Label>(view, "projectPathValue").Text);
                    Assert.AreEqual("B", Field<Label>(view, "projectNameValue").Text);
                    Assert.AreEqual("新工件材质", Field<Label>(view, "currentProjectValue").Text);
                    Assert.AreEqual(2, Field<DarkComboBox>(view, "darkComboBox1").Items.Count);
                    Assert.IsFalse(editor.HasUnsavedWork);
                    CollectionAssert.AreEqual(originalBytes, File.ReadAllBytes(first));
                    Assert.IsTrue(windows.CloseProjectEditor());
                }

                // 5、独立宿主重启仅恢复列表；选择原工程才重新加载并显示原始工件数据。
                using (var view = new MainView())
                using (var windows = new OfflineEditorWindows())
                {
                    StartIsolatedPresenter(view, windows, index);
                    Assert.AreEqual(2, Field<DarkComboBox>(view, "darkComboBox1").Items.Count);
                    Assert.IsNull(view.SelectedProjectPath);
                    Assert.AreEqual("—", Field<Label>(view, "projectNameValue").Text);
                    Assert.IsNull(windows.Editor);
                    SelectPath(view, first);
                    Assert.AreEqual(first, view.SelectedProjectPath);
                    Assert.AreEqual("A", Field<Label>(view, "projectNameValue").Text);
                    Assert.AreEqual("原工件材质", Field<Label>(view, "currentProjectValue").Text);
                }
                using (var saved = ProjectSession.OpenSaved(second))
                {
                    Assert.AreEqual("B", saved.Current.Info.Name);
                    Assert.AreEqual("新工件材质", saved.Current.Workpiece.Material);
                }
                CollectionAssert.AreEqual(originalBytes, File.ReadAllBytes(first));
            }
            finally { Directory.Delete(directory, true); }
        }

        /// <summary>使用正式 Presenter 的隔离构造入口，禁止读写真实用户工程索引。</summary>
        /// <param name="view">实际主界面。</param>
        /// <param name="windows">离线窗口服务。</param>
        /// <param name="indexPath">测试专用索引路径；空值禁用持久化。</param>
        private static void StartIsolatedPresenter(MainView view, IWindowService windows, string indexPath = null)
        {
            // 使用隔离构造入口，既能覆盖真实索引事务，也不污染本机应用数据。
            var constructor = typeof(MainPresenter).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(IMainView), typeof(IWindowService), typeof(string) }, null);
            Assert.IsNotNull(constructor);
            ((MainPresenter)constructor.Invoke(new object[] { view, windows, indexPath })).Start();
        }

        /// <summary>模拟普通工程按钮的 Click 事件，不要求测试桌面处于前台。</summary>
        private static void Click(MainView view, string field)
        {
            typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Field<Control>(view, field), new object[] { EventArgs.Empty });
        }

        /// <summary>模拟用户提交已登记路径的选择，仍通过真实主界面事件转发。</summary>
        private static void SelectPath(MainView view, string path)
        {
            var choices = Field<DarkComboBox>(view, "darkComboBox1");
            // 两项按名称排序为 A、B；选择 A，不直接改正式会话。
            choices.SelectedIndex = 0;
            Assert.AreEqual(path, view.SelectedProjectPath);
            typeof(MainView).GetMethod("OnProjectChoiceCommitted", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(view, new object[] { choices, EventArgs.Empty });
        }

        /// <summary>读取正式编辑窗口的普通界面字段。</summary>
        private static T EditorField<T>(ProjectEditorForm editor, string name) where T : class
        {
            var field = typeof(ProjectEditorForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            var value = field.GetValue(editor) as T;
            Assert.IsNotNull(value, name);
            return value;
        }

        /// <summary>执行与真实普通保存按钮相同的归档入口，仅代替系统路径选择框。</summary>
        private static bool SaveEditor(ProjectEditorForm editor, string path) =>
            (bool)typeof(ProjectEditorForm).GetMethod("TrySaveProjectAndContinue", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(editor, new object[] { path });

        /// <summary>纯离线窗口服务替身；持有实际编辑窗，不创建 Shell 或其他业务窗口。</summary>
        private sealed class OfflineEditorWindows : IWindowService, IDisposable
        {
            public ProjectEditorForm Editor { get; private set; }
            public ProjectSession Session { get; private set; }
            public bool AllowDiscard { get; set; }

            /// <summary>可选的普通 WinForms 宿主；空值保持原有不显示窗口的测试行为。</summary>
            private readonly Form _owner;

            /// <summary>记录实际触发的放弃确认次数，检测重复确认。</summary>
            public int DiscardConfirmations { get; private set; }

            /// <summary>建立离线窗口测试替身，可选真实普通宿主。</summary>
            /// <param name="owner">普通测试窗体，不是生产 Shell；空值不显示窗口。</param>
            public OfflineEditorWindows(Form owner = null)
            {
                _owner = owner;
            }

            /// <summary>记录确认请求并返回测试指定的普通文档放弃决定。</summary>
            /// <param name="message">编辑窗发出的确认提示。</param>
            private bool ConfirmDiscard(string message)
            {
                DiscardConfirmations++;
                return AllowDiscard;
            }

            /// <summary>建立实际普通编辑窗口并转发保存、释放通知。</summary>
            public void ShowProjectEditor(ProjectSession session, Action closed, Action saved = null)
            {
                if (Editor != null)
                {
                    Assert.AreSame(Session, session);
                    return;
                }
                var editor = new ProjectEditorForm(session, ConfirmDiscard);
                Editor = editor;
                Session = session;
                editor.ProjectSaved += (sender, args) => saved?.Invoke();
                editor.Disposed += (sender, args) =>
                {
                    Editor = null;
                    Session = null;
                    closed?.Invoke();
                };
                // 有宿主的专项使用真实非模态 OwnedForm；既有测试继续使用不显示窗口的方式。
                if (_owner != null) editor.Show(_owner);
            }

            /// <summary>请求关闭普通编辑窗；真实宿主模式使用 WinForms Close，其他测试保持原模拟方式。</summary>
            public bool CloseProjectEditor()
            {
                if (Editor == null) return true;
                var editor = Editor;
                if (_owner != null)
                {
                    editor.Close();
                    return editor.IsDisposed;
                }
                var args = new FormClosingEventArgs(CloseReason.UserClosing, false);
                typeof(ProjectEditorForm).GetMethod("OnFormClosing", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(editor, new object[] { args });
                if (args.Cancel) return false;
                editor.Dispose();
                return true;
            }

            public void ShowSettings() { }
            public void Dispose() => Editor?.Dispose();
        }

        /// <summary>读取真实窗体控件，确保测试失败时能定位缺失或类型错误的字段。</summary>
        private static T Field<T>(MainView view, string name) where T : class
        {
            var field = typeof(MainView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            var value = field.GetValue(view) as T;
            Assert.IsNotNull(value, name);
            return value;
        }
    }
}
