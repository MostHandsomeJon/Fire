using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>本机离线字体资源及属性输入契约测试。</summary>
    [TestClass]
    public sealed class FontResourceManagerTests
    {
        /// <summary>系统字体列表按名称排序且无重复。</summary>
        [TestMethod]
        public void Catalog_SystemFamilies()
        {
            var names = FontResourceManager.ListFamilies(TextFontKind.TrueType, out var reason);
            Assert.IsNull(reason);
            Assert.IsTrue(names.Count > 0);
            Assert.AreEqual(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            CollectionAssert.AreEqual(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray(), names.ToArray());
        }

        /// <summary>通用系统字体可检查，缺失名称不会被替代。</summary>
        [TestMethod]
        public void Catalog_AvailableAndMissing()
        {
            using (var family = FontFamily.GenericSansSerif)
                Assert.AreEqual(FontResourceStatus.Available,
                    FontResourceManager.Check(new FontSettings(TextFontKind.TrueType, family.Name)));
            var missing = new FontSettings(TextFontKind.TrueType, "Missing_" + Guid.NewGuid().ToString("N"));
            Assert.AreEqual(FontResourceStatus.FamilyUnavailable, FontResourceManager.Check(missing));
        }

        /// <summary>特殊字体明确未接入，不列出系统字体作为替代。</summary>
        [TestMethod]
        public void Catalog_SpecialKinds()
        {
            foreach (var kind in new[] { TextFontKind.SingleLine, TextFontKind.DotMatrix, TextFontKind.Shx })
            {
                Assert.AreEqual(FontResourceStatus.AdapterUnavailable,
                    FontResourceManager.Check(new FontSettings(kind, "Example")));
                Assert.AreEqual(0, FontResourceManager.ListFamilies(kind, out var reason).Count);
                Assert.IsFalse(string.IsNullOrEmpty(reason));
            }
        }

        /// <summary>字体检查仅更新提示，不改名称、类别或提交草稿。</summary>
        [TestMethod]
        public void Field_CheckDoesNotCommit()
        {
            using (var editor = new TextPropertiesControl())
            {
                var item = new TextObject();
                editor.LoadObject(item);
                var field = Field<TextBox>(editor, "_family");
                var kind = Field<ComboBox>(editor, "_fontKind");
                var status = Field<Label>(editor, "_fontStatus");
                var button = Field<Button>(editor, "_fontCheck");
                int applies = 0;
                editor.ApplyRequested += (sender, args) => applies++;
                kind.SelectedItem = TextFontKind.Shx;
                field.Text = "Example";
                InvokeClick(button);
                Assert.AreEqual(FontResourceManager.Describe(FontResourceStatus.AdapterUnavailable), status.Text);
                Assert.AreEqual("Example", field.Text);
                Assert.AreEqual(TextFontKind.Shx, kind.SelectedItem);
                Assert.AreEqual(0, applies);
                Assert.IsTrue(editor.TryBuild(item, out var candidate, out var error), error);
                Assert.AreEqual("Example", candidate.Font.FamilyName);
                Assert.AreEqual(TextFontKind.Shx, candidate.Font.Kind);
                field.Text = "Other";
                Assert.AreEqual("待检查", status.Text);
            }
        }

        /// <summary>附属可读文字复用同一检查，保留缺失资源配置。</summary>
        [TestMethod]
        public void Field_BarcodeHumanText()
        {
            using (var editor = new BarcodePropertiesControl())
            {
                var item = new BarcodeObject();
                editor.LoadObject(item);
                Field<ComboBox>(editor, "_fontKind").SelectedItem = TextFontKind.DotMatrix;
                Field<TextBox>(editor, "_family").Text = "Example";
                InvokeClick(Field<Button>(editor, "_fontCheck"));
                Assert.AreEqual(FontResourceManager.Describe(FontResourceStatus.AdapterUnavailable),
                    Field<Label>(editor, "_fontStatus").Text);
                Assert.IsTrue(editor.TryBuild(item, out var candidate, out var error), error);
                Assert.AreEqual(TextFontKind.DotMatrix, candidate.HumanReadableText.Font.Kind);
            }
        }

        /// <summary>重新装入原稿时清除过期的检查提示。</summary>
        [TestMethod]
        public void Field_ReloadResetsStatus()
        {
            using (var editor = new TextPropertiesControl())
            {
                var item = new TextObject();
                editor.LoadObject(item);
                Field<ComboBox>(editor, "_fontKind").SelectedItem = TextFontKind.SingleLine;
                InvokeClick(Field<Button>(editor, "_fontCheck"));
                editor.LoadObject(item);
                Assert.AreEqual("待检查", Field<Label>(editor, "_fontStatus").Text);
                Assert.AreEqual(item.Font.FamilyName, Field<TextBox>(editor, "_family").Text);
            }
        }

        #region 私有方法

        /// <summary>访问现有设计器字段以模拟输入。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>模拟检查按钮事件，不需要打开窗体。</summary>
        private static void InvokeClick(Button button) =>
            typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(button, new object[] { EventArgs.Empty });

        #endregion
    }
}
