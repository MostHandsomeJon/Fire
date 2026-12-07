using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>统一离线属性绑定及原有控件复用测试。</summary>
    [TestClass]
    public sealed class OfflinePropertyBinderTests
    {
        #region 测试方法

        /// <summary>全部对象只展示当前已绑定的公共页签。</summary>
        [TestMethod]
        public void Profiles_AllTypesUseCommonSections()
        {
            foreach (var type in ObjectFactory.SupportedTypes)
            {
                var profile = ObjectPropertyProfiles.ForOffline(ObjectFactory.Create(type));
                var expected = ObjectPropertySections.Basic | ObjectPropertySections.PositionAndSize;
                if (type == GeometryObjectType.Rectangle || type == GeometryObjectType.Circle ||
                    type == GeometryObjectType.Ellipse || type == GeometryObjectType.Line ||
                    type == GeometryObjectType.Curve || type == GeometryObjectType.Polygon || type == GeometryObjectType.Spiral || type == GeometryObjectType.Text || type == GeometryObjectType.Barcode || type == GeometryObjectType.Image)
                {
                    expected |= ObjectPropertySections.Specific;
                }
                Assert.AreEqual(expected, profile.Sections);
                Assert.IsFalse(string.IsNullOrWhiteSpace(profile.TypeCaption));
            }
        }

        /// <summary>未知尺寸、已知零尺寸和只读线段边界应分别显示。</summary>
        [TestMethod]
        public void Bind_DistinguishesUnknownAndZero()
        {
            var items = new ObjectCollection();
            var point = new PointObject();
            var text = new TextObject();
            var line = new LineObject(new PlanarPoint(0, 0), new PlanarPoint(10, 0), 0);
            items.Add(point);
            items.Add(text);
            items.Add(line);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(point.Id);
                Assert.AreEqual(0.0, panel.PositionPanel.SizeX);
                Assert.IsFalse(Field<DarkNumericUpDown>(panel.PositionPanel, "_width").Blank);
                binder.Bind(text.Id);
                Assert.IsTrue(Field<DarkNumericUpDown>(panel.PositionPanel, "_width").Blank);
                binder.Bind(line.Id);
                Assert.AreEqual(0.0, panel.PositionPanel.SizeY);
                Assert.IsTrue(Field<DarkNumericUpDown>(panel.PositionPanel, "_width").ReadOnly);
            }
        }

        /// <summary>基本属性只在应用后提交，另一个对象版本变化不冲突。</summary>
        [TestMethod]
        public void Basic_ExplicitCommitAndOtherObjectEdit()
        {
            var items = new ObjectCollection();
            var a = new PointObject();
            var b = new RectangleObject();
            items.Add(a);
            items.Add(b);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                panel.ObjectName = "新名称";
                panel.ShowObject = false;
                Assert.AreEqual(a.Name, items.GetSnapshot()[0].Name);
                Assert.IsTrue(items.TryApply(items.BeginEdit(b.Id)));
                Invoke(binder, "OnBasicApply");
                Assert.AreEqual("新名称", items.GetSnapshot()[0].Name);
                Assert.IsFalse(items.GetSnapshot()[0].Visible);
                Assert.IsNull(binder.LastError);
            }
        }

        /// <summary>同对象外部修改后拒绝旧基本草稿，取消重新绑定。</summary>
        [TestMethod]
        public void Basic_RejectsStaleAndReloads()
        {
            var items = new ObjectCollection();
            var a = new PointObject();
            items.Add(a);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                panel.ObjectName = "旧草稿";
                var edit = items.BeginEdit(a.Id);
                edit.Draft.Rename("外部修改");
                Assert.IsTrue(items.TryApply(edit));
                Invoke(binder, "OnBasicApply");
                Assert.IsFalse(string.IsNullOrEmpty(binder.LastError));
                Assert.AreEqual("外部修改", items.GetSnapshot()[0].Name);
                Invoke(binder, "OnBasicCancel");
                Assert.AreEqual("外部修改", panel.ObjectName);
            }
        }

        /// <summary>切换定位点不提交对象；位置应用保留未提交名称。</summary>
        [TestMethod]
        public void Position_AnchorReadAndIndependentCommit()
        {
            var items = new ObjectCollection();
            var a = new RectangleObject(10, 20, 0, 40, 10);
            items.Add(a);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                panel.PositionPanel.SelectedAnchor = AnchorPoint.MiddleCenter;
                Invoke(binder, "OnAnchorChanged");
                Assert.AreEqual(30.0, panel.PositionPanel.X);
                Assert.AreEqual(25.0, panel.PositionPanel.Y);
                Assert.AreEqual(1L, items.Revision);
                panel.ObjectName = "未应用名称";
                panel.PositionPanel.X = 40;
                Invoke(binder, "OnPositionApply");
                Assert.AreEqual(20.0, ((RectangleObject)items.GetSnapshot()[0]).X);
                Assert.AreEqual(a.Name, items.GetSnapshot()[0].Name);
                Assert.AreEqual("未应用名称", panel.ObjectName);
                Invoke(binder, "OnBasicApply");
                Assert.AreEqual("未应用名称", items.GetSnapshot()[0].Name);
            }
        }

        /// <summary>未知边界取消位置输入后仍保持破折号。</summary>
        [TestMethod]
        public void Position_CancelUnknownKeepsBlank()
        {
            var items = new ObjectCollection();
            var item = new BarcodeObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnPositionCancel");
                Assert.IsTrue(Field<DarkNumericUpDown>(panel.PositionPanel, "_width").Blank);
                Assert.AreEqual(1L, items.Revision);
            }
        }

        /// <summary>验证属性栏初始空选择、长名称显示边界及清除选择后的标题恢复。</summary>
        [TestMethod]
        public void Header_EmptySelectionAndLongName()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                // 1、无需创建宿主窗口或触发 Load，即可检查运行时初始空状态。
                var title = Field<Label>(panel, "_title");
                var badge = Field<Label>(panel, "_typeBadge");
                var tabs = Field<TabControl>(panel, "_tabControl");
                Assert.IsNull(panel.Profile);
                Assert.AreEqual(0, tabs.TabPages.Count);
                Assert.AreEqual(ObjectPropertySections.None, panel.SelectedSection);
                Assert.AreEqual(string.Empty, panel.ObjectName);
                Assert.AreEqual("未选择对象", title.Text);
                Assert.AreEqual(string.Empty, badge.Text);

                // 2、切换普通文字对象的属性显示能力，检查长名称保留原始输入。
                panel.Profile = ObjectPropertyProfiles.ForOffline(new TextObject());
                string name = new string('名', 120);
                panel.ObjectName = name;
                Assert.AreEqual(name, panel.ObjectName);
                Assert.AreEqual(name, title.Text);
                Assert.AreEqual(name, title.AccessibleName);
                Assert.AreEqual("文字", badge.Text);
                Assert.IsFalse(title.AutoSize);
                Assert.IsTrue(title.AutoEllipsis);

                // 3、使用两种属性栏宽度检查标题与类型标签实际布局边界。
                //    不要求固定像素宽度，也不将程序化布局当成真实 DPI 验收。
                foreach (int width in new[] { 460, 320 })
                {
                    panel.Width = width;
                    panel.PerformLayout();
                    title.Parent.PerformLayout();
                    Assert.IsTrue(title.Width > 0);
                    Assert.IsTrue(title.Right <= badge.Left, "对象名称不能覆盖类型标签。");
                }

                // 4、清除显示选择时恢复空状态；提示文字不能替换真实名称输入。
                panel.Profile = null;
                Assert.AreEqual("未选择对象", title.Text);
                Assert.AreEqual(name, panel.ObjectName);
                panel.ObjectName = string.Empty;
                Assert.AreEqual("未选择对象", title.Text);
                Assert.AreEqual(0, tabs.TabPages.Count);
                Assert.AreEqual(string.Empty, badge.Text);
            }
        }

        /// <summary>核对属性栏公共按钮、背景和字体，确保不同显示状态下沿用统一主题。</summary>
        [TestMethod]
        public void Presentation_UsesSharedControlsAndTheme()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                // 1、先检查属性栏外壳及公共布局容器，避免重新引入独立配色。
                Assert.AreEqual(FireflyTheme.ContentBack, panel.BackColor);
                Assert.AreEqual(FireflyTheme.Text, panel.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, panel.Font.Name);
                Assert.AreEqual(FireflyTheme.ContentBack, Field<Panel>(panel, "_header").BackColor);
                Assert.AreEqual(FireflyTheme.GridRowAlt, Field<Panel>(panel, "_basicCard").BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, Field<Label>(panel, "_basicHeader").BackColor);
                var badge = Field<Label>(panel, "_typeBadge");
                Assert.AreEqual(FireflyTheme.GridHeaderBack, badge.BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderText, badge.ForeColor);

                // 2、页签可能因空选择或能力切换暂时移出容器；直接检查其实际主题，
                //    不依赖当前显示顺序，也不改变原有页签能力。
                foreach (string name in new[] { "_basicTab", "_transformTab", "_specificTab" })
                {
                    Assert.AreEqual(FireflyTheme.ContentBack, Field<TabPage>(panel, name).BackColor, name);
                }

                // 3、确认主操作和两个取消按钮实际复用公共控件。
                var apply = Field<Button>(panel, "_basicApplyButton");
                var cancel = Field<Button>(panel, "_basicCancelButton");
                var specificCancel = Field<Button>(panel, "_specificCancel");
                Assert.IsInstanceOfType(apply, typeof(PrimaryButton));
                Assert.IsInstanceOfType(cancel, typeof(SecondaryButton));
                Assert.IsInstanceOfType(specificCancel, typeof(SecondaryButton));
                foreach (var button in new[] { apply, cancel, specificCancel })
                {
                    Assert.AreEqual(FireflyTheme.UiFont.Name, button.Font.Name);
                    Assert.AreEqual(button.Text, button.AccessibleName);
                }

                // 4、检查禁用与重新启用时仍保留统一按钮类型、文字和字体。
                //    仅验证程序化属性；不触发属性编辑事件，也不替代人工视觉及 DPI 验收。
                foreach (var button in new[] { apply, cancel, specificCancel })
                {
                    string caption = button.Text;
                    button.Enabled = false;
                    Assert.IsFalse(button.Enabled);
                    Assert.AreEqual(caption, button.Text);
                    button.Enabled = true;
                    Assert.IsTrue(button.Enabled);
                    Assert.AreEqual(FireflyTheme.UiFont.Name, button.Font.Name);
                }
            }
        }

        /// <summary>验证属性栏重复释放时清理独占字体及页签，并保留全局共享主题字体。</summary>
        [TestMethod]
        public void Presentation_DisposesOwnedResourcesWithoutDisposingSharedTheme()
        {
            // 1、重复构建独立属性栏，交替保留已附着的普通属性页或切换至空选择。
            //    同时覆盖仍处于控件树中的页签及此前移出控件树的页签。
            var sharedFont = FireflyTheme.UiFont;
            for (int i = 0; i < 8; i++)
            {
                using (var panel = new ObjectPropertiesPanel())
                {
                    panel.Profile = ObjectPropertyProfiles.ForOffline(new TextObject());
                    var basic = Field<TabPage>(panel, "_basicTab");
                    var specific = Field<TabPage>(panel, "_specificTab");
                    var title = Field<Label>(panel, "_title");
                    var header = Field<Label>(panel, "_basicHeader");
                    var titleFont = Field<System.Drawing.Font>(panel, "_ownedTitleFont");
                    var headerFont = Field<System.Drawing.Font>(panel, "_ownedBasicHeaderFont");

                    // 2、先确认测试引用的确是生产控件所拥有的独立标题字体。
                    //    共享正文字体不属于任何一个属性栏。
                    Assert.AreSame(titleFont, title.Font);
                    Assert.AreSame(headerFont, header.Font);
                    Assert.AreNotSame(sharedFont, titleFont);
                    Assert.AreNotSame(sharedFont, headerFont);
                    Assert.AreSame(sharedFont, panel.Font);
                    if (i % 2 == 0)
                    {
                        panel.Profile = null;
                        Assert.IsNull(basic.Parent);
                        Assert.IsNull(specific.Parent);
                    }

                    // 3、重复释放后检查附着和分离的普通页签、标题控件及所有权字段。
                    //    不读取已释放字体的属性，不使用依赖 GC 时序的内存断言。
                    panel.Dispose();
                    panel.Dispose();
                    Assert.IsTrue(panel.IsDisposed);
                    Assert.IsTrue(basic.IsDisposed);
                    Assert.IsTrue(specific.IsDisposed);
                    Assert.IsTrue(title.IsDisposed);
                    Assert.IsTrue(header.IsDisposed);
                    Assert.IsNull(Field<System.Drawing.Font>(panel, "_ownedTitleFont"));
                    Assert.IsNull(Field<System.Drawing.Font>(panel, "_ownedBasicHeaderFont"));
                    Assert.IsTrue(Field<bool>(panel, "_ownedResourcesDisposed"));
                }

                // 4、每次关闭后实际使用共享字体测量普通文字，检查后续窗口仍可使用主题资源。
                Assert.AreSame(sharedFont, FireflyTheme.UiFont);
                Assert.IsTrue(TextRenderer.MeasureText("属性", sharedFont).Width > 0);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>读取现有设计器控件以核对实际显示状态。</summary>
        private static T Field<T>(object owner, string name)
        {
            return (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        }

        /// <summary>直接调用绑定事件处理器，隔离窗体消息循环依赖。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string name)
        {
            binder.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });
        }

        #endregion
    }
}
