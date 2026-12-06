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
    public sealed class DxfImageScreenTests
    {
        private const string Layers="0\nSECTION\n2\nTABLES\n0\nTABLE\n2\nLAYER\n"+
            "0\nLAYER\n2\nA\n62\n1\n70\n0\n6\nCONTINUOUS\n"+
            "0\nLAYER\n2\nB\n62\n5\n70\n0\n6\nCONTINUOUS\n"+
            "0\nENDTAB\n0\nENDSEC\n";
        private const string Start="0\nSECTION\n2\nENTITIES\n";
        private const string End="0\nENDSEC\n0\nEOF\n";
        private const string Line="0\nLINE\n8\nA\n10\n0\n20\n0\n11\n100\n21\n100\n";
        private const string Circle="0\nCIRCLE\n8\nB\n10\n50\n20\n50\n40\n20\n";

        [TestMethod]
        public void BasicEntitiesAndLayerColor()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var item=Register(store,Layers+Start+Line+Circle+
                    "0\nARC\n8\nA\n10\n50\n20\n50\n40\n30\n50\n0\n51\n90\n"+
                    "0\nLWPOLYLINE\n8\nB\n90\n3\n70\n1\n10\n0\n20\n0\n10\n30\n20\n0\n10\n30\n20\n30\n"+End);
                Assert.AreEqual(ImagePreviewStatus.Ready,Check(store,item));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                Assert.IsTrue(HasColor(bitmap,true));
                Assert.IsTrue(HasColor(bitmap,false));
            }
        }

        [TestMethod]
        public void LayerSelectionAndMissingLayer()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var item=Register(store,Layers+Start+Line+Circle+End);
                item.SetVector(new VectorImageSettings(true,false,new[]{"A"}));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                Assert.IsTrue(HasColor(bitmap,true));
                Assert.IsFalse(HasColor(bitmap,false));
                item.SetVector(new VectorImageSettings(true,false,new[]{"Unknown"}));
                Assert.AreEqual(ImagePreviewStatus.UnsupportedOptions,Check(store,item));
                item.SetVector(new VectorImageSettings(true,false,new string[0]));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                Assert.AreEqual(Color.White.ToArgb(),bitmap.GetPixel(125,75).ToArgb());
            }
        }

        [TestMethod]
        public void UnsupportedEntitiesAndNonPlanarDataRejected()
        {
            using(var store=new ImageAssetStore())
                foreach(string body in new[]{"0\nINSERT\n8\nA\n2\nBLOCK\n",
                    Line+"30\n2\n",Line+"6\nDASHED\n",
                    "0\nLWPOLYLINE\n8\nA\n90\n2\n10\n0\n20\n0\n42\n1\n10\n10\n20\n10\n"})
                    Assert.AreEqual(ImagePreviewStatus.UnsupportedOptions,
                        Check(store,Register(store,Layers+Start+body+End)));
        }

        [TestMethod]
        public void InvalidPairAndMissingEof()
        {
            using(var store=new ImageAssetStore())
            {
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,Register(store,"0\n")));
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Check(store,Register(store,Layers+Start+Line)));
            }
        }

        [TestMethod]
        public void YAxisInvertedAndTrueColor()
        {
            using(var store=new ImageAssetStore())
            using(var bitmap=new Bitmap(200,200))
            {
                var item=Register(store,Start+"0\nLINE\n10\n0\n20\n0\n11\n100\n21\n100\n420\n16711680\n"+End);
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,bitmap));
                // 从左下向右上；抗锯齿时检查邻域而非单个像素。
                Assert.IsTrue(RedNear(bitmap,110,90));
                Assert.IsTrue(RedNear(bitmap,140,60));
                Assert.IsFalse(RedNear(bitmap,110,60));
            }
        }

        [TestMethod]
        public void LayerFilterDoesNotChangeDocumentMapping()
        {
            using(var store=new ImageAssetStore())
            using(var all=new Bitmap(200,200))
            using(var filtered=new Bitmap(200,200))
            {
                var item=Register(store,Layers+Start+Line+
                    "0\nLINE\n8\nB\n10\n200\n20\n200\n11\n300\n21\n300\n"+End);
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,all));
                item.SetVector(new VectorImageSettings(true,false,new[]{"A"}));
                Assert.AreEqual(ImagePreviewStatus.Drawn,Draw(store,item,filtered));
                int red=0;
                for(int y=50;y<100;y++)for(int x=100;x<150;x++)
                {
                    var pixel=all.GetPixel(x,y);
                    bool isRed=pixel.R>150&&pixel.G<180&&pixel.B<180;
                    var after=filtered.GetPixel(x,y);
                    bool stillRed=after.R>150&&after.G<180&&after.B<180;
                    Assert.AreEqual(isRed,stillRed);
                    if(isRed)red++;
                }
                Assert.IsTrue(red>0);
            }
        }

        private static bool RedNear(Bitmap bitmap,int x,int y)
        {
            for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++)
            {
                var p=bitmap.GetPixel(x+dx,y+dy);
                if(p.R>150&&p.G<180&&p.B<180)return true;
            }
            return false;
        }

        private static bool HasColor(Bitmap bitmap,bool red)
        {
            for(int y=50;y<100;y++)for(int x=100;x<150;x++)
            {
                var p=bitmap.GetPixel(x,y);
                if(red?p.R>150&&p.G<180&&p.B<180:p.B>150&&p.R<180&&p.G<180)return true;
            }
            return false;
        }

        private static ImageObject Register(ImageAssetStore store,string data)
        {
            var item=new ImageObject();
            var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample.dxf",ImageAssetFormat.Dxf);
            Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,Encoding.UTF8.GetBytes(data)));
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
