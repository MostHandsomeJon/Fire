using System;
using System.Collections.Generic;
using System.Drawing;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线条码预览服务契约测试，不生成实际码图。</summary>
    [TestClass]
    public sealed class BarcodePreviewServiceTests
    {
        [TestMethod]
        public void Default_AllEightKindsUnavailable()
        {
            var service = new BarcodePreviewService();
            foreach (BarcodeSymbology kind in Enum.GetValues(typeof(BarcodeSymbology)))
            {
                var item = new BarcodeObject();
                item.ChangeSymbology(kind);
                Assert.AreEqual(BarcodePreviewStatus.AdapterUnavailable, service.Check(new BarcodePreviewRequest(item)));
            }
        }

        [TestMethod]
        public void Check_EmptyLimitAndWhitespace()
        {
            var service = new BarcodePreviewService();
            Assert.AreEqual(BarcodePreviewStatus.EmptyContent, service.Check(new BarcodePreviewRequest(Create(""))));
            Assert.AreEqual(BarcodePreviewStatus.InputLimitExceeded,
                service.Check(new BarcodePreviewRequest(Create(new string('A',4097)))));
            Assert.AreEqual(BarcodePreviewStatus.AdapterUnavailable, service.Check(new BarcodePreviewRequest(Create(" "))));
        }

        [TestMethod]
        public void Request_PreservesSampleAndOptions()
        {
            var item = new BarcodeObject();
            var encoding = BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(QrErrorCorrection.H, 3, 2, QrEncodingMode.Byte));
            item.SetBarcodeProperties("fixed",encoding,item.Appearance,item.HumanReadableText,
                new VariableTextSettings(true,new[]{new VariableTextPart(TextSourceKind.File,"example"," A ")}));
            var request = new BarcodePreviewRequest(item);
            item.ChangeSymbology(BarcodeSymbology.Code39);
            Assert.AreEqual(" A ",request.Content);
            Assert.IsTrue(request.IsSample);
            Assert.AreSame(encoding,request.Encoding);
            Assert.AreEqual(BarcodeSymbology.QrCode,request.Encoding.Symbology);
            Assert.AreEqual(3,request.Encoding.Qr.Version.Value);
            Assert.AreEqual("fixed",item.Content);
        }

        [TestMethod]
        public void Registry_RejectsInvalidAndDuplicate()
        {
            var encoder = new RejectingEncoder();
            var entry = Pair(BarcodeSymbology.Code39,encoder);
            Assert.ThrowsException<ArgumentException>(()=>new BarcodePreviewService(new[]{entry,entry}));
            Assert.ThrowsException<ArgumentException>(()=>new BarcodePreviewService(new[]{Pair((BarcodeSymbology)999,encoder)}));
            Assert.ThrowsException<ArgumentException>(()=>new BarcodePreviewService(new[]{Pair(BarcodeSymbology.Code39,null)}));
        }

        [TestMethod]
        public void Registry_CopiesAndDispatchesOnlyMatchingKind()
        {
            var encoder = new RejectingEncoder();
            var entries = new List<KeyValuePair<BarcodeSymbology,IBarcodeScreenEncoder>>{Pair(BarcodeSymbology.Code39,encoder)};
            var service = new BarcodePreviewService(entries);
            entries.Clear();
            var item = new BarcodeObject();
            Assert.AreEqual(BarcodePreviewStatus.AdapterUnavailable,service.Check(new BarcodePreviewRequest(item)));
            item.ChangeSymbology(BarcodeSymbology.Code39);
            Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions,service.Check(new BarcodePreviewRequest(item)));
            Assert.AreEqual(1,encoder.Checks);
        }

        [TestMethod]
        public void Draw_RejectedCheckDoesNotCallEncoder()
        {
            var encoder = new RejectingEncoder();
            var service = new BarcodePreviewService(new[]{Pair(BarcodeSymbology.Code128,encoder)});
            var item = new BarcodeObject();
            var collection = new ObjectCollection();
            collection.Add(item);
            using(var bitmap = new Bitmap(100,100))
            using(var g = Graphics.FromImage(bitmap))
            {
                var frame = new CanvasRenderFrame(CanvasScene.Capture(collection),new CanvasViewport(),bitmap.Size,null);
                Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions,service.Draw(g,new BarcodePreviewRequest(item),frame));
                Assert.AreEqual(0,encoder.Draws);
            }
            Assert.AreEqual(1L,collection.Revision);
        }

        [TestMethod]
        public void Check_CannotClaimAlreadyDrawn()
        {
            var encoder = new RejectingEncoder { Status = BarcodePreviewStatus.Drawn };
            var service = new BarcodePreviewService(new[]{Pair(BarcodeSymbology.Code128,encoder)});
            Assert.AreEqual(BarcodePreviewStatus.Failed,service.Check(new BarcodePreviewRequest(new BarcodeObject())));
        }

        private static BarcodeObject Create(string content)
        {
            var item = new BarcodeObject();
            item.SetBarcodeProperties(content,item.Encoding,item.Appearance,item.HumanReadableText,item.Variables);
            return item;
        }

        private static KeyValuePair<BarcodeSymbology,IBarcodeScreenEncoder> Pair(BarcodeSymbology kind,IBarcodeScreenEncoder encoder) =>
            new KeyValuePair<BarcodeSymbology,IBarcodeScreenEncoder>(kind,encoder);

        /// <summary>只用于检查分发；不绘制模拟条码。</summary>
        private sealed class RejectingEncoder : IBarcodeScreenEncoder
        {
            public int Checks, Draws;
            public BarcodePreviewStatus Status = BarcodePreviewStatus.UnsupportedOptions;
            public BarcodePreviewStatus Check(BarcodePreviewRequest request) { Checks++; return Status; }
            public BarcodePreviewStatus Draw(Graphics graphics,BarcodePreviewRequest request,CanvasRenderFrame frame)
            { Draws++; throw new InvalidOperationException("拒绝状态不应进入绘制。"); }
        }
    }
}
