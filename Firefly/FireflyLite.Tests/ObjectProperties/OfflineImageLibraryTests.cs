using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FireflyLite.Application.UI.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImageLibraryTests
    {
        [TestMethod]
        public void RenameAndRemovePreserveDocumentIdentityAndCleanState()
        {
            var library=new OfflineImageLibrary();
            library.New("a");
            var id=library.Session.Current.Info.DocumentId;
            Assert.IsFalse(library.Rename("a"));
            Assert.IsTrue(library.Rename("b"));
            Assert.AreEqual(id,library.Session.Current.Info.DocumentId);
            Assert.IsFalse(library.Remove(Guid.NewGuid(),Guid.NewGuid()));
            Assert.AreEqual(0L,library.Session.Current.TotalBytes);
        }

        [TestMethod]
        public void ImportAndRemoveOrdinaryPngRoundTrip()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-library-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string png=Path.Combine(dir,"sample.png");
                using(var bitmap=new Bitmap(2,2))bitmap.Save(png,ImageFormat.Png);
                var library=new OfflineImageLibrary();
                library.New("test");
                string package=Path.Combine(dir,"sample.fimg");
                library.Session.SaveAs(package);
                Assert.AreEqual(ImagePreviewStatus.Ready,library.Import(png,out var asset));
                Assert.IsNotNull(asset);
                Assert.IsTrue(library.Session.IsDirty);
                Assert.AreEqual(1,library.Session.Current.Resources.Count);
                Assert.IsTrue(library.Remove(asset.ResourceId,asset.ContentVersion));
                Assert.IsFalse(library.Session.IsDirty);
                Assert.IsTrue(library.Import(png,out asset)==ImagePreviewStatus.Ready);
                library.Session.Save(true);
                var opened=OfflineImagePackageFile.Open(package);
                Assert.IsTrue(opened.HasSameContent(library.Session.Current));
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void RejectedImportDoesNotReplaceSnapshot()
        {
            var library=new OfflineImageLibrary();
            Assert.AreEqual(ImagePreviewStatus.NoAsset,library.Import("sample.png",out var asset));
            library.New("test");
            var current=library.Session.Current;
            Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable,library.Import("sample.svg",out asset));
            Assert.AreSame(current,library.Session.Current);
            Assert.IsNull(asset);
        }
    }
}
