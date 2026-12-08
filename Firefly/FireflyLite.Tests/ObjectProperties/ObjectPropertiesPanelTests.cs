using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Controls.Hatch;
using FireflyLite.Application.UI.Controls.ProjectionWrap;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>
    /// 对象属性栏：按对象能力组装面板，位置与尺寸面板对「没有尺寸」的对象（点）的适配。
    /// </summary>
    [TestClass]
    public class ObjectPropertiesPanelTests
    {
        /// <summary>实际属性面板窄窗保留公共滚动和固定按钮，折叠不发布编辑事件。</summary>
        [TestMethod]
        public void BasicInfo_CompactViewportKeepsActionsOutsideScroll()
        {
            using (var host = new Form { ClientSize = new Size(220, 205), ShowInTaskbar = false })
            using (var panel = new ObjectPropertiesPanel { Dock = DockStyle.Fill })
            {
                host.Controls.Add(panel);
                panel.Profile = ObjectPropertyProfiles.Rectangle;
                panel.ConfigureOfflineBasicEditing(true);
                host.Show();
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Basic));
                var page = Field<TabPage>(panel, "_basicTab");
                var viewport = Field<Panel>(panel, "_basicViewport");
                var actions = Field<TableLayoutPanel>(panel, "_basicActions");
                var scroll = Field<FlatScrollHost>(panel, "_basicScrollHost");
                var card = Field<FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel>(panel, "_basicCard");
                var apply = Field<Button>(panel, "_basicApplyButton");
                var cancel = Field<Button>(panel, "_basicCancelButton");
                var name = Field<TextBox>(panel, "_nameBox");
                int changes = 0, applies = 0, cancels = 0;
                panel.BasicInfoChanged += (s, e) => changes++;
                panel.BasicApplyRequested += (s, e) => applies++;
                panel.BasicCancelRequested += (s, e) => cancels++;

                // 1、窄视口须提供公共横向滚动；底部按钮不属于滚动内容树。
                page.PerformLayout();
                scroll.UpdateScroll();
                Assert.AreSame(page, actions.Parent);
                Assert.AreSame(viewport, scroll.Parent);
                Assert.AreSame(actions, apply.Parent);
                Assert.AreSame(actions, cancel.Parent);
                Assert.AreEqual(DockStyle.Bottom, actions.Dock);
                Assert.IsTrue(viewport.Bottom <= actions.Top);
                Assert.IsTrue(actions.ClientRectangle.Contains(apply.Bounds));
                Assert.IsTrue(actions.ClientRectangle.Contains(cancel.Bounds));
                var bar = Field<HorizontalScrollBar>(scroll, "_horizontal");
                Assert.IsTrue(bar.Visible);
                Assert.IsTrue(bar.MaximumValue > 0);

                // 2、折叠仅改变显示；输入仍为原实例，应用与取消仍可触发原事件。
                name.Text = "待应用名称";
                int before = changes;
                card.Collapsed = true;
                Assert.IsTrue(apply.Visible && cancel.Visible);
                Assert.AreEqual("待应用名称", name.Text);
                Assert.AreEqual(before, changes);
                apply.PerformClick();
                cancel.PerformClick();
                Assert.AreEqual(1, applies);
                Assert.AreEqual(1, cancels);
                card.Collapsed = false;
                Assert.AreSame(name, Field<TextBox>(panel, "_nameBox"));

                // 3、宽裕尺寸收起横向滚动；旧编辑模式不残留空白操作行。
                host.ClientSize = new Size(500, 440);
                page.PerformLayout();
                scroll.UpdateScroll();
                Assert.IsFalse(bar.Visible);
                panel.ConfigureOfflineBasicEditing(false);
                Assert.IsFalse(actions.Visible);
                Assert.AreEqual(before, changes);
            }
        }

        private static T Field<T>(object owner, string name)
        {
            FieldInfo field = owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, name);
            return (T)field.GetValue(owner);
        }

        /// <summary>
        /// 加载一个有尺寸的对象（宽 100、高 50、厚 10）。
        /// </summary>
        private static void LoadRectangle(PositionAndDimensionsControl panel)
        {
            panel.LoadValues(1, 2, 3, 100, 50, 10, AnchorPoint.BottomLeft, false, false, true, true);
        }

        private static Form ShowOffscreen(Control content, int width, int height)
        {
            Form form = new Form();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-5000, 0);
            form.ClientSize = new Size(width, height);
            content.Dock = DockStyle.Fill;
            form.Controls.Add(content);
            form.Show();
            return form;
        }

        private static void Collect<T>(Control root, List<T> found) where T : Control
        {
            foreach (Control child in root.Controls)
            {
                T match = child as T;
                if (match != null)
                {
                    found.Add(match);
                }

                Collect(child, found);
            }
        }

        // ---------- 位置与尺寸面板：没有尺寸的对象 ----------

        [TestMethod]
        public void HasSizeFalse_ShowsZeroAndLocksSize()
        {
            PositionAndDimensionsControl panel = new PositionAndDimensionsControl();
            panel.HasSize = false;

            // 外面给的是非零尺寸，面板也要按 0 显示。
            LoadRectangle(panel);

            Assert.AreEqual(0, panel.SizeX);
            Assert.AreEqual(0, panel.SizeY);
            Assert.AreEqual(0, panel.SizeZ);
            Assert.AreEqual(1, panel.X);
            Assert.AreEqual(3, panel.Z);

            foreach (string name in new[] { "_width", "_height", "_depth" })
            {
                DarkNumericUpDown box = Field<DarkNumericUpDown>(panel, name);
                Assert.IsTrue(box.ReadOnly, name + " 应只读");
                Assert.IsFalse(box.Blank, name + " 应显示 0.000，不是破折号");
                Assert.AreEqual(0m, box.Value, name);
            }
        }

        [TestMethod]
        public void HasSizeFalse_HidesKeepRatioControls()
        {
            PositionAndDimensionsControl panel = new PositionAndDimensionsControl();
            panel.HasSize = false;
            LoadRectangle(panel);

            Assert.IsFalse(Field<Control>(panel, "_keepRatio").Visible);
            Assert.IsFalse(Field<Control>(panel, "_ratioLabel").Visible);
            Assert.IsFalse(Field<Control>(panel, "_resetButton").Visible);
            Assert.IsFalse(panel.KeepAspectRatio);

            // 强制等宽高、用户勾选都不应让它出现。
            panel.LoadValues(0, 0, 0, 0, 0, 0, AnchorPoint.BottomLeft, true, true, true, true);
            Assert.IsFalse(panel.KeepAspectRatio);
            Assert.IsFalse(Field<Control>(panel, "_keepRatio").Visible);
        }

        [TestMethod]
        public void HasSizeFalse_PositionStillEditableAndSizeNeverDirty()
        {
            PositionAndDimensionsControl panel = new PositionAndDimensionsControl();
            panel.HasSize = false;
            LoadRectangle(panel);
            Assert.IsFalse(panel.HasPending, "刚载入不应有待提交修改");

            // 位置照常可以编辑（Z 可编辑时也不只读）。
            Assert.IsFalse(Field<DarkNumericUpDown>(panel, "_x").ReadOnly);
            Assert.IsFalse(Field<DarkNumericUpDown>(panel, "_y").ReadOnly);
            Assert.IsFalse(Field<DarkNumericUpDown>(panel, "_z").ReadOnly);

            // 之后再给位置赋值，尺寸仍是 0。
            panel.X = 7;
            Assert.AreEqual(7, panel.X);
            Assert.AreEqual(0, panel.SizeX);
        }

        [TestMethod]
        public void HasSizeDefaultsToTrue_KeepsOriginalBehavior()
        {
            PositionAndDimensionsControl panel = new PositionAndDimensionsControl();
            Assert.IsTrue(panel.HasSize);

            LoadRectangle(panel);

            Assert.AreEqual(100, panel.SizeX);
            Assert.AreEqual(50, panel.SizeY);
            Assert.AreEqual(10, panel.SizeZ);
            Assert.IsTrue(Field<Control>(panel, "_keepRatio").Visible);
            Assert.IsTrue(Field<Control>(panel, "_resetButton").Visible);
            Assert.IsFalse(Field<DarkNumericUpDown>(panel, "_width").ReadOnly);
        }

        [TestMethod]
        public void SwitchingToNoSize_ClearsSizeWithoutMarkingPending()
        {
            PositionAndDimensionsControl panel = new PositionAndDimensionsControl();
            LoadRectangle(panel);
            Assert.AreEqual(100, panel.SizeX);

            panel.HasSize = false;

            Assert.AreEqual(0, panel.SizeX);
            Assert.AreEqual(0, panel.SizeY);
            Assert.AreEqual(0, panel.SizeZ);
            Assert.IsFalse(panel.HasPending, "切换对象能力不应点亮应用");
            Assert.IsFalse(Field<Control>(panel, "_keepRatio").Visible);

            // 再换回有尺寸的对象，重新载入后恢复编辑。
            panel.HasSize = true;
            LoadRectangle(panel);
            Assert.AreEqual(100, panel.SizeX);
            Assert.IsTrue(Field<Control>(panel, "_keepRatio").Visible);
            Assert.IsFalse(Field<DarkNumericUpDown>(panel, "_width").ReadOnly);
            Assert.IsFalse(panel.HasPending);
        }

        [TestMethod]
        public void HasSizeFalse_WithoutSelection_StillShowsDashes()
        {
            PositionAndDimensionsControl panel = new PositionAndDimensionsControl();
            panel.HasSize = false;

            Assert.IsFalse(panel.HasSelection);
            Assert.IsTrue(Field<DarkNumericUpDown>(panel, "_width").Blank);
            Assert.IsTrue(Field<DarkNumericUpDown>(panel, "_x").Blank);
        }

        // ---------- 能力描述 ----------

        [TestMethod]
        public void PointProfile_HasAllFiveSectionsButNoSize()
        {
            ObjectPropertyProfile point = ObjectPropertyProfiles.Point;

            Assert.IsTrue(point.Has(ObjectPropertySections.Basic));
            Assert.IsTrue(point.Has(ObjectPropertySections.PositionAndSize));
            Assert.IsTrue(point.Has(ObjectPropertySections.Hatch));
            Assert.IsTrue(point.Has(ObjectPropertySections.Projection));
            Assert.IsTrue(point.Has(ObjectPropertySections.Laser));
            Assert.IsFalse(point.HasSize);
            Assert.AreEqual("点", point.TypeCaption);
        }

        [TestMethod]
        public void RectangleProfile_HasSize()
        {
            ObjectPropertyProfile rectangle = ObjectPropertyProfiles.Rectangle;

            Assert.IsTrue(rectangle.Has(ObjectPropertySections.PositionAndSize));
            Assert.IsTrue(rectangle.HasSize);
            Assert.AreEqual("矩形", rectangle.TypeCaption);
            Assert.IsFalse(rectangle.Has(ObjectPropertySections.None));
        }

        // ---------- 属性栏组装 ----------

        private static readonly ObjectPropertySections[] AllSections =
        {
            ObjectPropertySections.Basic,
            ObjectPropertySections.PositionAndSize,
            ObjectPropertySections.Hatch,
            ObjectPropertySections.Projection,
            ObjectPropertySections.Laser,
        };

        [TestMethod]
        public void NullProfile_ShowsNoTabs()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel, 460, 600))
            {
                foreach (ObjectPropertySections section in AllSections)
                {
                    Assert.IsFalse(panel.IsShown(section), section.ToString());
                }

                Assert.AreEqual(ObjectPropertySections.None, panel.SelectedSection);
                Assert.IsFalse(Field<Control>(panel, "_typeBadge").Visible);
            }
        }

        [TestMethod]
        public void PointProfile_ShowsFiveTabsInOrder()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel, 460, 600))
            {
                panel.Profile = ObjectPropertyProfiles.Point;

                foreach (ObjectPropertySections section in AllSections)
                {
                    Assert.IsTrue(panel.IsShown(section), section.ToString());
                }

                TabControl tabs = Field<TabControl>(panel, "_tabControl");
                string[] titles = new string[tabs.TabPages.Count];
                for (int i = 0; i < titles.Length; i++)
                {
                    titles[i] = tabs.TabPages[i].Text;
                }

                CollectionAssert.AreEqual(new[] { "属性", "变换", "对象处理", "曲面贴合", "激光参数" }, titles);
                Assert.AreEqual(ObjectPropertySections.Basic, panel.SelectedSection);
                Assert.IsFalse(panel.PositionPanel.HasSize);
                Assert.AreEqual("点", Field<Label>(panel, "_typeBadge").Text);
                Assert.IsTrue(Field<Control>(panel, "_typeBadge").Visible);
            }
        }

        [TestMethod]
        public void RectangleProfile_PositionHasSize()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel, 460, 600))
            {
                panel.Profile = ObjectPropertyProfiles.Rectangle;

                Assert.IsTrue(panel.PositionPanel.HasSize);
                Assert.AreEqual("矩形", Field<Label>(panel, "_typeBadge").Text);
            }
        }

        [TestMethod]
        public void CustomProfile_ShowsOnlyChosenTabs()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel, 460, 600))
            {
                panel.Profile = new ObjectPropertyProfile(
                    "测试",
                    ObjectPropertySections.Basic | ObjectPropertySections.Projection,
                    true);

                Assert.IsTrue(panel.IsShown(ObjectPropertySections.Basic));
                Assert.IsTrue(panel.IsShown(ObjectPropertySections.Projection));
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.PositionAndSize));
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.Hatch));
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.Laser));
                Assert.IsFalse(panel.SelectSection(ObjectPropertySections.Hatch));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Projection));
                Assert.AreEqual(ObjectPropertySections.Projection, panel.SelectedSection);
            }
        }

        [TestMethod]
        public void SwitchingProfiles_KeepsSelectedTabWhenStillThere()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel, 460, 600))
            {
                panel.Profile = ObjectPropertyProfiles.Rectangle;
                LoadRectangle(panel.PositionPanel);
                Assert.AreEqual(100, panel.PositionPanel.SizeX);
                panel.SelectSection(ObjectPropertySections.Hatch);

                panel.Profile = ObjectPropertyProfiles.Point;
                Assert.IsFalse(panel.PositionPanel.HasSize);
                Assert.AreEqual(0, panel.PositionPanel.SizeX);
                Assert.AreEqual(ObjectPropertySections.Hatch, panel.SelectedSection, "同样有这个页签时应保持选中");

                panel.Profile = null;
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.Hatch));
                Assert.AreEqual(ObjectPropertySections.None, panel.SelectedSection);

                panel.Profile = ObjectPropertyProfiles.Rectangle;
                Assert.AreEqual(ObjectPropertySections.Basic, panel.SelectedSection, "之前的页签没了又回来时从第一个开始");
                Assert.IsTrue(panel.PositionPanel.HasSize);
            }
        }

        [TestMethod]
        public void ProfileChanged_RaisedOnlyWhenProfileChanges()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            int raised = 0;
            panel.ProfileChanged += (s, e) => raised++;

            panel.Profile = ObjectPropertyProfiles.Point;
            panel.Profile = ObjectPropertyProfiles.Point;
            panel.Profile = ObjectPropertyProfiles.Rectangle;

            Assert.AreEqual(2, raised);
        }

        [TestMethod]
        public void PanelsAreTheExistingControls_NotCopies()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();

            Assert.IsInstanceOfType(panel.PositionPanel, typeof(PositionAndDimensionsControl));
            Assert.IsInstanceOfType(panel.HatchPanel, typeof(HatchControl));
            Assert.IsInstanceOfType(panel.ProjectionPanel, typeof(ProjectionWrapControl));
        }

        /// <summary>核对普通属性标题及基本说明的公共显示样式、完整提示与独占资源。</summary>
        [TestMethod]
        public void Presentation_HeaderAndBasicCaptionsKeepFullText()
        {
            using (var first = new ObjectPropertiesPanel())
            using (var second = new ObjectPropertiesPanel())
            {
                // 1、仅核对现有普通显示控件，不绑定对象、不提交属性或调用其他面板。
                var tip = Field<ToolTip>(first, "_headerTip");
                var secondTip = Field<ToolTip>(second, "_headerTip");
                Assert.IsNotNull(tip);
                Assert.IsNotNull(secondTip);
                Assert.AreNotSame(tip, secondTip);
                var title = Field<Label>(first, "_title");
                var badge = Field<Label>(first, "_typeBadge");
                var header = Field<Label>(first, "_basicHeader");
                var caption = Field<Label>(first, "_nameLabel");
                Assert.AreEqual(FireflyTheme.GridRowAlt, Field<TableLayoutPanel>(first, "_basicBody").BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, header.BackColor);
                Assert.IsTrue(title.AutoEllipsis);
                Assert.IsTrue(badge.AutoEllipsis);
                Assert.IsTrue(header.AutoEllipsis);
                Assert.IsFalse(title.TabStop);
                Assert.IsFalse(badge.TabStop);
                Assert.IsFalse(header.TabStop);
                Assert.IsFalse(caption.TabStop);
                Assert.AreEqual(caption.Text, Field<TextBox>(first, "_nameBox").AccessibleName);

                // 2、固定说明保留完整原文；人工标题只用于显示测试。
                foreach (var label in new[] { header, caption })
                {
                    Assert.AreEqual(label.Text, label.AccessibleName);
                    Assert.AreEqual(label.Text, tip.GetToolTip(label));
                }
                string originalInput = Field<TextBox>(first, "_nameBox").Text;
                string longTitle = "普通文档名称：" + new string('字', 120);
                title.Text = longTitle;
                badge.Text = "人工类别说明";
                Assert.AreEqual(longTitle, tip.GetToolTip(title));
                Assert.AreEqual(longTitle, title.AccessibleDescription);
                Assert.AreEqual(badge.Text, tip.GetToolTip(badge));
                Assert.AreEqual(badge.Text, badge.AccessibleDescription);

                // 3、缩窄面板时保留完整显示原文及提示实例，不以属性检查代替实际 DPI 绘制。
                foreach (int width in new[] { 320, 460 })
                {
                    first.Width = width;
                    first.PerformLayout();
                    Assert.AreEqual(longTitle, title.Text);
                    Assert.AreEqual(longTitle, tip.GetToolTip(title));
                    Assert.AreSame(tip, Field<ToolTip>(first, "_headerTip"));
                }
                title.Text = string.Empty;
                Assert.AreEqual(string.Empty, tip.GetToolTip(title));
                Assert.AreEqual(string.Empty, title.AccessibleDescription);
                Assert.AreEqual(badge.Text, tip.GetToolTip(badge));
                Assert.AreEqual(originalInput, Field<TextBox>(first, "_nameBox").Text);

                // 4、释放一个面板后，另一个面板的普通标题提示仍独立有效。
                first.Dispose();
                first.Dispose();
                Assert.IsNull(Field<ToolTip>(first, "_headerTip"));
                Assert.IsNull(Field<System.ComponentModel.IContainer>(first, "components"));
                Assert.IsFalse(second.IsDisposed);
                var secondTitle = Field<Label>(second, "_title");
                secondTitle.Text = "独立普通显示样本";
                Assert.AreEqual(secondTitle.Text, secondTip.GetToolTip(secondTitle));
                second.Dispose();
                Assert.IsNull(Field<ToolTip>(second, "_headerTip"));
                Assert.IsTrue(TextRenderer.MeasureText("普通说明", FireflyTheme.UiFont).Width > 0);
            }
        }

        /// <summary>验证五个只读说明标签的文字反馈、稳定名称与释放隔离。</summary>
        [TestMethod]
        public void Presentation_AllHeaderLabelsKeepCurrentFeedback()
        {
            using (var first = new ObjectPropertiesPanel())
            using (var second = new ObjectPropertiesPanel())
            {
                // 1、仅检查独立显示反馈，不绑定任何对象，也不调用属性提交接口。
                var tip = Field<ToolTip>(first, "_headerTip");
                var secondTip = Field<ToolTip>(second, "_headerTip");
                string[] fields = { "_title", "_typeBadge", "_basicHeader", "_nameLabel", "_offlineStatus" };
                Assert.AreNotSame(tip, secondTip);
                string originalInput = Field<TextBox>(first, "_nameBox").Text;
                foreach (string field in fields)
                {
                    var label = Field<Label>(first, field);
                    var other = Field<Label>(second, field);
                    string otherText = other.Text;
                    string originalName = label.AccessibleName;
                    Assert.AreEqual(AccessibleRole.StaticText, label.AccessibleRole, field);
                    Assert.IsFalse(label.TabStop, field);
                    Assert.AreEqual(label.Text, label.AccessibleDescription, field);
                    Assert.AreEqual(label.Text, tip.GetToolTip(label), field);

                    // 2、检查变化后的完整原文与空文字，不依赖原生悬停窗口绘制。
                    //    标题、类别及离线状态保持稳定名称，固定说明使用当前文字。
                    bool stableName = field == "_title" || field == "_typeBadge" || field == "_offlineStatus";
                    string sample = "只读显示样本：" + new string('字', 120) + "\r\n第二行";
                    foreach (string value in new[] { sample, string.Empty, "更新后的说明" })
                    {
                        label.Text = value;
                        Assert.AreEqual(value, tip.GetToolTip(label), field);
                        Assert.AreEqual(value, label.AccessibleDescription, field);
                        Assert.AreEqual(stableName ? originalName : value, label.AccessibleName, field);
                        Assert.AreEqual(otherText, other.Text, field);
                        Assert.AreEqual(otherText, secondTip.GetToolTip(other), field);
                    }
                }

                // 3、变更说明文字不应覆盖名称编辑框或影响其他窗口的提示。
                Assert.AreEqual(originalInput, Field<TextBox>(first, "_nameBox").Text);
                first.Dispose();
                first.Dispose();
                Assert.IsNull(Field<ToolTip>(first, "_headerTip"));
                foreach (string field in fields)
                {
                    var other = Field<Label>(second, field);
                    other.Text = "第二窗口独立说明";
                    Assert.AreEqual(other.Text, secondTip.GetToolTip(other), field);
                    Assert.AreEqual(other.Text, other.AccessibleDescription, field);
                }
            }
        }

        /// <summary>检查离线状态标签的纯显示配置及长文字反馈，不执行任何对象操作。</summary>
        [TestMethod]
        public void Presentation_OfflineStatusUsesSharedThemeAndFullFeedback()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                // 1、只读取独立显示区域；原有初始隐藏状态和名称输入值保持不变。
                var status = Field<Label>(panel, "_offlineStatus");
                var tip = Field<ToolTip>(panel, "_headerTip");
                string originalName = Field<TextBox>(panel, "_nameBox").Text;
                Assert.IsFalse(status.Visible);
                Assert.AreEqual(FireflyTheme.PrimaryButton, status.BackColor);
                Assert.AreEqual(DockStyle.Bottom, status.Dock);
                Assert.AreEqual(AccessibleRole.StaticText, status.AccessibleRole);
                Assert.AreEqual("离线属性状态", status.AccessibleName);
                Assert.AreEqual(ContentAlignment.MiddleLeft, status.TextAlign);
                Assert.IsTrue(status.AutoEllipsis);
                Assert.IsFalse(status.AutoSize);
                Assert.IsFalse(status.TabStop);

                // 2、模拟普通只读文字，验证不同宽度下完整原文及辅助访问反馈保留。
                //    此处不调用业务接口，也不以属性断言代替真实窗口绘制测试。
                string sample = "离线显示样本：" + new string('字', 160) + "\r\n第二行说明";
                status.Text = sample;
                foreach (int width in new[] { 320, 460 })
                {
                    panel.Width = width;
                    panel.PerformLayout();
                    Assert.AreEqual(sample, status.Text);
                    Assert.AreEqual(sample, tip.GetToolTip(status));
                    Assert.AreEqual(sample, status.AccessibleDescription);
                    Assert.IsFalse(status.Visible);
                }

                // 3、清空状态文字只清理显示反馈，不修改名称输入或面板可见性。
                status.Text = string.Empty;
                Assert.AreEqual(string.Empty, tip.GetToolTip(status));
                Assert.AreEqual(string.Empty, status.AccessibleDescription);
                Assert.AreEqual(originalName, Field<TextBox>(panel, "_nameBox").Text);
                Assert.IsFalse(status.Visible);
            }
        }

        // ---------- 属性页：基本信息 ----------

        /// <summary>已选中对象的程序化基本信息赋值同步标题，不发布用户编辑事件。</summary>
        [TestMethod]
        public void BasicInfo_ReadsAndWritesWithoutRaisingEvent()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                // 正式绑定器先建立对象能力，再写入名称；空选择不显示对象标题。
                panel.Profile = ObjectPropertyProfiles.Point;
                int raised = 0;
                panel.BasicInfoChanged += (s, e) => raised++;

                panel.ObjectName = "点_7";
                panel.ShowObject = false;
                panel.ParticipateInSimulation = false;

                Assert.AreEqual("点_7", panel.ObjectName);
                Assert.AreEqual("点_7", Field<Control>(panel, "_title").Text, "顶部名称跟着变");
                Assert.IsFalse(panel.ShowObject);
                Assert.IsFalse(panel.ParticipateInSimulation);
                Assert.AreEqual(0, raised, "代码赋值不应触发事件");
            }
        }

        [TestMethod]
        public void BasicInfo_DefaultsToShownAndSimulated()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();

            Assert.IsTrue(panel.ShowObject);
            Assert.IsTrue(panel.ParticipateInSimulation);
        }

        /// <summary>已选中对象的输入修改更新完整标题，并保留原用户编辑事件语义。</summary>
        [TestMethod]
        public void BasicInfo_UserEditRaisesEventAndUpdatesTitle()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                // 先明确存在选中对象，再模拟当前属性输入控件的用户变化。
                panel.Profile = ObjectPropertyProfiles.Point;
                int raised = 0;
                panel.BasicInfoChanged += (s, e) => raised++;

                Field<TextBox>(panel, "_nameBox").Text = "我的点";
                Field<FlatCheckBox>(panel, "_showBox").Checked = false;
                Field<FlatCheckBox>(panel, "_simulateBox").Checked = false;

                Assert.AreEqual(3, raised);
                Assert.AreEqual("我的点", Field<Control>(panel, "_title").Text);
                Assert.AreEqual("我的点", panel.ObjectName);
            }
        }

        /// <summary>空选择标题不泄露暂存名称；重新选择后标题与完整提示随输入恢复。</summary>
        [TestMethod]
        public void BasicInfo_EmptySelectionKeepsPlaceholderUntilProfileAssigned()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                var title = Field<Label>(panel, "_title");
                var tip = Field<ToolTip>(panel, "_headerTip");
                int raised = 0;
                panel.BasicInfoChanged += (s, e) => raised++;

                // 1、初始化及尚未建立选择的名称赋值只改变输入，不冒充选中对象。
                Assert.IsNull(panel.Profile);
                Assert.AreEqual("未选择对象", title.Text);
                Assert.AreEqual(string.Empty, panel.ObjectName);
                panel.ObjectName = "暂存名称";
                Assert.AreEqual("暂存名称", panel.ObjectName);
                Assert.AreEqual("未选择对象", title.Text);
                Assert.AreEqual(title.Text, tip.GetToolTip(title));
                Assert.AreEqual(title.Text, title.AccessibleDescription);
                Assert.AreEqual(ObjectPropertySections.None, panel.SelectedSection);

                // 2、建立对象能力后，完整名称进入标题和反馈，不发布用户编辑事件。
                panel.Profile = ObjectPropertyProfiles.Point;
                Assert.AreEqual("暂存名称", title.Text);
                Assert.AreEqual(title.Text, tip.GetToolTip(title));
                Assert.AreEqual(title.Text, title.AccessibleDescription);

                // 3、正式取消选择按绑定器的顺序清理能力和名称，恢复空选择契约。
                panel.Profile = null;
                panel.ObjectName = string.Empty;
                Assert.AreEqual("未选择对象", title.Text);
                Assert.AreEqual(title.Text, tip.GetToolTip(title));
                Assert.AreEqual(title.Text, title.AccessibleDescription);
                Assert.AreEqual(string.Empty, panel.ObjectName);
                Assert.AreEqual(ObjectPropertySections.None, panel.SelectedSection);
                Assert.AreEqual(0, raised);
            }
        }

        /// <summary>真实属性栏空状态随正式能力变化，提示不替换原页签或写回名称。</summary>
        [TestMethod]
        public void EmptyState_PropertyTracksProfileNotDraftName()
        {
            using (var panel = new ObjectPropertiesPanel())
            using (var form = ShowOffscreen(panel, 460, 560))
            {
                var empty = Field<EmptyStateControl>(panel, "_emptyState");
                var tabs = Field<PageTabControl>(panel, "_tabControl");
                Assert.IsTrue(empty.Visible);
                Assert.IsFalse(tabs.Visible);
                Assert.AreEqual(0, tabs.TabPages.Count);
                panel.ObjectName = "暂存名称";
                Assert.IsTrue(empty.Visible);
                panel.Profile = ObjectPropertyProfiles.Rectangle;
                Assert.IsFalse(empty.Visible);
                Assert.IsTrue(tabs.Visible);
                Assert.IsTrue(tabs.TabPages.Count > 0);
                Assert.AreSame(tabs, Field<PageTabControl>(panel, "_tabControl"));
                panel.Profile = null;
                Assert.IsTrue(empty.Visible);
                Assert.IsFalse(tabs.Visible);
                Assert.AreEqual(0, tabs.TabPages.Count);
                Assert.AreEqual("暂存名称", panel.ObjectName);
            }
        }

        /// <summary>公共分区默认保持展开；折叠和恢复保留子控件、文字和更新后的展开高度。</summary>
        [TestMethod]
        public void SectionPanel_CollapsePreservesContentAndHeight()
        {
            using (var section = new FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel { Height = 220 })
            using (var form = ShowOffscreen(section, 360, 300))
            {
                section.Dock = DockStyle.Top;
                section.Height = 220;
                var input = new TextBox { Text = "暂存内容" };
                section.Controls.Add(input);
                Assert.AreSame(section.ContentPanel, input.Parent);
                Assert.IsFalse(section.Collapsible);
                section.Collapsed = true;
                Assert.IsFalse(section.Collapsed);
                section.Collapsible = true;
                int changes = 0;
                section.CollapsedChanged += (sender, args) => changes++;
                section.Collapsed = true;
                Assert.IsTrue(section.Collapsed);
                Assert.AreEqual(section.HeaderHeight + section.Padding.Vertical, section.Height);
                Assert.IsFalse(input.Visible);
                section.ExpandedHeight = 180;
                Assert.IsTrue(section.Collapsed);
                Assert.AreEqual(section.HeaderHeight + section.Padding.Vertical, section.Height);
                section.Collapsed = false;
                Assert.AreEqual(180, section.Height);
                Assert.IsTrue(input.Visible);
                Assert.AreEqual("暂存内容", input.Text);
                Assert.AreSame(section.ContentPanel, input.Parent);
                Assert.AreEqual(2, changes);
            }
        }

        /// <summary>正式基本属性卡片折叠不发布编辑、提交或取消事件，切换编辑模式不强制展开。</summary>
        [TestMethod]
        public void SectionPanel_BasicCardRetainsDraftAndEvents()
        {
            using (var panel = new ObjectPropertiesPanel())
            using (var form = ShowOffscreen(panel, 460, 560))
            {
                panel.Profile = ObjectPropertyProfiles.Rectangle;
                panel.ConfigureOfflineBasicEditing(true);
                panel.ObjectName = "暂存草稿";
                var card = Field<FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel>(panel, "_basicCard");
                var body = Field<TableLayoutPanel>(panel, "_basicBody");
                int applied = 0, cancelled = 0;
                panel.BasicApplyRequested += (sender, args) => applied++;
                panel.BasicCancelRequested += (sender, args) => cancelled++;
                Assert.IsTrue(card.Collapsible);
                Assert.AreSame(card.ContentPanel, body.Parent);
                int expandedHeight = card.Height;
                card.Collapsed = true;
                Assert.IsFalse(body.Visible);
                panel.ConfigureOfflineBasicEditing(false);
                Assert.IsTrue(card.Collapsed);
                card.Collapsed = false;
                // UI-R04 的操作行已移出卡片，恢复高度应等于实际正文预算，而非旧版固定 146。
                int required = card.HeaderHeight + card.Padding.Vertical +
                    card.ContentPanel.Padding.Vertical + body.Padding.Vertical;
                foreach (RowStyle row in body.RowStyles)
                {
                    Assert.AreEqual(SizeType.Absolute, row.SizeType);
                    required += (int)Math.Ceiling(row.Height);
                }
                Assert.AreEqual(3, body.RowStyles.Count);
                Assert.AreEqual(required, card.Height);
                Assert.AreEqual(expandedHeight, card.Height, "切换编辑模式不能改变正文高度");
                Assert.IsTrue(body.Visible);
                body.PerformLayout();
                foreach (Control input in body.Controls)
                    if (input.Visible) Assert.IsTrue(body.ClientRectangle.Contains(input.Bounds), input.Name);
                Assert.IsFalse(Field<TableLayoutPanel>(panel, "_basicActions").Visible);
                Assert.AreEqual("暂存草稿", panel.ObjectName);
                Assert.AreEqual(0, applied);
                Assert.AreEqual(0, cancelled);
            }
        }
    }
}