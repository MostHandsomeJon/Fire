using System;
using System.Linq;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class ObjectHistoryTests
    {
        [TestMethod]
        public void AddDeleteDuplicateAndOrderRoundTrip()
        {
            var items=new ObjectCollection();
            var a=new PointObject();var b=new RectangleObject();
            items.Add(a);items.Add(b);
            Guid copy=items.Duplicate(a.Id);
            items.Move(copy,2);items.Remove(a.Id);
            CollectionAssert.AreEqual(new[]{b.Id,copy},items.GetSnapshot().Select(x=>x.Id).ToArray());
            Assert.IsTrue(items.TryUndo());
            Assert.IsTrue(items.TryUndo());
            Assert.IsTrue(items.TryUndo());
            CollectionAssert.AreEqual(new[]{a.Id,b.Id},items.GetSnapshot().Select(x=>x.Id).ToArray());
            Assert.IsTrue(items.TryRedo());Assert.IsTrue(items.TryRedo());Assert.IsTrue(items.TryRedo());
            CollectionAssert.AreEqual(new[]{b.Id,copy},items.GetSnapshot().Select(x=>x.Id).ToArray());
            Assert.AreEqual(11L,items.Revision);
            Assert.AreEqual(11L,items.StructureRevision);
            Assert.AreEqual(ObjectChangeKind.Redone,items.LastChange.Kind);
            Assert.AreEqual(ObjectChangeKind.Removed,items.LastChange.OriginalKind.Value);
        }

        [TestMethod]
        public void EditHistoryRejectsStaleVersionsAndPreservesUnrelatedSession()
        {
            var items=new ObjectCollection();var a=new PointObject();var b=new PointObject();
            items.Add(a);items.Add(b);
            var unrelated=items.BeginEdit(b.Id);var stale=items.BeginEdit(a.Id);
            var edit=items.BeginEdit(a.Id);((PointObject)edit.Draft).SetPosition(5,6,0);
            Assert.IsTrue(items.TryApply(edit));var after=items.BeginEdit(a.Id);
            Assert.IsTrue(items.TryUndo());
            Assert.AreEqual(0d,((PointObject)items.GetSnapshot()[0]).X);
            Assert.IsFalse(items.IsCurrent(stale.BaseVersion));
            Assert.IsFalse(items.IsCurrent(after.BaseVersion));
            Assert.IsTrue(items.IsCurrent(unrelated.BaseVersion));
            Assert.IsTrue(items.TryRedo());
            Assert.AreEqual(5d,((PointObject)items.GetSnapshot()[0]).X);
            Assert.AreEqual(4L,items.BeginEdit(a.Id).BaseVersion.Version);
            Assert.AreEqual(2L,items.StructureRevision);
        }

        [TestMethod]
        public void RestoredIdentityGetsNewGeneration()
        {
            var items=new ObjectCollection();var a=new PointObject();items.Add(a);
            var old=items.BeginEdit(a.Id);items.Remove(a.Id);
            Assert.IsTrue(items.TryUndo());
            Assert.AreEqual(a.Id,items.GetSnapshot()[0].Id);
            Assert.IsFalse(items.TryApply(old));
            Assert.AreNotEqual(old.BaseVersion.Generation,items.BeginEdit(a.Id).BaseVersion.Generation);
            Assert.IsTrue(items.TryRedo());Assert.AreEqual(0,items.Count);
        }

        [TestMethod]
        public void BranchLimitAndFailedOperations()
        {
            var items=new ObjectCollection();var a=new PointObject();items.Add(a);
            for(int i=0;i<110;i++)
            {
                var edit=items.BeginEdit(a.Id);((PointObject)edit.Draft).SetPosition(i+1,0,0);
                Assert.IsTrue(items.TryApply(edit));
            }
            Assert.AreEqual(ObjectCollection.HistoryCapacity,items.UndoCount);
            Assert.IsTrue(items.TryUndo());
            Assert.IsFalse(items.Remove(Guid.NewGuid()));Assert.IsTrue(items.CanRedo);
            items.Add(new PointObject());Assert.IsFalse(items.CanRedo);
            Assert.IsFalse(items.TryRedo());
        }

        [TestMethod]
        public void ImageAssetReferencesIncludeUndoAndRedoBranches()
        {
            var items=new ObjectCollection();var image=new ImageObject();
            var a=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"a.png",ImageAssetFormat.Png);
            var b=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"b.png",ImageAssetFormat.Png);
            image.ReplaceAsset(a);items.Add(image);
            var edit=items.BeginEdit(image.Id);((ImageObject)edit.Draft).ReplaceAsset(b);
            Assert.IsTrue(items.TryApply(edit));Assert.IsTrue(items.TryUndo());
            Assert.IsTrue(items.GetReferencedImageAssets().Any(x=>x.ResourceId==a.ResourceId));
            Assert.IsTrue(items.GetReferencedImageAssets().Any(x=>x.ResourceId==b.ResourceId));
            items.Add(new PointObject());
            Assert.IsFalse(items.GetReferencedImageAssets().Any(x=>x.ResourceId==b.ResourceId));
        }
    }
}
