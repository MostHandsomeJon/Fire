using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>公共工具栏自动换行及真实普通编辑页面的离线布局契约。</summary>
    [TestClass]
    public sealed class ResponsiveToolbarTests
    {
        /// <summary>有限宽度下推荐高度增加，不替换按钮实例或触发命令。</summary>
        [TestMethod]
        public void Toolbar_NarrowWidthIncreasesPreferredHeight()
        {
            using (var panel = new ResponsiveToolPanel())
            {
                int clicks = 0;
                for (int i = 0; i < 6; i++)
                {
                    var button = new SecondaryButton { Text = "操作 " + i, Size = new Size(76, 28) };
                    button.Click += (sender, args) => clicks++;
                    panel.Controls.Add(button);
                }
                var wide = panel.GetPreferredSize(new Size(600, 0));
                var narrow = panel.GetPreferredSize(new Size(180, 0));
                Assert.IsTrue(narrow.Height > wide.Height);
                Assert.AreEqual(6, panel.Controls.Count);
                Assert.AreEqual(0, clicks);
                Assert.IsFalse(panel.AutoScroll);
            }
        }

        /// <summary>提示随文字更新，移除按钮后解除订阅，控件由各自宿主管理。</summary>
        [TestMethod]
        public void Toolbar_HintsFollowCaptionWithoutChangingIdentity()
        {
            using (var panel = new ResponsiveToolPanel())
            using (var button = new SecondaryButton { Text = "原文字", AccessibleName = "固定操作名称" })
            {
                panel.Controls.Add(button);
                Assert.AreEqual("原文字", panel.GetToolHint(button));
                button.Text = "新文字";
                Assert.AreEqual("新文字", panel.GetToolHint(button));
                Assert.AreEqual("固定操作名称", button.AccessibleName);
                panel.Controls.Remove(button);
                button.Text = "移除后";
                Assert.AreEqual(string.Empty, panel.GetToolHint(button));
            }
        }

        /// <summary>正式画布与对象列表使用自动高度行和公共容器，保留操作数量。</summary>
        [TestMethod]
        public void EditorPanels_UseResponsiveToolRows()
        {
            using (var canvas = new DrawingCanvasControl())
            using (var list = new ObjectListControl())
            {
                foreach (Control owner in new Control[] { canvas, list })
                {
                    var panel = Field<ResponsiveToolPanel>(owner, "_tools");
                    var table = Field<TableLayoutPanel>(owner, "_layout");
                    Assert.AreEqual(SizeType.AutoSize, table.RowStyles[0].SizeType);
                    Assert.IsTrue(panel.WrapContents);
                    Assert.IsFalse(panel.AutoScroll);
                    Assert.AreEqual(owner == canvas ? 4 : 10, panel.Controls.Count);
                    if (owner == canvas)
                    {
                        var display = Field<ResponsiveToolPanel>(canvas, "_displayTools");
                        var view=Field<ResponsiveToolPanel>(canvas,"_viewTools");
                        Assert.AreEqual(SizeType.AutoSize,table.RowStyles[3].SizeType);
                        Assert.AreEqual(3,table.GetRow(panel));
                        Assert.AreEqual(0,table.GetRow(view));
                        Assert.AreEqual(6,view.Controls.Count);
                        Assert.AreSame(view, display.Parent);
                        Assert.IsTrue(view.WrapContents);
                        Assert.IsFalse(view.AutoScroll);
                        Assert.AreSame(display, Field<CheckBox>(canvas, "_grid").Parent);
                        Assert.AreSame(display, Field<CheckBox>(canvas, "_axes").Parent);
                        Assert.AreEqual(2, display.Controls.Count);
                        var rail = Field<ResponsiveToolPanel>(canvas, "_drawingRail");
                        Assert.AreEqual(11, rail.Controls.Count);
                        Assert.AreEqual(FlowDirection.TopDown, rail.FlowDirection);
                        Assert.IsFalse(rail.WrapContents);
                        Assert.IsTrue(rail.CompactIcons);
                        foreach (Control child in rail.Controls)
                        {
                            Assert.IsInstanceOfType(child, typeof(SecondaryButton));
                            Assert.IsFalse(string.IsNullOrEmpty(child.AccessibleName));
                        }
                    }
                }
            }
        }

        /// <summary>独立真实窗口下收窄再扩大；每个普通工具仍在工具栏内可见。</summary>
        [TestMethod]
        public void Canvas_NarrowLayoutKeepsToolsInsideRow()
        {
            using (var form = new Form { ClientSize = new Size(180, 500), ShowInTaskbar = false })
            using (var canvas = new DrawingCanvasControl { Dock = DockStyle.Fill })
            {
                form.Controls.Add(canvas);
                form.Show();
                form.PerformLayout();
                canvas.PerformLayout();
                var table = Field<TableLayoutPanel>(canvas, "_layout");
                var edit=Field<ResponsiveToolPanel>(canvas,"_tools");
                var view=Field<ResponsiveToolPanel>(canvas,"_viewTools");
                // 两个自动高度行分别检查完整子项；短编辑行不一定与较长视图行同时换行。
                table.PerformLayout();
                foreach(var panel in new[]{edit,view})
                {
                    panel.PerformLayout();
                    foreach(Control child in panel.Controls)
                        Assert.IsTrue(panel.ClientRectangle.Contains(child.Bounds),child.Name+" "+child.Bounds+" / "+panel.ClientRectangle);
                }
                int narrowHeight=view.Height+edit.Height;
                form.ClientSize=new Size(1000,500);
                table.PerformLayout();
                Assert.IsTrue(view.Height+edit.Height<narrowHeight);
                foreach(var panel in new[]{edit,view})
                {
                    panel.PerformLayout();
                    foreach(Control child in panel.Controls)
                        Assert.IsTrue(panel.ClientRectangle.Contains(child.Bounds),child.Name);
                }
            }
        }

        /// <summary>模式切换不修改按钮身份、文字、提示及原生点击事件。</summary>
        [TestMethod]
        public void Toolbar_CompactModePreservesButtonContract()
        {
            using (var panel = new ResponsiveToolPanel())
            using (var button = new SecondaryButton { Text = "复制对象", ToolbarIcon = ButtonIconKind.Copy, AccessibleName = "复制对象", AutoSize = true })
            {
                panel.Controls.Add(button);
                int wide = button.GetPreferredSize(Size.Empty).Width;
                int clicks = 0;
                button.Click += (sender, args) => clicks++;
                panel.CompactIcons = true;
                Assert.IsFalse(button.ShowIconText);
                Assert.IsTrue(button.GetPreferredSize(Size.Empty).Width < wide);
                Assert.AreEqual("复制对象", button.Text);
                Assert.AreEqual("复制对象", panel.GetToolHint(button));
                Assert.AreEqual("复制对象", button.AccessibleName);
                button.PerformClick();
                Assert.AreEqual(1, clicks);
                panel.CompactIcons = false;
                Assert.IsTrue(button.ShowIconText);
                Assert.AreEqual(wide, button.GetPreferredSize(Size.Empty).Width);
            }
        }

        /// <summary>新增图标通过既有入口共享，并可真实绘制到位图。</summary>
        [TestMethod]
        public void Toolbar_EditingGlyphsShareExistingIconContract()
        {
            foreach (ButtonIconKind kind in Enum.GetValues(typeof(ButtonIconKind)))
            {
                if ((int)kind < 7) continue;
                var icon = ButtonIcons.FromKind(kind);
                Assert.IsNotNull(icon, kind.ToString());
                Assert.AreSame(icon, ButtonIcons.FromKind(kind));
                using (var bitmap = new Bitmap(32, 32))
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    graphics.Clear(Color.Black);
                    icon.Draw(graphics, new Rectangle(4, 4, 24, 24), new ButtonIconRenderContext(Color.White, true, 1, 1.5f));
                    bool painted = false;
                    for (int y = 4; y < 28; y++)
                        for (int x = 4; x < 28; x++) painted |= bitmap.GetPixel(x, y).R > 100;
                    Assert.IsTrue(painted, kind.ToString());
                    Assert.AreEqual(Color.Black.ToArgb(), bitmap.GetPixel(0, 0).ToArgb());
                }
            }
        }

        /// <summary>正式工具栏默认紧凑并保留全部操作提示。</summary>
        [TestMethod]
        public void EditorPanels_CompactIconsKeepAllCommands()
        {
            using (var list = new ObjectListControl())
            using (var canvas = new DrawingCanvasControl())
            {
                foreach (Control owner in new Control[] { list, canvas })
                {
                    var panel = Field<ResponsiveToolPanel>(owner, "_tools");
                    Assert.IsTrue(panel.CompactIcons);
                    foreach (Control child in panel.Controls)
                    {
                        if (!(child is FireflyTextButton button) || button.ToolbarIcon == ButtonIconKind.None) continue;
                        Assert.IsFalse(button.ShowIconText);
                        Assert.IsFalse(string.IsNullOrEmpty(button.Text));
                        Assert.AreEqual(button.Text, panel.GetToolHint(button));
                    }
                }
                Assert.AreEqual(ButtonIconKind.Copy, Field<SecondaryButton>(list, "_duplicate").ToolbarIcon);
                Assert.AreEqual(ButtonIconKind.Undo, Field<SecondaryButton>(canvas, "_undoButton").ToolbarIcon);
            }
        }

        /// <summary>普通对象工具分组与画布显示小组复用公共容器，保持原始命令和切换控件。</summary>
        [TestMethod]
        public void EditorPanels_GroupObjectAndDisplayTools()
        {
            using (var form = new Form { ClientSize = new Size(320, 500), ShowInTaskbar = false })
            using (var list = new ObjectListControl { Dock = DockStyle.Fill })
            using (var canvas = new DrawingCanvasControl())
            {
                // 1、检查真实 Designer 的对象顺序组边界及原按钮身份。
                form.Controls.Add(list);
                form.Show();
                var tools = Field<ResponsiveToolPanel>(list, "_tools");
                var remove = Field<SecondaryButton>(list, "_remove");
                var up = Field<SecondaryButton>(list, "_up");
                Assert.IsTrue(tools.GetFlowBreak(remove));
                Assert.AreSame(tools, up.Parent);
                tools.PerformLayout();
                Assert.IsTrue(up.Top >= remove.Bottom, "顺序组应在新增/删除组之后");
                Assert.AreEqual(remove.Text, tools.GetToolHint(remove));

                // 2、网格和坐标轴为一个公共子组，仍保留各自原生勾选及状态。
                var display = Field<ResponsiveToolPanel>(canvas, "_displayTools");
                var grid = Field<CheckBox>(canvas, "_grid");
                var axes = Field<CheckBox>(canvas, "_axes");
                Assert.IsFalse(display.WrapContents);
                Assert.AreSame(display, grid.Parent);
                Assert.AreSame(display, axes.Parent);
                Assert.AreEqual(2, display.Controls.Count);
                Assert.IsTrue(grid.Checked && axes.Checked);
            }
        }

        /// <summary>读取实际 Designer 控件实例，不重建业务组件。</summary>
        private static T Field<T>(object owner, string name)
        {
            var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return (T)field.GetValue(owner);
        }
    }
}
