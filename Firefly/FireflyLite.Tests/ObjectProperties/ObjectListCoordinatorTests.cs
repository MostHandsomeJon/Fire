using System;
using System.Drawing;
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

        /// <summary>取消属性草稿清除其关联列表反馈，但保留独立列表拒绝及正式对象。</summary>
        [TestMethod]
        public void PropertyFeedback_CancelClearsOnlyPropertyOwnedStatus()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var c = new ObjectListCoordinator(new ObjectCollection(), view, panel))
            {
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                var original = c.SelectedId;
                var version = view.GetRows()[0].Version;
                var listStatus = PresentationField<Label>(view, "_status");
                var panelStatus = PresentationField<Label>(panel, "_offlineStatus");
                int changes = 0;
                c.CollectionChanged += (sender, args) => changes++;

                // 1、属性草稿拒绝切换对象，两个面板应显示同一来源的错误。
                panel.ObjectName = "未应用名称";
                Assert.IsFalse(c.TrySelect(null));
                Assert.IsFalse(string.IsNullOrEmpty(c.Properties.LastError));
                Assert.AreEqual(c.Properties.LastError, c.LastError);
                Assert.AreEqual(c.LastError, listStatus.Text);
                Assert.AreEqual(c.LastError, panelStatus.Text);

                // 2、显式取消恢复属性原稿，清除对应反馈，不产生集合修改或版本变化。
                Invoke(c.Properties, "OnBasicCancel");
                Assert.IsNull(c.Properties.LastError);
                Assert.IsNull(c.LastError);
                Assert.AreEqual("对象数量：1", listStatus.Text);
                Assert.AreEqual(string.Empty, panelStatus.Text);
                Assert.IsFalse(c.Properties.HasPendingEdits);

                // 3、较新的独立列表错误不属于属性反馈，取消属性不能将其覆盖。
                panel.ObjectName = "第二次草稿";
                Assert.IsFalse(c.TrySelect(null));
                Assert.IsFalse(c.TryMove(-1));
                string listError = c.LastError;
                Assert.AreNotEqual(c.Properties.LastError, listError);
                Invoke(c.Properties, "OnBasicCancel");
                Assert.IsNull(c.Properties.LastError);
                Assert.AreEqual(listError, c.LastError);
                Assert.AreEqual(listError, listStatus.Text);

                // 4、未改变对象身份、版本或正式提交次数；无需刷新画布。
                Assert.AreEqual(original, c.SelectedId);
                Assert.AreEqual(original, view.SelectedId);
                Assert.AreSame(version, view.GetRows()[0].Version);
                Assert.AreEqual(0, changes);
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
                Assert.IsFalse(tools.AutoScroll);
                Assert.IsTrue(tools.AutoSize);
                Assert.IsInstanceOfType(tools, typeof(ResponsiveToolPanel));

                // 2、检查公共选择框的颜色、名称及原生选择语义，不触发命令事件。
                var type = PresentationField<DarkComboBox>(view, "_type");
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

                // 3、只检查工具按钮的公共显示属性，使用公共次按钮并保留原生 Button 契约及自适应尺寸。
                foreach (string name in new[] { "_add", "_duplicate", "_remove", "_up", "_down",
                    "_top", "_bottom", "_visibility", "_clear" })
                {
                    var button = PresentationField<Button>(view, name);
                    Assert.IsInstanceOfType(button, typeof(SecondaryButton), name);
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

        /// <summary>验证普通列表的完整名称提示与原生选择显示配置。</summary>
        [TestMethod]
        public void Presentation_LongNameAndNativeSelectionSettings()
        {
            using (var view = new ObjectListControl())
            {
                // 1、只检查显示配置，不连接协调器或发布对象操作。
                var list = PresentationField<DetailListView>(view, "_list");
                Assert.IsTrue(list.ShowItemToolTips);
                Assert.IsTrue(list.FullRowSelect);
                Assert.IsFalse(list.HideSelection);
                Assert.IsFalse(list.MultiSelect);
                Assert.IsFalse(list.LabelEdit);
                Assert.AreEqual(ColumnHeaderStyle.Nonclickable, list.HeaderStyle);
                Assert.AreEqual(SortOrder.None, list.Sorting);
                Assert.AreEqual("对象名称", list.Columns[1].Text);
                Assert.IsTrue(list.Columns[1].Width > 0);

                // 2、人工构造纯显示行，核对原生控件保留完整文字及独立行提示。
                //    不设置业务身份，不调用正式行加载或选择处理接口。
                string name = "普通文档显示样本_" + new string('字', 120);
                var sample = new ListViewItem("1") { ToolTipText = name };
                sample.SubItems.Add(name);
                list.Items.Add(sample);
                Assert.AreEqual(name, list.Items[0].SubItems[1].Text);
                Assert.AreEqual(name, list.Items[0].ToolTipText);

                // 3、直接改变真实列表客户区宽度，验证名称列随空间增长而扩展。
                //    独立测试宿主不依赖 CI 屏幕尺寸；实际整窗布局仍由工程窗口测试覆盖。
                var host = list.Parent;
                host.SuspendLayout();
                int previous = 0;
                try
                {
                    foreach (int width in new[] { 320, 460 })
                    {
                        list.Width = width;
                        Assert.AreEqual(width, list.Width);
                        Assert.IsTrue(list.Columns[1].Width > previous, "名称列应随客户区扩展");
                        previous = list.Columns[1].Width;
                    Assert.AreEqual(name, sample.SubItems[1].Text);
                    Assert.AreEqual(name, sample.ToolTipText);
                        Assert.IsFalse(list.HideSelection);
                    }
                }
                finally { host.ResumeLayout(true); }

                // 4、删除人工显示行并核对列表恢复为空，不改变正式对象数据。
                list.Items.Clear();
                Assert.AreEqual(0, list.Items.Count);
                Assert.AreEqual(0, view.ObjectCount);
                Assert.IsNull(view.SelectedId);
            }
        }

        /// <summary>验证普通列表状态原文、辅助访问说明及提示资源在两个窗口之间相互独立。</summary>
        [TestMethod]
        public void Presentation_ListStatusKeepsFullTextAndIndependentHints()
        {
            using (var first = new ObjectListControl())
            using (var second = new ObjectListControl())
            {
                // 1、仅访问空白显示面板，不绑定协调器、不执行对象或设备操作。
                var firstStatus = PresentationField<Label>(first, "_status");
                var secondStatus = PresentationField<Label>(second, "_status");
                var firstTip = PresentationField<ToolTip>(first, "_statusTip");
                var secondTip = PresentationField<ToolTip>(second, "_statusTip");
                Assert.AreNotSame(firstTip, secondTip);
                Assert.IsTrue(firstStatus.AutoEllipsis);
                Assert.IsFalse(firstStatus.AutoSize);
                Assert.IsFalse(firstStatus.TabStop);
                Assert.AreEqual(ContentAlignment.MiddleLeft, firstStatus.TextAlign);
                Assert.AreEqual(AccessibleRole.StaticText, firstStatus.AccessibleRole);
                Assert.AreEqual(FireflyTheme.ContentBack, firstStatus.BackColor);
                Assert.AreEqual(firstStatus.Text, firstTip.GetToolTip(firstStatus));
                Assert.AreEqual(firstStatus.Text, firstStatus.AccessibleDescription);

                // 2、直接赋予纯显示样本，检查长文字、空白及换行原文完整同步。
                //    另一个窗口的提示不得受到本窗口变化影响。
                string secondMessage = secondStatus.Text;
                string message = "普通列表状态：" + new string('字', 160) + "\r\n第二行说明";
                firstStatus.Text = message;
                foreach (int width in new[] { 320, 460 })
                {
                    first.Width = width;
                    first.PerformLayout();
                    Assert.AreEqual(message, firstStatus.Text);
                    Assert.AreEqual(message, firstTip.GetToolTip(firstStatus));
                    Assert.AreEqual(message, firstStatus.AccessibleDescription);
                    Assert.AreEqual(secondMessage, secondTip.GetToolTip(secondStatus));
                }
                firstStatus.Text = string.Empty;
                Assert.AreEqual(string.Empty, firstTip.GetToolTip(firstStatus));
                Assert.AreEqual(string.Empty, firstStatus.AccessibleDescription);

                // 3、重复释放第一个面板，验证独占提示引用已清理。
                //    第二个面板继续显示自身反馈，共享字体仍可使用。
                first.Dispose();
                first.Dispose();
                Assert.IsNull(PresentationField<ToolTip>(first, "_statusTip"));
                secondStatus.Text = "独立显示反馈";
                Assert.AreEqual(secondStatus.Text, secondTip.GetToolTip(secondStatus));
                Assert.AreEqual(secondStatus.Text, secondStatus.AccessibleDescription);
                Assert.IsTrue(TextRenderer.MeasureText("普通文字", FireflyTheme.UiFont).Width > 0);
            }
        }

        /// <summary>公共提示仅负责显示，完整辅助访问文字及空值处理不依赖业务。</summary>
        [TestMethod]
        public void EmptyState_MessageAndAccessibility()
        {
            using (var empty = new EmptyStateControl())
            {
                Assert.AreEqual(FireflyTheme.ContentBack, empty.BackColor);
                Assert.IsFalse(empty.TabStop);
                empty.SetMessage("没有结果", "完整说明");
                Assert.AreEqual("没有结果", empty.Heading);
                Assert.AreEqual("完整说明", empty.Detail);
                Assert.AreEqual(empty.Heading, empty.AccessibleName);
                Assert.AreEqual(empty.Detail, empty.AccessibleDescription);
                empty.SetMessage(null, null);
                Assert.AreEqual(string.Empty, empty.Heading);
                Assert.AreEqual(string.Empty, empty.Detail);
            }
        }

        /// <summary>真实列表从空到有对象再回到空，保留列表身份和正式选择。</summary>
        [TestMethod]
        public void EmptyState_ListTracksCommittedRows()
        {
            using (var form = new Form { ClientSize = new Size(420, 500), ShowInTaskbar = false })
            using (var view = new ObjectListControl { Dock = DockStyle.Fill })
            using (var panel = new ObjectPropertiesPanel())
            using (var coordinator = new ObjectListCoordinator(new ObjectCollection(), view, panel))
            {
                form.Controls.Add(view);
                form.Show();
                var empty = PresentationField<EmptyStateControl>(view, "_emptyState");
                var list = PresentationField<DetailListView>(view, "_list");
                Assert.IsTrue(empty.Visible);
                Assert.IsTrue(list.Visible);
                Assert.IsFalse(list.Enabled);
                Assert.IsFalse(list.TabStop);
                Assert.AreEqual("暂无对象", empty.Heading);
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsFalse(empty.Visible);
                Assert.IsTrue(list.Visible);
                Assert.IsTrue(list.Enabled);
                Assert.AreEqual(coordinator.SelectedId, view.SelectedId);
                Assert.AreSame(list, PresentationField<DetailListView>(view, "_list"));
                Assert.IsTrue(coordinator.TryRemove(view.GetRows()[0].Version, true));
                Assert.IsTrue(empty.Visible);
                Assert.IsTrue(list.Visible);
                Assert.IsFalse(list.Enabled);
                Assert.IsFalse(list.TabStop);
                Assert.AreEqual(0, view.ObjectCount);
                Assert.IsFalse(view.SelectedId.HasValue);
            }
        }

        /// <summary>公共搜索控件发布真实变化，清除操作不产生重复通知。</summary>
        [TestMethod]
        public void SearchBox_QueryChangeAndClear()
        {
            using (var search = new SearchBox())
            {
                int changes = 0;
                search.QueryChanged += (sender, args) => changes++;
                search.Query = "矩形";
                search.Query = "矩形";
                Assert.AreEqual(1, changes);
                PresentationField<Button>(search, "_clear").PerformClick();
                Assert.AreEqual(string.Empty, search.Query);
                Assert.AreEqual(2, changes);
                Assert.IsFalse(PresentationField<Button>(search, "_clear").Enabled);
            }
        }

        /// <summary>筛选保留正式身份、序号、版本及未提交草稿；清除查询恢复可见选择。</summary>
        [TestMethod]
        public void Search_FilterPreservesSelectionAndDraft()
        {
            using (var view = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var c = new ObjectListCoordinator(items, view, panel))
                {
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                    Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                    var id = c.SelectedId;
                    var rows = view.GetRows();
                    long revision = items.Revision;
                    panel.ObjectName = "未提交草稿";
                    int requests = 0;
                    view.SelectionRequested += (sender, args) => requests++;
                    view.SearchText = " RECTANGLE ";
                    Assert.AreEqual(2, view.ObjectCount);
                    Assert.AreEqual(1, view.MatchCount);
                    Assert.AreEqual(id, view.SelectedId);
                    Assert.AreEqual(id, c.SelectedId);
                    Assert.AreEqual("未提交草稿", panel.ObjectName);
                    Assert.IsTrue(c.Properties.HasPendingEdits);
                    Assert.IsFalse(PresentationField<Button>(view, "_remove").Enabled);
                    var list = PresentationField<DetailListView>(view, "_list");
                    Assert.AreEqual("1", list.Items[0].Text);
                    Assert.AreEqual(rows[0].Id, (Guid)list.Items[0].Tag);
                    view.SearchText = "无匹配_123";
                    Assert.AreEqual(0, view.MatchCount);
                    Assert.AreEqual("未找到匹配对象", PresentationField<EmptyStateControl>(view, "_emptyState").Heading);
                    view.SearchText = string.Empty;
                    Assert.AreEqual(2, view.MatchCount);
                    Assert.IsTrue(list.Items[1].Selected);
                    Assert.AreEqual(revision, items.Revision);
                    Assert.AreSame(rows[1].Version, view.GetRows()[1].Version);
                    Assert.AreEqual(0, requests);
                }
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
