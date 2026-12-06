using System;
using System.IO;
using System.Text;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImagePackageFileTests
    {
        private static OfflineImageResourceSet Sample(string title,byte value)
        {
            using(var store=new ImageAssetStore())
            {
                var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample.png",ImageAssetFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,new[]{value}));
                return OfflineImageResourceSet.Capture(new OfflineImageDocumentInfo(Guid.NewGuid(),title),
                    new[]{asset},store);
            }
        }

        private static void InDirectory(Action<string> test)
        {
            string dir=Path.Combine(Path.GetTempPath(),"offline-image-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{test(dir);}
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void NewSaveAndExplicitReplacement()
        {
            InDirectory(dir=>
            {
                string path=Path.Combine(dir,"sample.fimg");
                var first=Sample("first",1);var second=Sample("second",2);
                OfflineImagePackageFile.Save(path,first);
                Assert.AreEqual(first.Info.DocumentId,OfflineImagePackageFile.Open(path).Info.DocumentId);
                Assert.ThrowsException<IOException>(()=>OfflineImagePackageFile.Save(path,second));
                Assert.AreEqual("first",OfflineImagePackageFile.Open(path).Info.Title);
                OfflineImagePackageFile.Save(path,second,true);
                var restored=OfflineImagePackageFile.Open(path);
                Assert.AreEqual(second.Info.DocumentId,restored.Info.DocumentId);
                using(var bytes=restored.Resources[0].OpenRead())Assert.AreEqual(2,bytes.ReadByte());
                Assert.AreEqual(1,Directory.GetFiles(dir).Length);
            });
        }

        [TestMethod]
        public void FailedEncodingLeavesOriginalAndRemovesTemporary()
        {
            InDirectory(dir=>
            {
                string path=Path.Combine(dir,"sample.fimg");
                OfflineImagePackageFile.Save(path,Sample("valid",1));
                var original=File.ReadAllBytes(path);
                var invalid=Sample(new string((char)0xd800,1),2);
                Assert.ThrowsException<EncoderFallbackException>(()=>OfflineImagePackageFile.Save(path,invalid,true));
                CollectionAssert.AreEqual(original,File.ReadAllBytes(path));
                Assert.AreEqual(1,Directory.GetFiles(dir).Length);
            });
        }

        [TestMethod]
        public void LockedDestinationPreservesOriginalFileAndCleansTemporary()
        {
            InDirectory(dir=>
            {
                string path=Path.Combine(dir,"locked.fimg");
                OfflineImagePackageFile.Save(path,Sample("original",1));
                var original=File.ReadAllBytes(path);
                using(var held=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    Assert.ThrowsException<IOException>(()=>
                        OfflineImagePackageFile.Save(path,Sample("replacement",2),true));
                    CollectionAssert.AreEqual(original,File.ReadAllBytes(path));
                }
                Assert.AreEqual(1,Directory.GetFiles(dir).Length);
                Assert.AreEqual("original",OfflineImagePackageFile.Open(path).Info.Title);
            });
        }

        [TestMethod]
        public void MissingDirectoryAndCorruptFileAreRejected()
        {
            InDirectory(dir=>
            {
                string missing=Path.Combine(dir,"missing","sample.fimg");
                Assert.ThrowsException<DirectoryNotFoundException>(()=>OfflineImagePackageFile.Save(missing,Sample("x",1)));
                Assert.IsFalse(Directory.Exists(Path.GetDirectoryName(missing)));
                string path=Path.Combine(dir,"corrupt.fimg");
                File.WriteAllBytes(path,new byte[]{1,2});
                Assert.ThrowsException<EndOfStreamException>(()=>OfflineImagePackageFile.Open(path));
            });
        }
    }
}
