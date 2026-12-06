using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZXing;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>QR 离线位图及公共服务回归测试，不连接设备。</summary>
    [TestClass]
    public sealed class QrBarcodeScreenTests
    {
        #region 测试方法

        /// <summary>自动模式的固定内容、中文及空格原样进行库内往返。</summary>
        [TestMethod]
        public void Preview_AutoUnicodeRoundTrip()
        {
            foreach (var content in new[] { "Firefly-001", "萤火软件", " A B ", "123456" })
            using (var bitmap = Render(Create(content)))
                Verify(bitmap, content, null);
        }

        /// <summary>四种纠错等级逐一请求并检查解码元数据。</summary>
        [TestMethod]
        public void Preview_AllCorrectionLevels()
        {
            foreach (QrErrorCorrection level in Enum.GetValues(typeof(QrErrorCorrection)))
            using (var bitmap = Render(Create("Firefly", new QrBarcodeOptions(level))))
                Verify(bitmap, "Firefly", level.ToString());
        }

        /// <summary>指定版本与掩码组合应能产生不同的屏幕位图。</summary>
        [TestMethod]
        public void Preview_VersionAndMaskRequests()
        {
            using (var a = Render(Create("Firefly", new QrBarcodeOptions(version: 2, mask: 0))))
            using (var b = Render(Create("Firefly", new QrBarcodeOptions(version: 3, mask: 0))))
            using (var c = Render(Create("Firefly", new QrBarcodeOptions(version: 2, mask: 7))))
            {
                Verify(a, "Firefly", null);
                Verify(b, "Firefly", null);
                Verify(c, "Firefly", null);
                Assert.IsTrue(Different(a,b));
                Assert.IsTrue(Different(a,c));
            }
        }

        /// <summary>指定版本容量不足时拒绝，不自动升版本。</summary>
        [TestMethod]
        public void Preview_InsufficientVersion()
        {
            var item = Create(new string('A',200), new QrBarcodeOptions(QrErrorCorrection.H,version:1));
            Assert.AreEqual(BarcodePreviewStatus.InvalidContent, Check(item));
        }

        /// <summary>强制编码模式及尚未支持的外观不静默降级。</summary>
        [TestMethod]
        public void Preview_UnsupportedModeAndInvertAppearance()
        {
            foreach (var mode in new[]{QrEncodingMode.Numeric,QrEncodingMode.Alphanumeric,QrEncodingMode.Byte,QrEncodingMode.Kanji})
                Assert.AreEqual(BarcodePreviewStatus.UnsupportedOptions,
                    Check(Create("123",new QrBarcodeOptions(mode:mode))));
            var item = Create("ABC");
            item.SetBarcodeProperties(item.Content,item.Encoding,
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(),invertPreviewColors:true),
                item.HumanReadableText,item.Variables);
            Assert.AreEqual(BarcodePreviewStatus.Ready,Check(item));
        }

        /// <summary>限制 UTF-8 输入资源，拒绝无效代理项。</summary>
        [TestMethod]
        public void Preview_InputValidation()
        {
            Assert.AreEqual(BarcodePreviewStatus.EmptyContent,Check(Create("")));
            Assert.AreEqual(BarcodePreviewStatus.InputLimitExceeded,Check(Create(new string('汉',700))));
            Assert.AreEqual(BarcodePreviewStatus.InvalidContent,Check(Create(new string((char)0xD800,1))));
        }

        /// <summary>视图不足时拒绝绘制，且不接受不同快照的请求。</summary>
        [TestMethod]
        public void Preview_ViewAndSnapshotValidation()
        {
            var items = new ObjectCollection();
            var item = Create("ABC");
            items.Add(item);
            var before = CanvasScene.Capture(items);
            var after = CanvasScene.Capture(items);
            var service = BarcodePreviewService.CreateScreenPreview();
            using (var small = new Bitmap(32,32))
            using (var g = Graphics.FromImage(small))
                Assert.AreEqual(BarcodePreviewStatus.ViewUnavailable,service.Draw(g,Request(before),
                    new CanvasRenderFrame(before,new CanvasViewport(),small.Size,null)));
            using (var large = new Bitmap(800,800))
            using (var g = Graphics.FromImage(large))
                Assert.AreEqual(BarcodePreviewStatus.Failed,service.Draw(g,Request(before),
                    new CanvasRenderFrame(after,new CanvasViewport(),large.Size,null)));
            Assert.AreEqual(1L,items.Revision);
        }

        #endregion

        #region 私有方法

        /// <summary>生成正式快照的离线测试位图，调用方释放。</summary>
        private static Bitmap Render(BarcodeObject item)
        {
            var collection = new ObjectCollection();
            collection.Add(item);
            var scene = CanvasScene.Capture(collection);
            var bitmap = new Bitmap(800,800);
            try
            {
                var service = BarcodePreviewService.CreateScreenPreview();
                Assert.AreEqual(BarcodePreviewStatus.Ready,service.Check(Request(scene)));
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.White);
                    Assert.AreEqual(BarcodePreviewStatus.Drawn,service.Draw(g,Request(scene),
                        new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null)));
                }
                Assert.AreEqual(1L,collection.Revision);
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        /// <summary>使用同库离线解码，仅验证测试位图，不代表实际扫码验收。</summary>
        private static void Verify(Bitmap bitmap,string expected,string level)
        {
            var reader = new BarcodeReader();
            reader.Options.PossibleFormats = new[]{BarcodeFormat.QR_CODE};
            reader.Options.TryHarder = true;
            var result = reader.Decode(bitmap);
            Assert.IsNotNull(result);
            Assert.AreEqual(expected,result.Text);
            if (level != null)
                Assert.AreEqual(level,Convert.ToString(result.ResultMetadata[ResultMetadataType.ERROR_CORRECTION_LEVEL]));
        }

        /// <summary>比较测试位图外观，不提取编码矩阵。</summary>
        private static bool Different(Bitmap a,Bitmap b)
        {
            for(int y=0;y<a.Height;y++)
                for(int x=0;x<a.Width;x++)
                    if(a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb()) return true;
            return false;
        }

        private static BarcodePreviewStatus Check(BarcodeObject item) =>
            BarcodePreviewService.CreateScreenPreview().Check(new BarcodePreviewRequest(item));

        private static BarcodePreviewRequest Request(CanvasScene scene) =>
            (BarcodePreviewRequest)typeof(CanvasReference).GetProperty("BarcodePreview",
                BindingFlags.Instance|BindingFlags.NonPublic).GetValue(scene.Items[0]);

        private static BarcodeObject Create(string content,QrBarcodeOptions options=null)
        {
            var item = new BarcodeObject();
            item.SetBarcodeProperties(content,BarcodeEncodingSettings.ForQr(options??new QrBarcodeOptions()),
                item.Appearance,item.HumanReadableText,item.Variables);
            return item;
        }

        #endregion
    }
}
