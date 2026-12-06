using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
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
        public void BatchSkipsByteDuplicatesAndKeepsSuccessfulFiles()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-batch-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string a=Path.Combine(dir,"alpha.png"),b=Path.Combine(dir,"renamed.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(a,ImageFormat.Png);
                File.Copy(a,b);
                var library=new OfflineImageLibrary();library.New("batch");
                var results=library.ImportBatch(new[]{a,Path.Combine(dir,"missing.png"),b});
                Assert.AreEqual(3,results.Count);
                Assert.AreEqual(ImagePreviewStatus.Ready,results[0].Status);
                Assert.AreNotEqual(ImagePreviewStatus.Ready,results[1].Status);
                Assert.IsTrue(results[2].IsDuplicate);
                Assert.AreEqual(results[0].Asset.ResourceId,results[2].Asset.ResourceId);
                Assert.AreEqual(1,library.Session.Current.Resources.Count);
                var snapshot=library.Session.Current;
                Assert.IsTrue(library.ImportBatch(new[]{b})[0].IsDuplicate);
                Assert.AreSame(snapshot,library.Session.Current);
                Assert.AreEqual(1,library.Search("ALPHA").Count);
                Assert.AreEqual(1,library.Search("png").Count);
                Assert.AreEqual(1,library.Search(snapshot.Resources[0].Sha256.Substring(0,8)).Count);
                Assert.AreEqual(0,library.Search("renamed").Count);
                Assert.AreSame(snapshot,library.Session.Current);
                Assert.IsFalse(library.ImportBatch(new[]{b},false)[0].IsDuplicate);
                Assert.AreEqual(2,library.Session.Current.Resources.Count);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void RemoveBatchAffectsOnlyExplicitReferencesAndRecountsBytes()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-remove-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string a=Path.Combine(dir,"a.png"),b=Path.Combine(dir,"b.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(a,ImageFormat.Png);
                File.Copy(a,b);
                var library=new OfflineImageLibrary();library.New("batch");
                var results=library.ImportBatch(new[]{a,b},false);
                Assert.AreEqual(2,library.Session.Current.Resources.Count);
                long bytes=library.Session.Current.TotalBytes;
                var first=results[0].Asset;
                Assert.AreEqual(1,library.RemoveBatch(new[]{first,first,null}));
                Assert.AreEqual(bytes/2,library.Session.Current.TotalBytes);
                Assert.AreEqual(results[1].Asset.ResourceId,library.Session.Current.Resources[0].Reference.ResourceId);
                var unchanged=library.Session.Current;
                Assert.AreEqual(0,library.RemoveBatch(new[]{first}));
                Assert.AreSame(unchanged,library.Session.Current);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void OversizedBatchIsRejectedBeforeAnyImport()
        {
            var library=new OfflineImageLibrary();library.New("limit");
            var snapshot=library.Session.Current;
            Assert.ThrowsException<ArgumentException>(()=>
                library.ImportBatch(Enumerable.Repeat("sample.png",OfflineImageLibrary.MaxBatchFiles+1)));
            Assert.AreSame(snapshot,library.Session.Current);
            Assert.AreEqual(0,library.ImportBatch(new string[0]).Count);
            Assert.AreSame(snapshot,library.Session.Current);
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
