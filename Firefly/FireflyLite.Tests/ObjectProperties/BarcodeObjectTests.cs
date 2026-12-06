using System;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>统一离线条码对象的配置、切换及编辑隔离回归测试。</summary>
    [TestClass]
    public sealed class BarcodeObjectTests
    {
        #region 测试方法

        /// <summary>八种配置均属于同一业务对象，且只有相应专属参数有效。</summary>
        [TestMethod]
        public void Factory_AllSymbologiesUseOneObject()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = (BarcodeObject)ObjectFactory.Create(GeometryObjectType.Barcode);
            Guid id = item.Id;
            foreach (BarcodeSymbology kind in Enum.GetValues(typeof(BarcodeSymbology)))
            {
                item.ChangeSymbology(kind);
                Assert.AreEqual(id, item.Id);
                Assert.AreEqual(GeometryObjectType.Barcode, item.ObjectType);
                Assert.AreEqual(kind, item.Symbology);
                var e = item.Encoding;
                int groups = (e.Linear == null ? 0 : 1) + (e.Qr == null ? 0 : 1) +
                    (e.DataMatrix == null ? 0 : 1) + (e.Pdf417 == null ? 0 : 1);
                Assert.AreEqual(1, groups);
            }
        }

        /// <summary>切换码制保留公共属性，重复选择不重置专属配置。</summary>
        [TestMethod]
        public void Switch_PreservesCommonState()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = new BarcodeObject();
            item.Rename("样例");
            item.SetPosition(new PlanarPoint(3, 4), 5);
            var qr = BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(QrErrorCorrection.H, 4, 0));
            item.SetBarcodeProperties("内容", qr, item.Appearance, item.HumanReadableText, item.Variables);
            var appearance = item.Appearance;
            item.ChangeSymbology(BarcodeSymbology.QrCode);
            Assert.AreSame(qr, item.Encoding);
            item.ChangeSymbology(BarcodeSymbology.Pdf417);
            Assert.IsNull(item.Encoding.Qr);
            Assert.AreEqual("内容", item.Content);
            Assert.AreEqual("样例", item.Name);
            Assert.AreEqual(new PlanarPoint(3, 4), item.Position);
            Assert.AreEqual(5.0, item.Z);
            Assert.AreSame(appearance, item.Appearance);
        }

        /// <summary>未知码制不能破坏已设置的配置。</summary>
        [TestMethod]
        public void Switch_RejectsUnknown()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = new BarcodeObject();
            var old = item.Encoding;
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => item.ChangeSymbology((BarcodeSymbology)999));
            Assert.AreSame(old, item.Encoding);
        }

        /// <summary>区分自动选择、显式掩码零及非法版本。</summary>
        [TestMethod]
        public void Qr_ValidatesRequests()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var auto = new QrBarcodeOptions();
            Assert.IsFalse(auto.Version.HasValue);
            Assert.IsFalse(auto.Mask.HasValue);
            Assert.AreEqual(0, new QrBarcodeOptions(mask: 0).Mask.Value);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new QrBarcodeOptions(version: 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new QrBarcodeOptions(mask: 8));
            Assert.ThrowsException<ArgumentException>(() => new QrBarcodeOptions((QrErrorCorrection)99));
        }

        /// <summary>Code39 可选校验不能套用到其他码制。</summary>
        [TestMethod]
        public void Linear_RejectsInapplicableOptions()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var options = new LinearBarcodeOptions(true, 1);
            Assert.IsTrue(BarcodeEncodingSettings.ForLinear(BarcodeSymbology.Code39, options).Linear.Code39CheckCharacter);
            Assert.ThrowsException<ArgumentException>(() => BarcodeEncodingSettings.ForLinear(BarcodeSymbology.Ean13, options));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => BarcodeEncodingSettings.ForLinear(BarcodeSymbology.QrCode, options));
        }

        /// <summary>分别检查矩阵尺寸请求与 PDF417 参数范围。</summary>
        [TestMethod]
        public void MatrixAndStacked_ValidateRanges()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            Assert.ThrowsException<ArgumentException>(() => new DataMatrixBarcodeOptions(rows: 10));
            Assert.ThrowsException<ArgumentException>(() => new DataMatrixBarcodeOptions(0, 10));
            Assert.AreEqual(8, new DataMatrixBarcodeOptions(8, 18).Rows.Value);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Pdf417BarcodeOptions(errorCorrection: 9));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Pdf417BarcodeOptions(rows: 2));
            Assert.AreEqual(0, new Pdf417BarcodeOptions(errorCorrection: 0).ErrorCorrection.Value);
        }

        /// <summary>固定宽高成对设置，留白和模块尺寸必须合法。</summary>
        [TestMethod]
        public void Appearance_ValidatesIndependentSizes()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            Assert.IsFalse(new BarcodeSizeSettings().IsFixed);
            Assert.IsTrue(new BarcodeSizeSettings(fixedWidth: 20, fixedHeight: 10).IsFixed);
            Assert.ThrowsException<ArgumentException>(() => new BarcodeSizeSettings(fixedWidth: 20));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new BarcodeSizeSettings(moduleSize: 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new BarcodeQuietZone(1, -1, 2, 2));
        }

        /// <summary>附属显示文字与内容独立，禁止重复固定尺寸配置。</summary>
        [TestMethod]
        public void Readable_DoesNotChangePayload()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = new BarcodeObject();
            var label = new HumanReadableTextSettings(true, item.HumanReadableText.Font,
                new TextLayoutSettings(3), customText: "标签");
            item.SetBarcodeProperties("原始内容", item.Encoding, item.Appearance, label, item.Variables);
            Assert.AreEqual("原始内容", item.GetPreviewContent());
            Assert.AreEqual("标签", item.HumanReadableText.CustomText);
            Assert.ThrowsException<ArgumentException>(() => new HumanReadableTextSettings(true, label.Font,
                new TextLayoutSettings(fixedTextLength: 20)));
        }

        /// <summary>无效属性组不会导致部分更新。</summary>
        [TestMethod]
        public void Apply_IsAtomic()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = new BarcodeObject();
            var original = item.Encoding;
            Assert.ThrowsException<ArgumentException>(() => item.SetBarcodeProperties("新值", null,
                item.Appearance, item.HumanReadableText, item.Variables));
            Assert.AreEqual("Firefly-001", item.Content);
            Assert.AreSame(original, item.Encoding);
        }

        /// <summary>变量示例不覆盖固定原稿，不裁剪文本。</summary>
        [TestMethod]
        public void Variables_KeepOriginal()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = new BarcodeObject();
            var v = new VariableTextSettings(true, new[] {
                new VariableTextPart(TextSourceKind.Literal, null, "ID-"),
                new VariableTextPart(TextSourceKind.SerialNumber, "sample", "001") });
            item.SetBarcodeProperties("  原稿  ", item.Encoding, item.Appearance, item.HumanReadableText, v);
            Assert.AreEqual("ID-001", item.GetPreviewContent());
            Assert.AreEqual("  原稿  ", item.Content);
        }

        /// <summary>复制与会话隔离保留对象身份和配置。</summary>
        [TestMethod]
        public void Collection_IsolatesBarcodeEdits()
        {
            // 验证编辑数据契约，不依赖实际编码器、显示设备或外部数据。
            var item = new BarcodeObject();
            var collection = new ObjectCollection();
            collection.Add(item);
            var edit = collection.BeginEdit(item.Id);
            var draft = (BarcodeObject)edit.Draft;
            draft.ChangeSymbology(BarcodeSymbology.QrCode);
            Assert.AreEqual(BarcodeSymbology.Code128, ((BarcodeObject)collection.GetSnapshot()[0]).Symbology);
            Assert.IsTrue(collection.TryApply(edit));
            draft.ChangeSymbology(BarcodeSymbology.DataMatrix);
            var saved = (BarcodeObject)collection.GetSnapshot()[0];
            Assert.AreEqual(BarcodeSymbology.QrCode, saved.Symbology);
            Assert.AreEqual(item.Id, saved.Id);
            Assert.AreNotEqual(saved.Id, saved.Duplicate().Id);
        }

        #endregion
    }
}
