using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>公共选择框和数值输入的离线界面契约。</summary>
    [TestClass]
    public sealed class InputControlContractTests
    {
        /// <summary>原生格式化仅改变显示文字，选项对象及选择事件保持原有语义。</summary>
        [TestMethod]
        public void Combo_FormattingPreservesIdentity()
        {
            using (var combo = new DarkComboBox())
            {
                combo.Items.Add(GeometryObjectType.Rectangle);
                combo.FormattingEnabled = true;
                combo.Format += (sender, args) => args.Value = "矩形";
                int changes = 0;
                combo.SelectedIndexChanged += (sender, args) => changes++;
                combo.SelectedIndex = 0;
                Assert.AreEqual(GeometryObjectType.Rectangle, combo.SelectedItem);
                Assert.AreEqual("矩形", combo.GetItemText(combo.SelectedItem));
                Assert.AreEqual(1, changes);
                combo.ClearSelection();
                Assert.AreEqual(-1, combo.SelectedIndex);
                Assert.AreEqual(2, changes);
            }
        }

        /// <summary>画布使用紧凑公共选择框，保留全部原工具顺序和初始选择。</summary>
        [TestMethod]
        public void Canvas_UsesSharedSelectionControl()
        {
            using (var canvas = new DrawingCanvasControl())
            {
                var field = typeof(DrawingCanvasControl).GetField("_editTool", BindingFlags.Instance | BindingFlags.NonPublic);
                var combo = (DarkComboBox)field.GetValue(canvas);
                Assert.AreEqual(10, combo.Items.Count);
                Assert.AreEqual(0, combo.SelectedIndex);
                Assert.AreEqual("选择", combo.SelectedItem);
                Assert.AreEqual("直线终点", combo.Items[9]);
                Assert.AreEqual(FireflyTheme.PrimaryButton, combo.BackColor);
                Assert.AreEqual(ComboBoxStyle.DropDownList, combo.DropDownStyle);
            }
        }

        /// <summary>数值舍入不能越过宿主配置的上下边界。</summary>
        [TestMethod]
        public void Numeric_RoundingRemainsInsideBounds()
        {
            using (var input = new DarkNumericUpDown())
            {
                input.DecimalPlaces = 2;
                input.Minimum = -0.006m;
                input.Maximum = 0.006m;
                input.Value = 1m;
                Assert.AreEqual(0.006m, input.Value);
                input.Value = -1m;
                Assert.AreEqual(-0.006m, input.Value);
            }
        }

        /// <summary>只读或禁用状态下的 Enter 不产生提交请求。</summary>
        [TestMethod]
        public void Numeric_BlockedEnterDoesNotCommit()
        {
            using (var input = new DarkNumericUpDown())
            {
                int commits = 0;
                input.CommitRequested += (sender, args) => commits++;
                var key = typeof(DarkNumericUpDown).GetMethod("OnTextKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
                input.ReadOnly = true;
                key.Invoke(input, new object[] { null, new KeyEventArgs(Keys.Enter) });
                input.ReadOnly = false;
                input.Enabled = false;
                key.Invoke(input, new object[] { null, new KeyEventArgs(Keys.Enter) });
                Assert.AreEqual(0, commits);
            }
        }
    }
}
