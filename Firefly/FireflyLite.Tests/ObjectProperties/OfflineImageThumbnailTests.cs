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
