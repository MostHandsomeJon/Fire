using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZXing;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>DataMatrix、PDF417 自动编码屏幕预览回归测试，不涉及设备。</summary>
    [TestClass]
    public sealed class MatrixStackedBarcodeScreenTests
    {
        private static readonly BarcodeSymbology[] Kinds =
            { BarcodeSymbology.DataMatrix, BarcodeSymbology.Pdf417 };

        [TestMethod]
        public void Preview_DefaultRoundTrip()
        {
            foreach (var kind in Kinds)
            foreach (var content in new[] { "Firefly-001", " A B ", "123456" })
            {
                var items = new ObjectCollection();
                items.Add(Create(kind, content));
                var scene = CanvasScene.Capture(items);
                var service = BarcodePreviewService.CreateScreenPreview();
                using (var bitmap = new Bitmap(1200, 800))
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.White);
                    Assert.AreEqual(BarcodePreviewStatus.Ready, service.Check(Request(scene)));
                    Assert.AreEqual(BarcodePreviewStatus.Drawn, service.Draw(g, Request(scene),
                        new CanvasRenderFrame(scene, new CanvasViewport(), bitmap.Size, null)));
                    var reader = new BarcodeReader();
                    reader.Options.PossibleFormats = new[] { kind == BarcodeSymbology.DataMatrix
                        ? BarcodeFormat.DATA_MATRIX : BarcodeFormat.PDF_417 };
                    reader.Options.TryHarder = true;
                    var result = reader.Decode(bitmap);
                    Assert.IsNotNull(result);
                    Assert.AreEqual(content, result.Text);
                }
                Assert.AreEqual(1L, items.Revision);
            }
        }

        [TestMethod]
        public void Preview_InvalidAndLimitedInput()
        {
            foreach (var kind in Kinds)
            {
                Assert.AreEqual(BarcodePreviewStatus.EmptyContent, Check(Create(kind, "")));
                Assert.AreEqual(BarcodePreviewStatus.InvalidContent, Check(Create(kind, "中文")));
                Assert.AreEqual(BarcodePreviewStatus.InvalidContent, Check(Create(kind, new string((char)0xD800, 1))));
                Assert.AreEqual(BarcodePreviewStatus.InputLimitExceeded, Check(Create(kind, new string('A', 2049))));
            }
        }

        [TestMethod]
        public void Preview_ExplicitOptionsRejected()
        {
            var dm = Create(BarcodeSymbology.DataMatrix, "ABC");
            SetEncoding(dm, BarcodeEncodingSettings.ForDataMatrix(new DataMatrixBarcodeOptions(12,12)));
            Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions, Check(dm));
            var pdf = Create(BarcodeSymbology.Pdf417, "ABC");
            foreach (var options in new[] { new Pdf417BarcodeOptions(rows:5),
                new Pdf417BarcodeOptions(columns:3), new Pdf417BarcodeOptions(errorCorrection:2),
                new Pdf417BarcodeOptions(compact:true) })
            {
                SetEncoding(pdf, BarcodeEncodingSettings.ForPdf417(options));
                Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions, Check(pdf));
            }
        }

        [TestMethod]
        public void Preview_UnsupportedAppearance()
        {
            foreach (var kind in Kinds)
            {
                var item = Create(kind, "ABC");
                item.SetBarcodeProperties(item.Content, item.Encoding,
                    new BarcodeAppearanceSettings(new BarcodeSizeSettings(), invertPreviewColors:true),
                    item.HumanReadableText, item.Variables);
                Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions, Check(item));
            }
        }

        [TestMethod]
        public void Preview_RejectsSmallViewAndStaleSnapshot()
        {
            foreach (var kind in Kinds)
            {
                var items = new ObjectCollection();
                items.Add(Create(kind, "ABC"));
                var scene = CanvasScene.Capture(items);
                var service = BarcodePreviewService.CreateScreenPreview();
                using (var bitmap = new Bitmap(32,32))
                using (var g = Graphics.FromImage(bitmap))
                    Assert.AreEqual(BarcodePreviewStatus.ViewUnavailable, service.Draw(g, Request(scene),
                        new CanvasRenderFrame(scene, new CanvasViewport(), bitmap.Size, null)));
                using (var bitmap = new Bitmap(1200,800))
                using (var g = Graphics.FromImage(bitmap))
                    Assert.AreEqual(BarcodePreviewStatus.Failed, service.Draw(g, Request(scene),
                        new CanvasRenderFrame(CanvasScene.Capture(items), new CanvasViewport(), bitmap.Size, null)));
                Assert.AreEqual(1L, items.Revision);
            }
        }

        private static void SetEncoding(BarcodeObject item, BarcodeEncodingSettings encoding) =>
            item.SetBarcodeProperties(item.Content, encoding, item.Appearance, item.HumanReadableText, item.Variables);

        private static BarcodePreviewStatus Check(BarcodeObject item) =>
            BarcodePreviewService.CreateScreenPreview().Check(new BarcodePreviewRequest(item));

        private static BarcodePreviewRequest Request(CanvasScene scene) =>
            (BarcodePreviewRequest)typeof(CanvasReference).GetProperty("BarcodePreview",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(scene.Items[0]);

        private static BarcodeObject Create(BarcodeSymbology kind, string content)
        {
            var item = new BarcodeObject();
            item.ChangeSymbology(kind);
            item.SetBarcodeProperties(content, item.Encoding, item.Appearance, item.HumanReadableText, item.Variables);
            return item;
        }
    }
}
