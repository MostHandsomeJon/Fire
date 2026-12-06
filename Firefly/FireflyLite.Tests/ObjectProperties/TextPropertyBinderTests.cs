using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>文字离线属性往返、校验及会话隔离测试。</summary>
    [TestClass]
    public sealed class TextPropertyBinderTests
    {
        #region 测试方法

        /// <summary>所有属性以原始值往返，换行及可选值不丢失。</summary>
        [TestMethod]
        public void Control_RoundTripAllGroups()
        {
            var item = new TextObject();
            item.SetTextProperties(" A\nB ", new FontSettings(TextFontKind.Shx, "Test", true, true),
                new TextLayoutSettings(5.123456789, 2, 0, 12, TextSpacingMode.FixedAdvance, 3, 2,
                    TextAlignment.Right, TextArrangement.Vertical, 40),
                TextShapeSettings.ForArc(new ArcTextSettings(30, -30, 90, true, true)),
                new VariableTextSettings(false, new[] { new VariableTextPart(TextSourceKind.Date, "date", "示例") }));
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.IsTrue(TextPropertyData.Equivalent(item, copy));
                Assert.AreEqual(item.Id, copy.Id);
            }
        }

        /// <summary>非法排版不会修改原稿。</summary>
        [TestMethod]
        public void Control_InvalidInput()
        {
            var item = new TextObject();
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_height").Text = "0";
                Assert.IsFalse(control.TryBuild(item, out var copy, out var error));
                Assert.IsNull(copy);
                Assert.IsFalse(string.IsNullOrEmpty(error));
                Assert.AreEqual(5.0, item.Layout.CharacterHeight);
            }
        }

        /// <summary>变量片段按顺序保存，示例来自输入而非外部读取。</summary>
        [TestMethod]
        public void Control_VariableSamples()
        {
            var item = new TextObject();
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Field<CheckBox>(control, "_variableEnabled").Checked = true;
                var grid = Field<DataGridView>(control, "_variables");
                grid.Rows.Add("固定文本", "", "A");
                grid.Rows.Add("日期", "sample", "B");
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.AreEqual("AB", copy.GetPreviewText());
                Assert.AreEqual("Firefly", copy.Content);
                Assert.IsFalse(item.Variables.Enabled);
            }
        }

        /// <summary>已有参考曲线配置可无损保留，不虚构引用解析。</summary>
        [TestMethod]
        public void Control_ReservedCurvePreserved()
        {
            var item = new TextObject();
            item.SetTextProperties(item.Content, item.Font, item.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(Guid.NewGuid(), true)), item.Variables);
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.IsTrue(TextPropertyData.Equivalent(item, copy));
            }
        }

        /// <summary>文字应用与基本信息草稿分离，无变化时不增加版本。</summary>
        [TestMethod]
        public void Binder_IndependentCommit()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnTextApply");
                Assert.AreEqual(1L, items.Revision);
                panel.ObjectName = "未应用名称";
                Field<TextBox>(panel.TextPanel, "_content").Text = "新文字";
                Invoke(binder, "OnTextApply");
                Assert.AreEqual(2L, items.Revision);
                Assert.AreEqual("新文字", ((TextObject)items.GetSnapshot()[0]).Content);
                Assert.AreEqual(item.Name, items.GetSnapshot()[0].Name);
                Assert.AreEqual("未应用名称", panel.ObjectName);
            }
        }

        /// <summary>位置独立提交不覆盖文字输入，之后仍能提交文字。</summary>
        [TestMethod]
        public void Binder_PositionDoesNotDiscardText()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.TextPanel, "_content").Text = "草稿";
                var x = Field<object>(panel.PositionPanel, "_x");
                x.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(x, new object[] { 12m, true });
                Invoke(binder, "OnPositionApply");
                Assert.AreEqual(12.0, ((TextObject)items.GetSnapshot()[0]).Position.X);
                Invoke(binder, "OnTextApply");
                var saved = (TextObject)items.GetSnapshot()[0];
                Assert.AreEqual("草稿", saved.Content);
                Assert.AreEqual(12.0, saved.Position.X);
            }
        }

        /// <summary>外部编辑冲突拒绝提交，取消时恢复新原稿。</summary>
        [TestMethod]
        public void Binder_StaleCancel()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.TextPanel, "_content").Text = "旧草稿";
                var session = items.BeginEdit(item.Id);
                var draft = (TextObject)session.Draft;
                draft.SetTextProperties("外部文字", draft.Font, draft.Layout, draft.Shape, draft.Variables);
                Assert.IsTrue(items.TryApply(session));
                Invoke(binder, "OnTextApply");
                Assert.IsNotNull(binder.LastError);
                Assert.AreEqual(2L, items.Revision);
                Invoke(binder, "OnSpecificCancel");
                Assert.AreEqual("外部文字", Field<TextBox>(panel.TextPanel, "_content").Text);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>读取设计器字段用于离线回归测试。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>直接调用绑定事件处理器。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method) =>
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });

        #endregion
    }
}
