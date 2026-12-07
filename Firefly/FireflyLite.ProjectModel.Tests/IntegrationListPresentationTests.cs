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

        /// <summary>非空列表的正式选择、原生选中行及键盘焦点必须一致。</summary>
        [TestMethod]
        public void ConfirmedSelectionSynchronizesNativeFocusWithoutPublishingRequests()
        {
            // 1、在 STA 上建立真实列表句柄，不启动正式应用。
            Exception failure = null;
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    using (var host = new Form { ShowInTaskbar = false, Width = 540, Height = 320 })
                    using (var view = new ObjectListControl { Dock = DockStyle.Fill })
                    {
                        host.Controls.Add(view);
                        host.Show();
                        host.PerformLayout();
                        var list = Field<DetailListView>(view, "_list");
                        Assert.IsTrue(list.IsHandleCreated);

                        // 2、使用真实模型身份和版本，选中依据不能依赖显示名称。
                        var items = new FireflyLite.Model.Objects.ObjectCollection();
                        items.Add(FireflyLite.Model.Objects.ObjectFactory.Create(
                            FireflyLite.Model.Objects.GeometryObjectType.Rectangle));
                        items.Add(FireflyLite.Model.Objects.ObjectFactory.Create(
                            FireflyLite.Model.Objects.GeometryObjectType.Rectangle));
                        var rows = new System.Collections.Generic.List<ObjectListRow>();
                        foreach (var item in items.GetSnapshot())
                        {
                            Assert.IsTrue(items.TryGetVersion(item.Id, out var version));
                            rows.Add(new ObjectListRow(item, version));
                        }
                        var firstId = rows[0].Id;
                        var secondId = rows[1].Id;
                        int requests = 0;
                        view.SelectionRequested += (sender, args) => requests++;
                        view.LoadRows(rows, firstId);
                        Assert.AreEqual(firstId, view.SelectedId);
                        Assert.IsNotNull(list.FocusedItem, "首次刷新没有同步焦点行。");
                        Assert.AreEqual(firstId, (Guid)list.FocusedItem.Tag);
                        Assert.IsTrue(list.Items[0].Selected);

                        // 3、外部确认选择、反向排序和未知身份均须保持原生状态一致。
                        view.ConfirmSelection(secondId);
                        Assert.AreEqual(secondId, (Guid)list.FocusedItem.Tag);
                        Assert.IsTrue(list.Items[1].Selected);
                        view.LoadRows(new[] { rows[1], rows[0] }, secondId);
                        Assert.AreEqual(secondId, view.SelectedId);
                        Assert.AreEqual(secondId, (Guid)list.FocusedItem.Tag);
                        Assert.IsTrue(list.Items[0].Selected);
                        view.ConfirmSelection(Guid.NewGuid());
                        Assert.IsNull(view.SelectedId);
                        Assert.AreEqual(0, list.SelectedItems.Count);
                        Assert.IsNull(list.FocusedItem);
                        Assert.IsFalse(Field<Button>(view, "_remove").Enabled);
                        Assert.AreEqual(0, requests);
                    }
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
            thread.Join();

            // 原生控件断言必须传回测试运行器。
            if (failure != null)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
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
