using System;
using System.IO;
using System.Linq;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImageResourceSetTests
    {
        private static OfflineImageDocumentInfo Info()=>new OfflineImageDocumentInfo(Guid.NewGuid(),"图片文档");
        private static ImageAssetReference Asset()=>new ImageAssetReference(
            Guid.NewGuid(),Guid.NewGuid(),"sample.png",ImageAssetFormat.Png);

        [TestMethod]
        public void CaptureDeduplicatesAndRetainsExactVersions()
        {
            var a=Asset();
            var b=new ImageAssetReference(a.ResourceId,Guid.NewGuid(),"sample.png",a.Format);
            using(var store=new ImageAssetStore())
            {
                store.Register(a,new byte[]{1,2,3});
                store.Register(b,new byte[]{4,5});
                var set=OfflineImageResourceSet.Capture(Info(),new[]{a,a,b,null},store);
                Assert.AreEqual(2,set.Resources.Count);
                Assert.AreEqual(5L,set.TotalBytes);
                Assert.AreEqual(2,set.Resources.Select(x=>x.EntryName).Distinct().Count());
                Assert.IsTrue(set.Resources.All(x=>x.Sha256.Length==64));
                Assert.IsTrue(set.Resources.All(x=>!x.EntryName.Contains("sample.png")));
            }
        }

        [TestMethod]
        public void SnapshotSurvivesStoreDisposalAndRestoresIndependentBytes()
        {
            var a=Asset();
            OfflineImageResourceSet set;
            using(var store=new ImageAssetStore())
            {
                store.Register(a,new byte[]{1,2,3});
                set=OfflineImageResourceSet.Capture(Info(),new[]{a},store);
            }
            Assert.AreEqual("039058c6f2c0cb492c533b0a4d14ef77cc0f78abccced5287d84a1a2011cfb81",
                set.Resources[0].Sha256);
            using(var stream=set.Resources[0].OpenRead())
            {
                Assert.IsFalse(stream.CanWrite);
                Assert.AreEqual(1,stream.ReadByte());
            }
            using(var restored=set.CreateStore())
            {
                Assert.AreEqual(ImagePreviewStatus.Ready,restored.TryOpen(a,out var stream));
                using(stream)Assert.AreEqual(1,stream.ReadByte());
                Assert.IsTrue(restored.Remove(a));
                Assert.AreEqual(3L,set.TotalBytes);
            }
        }

        [TestMethod]
        public void MissingAndConflictingReferencesRejectWholeCapture()
        {
            var a=Asset();
            var wrong=new ImageAssetReference(a.ResourceId,a.ContentVersion,"sample.svg",ImageAssetFormat.Svg);
            using(var store=new ImageAssetStore())
            {
                store.Register(a,new byte[]{1});
                Assert.ThrowsException<InvalidDataException>(()=>
                    OfflineImageResourceSet.Capture(Info(),new[]{a,Asset()},store));
                Assert.ThrowsException<InvalidDataException>(()=>
                    OfflineImageResourceSet.Capture(Info(),new[]{a,wrong},store));
                Assert.AreEqual(1L,store.TotalBytes);
            }
        }

        [TestMethod]
        public void SameContentUsesStableOrderAndAllPersistedMetadata()
        {
            var a=Asset();var b=Asset();var info=Info();
            using(var store=new ImageAssetStore())
            {
                store.Register(a,new byte[]{1,2});
                store.Register(b,new byte[]{3});
                var original=OfflineImageResourceSet.Capture(info,new[]{a,b},store);
                var reordered=OfflineImageResourceSet.Capture(info,new[]{b,a,a},store);
                Assert.IsTrue(original.HasSameContent(reordered));
                var renamed=new ImageAssetReference(a.ResourceId,a.ContentVersion,"renamed.png",a.Format);
                Assert.IsFalse(original.HasSameContent(OfflineImageResourceSet.Capture(info,new[]{renamed,b},store)));
                Assert.ThrowsException<InvalidDataException>(()=>
                    OfflineImageResourceSet.Capture(info,new[]{a,renamed},store));
                Assert.IsFalse(original.HasSameContent(OfflineImageResourceSet.Capture(
                    new OfflineImageDocumentInfo(info.DocumentId,"changed"),new[]{a,b},store)));
                Assert.IsFalse(original.HasSameContent(null));
            }
        }

        [TestMethod]
        public void EmptyDocumentAndInvalidIdentity()
        {
            using(var store=new ImageAssetStore())
            {
                var info=Info();
                var set=OfflineImageResourceSet.Capture(info,new ImageAssetReference[0],store);
                Assert.AreEqual(1,info.SchemaVersion);
                Assert.AreEqual(0,set.Resources.Count);
                Assert.AreEqual(0L,set.TotalBytes);
                Assert.ThrowsException<ArgumentException>(()=>new OfflineImageDocumentInfo(Guid.Empty,"x"));
                Assert.ThrowsException<ArgumentException>(()=>new OfflineImageDocumentInfo(Guid.NewGuid(),"a\nb"));
            }
        }
    }
}
