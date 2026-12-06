using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class ImageAssetImporterTests
    {
        [TestMethod]
        public void ImportCopiesValidResourceAndLeavesStreamOpen()
        {
            using(var store=new ImageAssetStore())
            using(var source=new MemoryStream())
            using(var bitmap=new Bitmap(2,2))
            {
                bitmap.Save(source,ImageFormat.Png);
                var original=source.ToArray();source.Position=0;
                var importer=new ImageAssetImporter(store);
                Assert.AreEqual(ImagePreviewStatus.Ready,importer.Import(source,"photo.PNG",out var asset));
                Assert.IsTrue(source.CanRead);
                Assert.AreEqual("photo.PNG",asset.FileName);
                Assert.AreEqual(ImageAssetFormat.Png,asset.Format);
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(asset,out var opened));
                using(opened)
                using(var copy=new MemoryStream())
                {
                    opened.CopyTo(copy);
                    CollectionAssert.AreEqual(original,copy.ToArray());
                }
            }
        }

        [TestMethod]
        public void ImportFailureDoesNotRetainResource()
        {
            using(var store=new ImageAssetStore())
            using(var source=new MemoryStream(Encoding.UTF8.GetBytes("<bad/>")))
            {
                var importer=new ImageAssetImporter(store);
                Assert.AreEqual(ImagePreviewStatus.FormatMismatch,importer.Import(source,"wrong.svg",out var asset));
                Assert.IsNull(asset);
                Assert.AreEqual(0L,store.TotalBytes);
                source.Position=0;
                Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable,importer.Import(source,"wrong.ai",out asset));
                Assert.IsNull(asset);
                Assert.AreEqual(0L,store.TotalBytes);
            }
        }

        [TestMethod]
        public void ImportOverLimitIsRejected()
        {
            using(var store=new ImageAssetStore())
            using(var source=new MemoryStream(new byte[ImageAssetStore.MaxAssetBytes+1]))
            {
                Assert.AreEqual(ImagePreviewStatus.ResourceLimitExceeded,
                    new ImageAssetImporter(store).Import(source,"large.png",out var asset));
                Assert.IsNull(asset);
                Assert.AreEqual(0L,store.TotalBytes);
            }
        }

        [TestMethod]
        public void ImportRecognizesAliases()
        {
            Assert.IsTrue(ImageAssetImporter.TryFormat("a.JPEG",out var format));
            Assert.AreEqual(ImageAssetFormat.Jpeg,format);
            Assert.IsTrue(ImageAssetImporter.TryFormat("a.TIF",out format));
            Assert.AreEqual(ImageAssetFormat.Tiff,format);
            Assert.IsFalse(ImageAssetImporter.TryFormat("a.pdf",out format));
        }
    }
}
