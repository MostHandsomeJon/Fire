using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.ControlStyle.Panel;
using FireflyLite.Application.UI.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>验证真实展示窗口的分类、独立示例及交互，不启动主程序。</summary>
    [TestClass]
    public sealed class UiGalleryTests
    {
        /// <summary>真实公共窗体与所有主要控件类别均已接入。</summary>
        [TestMethod]
        public void Gallery_UsesProductionControlsAndSixCategories()
        {
            using (var gallery = new UiGalleryForm())
            {
                Assert.IsInstanceOfType(gallery, typeof(FireflyForm));
                Assert.AreEqual(6, gallery.CategoryCount);
                Assert.IsNotNull(Field<PrimaryButton>(gallery, "_primary"));
                Assert.IsNotNull(Field<IconButton>(gallery, "_icon"));
                Assert.IsNotNull(Field<RoundedTextBox>(gallery, "_rounded"));
                Assert.IsNotNull(Field<DarkNumericUpDown>(gallery, "_numeric"));
                Assert.IsNotNull(Field<DarkComboBox>(gallery, "_choice"));
                Assert.IsNotNull(Field<DetailListView>(gallery, "_list"));
                Assert.IsNotNull(Field<DataTableGrid>(gallery, "_grid"));
                Assert.IsNotNull(Field<VerticalScrollBar>(gallery, "_vertical"));
                Assert.IsNotNull(Field<HorizontalScrollBar>(gallery, "_horizontal"));
                Assert.IsNotNull(Field<FlatScrollHost>(gallery, "_scrollHost"));
                Assert.IsNotNull(Field<ResponsiveToolPanel>(gallery, "_toolSample"));
                Assert.IsNotNull(Field<EmptyStateControl>(gallery, "_empty"));
                Assert.IsNotNull(Field<SectionPanel>(gallery, "_section"));
            }
        }

        /// <summary>每个展示窗口独立持有示例状态，搜索不修改另一窗口。</summary>
        [TestMethod]
        public void Gallery_SearchAndSamplesAreIsolated()
        {
            using (var first = new UiGalleryForm())
            using (var second = new UiGalleryForm())
            {
                var list = Field<DetailListView>(first, "_list");
                Assert.AreEqual(3, list.Items.Count);
                Field<SearchBox>(first, "_search").Query = "矩形";
                Assert.AreEqual(1, list.Items.Count);
                Assert.AreEqual(3, Field<DetailListView>(second, "_list").Items.Count);
                Field<SearchBox>(first, "_search").Query = "";
                Assert.AreEqual(3, list.Items.Count);
                Assert.AreEqual(2, Field<DataTableGrid>(first, "_grid").Rows.Count);
            }
        }

        /// <summary>实际窗体切换分类后操作公共按钮，验证紧凑及折叠交互。</summary>
        [TestMethod]
        public void Gallery_RealWindowInteractionsRetainDraft()
        {
            using (var gallery = new UiGalleryForm { ShowInTaskbar = false })
            {
                gallery.Show();
                var tabs = Field<PageTabControl>(gallery, "_tabs");
                tabs.SelectedIndex = 0;
                Field<SecondaryButton>(gallery, "_enableToggle").PerformClick();
                Assert.IsFalse(Field<PrimaryButton>(gallery, "_primary").Enabled);
                Field<SecondaryButton>(gallery, "_enableToggle").PerformClick();
                Assert.IsTrue(Field<PrimaryButton>(gallery, "_primary").Enabled);
                tabs.SelectedIndex = 4;
                var tool = Field<ResponsiveToolPanel>(gallery, "_toolSample");
                Assert.IsTrue(tool.CompactIcons);
                Field<SecondaryButton>(gallery, "_compactToggle").PerformClick();
                Assert.IsFalse(tool.CompactIcons);
                tabs.SelectedIndex = 5;
                var section = Field<SectionPanel>(gallery, "_section");
                var draft = Field<InputTextBox>(gallery, "_draft");
                draft.Text = "保留草稿";
                section.Collapsed = true;
                Assert.IsFalse(draft.Visible);
                section.Collapsed = false;
                Assert.IsTrue(draft.Visible);
                Assert.AreEqual("保留草稿", draft.Text);
                Assert.IsTrue(Field<Label>(gallery, "_status").Text.Contains("DPI"));
            }
        }

        /// <summary>独立窗口实际切页及缩放后，状态栏与真实客户区和 DPI 一致。</summary>
        [TestMethod]
        public void Gallery_StatusTracksActualWindowAndCategory()
        {
            using (var gallery = new UiGalleryForm { ShowInTaskbar = false })
            {
                gallery.Show();
                var tabs = Field<PageTabControl>(gallery, "_tabs");
                tabs.SelectedIndex = 2;
                gallery.ClientSize = new System.Drawing.Size(940, 600);
                var status = Field<Label>(gallery, "_status");
                Assert.IsTrue(status.Text.Contains(tabs.SelectedTab.Text));
                Assert.IsTrue(status.Text.Contains(gallery.ClientSize.Width + " × " + gallery.ClientSize.Height));
                Assert.IsTrue(status.Text.Contains("DPI " + gallery.DeviceDpi));
            }
        }

        /// <summary>读取实际展示窗口中的 Designer 控件，避免替代实现。</summary>
        private static T Field<T>(object owner, string name)
        {
            var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return (T)field.GetValue(owner);
        }
    }
}
