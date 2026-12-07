using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Integration
{
    /// <summary>真实公共列表的普通离线显示契约，不打开主窗口或访问设备。</summary>
    [TestClass]
    public sealed class IntegrationListPresentationTests
    {
        /// <summary>读取真实控件字段，仅用于核对已有布局和状态。</summary>
        /// <param name="owner">当前列表实例。</param>
        /// <param name="name">已有设计器字段名。</param>
        /// <returns>实际字段对应的控件。</returns>
        private static T Field<T>(object owner, string name)
        {
            var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return (T)field.GetValue(owner);
        }

        /// <summary>空列表采用公共主题及原生详情列表，不产生虚假选择。</summary>
        [TestMethod]
        public void EmptyListUsesSharedTheme()
        {
            using (var view = new ObjectListControl())
            {
                // 1、核对实际设计器创建的公共控件，而非替代测试控件。
                var list = Field<DetailListView>(view, "_list");
                Assert.AreEqual(Color.FromArgb(42, 44, 70), FireflyTheme.WindowBack);
                Assert.AreEqual(FireflyTheme.ContentBack, view.BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, list.BackColor);
                Assert.AreEqual(View.Details, list.View);
                Assert.IsTrue(list.FullRowSelect);
                Assert.IsFalse(list.HideSelection);
                Assert.IsTrue(list.ShowItemToolTips);
                // 2、空列表的选中和按钮状态不包含任何有效对象。
                Assert.AreEqual(0, view.ObjectCount);
                Assert.IsNull(view.SelectedId);
                Assert.IsFalse(Field<Button>(view, "_remove").Enabled);
                Assert.IsFalse(Field<Button>(view, "_duplicate").Enabled);
            }
        }

        /// <summary>长状态文字与提示保持一致，两个控件资源和释放互不影响。</summary>
        [TestMethod]
        public void StatusHintsAndDisposalAreIndependent()
        {
            using (var first = new ObjectListControl())
            using (var second = new ObjectListControl())
            {
                var message = new string('A', 200) + "完整说明";
                first.SetStatus(message);
                second.SetStatus("独立说明");
                var firstLabel = Field<Label>(first, "_status");
                var secondLabel = Field<Label>(second, "_status");
                // 1、显示可省略但原文及辅助访问说明必须完整保留。
                Assert.AreEqual(message, firstLabel.Text);
                Assert.AreEqual(message, firstLabel.AccessibleDescription);
                Assert.AreEqual(message, Field<ToolTip>(first, "_statusTip").GetToolTip(firstLabel));
                Assert.AreEqual("独立说明", secondLabel.Text);
                // 2、释放一个列表后另一个列表仍能刷新自身提示。
                first.Dispose();
                first.Dispose();
                second.SetStatus(null);
                Assert.AreEqual("对象数量：0", secondLabel.Text);
                Assert.AreEqual(secondLabel.Text, Field<ToolTip>(second, "_statusTip").GetToolTip(secondLabel));
            }
        }

        /// <summary>空行刷新及未知选中身份不产生虚假的用户选择事件。</summary>
        [TestMethod]
        public void EmptyRefreshDoesNotPublishSelection()
        {
            using (var view = new ObjectListControl())
            {
                int selections = 0;
                int actions = 0;
                view.SelectionRequested += (sender, args) => selections++;
                view.ActionRequested += (sender, args) => actions++;
                // 仅测试只读列表的数据刷新，不执行对象或设备操作。
                view.LoadRows(new ObjectListRow[0], Guid.NewGuid());
                view.ConfirmSelection(null);
                Assert.AreEqual(0, selections);
                Assert.AreEqual(0, actions);
                Assert.AreEqual(0, view.GetRows().Count);
                Assert.IsNull(view.SelectedId);
            }
        }
    }
}
