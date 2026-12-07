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
                    Assert.AreEqual(owner == canvas ? 11 : 10, panel.Controls.Count);
                }
            }
        }

        /// <summary>独立真实窗口下收窄再扩大；每个普通工具仍在工具栏内可见。</summary>
        [TestMethod]
        public void Canvas_NarrowLayoutKeepsToolsInsideRow()
        {
            using (var form = new Form { ClientSize = new Size(360, 500), ShowInTaskbar = false })
            using (var canvas = new DrawingCanvasControl { Dock = DockStyle.Fill })
            {
                form.Controls.Add(canvas);
                form.Show();
                form.PerformLayout();
                canvas.PerformLayout();
                var table = Field<TableLayoutPanel>(canvas, "_layout");
                var panel = Field<ResponsiveToolPanel>(canvas, "_tools");
                table.PerformLayout();
                panel.PerformLayout();
                foreach (Control child in panel.Controls)
                    Assert.IsTrue(panel.ClientRectangle.Contains(child.Bounds), child.Name + " " + child.Bounds + " / " + panel.ClientRectangle);
                int narrowHeight = panel.Height;
                form.ClientSize = new Size(1000, 500);
                table.PerformLayout();
                panel.PerformLayout();
                Assert.IsTrue(panel.Height < narrowHeight);
                foreach (Control child in panel.Controls)
                    Assert.IsTrue(panel.ClientRectangle.Contains(child.Bounds), child.Name);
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
