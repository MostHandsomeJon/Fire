using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZXing;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>一维码屏幕预览及库内位图解码回归测试，未涉及设备。</summary>
    [TestClass]
    public sealed class LinearBarcodeScreenTests
    {
        [TestMethod]
        public void Preview_FiveKinds()
        {
            Verify(BarcodeSymbology.Code39,"ABC-123",BarcodeFormat.CODE_39,"ABC-123");
            Verify(BarcodeSymbology.Code128,"Firefly-001",BarcodeFormat.CODE_128,"Firefly-001");
            Verify(BarcodeSymbology.Ean13,"5901234123457",BarcodeFormat.EAN_13,"5901234123457");
            Verify(BarcodeSymbology.Ean8,"96385074",BarcodeFormat.EAN_8,"96385074");
            Verify(BarcodeSymbology.UpcA,"036000291452",BarcodeFormat.UPC_A,"036000291452");
        }

        [TestMethod]
        public void Preview_InvalidCharactersAndCheckDigit()
        {
            var service = BarcodePreviewService.CreateScreenPreview();
            foreach(var item in new[]{
                Create(BarcodeSymbology.Code39,"abc"),
                Create(BarcodeSymbology.Code128,"中文"),
                Create(BarcodeSymbology.Ean13,"5901234123458"),
                Create(BarcodeSymbology.Ean8,"ABC"),
                Create(BarcodeSymbology.UpcA,"123")})
                Assert.AreEqual(BarcodePreviewStatus.InvalidContent,service.Check(new BarcodePreviewRequest(item)));
        }

        [TestMethod]
        public void Preview_UnregisteredKindsAndLimit()
        {
            var service = BarcodePreviewService.CreateScreenPreview();
            foreach(var kind in new[]{BarcodeSymbology.QrCode,BarcodeSymbology.DataMatrix,BarcodeSymbology.Pdf417})
                Assert.AreEqual(BarcodePreviewStatus.AdapterUnavailable,service.Check(new BarcodePreviewRequest(Create(kind,"123"))));
            Assert.AreEqual(BarcodePreviewStatus.InputLimitExceeded,
                service.Check(new BarcodePreviewRequest(Create(BarcodeSymbology.Code128,new string('A',81)))));
        }

        [TestMethod]
        public void Preview_UnsupportedAppearance()
        {
            var service=BarcodePreviewService.CreateScreenPreview();
            var item=Create(BarcodeSymbology.Code39,"ABC");
            item.SetBarcodeProperties(item.Content,BarcodeEncodingSettings.ForLinear(item.Symbology,
                new LinearBarcodeOptions(true)),item.Appearance,item.HumanReadableText,item.Variables);
            Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions,service.Check(new BarcodePreviewRequest(item)));
            item.SetBarcodeProperties(item.Content,BarcodeEncodingSettings.CreateDefault(item.Symbology),
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(fixedWidth:20,fixedHeight:10)),
                item.HumanReadableText,item.Variables);
            Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions,service.Check(new BarcodePreviewRequest(item)));
        }

        [TestMethod]
        public void Preview_RejectsClippedView()
        {
            var items=new ObjectCollection();
            items.Add(Create(BarcodeSymbology.Code128,"ABC"));
            var scene=CanvasScene.Capture(items);
            using(var bitmap=new Bitmap(200,100))
            using(var g=Graphics.FromImage(bitmap))
                Assert.AreEqual(BarcodePreviewStatus.ViewUnavailable,
                    BarcodePreviewService.CreateScreenPreview().Draw(g,Request(scene),
                        new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null)));
        }

        /// <summary>仅通过离线绘图上下文验证位图，并由同一库解码；不是实体扫码验收。</summary>
        private static void Verify(BarcodeSymbology kind,string input,BarcodeFormat format,string expected)
        {
            var items=new ObjectCollection();
            items.Add(Create(kind,input));
            var scene=CanvasScene.Capture(items);
            var request=Request(scene);
            var service=BarcodePreviewService.CreateScreenPreview();
            Assert.AreEqual(BarcodePreviewStatus.Ready,service.Check(request));
            using(var bitmap=new Bitmap(1000,600))
            using(var g=Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);
                Assert.AreEqual(BarcodePreviewStatus.Drawn,service.Draw(g,request,
                    new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null)));
                var reader=new BarcodeReader();
                reader.Options.PossibleFormats=new[]{format};
                reader.Options.TryHarder=true;
                var result=reader.Decode(bitmap);
                Assert.IsNotNull(result);
                Assert.AreEqual(expected,result.Text);
            }
            Assert.AreEqual(1L,items.Revision);
        }

        private static BarcodePreviewRequest Request(CanvasScene scene) =>
            (BarcodePreviewRequest)typeof(CanvasReference).GetProperty("BarcodePreview",
                BindingFlags.Instance|BindingFlags.NonPublic).GetValue(scene.Items[0]);

        private static BarcodeObject Create(BarcodeSymbology kind,string content)
        {
            var item=new BarcodeObject();
            item.ChangeSymbology(kind);
            item.SetBarcodeProperties(content,item.Encoding,item.Appearance,item.HumanReadableText,item.Variables);
            return item;
        }
    }
}
