using System;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线对象独立版本、集合结构变更和编辑冲突回归测试。</summary>
    [TestClass]
    public sealed class ObjectVersionTests
    {
        #region 测试方法

        /// <summary>不同对象的会话可连续提交，彼此版本不受影响。</summary>
        [TestMethod]
        public void DifferentObjects_CommitIndependently()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            var b = new RectangleObject();
            items.Add(a);
            items.Add(b);
            var ea = items.BeginEdit(a.Id);
            var eb = items.BeginEdit(b.Id);
            ea.Draft.Rename("A");
            eb.Draft.Rename("B");
            Assert.IsTrue(items.TryApply(ea));
            Assert.IsTrue(items.IsCurrent(eb.BaseVersion));
            Assert.IsTrue(items.TryApply(eb));
            Assert.AreEqual("A", items.GetSnapshot()[0].Name);
            Assert.AreEqual("B", items.GetSnapshot()[1].Name);
            Assert.AreEqual(2L, items.BeginEdit(a.Id).BaseVersion.Version);
            Assert.AreEqual(2L, items.BeginEdit(b.Id).BaseVersion.Version);
            Assert.AreEqual(2L, items.StructureRevision);
            Assert.AreEqual(4L, items.Revision);
        }

        /// <summary>同对象首次提交后拒绝旧会话及旧版本凭据。</summary>
        [TestMethod]
        public void SameObject_RejectsStale()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            items.Add(a);
            var first = items.BeginEdit(a.Id);
            var stale = items.BeginEdit(a.Id);
            Assert.IsTrue(items.TryApply(first));
            Assert.IsFalse(items.IsCurrent(stale.BaseVersion));
            var last = items.LastChange;
            Assert.IsFalse(items.TryApply(stale));
            Assert.AreSame(last, items.LastChange);
            Assert.AreEqual(2L, items.Revision);
        }

        /// <summary>添加、复制、排序和删除其他对象不会使目标编辑失效。</summary>
        [TestMethod]
        public void Structure_DoesNotInvalidateOtherEdits()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            var b = new RectangleObject();
            items.Add(a);
            items.Add(b);
            var edit = items.BeginEdit(a.Id);
            Guid duplicate = items.Duplicate(b.Id);
            items.Move(a.Id, 2);
            items.Remove(b.Id);
            items.Remove(duplicate);
            Assert.IsTrue(items.IsCurrent(edit.BaseVersion));
            Assert.IsTrue(items.TryApply(edit));
            Assert.AreEqual(6L, items.StructureRevision);
            Assert.AreEqual(7L, items.Revision);
        }

        /// <summary>相同 ID 删除后重新加入也不能接受旧草稿。</summary>
        [TestMethod]
        public void RemoveReadd_RejectsOldGeneration()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            items.Add(a);
            var old = items.BeginEdit(a.Id);
            Assert.IsTrue(items.Remove(a.Id));
            Assert.IsFalse(items.TryGetVersion(a.Id, out var absent));
            Assert.IsNull(absent);
            items.Add(a);
            var current = items.BeginEdit(a.Id);
            Assert.AreEqual(1L, current.BaseVersion.Version);
            Assert.AreNotEqual(old.BaseVersion.Generation, current.BaseVersion.Generation);
            Assert.IsFalse(items.TryApply(old));
            Assert.IsTrue(items.TryApply(current));
        }

        /// <summary>两个集合中的同 ID 同数字版本不共享凭据。</summary>
        [TestMethod]
        public void CrossCollection_RejectsMatchingValues()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var a = new PointObject();
            var left = new ObjectCollection();
            var right = new ObjectCollection();
            left.Add(a);
            right.Add(a);
            var edit = left.BeginEdit(a.Id);
            Assert.AreEqual(edit.BaseVersion.Generation, right.BeginEdit(a.Id).BaseVersion.Generation);
            Assert.IsFalse(right.IsCurrent(edit.BaseVersion));
            Assert.IsFalse(right.TryApply(edit));
            Assert.IsFalse(left.IsCurrent(null));
        }

        /// <summary>复制新对象初始版本为一，不改变源对象的版本。</summary>
        [TestMethod]
        public void Duplicate_NewIndependentVersion()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            items.Add(a);
            Assert.IsTrue(items.TryApply(items.BeginEdit(a.Id)));
            var original = items.BeginEdit(a.Id).BaseVersion;
            Guid id = items.Duplicate(a.Id);
            Assert.IsTrue(items.TryGetVersion(id, out var copy));
            Assert.AreEqual(1L, copy.Version);
            Assert.AreNotEqual(original.Generation, copy.Generation);
            Assert.IsTrue(items.IsCurrent(original));
            Assert.AreEqual(ObjectChangeKind.Duplicated, items.LastChange.Kind);
            Assert.AreEqual(id, items.LastChange.ObjectId);
            Assert.AreEqual(a.Id, items.LastChange.SourceObjectId.Value);
        }

        /// <summary>失败及无实际变化的结构操作不更新修订号或变更记录。</summary>
        [TestMethod]
        public void FailedAndNoOp_PreserveRevisions()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            Assert.IsNull(items.LastChange);
            items.Add(a);
            var last = items.LastChange;
            Assert.IsFalse(items.Move(a.Id, 0));
            Assert.IsFalse(items.Remove(Guid.NewGuid()));
            Assert.ThrowsException<InvalidOperationException>(() => items.Add(a));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => items.Move(a.Id, 1));
            Assert.AreSame(last, items.LastChange);
            Assert.AreEqual(1L, items.Revision);
            Assert.AreEqual(1L, items.StructureRevision);
        }

        /// <summary>编辑更新对象凭据与整体修订号，但结构版本保持不变。</summary>
        [TestMethod]
        public void Edit_ChangeRecordAndVersionIsolation()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            items.Add(a);
            var old = items.BeginEdit(a.Id);
            old.Draft.SetVisible(false);
            Assert.IsTrue(items.TryApply(old));
            Assert.IsTrue(items.TryGetVersion(a.Id, out var current));
            Assert.AreEqual(old.BaseVersion.Generation, current.Generation);
            Assert.AreEqual(2L, current.Version);
            Assert.AreEqual(ObjectChangeKind.Edited, items.LastChange.Kind);
            Assert.AreEqual(a.Id, items.LastChange.ObjectId);
            Assert.AreEqual(2L, items.LastChange.Revision);
            Assert.AreEqual(1L, items.LastChange.StructureRevision);
            Assert.IsFalse(items.GetSnapshot()[0].Visible);
        }

        /// <summary>排序记录结构变化，不更新任何对象版本。</summary>
        [TestMethod]
        public void Reorder_RecordsStructureOnly()
        {
            // 验证内存集合及独立会话，不依赖外部组件。
            var items = new ObjectCollection();
            var a = new PointObject();
            var b = new PointObject();
            items.Add(a);
            items.Add(b);
            var va = items.BeginEdit(a.Id).BaseVersion;
            var vb = items.BeginEdit(b.Id).BaseVersion;
            Assert.IsTrue(items.Move(a.Id, 1));
            Assert.IsTrue(items.IsCurrent(va));
            Assert.IsTrue(items.IsCurrent(vb));
            Assert.AreEqual(ObjectChangeKind.Reordered, items.LastChange.Kind);
            Assert.AreEqual(3L, items.StructureRevision);
        }

        #endregion
    }
}
