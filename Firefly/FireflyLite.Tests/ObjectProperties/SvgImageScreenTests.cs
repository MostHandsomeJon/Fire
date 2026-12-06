using System;
using System.Drawing;
using System.Reflection;
using System.Text;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class SvgImageScreenTests
    {
        private const string Root = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='10 20 100 100'>";
        private const string End = "</svg>";

        [TestMethod]
        public void ViewBoxAndGroupColorDraw()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var item=Register(store,Root+"<g fill='#f00'><rect x='10' y='20' width='100' height='100'/></g>"+End);
                Assert.AreEqual(ImagePreviewStatus.Ready,Check(store,item));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                var p=bitmap.GetPixel(125,75);
                Assert.IsTrue(p.R>240 && p.G<10 && p.B<10);
                Assert.AreEqual(Color.White.ToArgb(),bitmap.GetPixel(90,75).ToArgb());
            }
        }

        [TestMethod]
        public void AllBasicShapesAndPathCommands()
        {
            using(var store=new ImageAssetStore())
            {
                var item=Register(store,Root+
                    "<circle cx='20' cy='30' r='5'/><ellipse cx='30' cy='40' rx='5' ry='3'/>"+
                    "<line x1='10' y1='20' x2='30' y2='40' stroke='blue'/>"+
                    "<polygon points='10,20 20,30 30,20'/><polyline points='10,20 20,30 30,20'/>"+
                    "<path d='M 10 20 l 10 0 h 5 v 10 C 30 30 40 40 50 40 Q 60 50 70 40 z'/>"+End);
                Assert.AreEqual(ImagePreviewStatus.Ready,Check(store,item));
                using(var bitmap=new Bitmap(200,200))
                    Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
            }
        }

        [TestMethod]
        public void RejectsUnsupportedAndExternalFeatures()
        {
            using(var store=new ImageAssetStore())
                foreach(string body in new[]{"<script/>","<image href='https://example.org/a.png'/>",
                    "<rect width='10' height='10' transform='translate(1 2)'/>",
                    "<path d='M 0 0 A 5 5 0 0 1 10 10'/>","<rect width='10' height='10' fill='url(#g)'/>"})
                    Assert.AreEqual(ImagePreviewStatus.UnsupportedOptions,Check(store,Register(store,Root+body+End)));
        }

        [TestMethod]
        public void RejectsDtdMalformedAndWrongRoot()
        {
            using(var store=new ImageAssetStore())
            {
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,
                    Register(store,"<!DOCTYPE svg [<!ENTITY a SYSTEM 'file:///secret'>]>"+Root+End)));
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,Register(store,Root+"<rect>"+End)));
                Assert.AreEqual(ImagePreviewStatus.FormatMismatch,Check(store,Register(store,"<not-svg/>")));
            }
        }

        [TestMethod]
        public void WholeImageOpacityAndMonochrome()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var item=Register(store,Root+"<rect x='10' y='20' width='100' height='100' fill='red'/>"+
                    "<rect x='10' y='20' width='100' height='100' fill='blue'/>"+End);
                item.SetVector(new VectorImageSettings(false));
                item.SetDisplay(new ImageDisplaySettings(10,10,true,0.5));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                var p=bitmap.GetPixel(125,75);
                Assert.IsTrue(Math.Abs(p.R-127)<=3 && Math.Abs(p.G-127)<=3 && Math.Abs(p.B-127)<=3);
                item.SetVector(new VectorImageSettings(true,false,new[]{"A"}));
                Assert.AreEqual(ImagePreviewStatus.UnsupportedOptions,Check(store,item));
            }
        }

        private static ImageObject Register(ImageAssetStore store,string xml)
        {
            var item=new ImageObject();
            var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample.svg",ImageAssetFormat.Svg);
            Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,Encoding.UTF8.GetBytes(xml)));
            item.ReplaceAsset(asset); return item;
        }

        private static ImagePreviewStatus Check(ImageAssetStore store,ImageObject item) =>
            ImagePreviewService.CreateScreenPreview(store).Check(new ImagePreviewRequest(item));

        private static ImagePreviewStatus Draw(ImageAssetStore store,ImageObject item,Bitmap bitmap)
        {
            var collection=new ObjectCollection(); collection.Add(item);
            var scene=CanvasScene.Capture(collection);
            var request=(ImagePreviewRequest)typeof(CanvasReference).GetProperty("ImagePreview",
                BindingFlags.Instance|BindingFlags.NonPublic).GetValue(scene.Items[0]);
            using(var g=Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);
                var status=ImagePreviewService.CreateScreenPreview(store).Draw(g,request,
                    new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null));
                Assert.AreEqual(1L,collection.Revision);
                return status;
            }
        }
    }
}
