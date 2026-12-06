using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class AdditionalImageScreenTests
    {
        [TestMethod]
        public void TgaTrueColorAndOrientation()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                // 上方红、下方蓝；底部起始与顶部起始应得到相同显示。
                foreach(bool top in new[]{true,false})
                {
                    var item=Register(store,ImageAssetFormat.Tga,Tga(2,24,top?32:0,
                        top?new byte[]{0,0,255,255,0,0}:new byte[]{255,0,0,0,0,255}));
                    Assert.AreEqual(ImagePreviewStatus.Ready,Check(store,item));
                    Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                    var a=bitmap.GetPixel(125,60);var b=bitmap.GetPixel(125,90);
                    Assert.IsTrue(a.R>a.B);Assert.IsTrue(b.B>b.R);
                }
            }
        }

        [TestMethod]
        public void TgaRleGrayAndAlpha()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var gray=Register(store,ImageAssetFormat.Tga,Tga(11,8,32,new byte[]{129,64}));
                gray.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary,threshold:100));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,gray,bitmap));
                Assert.IsTrue(bitmap.GetPixel(125,75).R<10);
                var alpha=Register(store,ImageAssetFormat.Tga,Tga(10,32,40,new byte[]{129,0,0,255,128}));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,alpha,bitmap));
                var p=bitmap.GetPixel(125,75);
                Assert.IsTrue(p.R>240&&p.G>=120&&p.G<=135);
            }
        }

        [TestMethod]
        public void TgaInvalidAndUnsupported()
        {
            using(var store=new ImageAssetStore())
            {
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,
                    Register(store,ImageAssetFormat.Tga,Tga(10,24,32,new byte[]{130,0,0,255}))));
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,
                    Register(store,ImageAssetFormat.Tga,Tga(2,24,32,new byte[]{0}))));
                Assert.AreEqual(ImagePreviewStatus.UnsupportedOptions,Check(store,
                    Register(store,ImageAssetFormat.Tga,Tga(2,16,32,new byte[]{0}))));
            }
        }

        [TestMethod]
        public void PltStaticDrawingAndUnsupportedFeatures()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var item=Register(store,ImageAssetFormat.Plt,Encoding.ASCII.GetBytes("IN;PA;PU0,0;PD100,100;PU;"));
                Assert.AreEqual(ImagePreviewStatus.Ready,Check(store,item));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                bool drawn=false;
                for(int y=55;y<95;y++)for(int x=105;x<145;x++)
                    if(bitmap.GetPixel(x,y).R<180)drawn=true;
                Assert.IsTrue(drawn);
                Assert.AreEqual(ImagePreviewStatus.UnsupportedOptions,Check(store,
                    Register(store,ImageAssetFormat.Plt,Encoding.ASCII.GetBytes("IN;XX;"))));
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,
                    Register(store,ImageAssetFormat.Plt,Encoding.ASCII.GetBytes("IN;PA1;"))));
            }
        }

        [TestMethod]
        public void AiRemainsExplicitlyUnavailable()
        {
            using(var store=new ImageAssetStore())
                Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable,Check(store,
                    Register(store,ImageAssetFormat.Ai,Encoding.ASCII.GetBytes("%PDF-1.7"))));
        }

        private static byte[] Tga(int type,int depth,int descriptor,byte[] data)
        {
            using(var stream=new MemoryStream())
            using(var writer=new BinaryWriter(stream))
            {
                writer.Write((byte)0);writer.Write((byte)0);writer.Write((byte)type);
                writer.Write(new byte[5]);writer.Write((ushort)0);writer.Write((ushort)0);
                writer.Write((ushort)1);writer.Write((ushort)2);
                writer.Write((byte)depth);writer.Write((byte)descriptor);writer.Write(data);
                return stream.ToArray();
            }
        }

        private static ImageObject Register(ImageAssetStore store,ImageAssetFormat format,byte[] data)
        {
            var item=new ImageObject();
            var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample",format);
            Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,data));
            item.ReplaceAsset(asset);return item;
        }

        private static ImagePreviewStatus Check(ImageAssetStore store,ImageObject item)=>
            ImagePreviewService.CreateScreenPreview(store).Check(new ImagePreviewRequest(item));

        private static ImagePreviewStatus Draw(ImageAssetStore store,ImageObject item,Bitmap bitmap)
        {
            var collection=new ObjectCollection();collection.Add(item);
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
