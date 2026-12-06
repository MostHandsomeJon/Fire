using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class BarcodeScreenAppearanceTests
    {
        [TestMethod]
        public void FixedFrameAndInvert()
        {
            var item = Create(BarcodeSymbology.QrCode,
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(fixedWidth:40,fixedHeight:30),
                    new BarcodeQuietZone(4,4,4,4),true));
            using (var bitmap = Render(item,5))
            {
                Assert.AreEqual(Color.Black.ToArgb(), bitmap.GetPixel(608,242).ToArgb());
                Assert.AreEqual(Color.Black.ToArgb(), bitmap.GetPixel(807,391).ToArgb());
                Assert.AreEqual(Color.Gray.ToArgb(), bitmap.GetPixel(808,391).ToArgb());
            }
        }

        [TestMethod]
        public void NaturalSizeChangesWithViewport()
        {
            var item = Create(BarcodeSymbology.QrCode,
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(moduleSize:1)));
            using (var a = Render(item,2))
            using (var b = Render(item,4))
            {
                Assert.AreEqual(Color.Gray.ToArgb(), a.GetPixel(608,300).ToArgb());
                Assert.AreEqual(Color.White.ToArgb(), b.GetPixel(608,300).ToArgb());
            }
        }

        [TestMethod]
        public void AllEightAcceptCommonAppearance()
        {
            foreach (BarcodeSymbology kind in Enum.GetValues(typeof(BarcodeSymbology)))
            {
                var item = Create(kind,new BarcodeAppearanceSettings(new BarcodeSizeSettings(),
                    new BarcodeQuietZone(5,6,7,8),true));
                Assert.AreEqual(BarcodePreviewStatus.Ready,
                    BarcodePreviewService.CreateScreenPreview().Check(new BarcodePreviewRequest(item)));
            }
        }

        [TestMethod]
        public void TooSmallFixedFrameRejectedAtDraw()
        {
            var item = Create(BarcodeSymbology.QrCode,
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(fixedWidth:1,fixedHeight:1)));
            using (var bitmap = new Bitmap(1200,800))
                Assert.AreEqual(BarcodePreviewStatus.ViewUnavailable, Draw(item,bitmap,5));
        }

        [TestMethod]
        public void UnsupportedTextLayoutRejected()
        {
            var item = Create(BarcodeSymbology.QrCode,new BarcodeAppearanceSettings(new BarcodeSizeSettings()));
            item.SetBarcodeProperties(item.Content,item.Encoding,item.Appearance,
                new HumanReadableTextSettings(true,new FontSettings(TextFontKind.TrueType,"Arial"),
                    new TextLayoutSettings(arrangement:TextArrangement.Vertical)),item.Variables);
            Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions,
                BarcodePreviewService.CreateScreenPreview().Check(new BarcodePreviewRequest(item)));
        }

        [TestMethod]
        public void HumanReadableTextDoesNotMoveBarcode()
        {
            var item = Create(BarcodeSymbology.QrCode,
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(moduleSize:1)));
            using (var without = Render(item,5))
            {
                item.SetBarcodeProperties(item.Content,item.Encoding,item.Appearance,
                    new HumanReadableTextSettings(true,new FontSettings(TextFontKind.TrueType,"Arial"),
                        new TextLayoutSettings(2), offsetY:-3, customText:"DISPLAY"),item.Variables);
                using (var with = Render(item,5))
                {
                    for (int y = 247; y < 392; y++)
                        for (int x = 608; x < 753; x++)
                            Assert.AreEqual(without.GetPixel(x,y).ToArgb(),with.GetPixel(x,y).ToArgb());
                    bool painted = false;
                    for (int y = 409; y < 450; y++)
                        for (int x = 608; x < 750; x++)
                            if (with.GetPixel(x,y).ToArgb() != Color.Gray.ToArgb()) painted = true;
                    Assert.IsTrue(painted);
                }
            }
        }

        [TestMethod]
        public void TextOverlapRejectedBeforeDrawing()
        {
            var item = Create(BarcodeSymbology.QrCode,
                new BarcodeAppearanceSettings(new BarcodeSizeSettings()));
            item.SetBarcodeProperties(item.Content,item.Encoding,item.Appearance,
                new HumanReadableTextSettings(true,new FontSettings(TextFontKind.TrueType,"Arial"),
                    new TextLayoutSettings(2),offsetY:5),item.Variables);
            using (var bitmap = new Bitmap(1200,800))
            {
                Assert.AreEqual(BarcodePreviewStatus.ViewUnavailable,Draw(item,bitmap,5));
                Assert.AreEqual(Color.Gray.ToArgb(),bitmap.GetPixel(608,391).ToArgb());
            }
        }

        private static BarcodeObject Create(BarcodeSymbology kind, BarcodeAppearanceSettings appearance)
        {
            var item = new BarcodeObject();
            string content = kind == BarcodeSymbology.Ean13 ? "5901234123457" :
                kind == BarcodeSymbology.Ean8 ? "96385074" :
                kind == BarcodeSymbology.UpcA ? "036000291452" : "ABC";
            item.SetBarcodeProperties(content,BarcodeEncodingSettings.CreateDefault(kind),
                appearance,item.HumanReadableText,item.Variables);
            return item;
        }

        private static Bitmap Render(BarcodeObject item,double scale)
        {
            var bitmap = new Bitmap(1200,800);
            try { Assert.AreEqual(BarcodePreviewStatus.Drawn,Draw(item,bitmap,scale)); return bitmap; }
            catch { bitmap.Dispose(); throw; }
        }

        private static BarcodePreviewStatus Draw(BarcodeObject item,Bitmap bitmap,double scale)
        {
            var items = new ObjectCollection();
            items.Add(item);
            var scene = CanvasScene.Capture(items);
            var request = (BarcodePreviewRequest)typeof(CanvasReference).GetProperty("BarcodePreview",
                BindingFlags.Instance|BindingFlags.NonPublic).GetValue(scene.Items[0]);
            var view = new CanvasViewport();
            view.Set(0,0,scale);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Gray);
                var status = BarcodePreviewService.CreateScreenPreview().Draw(g,request,
                    new CanvasRenderFrame(scene,view,bitmap.Size,null));
                Assert.AreEqual(1L,items.Revision);
                return status;
            }
        }
    }
}
