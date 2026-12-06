using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class RasterImageScreenTests
    {
        [TestMethod]
        public void FiveFormatsPrecheckAndDraw()
        {
            foreach (var format in new[] { ImageAssetFormat.Png,ImageAssetFormat.Jpeg,
                ImageAssetFormat.Bmp,ImageAssetFormat.Tiff,ImageAssetFormat.Gif })
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            {
                var item = Register(store,format,Bytes(format,Color.Red));
                Assert.AreEqual(ImagePreviewStatus.Ready,ImagePreviewService.CreateScreenPreview(store)
                    .Check(new ImagePreviewRequest(item)),format.ToString());
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap),format.ToString());
                var p = bitmap.GetPixel(125,75);
                Assert.IsTrue(p.R > 180 && p.G < 80 && p.B < 80,format.ToString());
                Assert.AreEqual(Color.White.ToArgb(),bitmap.GetPixel(90,75).ToArgb());
            }
        }

        [TestMethod]
        public void OpacityAndAlphaAreIndependentOfOriginal()
        {
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            {
                var item = Register(store,ImageAssetFormat.Png,
                    Bytes(ImageAssetFormat.Png,Color.FromArgb(128,255,0,0)));
                item.SetDisplay(new ImageDisplaySettings(10,10,true,0.5));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                var p = bitmap.GetPixel(125,75);
                Assert.IsTrue(p.R > 240 && p.G >= 175 && p.G <= 205 && p.B >= 175 && p.B <= 205);
                item.SetDisplay(new ImageDisplaySettings(10,10,true,0));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                Assert.AreEqual(Color.White.ToArgb(),bitmap.GetPixel(125,75).ToArgb());
            }
        }

        [TestMethod]
        public void FormatMismatchAndCorruptContent()
        {
            using (var store = new ImageAssetStore())
            {
                var wrong = Register(store,ImageAssetFormat.Png,Bytes(ImageAssetFormat.Bmp,Color.Red));
                var service = ImagePreviewService.CreateScreenPreview(store);
                Assert.AreEqual(ImagePreviewStatus.FormatMismatch,service.Check(new ImagePreviewRequest(wrong)));
                var corrupt = Register(store,ImageAssetFormat.Png,new byte[]{1,2,3,4});
                var status = service.Check(new ImagePreviewRequest(corrupt));
                Assert.IsTrue(status == ImagePreviewStatus.InvalidContent ||
                    status == ImagePreviewStatus.ResourceLimitExceeded);
            }
        }

        [TestMethod]
        public void RasterAppearanceAndUnregisteredFormatAreExplicit()
        {
            using (var store = new ImageAssetStore())
            {
                var item = Register(store,ImageAssetFormat.Png,Bytes(ImageAssetFormat.Png,Color.Red));
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary));
                var service = ImagePreviewService.CreateScreenPreview(store);
                Assert.AreEqual(ImagePreviewStatus.Ready,service.Check(new ImagePreviewRequest(item)));
                var unsupported = Register(store,ImageAssetFormat.Tga,new byte[]{1});
                Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable,service.Check(new ImagePreviewRequest(unsupported)));
            }
        }

        [TestMethod]
        public void DecodedDimensionsLimited()
        {
            using (var store = new ImageAssetStore())
            using (var large = new Bitmap(4097,1))
            using (var stream = new MemoryStream())
            {
                large.Save(stream,ImageFormat.Png);
                var item = Register(store,ImageAssetFormat.Png,stream.ToArray());
                Assert.AreEqual(ImagePreviewStatus.ResourceLimitExceeded,
                    ImagePreviewService.CreateScreenPreview(store).Check(new ImagePreviewRequest(item)));
            }
        }

        [TestMethod]
        public void SceneRendererUsesInjectedResource()
        {
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            using (var g = Graphics.FromImage(bitmap))
            {
                var item = Register(store,ImageAssetFormat.Png,Bytes(ImageAssetFormat.Png,Color.Red));
                var collection = new ObjectCollection();
                collection.Add(item);
                g.Clear(Color.White);
                CanvasSceneRenderer.CreateScreenPreview(store).Draw(g,
                    new CanvasRenderFrame(CanvasScene.Capture(collection),new CanvasViewport(),bitmap.Size,null),
                    SystemFonts.DefaultFont);
                Assert.IsTrue(bitmap.GetPixel(125,75).R > 180 && bitmap.GetPixel(125,75).G < 80);
                Assert.AreEqual(1L,collection.Revision);
            }
        }

        [TestMethod]
        public void GrayscaleBinaryAndInvert()
        {
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            {
                var item = Register(store,ImageAssetFormat.Png,Bytes(ImageAssetFormat.Png,Color.Red));
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Grayscale));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),76,76,76);
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary,threshold:77));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),0,0,0);
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary,true,threshold:77));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),255,255,255);
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary,threshold:76));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),255,255,255);
            }
        }

        [TestMethod]
        public void BrightnessContrastAndColorInvert()
        {
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            {
                var item = Register(store,ImageAssetFormat.Png,
                    Bytes(ImageAssetFormat.Png,Color.FromArgb(64,128,192)));
                item.SetRaster(new RasterImageSettings(brightness:0.1,contrast:0.5));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),58,154,250);
                item.SetRaster(new RasterImageSettings(invertColors:true,brightness:0.1,contrast:0.5));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),197,101,5);
            }
        }

        [TestMethod]
        public void HalftoneIsStableAndUsesSourcePixelGrid()
        {
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            {
                var item = Register(store,ImageAssetFormat.Png,
                    Bytes(ImageAssetFormat.Png,Color.FromArgb(128,128,128)));
                item.SetDisplay(new ImageDisplaySettings(12,12));
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Halftone));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                int white = 0;
                for (int y=0;y<4;y++)
                    for (int x=0;x<4;x++)
                    {
                        var p = bitmap.GetPixel(102+x*5,42+y*5);
                        Assert.IsTrue(p.R == 0 || p.R == 255);
                        Assert.AreEqual(p.R,p.G);
                        Assert.AreEqual(p.R,p.B);
                        if (p.R == 255) white++;
                    }
                Assert.AreEqual(8,white);
            }
        }

        [TestMethod]
        public void ProcessedAlphaAndOriginalBytesRemainUnchanged()
        {
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            {
                var bytes = Bytes(ImageAssetFormat.Png,Color.FromArgb(128,255,0,0));
                var item = Register(store,ImageAssetFormat.Png,bytes);
                item.SetDisplay(new ImageDisplaySettings(10,10,true,0.5));
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary,threshold:128));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),191,191,191,4);
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(item.Asset,out var source));
                using (source)
                using (var copy = new MemoryStream())
                {
                    source.CopyTo(copy);
                    CollectionAssert.AreEqual(bytes,copy.ToArray());
                }
                item.SetRaster(new RasterImageSettings());
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                AssertColor(bitmap.GetPixel(125,75),255,191,191,4);
            }
        }

        private static void AssertColor(Color actual,int r,int g,int b,int tolerance=2)
        {
            Assert.IsTrue(Math.Abs(actual.R-r)<=tolerance &&
                Math.Abs(actual.G-g)<=tolerance && Math.Abs(actual.B-b)<=tolerance,
                "实际颜色："+actual);
        }

        private static ImageObject Register(ImageAssetStore store,ImageAssetFormat format,byte[] bytes)
        {
            var item = new ImageObject();
            var asset = new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample",format);
            Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,bytes));
            item.ReplaceAsset(asset);
            return item;
        }

        private static byte[] Bytes(ImageAssetFormat format,Color color)
        {
            using (var bitmap = new Bitmap(12,12,PixelFormat.Format32bppArgb))
            using (var stream = new MemoryStream())
            {
                using (var g = Graphics.FromImage(bitmap)) g.Clear(color);
                ImageFormat f = format == ImageAssetFormat.Png ? ImageFormat.Png :
                    format == ImageAssetFormat.Jpeg ? ImageFormat.Jpeg :
                    format == ImageAssetFormat.Bmp ? ImageFormat.Bmp :
                    format == ImageAssetFormat.Tiff ? ImageFormat.Tiff : ImageFormat.Gif;
                bitmap.Save(stream,f);
                return stream.ToArray();
            }
        }

        private static ImagePreviewStatus Draw(ImageAssetStore store,ImageObject item,Bitmap bitmap)
        {
            var collection = new ObjectCollection();
            collection.Add(item);
            var scene = CanvasScene.Capture(collection);
            var request = (ImagePreviewRequest)typeof(CanvasReference).GetProperty("ImagePreview",
                BindingFlags.Instance|BindingFlags.NonPublic).GetValue(scene.Items[0]);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);
                var status = ImagePreviewService.CreateScreenPreview(store).Draw(g,request,
                    new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null));
                Assert.AreEqual(1L,collection.Revision);
                return status;
            }
        }
    }
}
