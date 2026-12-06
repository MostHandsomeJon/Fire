using System;
using System.Collections.Generic;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>统一离线文字模型的配置、原子更新和对象隔离测试。</summary>
    [TestClass]
    public sealed class TextObjectTests
    {
        #region 测试方法

        /// <summary>普通、圆弧文字仍属于同一对象类型。</summary>
        [TestMethod]
        public void Factory_TextUsesSingleType()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var item = (TextObject)ObjectFactory.Create(GeometryObjectType.Text);
            Guid id = item.Id;
            item.SetTextProperties(item.Content, item.Font, item.Layout,
                TextShapeSettings.ForArc(new ArcTextSettings(20)), item.Variables);
            Assert.AreEqual(id, item.Id);
            Assert.AreEqual(GeometryObjectType.Text, item.ObjectType);
            Assert.AreEqual(TextShapeKind.Arc, item.Shape.Kind);
        }

        /// <summary>未知字体类别及空名称被拒绝。</summary>
        [TestMethod]
        public void Font_InvalidIdentity()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new FontSettings((TextFontKind)99, "Arial"));
            Assert.ThrowsException<ArgumentException>(() => new FontSettings(TextFontKind.TrueType, " "));
        }

        /// <summary>高度、字距、倾斜及枚举的非法配置被拒绝。</summary>
        [TestMethod]
        public void Layout_RejectsInvalidValues()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new TextLayoutSettings(characterHeight: 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new TextLayoutSettings(slantAngle: 90));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new TextLayoutSettings(spacingMode: TextSpacingMode.FixedAdvance));
            Assert.ThrowsException<ArgumentException>(() => new TextLayoutSettings(alignment: (TextAlignment)99));
        }

        /// <summary>排版配置区分自然尺寸与固定文本长度。</summary>
        [TestMethod]
        public void Layout_PreservesExplicitValues()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var natural = new TextLayoutSettings();
            Assert.IsFalse(natural.FixedTextLength.HasValue);
            var fixedSize = new TextLayoutSettings(characterWidth: 3, spaceWidth: 0, fixedTextLength: 30,
                spacingMode: TextSpacingMode.ExtraGap, characterSpacing: -0.1, arrangement: TextArrangement.Vertical);
            Assert.AreEqual(30.0, fixedSize.FixedTextLength.Value);
            Assert.AreEqual(3.0, fixedSize.CharacterWidth.Value);
            Assert.AreEqual(TextArrangement.Vertical, fixedSize.Arrangement);
        }

        /// <summary>圆弧角度规范化，非法限制角拒绝。</summary>
        [TestMethod]
        public void Arc_ValidatesAngles()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var arc = new ArcTextSettings(10, -90, 120, true, false);
            Assert.AreEqual(270.0, arc.ReferenceAngle);
            Assert.AreEqual(120.0, arc.AngleLimit.Value);
            Assert.IsTrue(arc.ReverseOrder);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ArcTextSettings(10, 0, 361));
        }

        /// <summary>造型属性互斥且不能直接引用自身。</summary>
        [TestMethod]
        public void Shape_ExclusiveAndSelfReference()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var item = new TextObject();
            var shape = TextShapeSettings.ForArc(new ArcTextSettings(10));
            Assert.IsNull(shape.Curve);
            Assert.IsNull(TextShapeSettings.Plain().Arc);
            Assert.ThrowsException<ArgumentException>(() => item.SetTextProperties("x", item.Font, item.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(item.Id)), item.Variables));
            Assert.AreEqual("Firefly", item.Content);
        }

        /// <summary>变量片段顺序稳定、输入隔离且只拼接人工示例。</summary>
        [TestMethod]
        public void Variables_OrderedAndReadOnly()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var a = new VariableTextPart(TextSourceKind.Literal, null, "ID-");
            var b = new VariableTextPart(TextSourceKind.SerialNumber, "serial-demo", "001");
            var input = new[] { a, b };
            var settings = new VariableTextSettings(true, input);
            input[1] = a;
            Assert.AreEqual("ID-001", settings.GetSampleText());
            Assert.ThrowsException<NotSupportedException>(() => ((IList<VariableTextPart>)settings.Parts)[0] = b);
        }

        /// <summary>来源键、空片段和启用空列表被拒绝。</summary>
        [TestMethod]
        public void Variables_RejectInvalidSource()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            Assert.ThrowsException<ArgumentException>(() => new VariableTextPart(TextSourceKind.File, "", "sample"));
            Assert.ThrowsException<ArgumentException>(() => new VariableTextSettings(true, new VariableTextPart[0]));
            Assert.ThrowsException<ArgumentException>(() => new VariableTextSettings(false, new VariableTextPart[] { null }));
        }

        /// <summary>固定原稿保持不变，变量示例独立；无效应用保留原配置。</summary>
        [TestMethod]
        public void Text_PreviewAndAtomicApply()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var item = new TextObject();
            var parts = new[] { new VariableTextPart(TextSourceKind.Literal, "", "示例") };
            item.SetTextProperties("原稿\n第二行", item.Font, item.Layout, item.Shape, new VariableTextSettings(true, parts));
            Assert.AreEqual("示例", item.GetPreviewText());
            Assert.AreEqual("原稿\n第二行", item.Content);
            Assert.ThrowsException<ArgumentException>(() => item.SetTextProperties("新内容", null, item.Layout, item.Shape, item.Variables));
            Assert.AreEqual("原稿\n第二行", item.Content);
        }

        /// <summary>文字复制及会话提交保持身份、属性和数据隔离。</summary>
        [TestMethod]
        public void Text_CloneAndEditIsolation()
        {
            // 验证离线数据契约，不依赖已安装字体或外部资源。
            var item = new TextObject();
            var collection = new ObjectCollection();
            collection.Add(item);
            var edit = collection.BeginEdit(item.Id);
            var draft = (TextObject)edit.Draft;
            draft.SetTextProperties("新文本", new FontSettings(TextFontKind.TrueType, "Arial", true),
                new TextLayoutSettings(8), TextShapeSettings.Plain(), draft.Variables);
            Assert.AreEqual("Firefly", ((TextObject)collection.GetSnapshot()[0]).Content);
            Assert.IsTrue(collection.TryApply(edit));
            draft.SetTextProperties("未提交", draft.Font, draft.Layout, draft.Shape, draft.Variables);
            var saved = (TextObject)collection.GetSnapshot()[0];
            Assert.AreEqual("新文本", saved.Content);
            Assert.IsTrue(saved.Font.Bold);
            Assert.AreEqual(item.Id, saved.Id);
            Assert.AreNotEqual(saved.Id, saved.Duplicate().Id);
        }

        #endregion
    }
}
