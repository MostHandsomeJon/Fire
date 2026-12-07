using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImageThumbnailTests
    {
        private static OfflineImageResource Resource(ImageAssetFormat format,byte[] data)
        {
            var reference=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample",format);
            using(var store=new ImageAssetStore())
            {
                Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(reference,data));
                return OfflineImageResourceSet.Capture(
                    new OfflineImageDocumentInfo(Guid.NewGuid(),"thumbnail"),
                    new[]{reference},store).Resources[0];
            }
        }

        /// <summary>验证普通静态图片的等比例、透明度、独立位图所有权及原始字节不变。</summary>
        [TestMethod]
        public void ThumbnailPreservesAspectAndOwnsIndependentBitmap()
        {
            byte[] bytes;
            using(var image=new Bitmap(80,40))
            using(var stream=new MemoryStream())
            {
                using(var graphics=Graphics.FromImage(image))graphics.Clear(Color.Red);
                image.Save(stream,ImageFormat.Png);
                bytes=stream.ToArray();
            }
            var resource=Resource(ImageAssetFormat.Png,bytes);
            Assert.AreEqual(ImagePreviewStatus.Drawn,OfflineImageThumbnail.Create(resource,20,
                out var bitmap,out var original));
            using(bitmap)
            {
                Assert.AreEqual(new Size(80,40),original);
                Assert.AreEqual(new Size(20,10),bitmap.Size);
                Assert.AreEqual(Color.Red.ToArgb(),bitmap.GetPixel(10,5).ToArgb());
            }
            using(var stream=resource.OpenRead())
            {
                Assert.AreEqual(bytes.Length,stream.Length);
                Assert.AreEqual(bytes[0],stream.ReadByte());
            }

            // 2、补充透明 PNG 与原尺寸预览。使用相互分离的纯色区域，
            //    避开插值边缘，不把特定 GDI+ 插值算法的细节作为文件契约。
            byte[] transparentBytes;
            using(var image=new Bitmap(24,12,PixelFormat.Format32bppArgb))
            using(var stream=new MemoryStream())
            {
                using(var graphics=Graphics.FromImage(image))
                {
                    graphics.Clear(Color.Transparent);
                    using(var brush=new SolidBrush(Color.Blue))
                        graphics.FillRectangle(brush,0,0,12,12);
                }
                image.Save(stream,ImageFormat.Png);
                transparentBytes=stream.ToArray();
            }
            var transparent=Resource(ImageAssetFormat.Png,transparentBytes);

            // 3、最大尺寸大于原图时不放大；同一资源生成两份独立预览。
            //    修改或释放一份不能影响另一份，更不能改写源资源。
            Assert.AreEqual(ImagePreviewStatus.Drawn,OfflineImageThumbnail.Create(
                transparent,OfflineImageThumbnail.MaxSide,out var first,out var firstSize));
            using(first)
            {
                Assert.AreEqual(new Size(24,12),firstSize);
                Assert.AreEqual(firstSize,first.Size);
                Assert.AreEqual(255,(int)first.GetPixel(5,5).A);
                Assert.AreEqual(Color.Blue.ToArgb(),first.GetPixel(5,5).ToArgb());
                Assert.AreEqual(0,(int)first.GetPixel(19,5).A);
                Assert.AreEqual(ImagePreviewStatus.Drawn,OfflineImageThumbnail.Create(
                    transparent,OfflineImageThumbnail.MaxSide,out var second,out var secondSize));
                using(second)
                {
                    Assert.AreNotSame(first,second);
                    Assert.AreEqual(firstSize,secondSize);
                    first.SetPixel(5,5,Color.Red);
                    Assert.AreEqual(Color.Blue.ToArgb(),second.GetPixel(5,5).ToArgb());
                }
            }

            // 4、缩小后的透明区域仍须透明，已释放的预览不得影响下一次生成。
            Assert.AreEqual(ImagePreviewStatus.Drawn,OfflineImageThumbnail.Create(
                transparent,12,out var reduced,out var reducedOriginal));
            using(reduced)
            {
                Assert.AreEqual(new Size(24,12),reducedOriginal);
                Assert.AreEqual(new Size(12,6),reduced.Size);
                Assert.AreEqual(255,(int)reduced.GetPixel(2,2).A);
                Assert.AreEqual(0,(int)reduced.GetPixel(10,2).A);
            }

            // 5、纵向极窄图片缩小时宽度至少保留一个像素，不返回零尺寸。
            byte[] narrowBytes;
            using(var image=new Bitmap(1,80))
            using(var stream=new MemoryStream())
            {
                image.Save(stream,ImageFormat.Png);
                narrowBytes=stream.ToArray();
            }
            Assert.AreEqual(ImagePreviewStatus.Drawn,OfflineImageThumbnail.Create(
                Resource(ImageAssetFormat.Png,narrowBytes),10,out var narrow,out var narrowOriginal));
            using(narrow)
            {
                Assert.AreEqual(new Size(1,80),narrowOriginal);
                Assert.AreEqual(new Size(1,10),narrow.Size);
            }

            // 6、重新读取原始资源并逐字节比较，确认所有预览操作都未改变源内容。
            using(var stream=transparent.OpenRead())
            using(var copy=new MemoryStream())
            {
                stream.CopyTo(copy);
                CollectionAssert.AreEqual(transparentBytes,copy.ToArray());
            }
        }

        [TestMethod]
        public void ThumbnailRejectsUnsupportedAndInvalidResources()
        {
            Assert.AreEqual(ImagePreviewStatus.NoAsset,OfflineImageThumbnail.Create(null,20,
                out var bitmap,out var size));
            Assert.IsNull(bitmap);Assert.AreEqual(Size.Empty,size);
            Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable,OfflineImageThumbnail.Create(
                Resource(ImageAssetFormat.Svg,new byte[]{1}),20,out bitmap,out size));
            Assert.IsNull(bitmap);
            var status=OfflineImageThumbnail.Create(Resource(ImageAssetFormat.Png,new byte[]{1,2,3}),
                20,out bitmap,out size);
            Assert.AreNotEqual(ImagePreviewStatus.Drawn,status);
            Assert.IsNull(bitmap);Assert.AreEqual(Size.Empty,size);
            Assert.ThrowsException<ArgumentOutOfRangeException>(()=>
                OfflineImageThumbnail.Create(null,513,out bitmap,out size));
        }
    }
}
