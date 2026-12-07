using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线对象列表与统一属性栏的宿主契约测试。</summary>
    [TestClass]
    public sealed class ObjectListCoordinatorTests
    {
        #region 测试方法

        /// <summary>全部已登记对象可通过工厂添加，列表只显示正式身份和版本。</summary>
        [TestMethod]
        public void Add_AllTypes()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var coordinator = new ObjectListCoordinator(items, view, panel))
                {
                    foreach (var type in ObjectFactory.SupportedTypes)
                    {
                        Assert.IsTrue(coordinator.TryAdd(type));
                        Assert.AreEqual(coordinator.SelectedId, view.SelectedId);
                    }
                    Assert.AreEqual(11, view.ObjectCount);
                    Assert.AreEqual(11, items.Count);
                    Assert.IsTrue(view.GetRows().All(r => r.Version.Version == 1));
                    Assert.AreEqual(11, view.GetRows().Select(r => r.Id).Distinct().Count());
                }
            }
        }

        /// <summary>复制产生新身份并插在原对象之后；排序不改变对象版本。</summary>
        [TestMethod]
        public void DuplicateAndMove_PreserveVersions()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                    var source = c.SelectedId.Value;
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                    Assert.IsTrue(c.TrySelect(source));
                    Assert.IsTrue(c.TryDuplicate());
                    var copy = c.SelectedId.Value;
                    Assert.AreNotEqual(source, copy);
                    Assert.AreEqual(copy, view.GetRows()[1].Id);
                    var stamp = view.GetRows()[1].Version;
                    panel.ObjectName = "未应用名称";
                    Assert.IsTrue(c.TryMove(0));
                    Assert.AreEqual(copy, view.GetRows()[0].Id);
                    Assert.AreSame(stamp, view.GetRows()[0].Version);
                    Assert.AreEqual("未应用名称", panel.ObjectName);
                    Assert.IsTrue(c.Properties.HasPendingEdits);
                    long revision = items.Revision;
                    Assert.IsTrue(c.TryMove(0));
                    Assert.AreEqual(revision, items.Revision);
                }
            }
        }

        /// <summary>选择、添加、复制、可见性及删除均保护未提交草稿。</summary>
        [TestMethod]
        public void Pending_BlocksReplacement()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                    var first = c.SelectedId.Value;
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                    var second = c.SelectedId.Value;
                    panel.ObjectName = "草稿";
                    Assert.IsFalse(c.TrySelect(first));
                    Assert.IsFalse(c.TryAdd(GeometryObjectType.Circle));
                    Assert.IsFalse(c.TryDuplicate());
                    Assert.IsFalse(c.TryToggleVisibility());
                    Assert.IsFalse(c.TryRemove(view.GetRows()[1].Version, true));
                    Assert.AreEqual(second, view.SelectedId);
                    Assert.AreEqual("草稿", panel.ObjectName);
                    Assert.AreEqual(2L, items.Revision);
                    Assert.IsTrue(c.TrySelect(first, true));
                    Assert.IsFalse(c.Properties.HasPendingEdits);
                }
            }
        }

        /// <summary>属性栏提交触发列表正式名称更新及一次分类通知。</summary>
        [TestMethod]
        public void PropertyCommit_UpdatesList()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var c = new ObjectListCoordinator(new ObjectCollection(), view, panel))
            {
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                var id = c.SelectedId;
                ObjectListChangedEventArgs notice = null;
                int count = 0;
                c.CollectionChanged += (sender, args) => { notice = args; count++; };
                panel.ObjectName = "新名称";
                Assert.AreNotEqual("新名称", view.GetRows()[0].Name);
                Invoke(c.Properties, "OnBasicApply");
                Assert.AreEqual("新名称", view.GetRows()[0].Name);
                Assert.AreEqual(2L, view.GetRows()[0].Version.Version);
                Assert.AreEqual(id, view.SelectedId);
                Assert.AreEqual(1, count);
                Assert.AreEqual(ObjectPropertySections.Basic, notice.PropertyCommit.Section);
                Assert.IsTrue(c.TryToggleVisibility());
                Assert.IsFalse(view.GetRows()[0].Visible);
                Assert.IsFalse(panel.ShowObject);
                Assert.AreEqual(2, count);
            }
        }

        /// <summary>删除确认拒绝错选和过期凭据，成功后清除选择。</summary>
        [TestMethod]
        public void Delete_RequiresCurrentConfirmation()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                    var stamp = view.GetRows()[0].Version;
                    Assert.IsFalse(c.TryRemove(stamp, false));
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Circle));
                    Assert.IsFalse(c.TryRemove(stamp, true));
                    Assert.IsTrue(c.TrySelect(stamp.ObjectId));
                    Assert.IsTrue(c.TryToggleVisibility());
                    Assert.IsFalse(c.TryRemove(stamp, true));
                    Assert.IsTrue(c.TryRemove(view.GetRows()[0].Version, true));
                    Assert.IsNull(c.SelectedId);
                    Assert.IsNull(view.SelectedId);
                    Assert.AreEqual(1, items.Count);
                }
            }
        }

        /// <summary>外部集合操作需刷新；其他对象变更不丢弃当前草稿。</summary>
        [TestMethod]
        public void ExternalRefresh_PreservesCurrentDraft()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                    var id = c.SelectedId.Value;
                    panel.ObjectName = "草稿";
                    items.Add(new PointObject());
                    Assert.IsFalse(c.TryMove(1));
                    Assert.IsTrue(c.TryRefresh());
                    Assert.AreEqual("草稿", panel.ObjectName);
                    Assert.AreEqual(2, view.ObjectCount);
                    items.Remove(id);
                    Assert.IsFalse(c.TryRefresh());
                    Assert.AreEqual("草稿", panel.ObjectName);
                    Assert.IsTrue(c.TryRefresh(true));
                    Assert.IsNull(c.SelectedId);
                    Assert.AreEqual(1, view.ObjectCount);
                }
            }
        }

        /// <summary>工具栏删除未接入确认时不执行实际删除。</summary>
        [TestMethod]
        public void Toolbar_DeleteOnlyRequests()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                    var handler = c.GetType().GetMethod("OnActionRequested", BindingFlags.Instance | BindingFlags.NonPublic);
                    var args = new ObjectListActionEventArgs(ObjectListAction.Remove, c.SelectedId);
                    handler.Invoke(c, new object[] { view, args });
                    Assert.AreEqual(1, items.Count);
                    Assert.IsNotNull(c.LastError);
                    ObjectVersionStamp requested = null;
                    c.RemoveRequested += (sender, e) => requested = e.Version;
                    handler.Invoke(c, new object[] { view, args });
                    Assert.AreSame(view.GetRows()[0].Version, requested);
                    Assert.AreEqual(1, items.Count);
                    Assert.IsTrue(c.TryRemove(requested, true));
                    Assert.AreEqual(0, items.Count);
                }
            }
        }

        /// <summary>列表协调器独占绑定，控件销毁后不允许继续操作。</summary>
        [TestMethod]
        public void Lifetime_ExclusiveAndAutoRelease()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var other = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.ThrowsException<InvalidOperationException>(() => new ObjectListCoordinator(items, view, other));
                    view.Dispose();
                    Assert.ThrowsException<ObjectDisposedException>(() => c.TrySelect(null));
                }
                using (var binder = new ObjectPropertyBinder(panel, items))
                    Assert.IsTrue(binder.TryBind(null));
            }
        }

        #endregion

        [TestMethod]
        public void History_ResyncsSelectionAndRejectsPendingAttributes()
        {
            using(var view=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            {
                var items=new ObjectCollection();
                using(var c=new ObjectListCoordinator(items,view,panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                    var id=c.SelectedId.Value;
                    panel.ObjectName="草稿";
                    Assert.IsFalse(c.TryUndo());
                    Assert.AreEqual(1,items.Count);
                    Assert.IsTrue(c.TrySelect(id,true));
                    Assert.IsTrue(c.TryUndo());
                    Assert.AreEqual(0,view.ObjectCount);
                    Assert.IsNull(c.SelectedId);
                    Assert.IsTrue(c.CanRedo);
                    Assert.IsTrue(c.TryRedo());
                    Assert.AreEqual(id,c.SelectedId.Value);
                    Assert.AreEqual(id,view.SelectedId.Value);
                    Assert.AreEqual(1,view.ObjectCount);
                    Assert.AreEqual(3L,items.Revision);
                }
            }
        }

        /// <summary>核对空对象列表的公共显示主题及原生列表配置。</summary>
        [TestMethod]
        public void Presentation_EmptyListUsesSharedTheme()
        {
            using (var view = new ObjectListControl())
            {
                // 1、检查空白列表的外壳和工具区域，不装入对象或执行任何操作。
                Assert.AreEqual(FireflyTheme.ContentBack, view.BackColor);
                Assert.AreEqual(FireflyTheme.Text, view.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, view.Font.Name);
                var layout = PresentationField<TableLayoutPanel>(view, "_layout");
                var tools = PresentationField<FlowLayoutPanel>(view, "_tools");
                Assert.AreEqual(FireflyTheme.ContentBack, layout.BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack, tools.BackColor);
                Assert.IsTrue(tools.WrapContents);
                Assert.IsTrue(tools.AutoScroll);

                // 2、检查已有原生控件的颜色、名称及列配置，不触发选择或命令事件。
                var type = PresentationField<ComboBox>(view, "_type");
                Assert.AreEqual(FireflyTheme.PrimaryButton, type.BackColor);
                Assert.AreEqual(FireflyTheme.Text, type.ForeColor);
                Assert.AreEqual("对象类型", type.AccessibleName);
                Assert.AreEqual(ComboBoxStyle.DropDownList, type.DropDownStyle);
                var list = PresentationField<DetailListView>(view, "_list");
                Assert.AreEqual(FireflyTheme.ContentBack, list.BackColor);
                Assert.AreEqual(FireflyTheme.Text, list.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, list.Font.Name);
                Assert.AreEqual("对象列表", list.AccessibleName);
                Assert.AreEqual(View.Details, list.View);
                Assert.IsTrue(list.FullRowSelect);
                Assert.IsFalse(list.HideSelection);
                Assert.IsFalse(list.MultiSelect);
                Assert.AreEqual(ColumnHeaderStyle.Nonclickable, list.HeaderStyle);
                Assert.AreEqual(5, list.Columns.Count);
                Assert.AreEqual(0, list.Items.Count);

                // 3、只检查工具按钮的公共显示属性，保留原有类型及自适应尺寸。
                foreach (string name in new[] { "_add", "_duplicate", "_remove", "_up", "_down",
                    "_top", "_bottom", "_visibility", "_clear" })
                {
                    var button = PresentationField<Button>(view, name);
                    Assert.AreEqual(typeof(Button), button.GetType(), name);
                    Assert.AreEqual(FireflyTheme.GridHeaderBack, button.BackColor, name);
                    Assert.AreEqual(FireflyTheme.Text, button.ForeColor, name);
                    Assert.AreEqual(button.Text, button.AccessibleName, name);
                    Assert.IsTrue(button.AutoSize, name);
                }

                // 4、空列表状态仅作为只读说明呈现；不把配置检查当作桌面绘制验收。
                var status = PresentationField<Label>(view, "_status");
                Assert.AreEqual(FireflyTheme.MutedText, status.ForeColor);
                Assert.AreEqual("对象列表状态", status.AccessibleName);
                Assert.IsFalse(status.TabStop);
            }
        }

        #region 私有方法

        /// <summary>读取指定显示控件字段，仅用于界面属性回归核查。</summary>
        /// <typeparam name="T">预期控件类型。</typeparam>
        /// <param name="owner">拥有该显示控件的面板。</param>
        /// <param name="name">设计器字段名称。</param>
        /// <returns>现有控件实例。</returns>
        private static T PresentationField<T>(object owner, string name)
        {
            // 只读取设计器字段，不修改其值或绑定关系。
            return (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        }

        /// <summary>调用绑定器事件处理器验证正式提交，不替代真实窗体测试。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method) =>
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });

        #endregion
    }
}
