using System;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>统一离线对象契约、独立快照及编辑会话回归测试。</summary>
    [TestClass]
    public sealed class ObjectCollectionTests
    {
        #region 测试方法

        /// <summary>原点对象 Clone 仍保留 ID，新对象复制使用新 ID。</summary>
        [TestMethod]
        public void Point_CloneAndDuplicateHaveDistinctSemantics()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var point = new PointObject(1, 2, 3);
            point.Rename("点 A");
            point.SetVisible(false);
            var clone = point.Clone();
            var copy = (PointObject)point.Duplicate();
            Assert.AreEqual(point.Id, clone.Id);
            Assert.AreNotEqual(point.Id, copy.Id);
            Assert.AreEqual("点 A", copy.Name);
            Assert.IsFalse(copy.Visible);
            Assert.AreEqual(ObjectCapabilities.Position, point.Capabilities);
            copy.SetPosition(4, 5, 6);
            Assert.AreEqual(1.0, point.X);
        }

        /// <summary>矩形拒绝无效尺寸，原位置和尺寸不变。</summary>
        [TestMethod]
        public void Rectangle_RejectsInvalidBoundsAtomically()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var rectangle = new RectangleObject(1, 2, 3, 4, 5);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => rectangle.SetBounds(7, 8, 9, 0, 10));
            Assert.AreEqual(1.0, rectangle.X);
            Assert.AreEqual(4.0, rectangle.Width);
            Assert.IsTrue(rectangle.Capabilities.HasFlag(ObjectCapabilities.Size2D));
        }

        /// <summary>添加对象及读取快照均不会暴露内部引用。</summary>
        [TestMethod]
        public void Collection_IsolatesInputAndSnapshot()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var point = new PointObject(1, 2, 3);
            var objects = new ObjectCollection();
            objects.Add(point);
            point.SetPosition(4, 5, 6);
            var snapshot = (PointObject)objects.GetSnapshot()[0];
            Assert.AreEqual(1.0, snapshot.X);
            snapshot.SetPosition(8, 9, 10);
            Assert.AreEqual(1.0, ((PointObject)objects.GetSnapshot()[0]).X);
        }

        /// <summary>禁止将同 ID 编辑副本当成新对象添加。</summary>
        [TestMethod]
        public void Collection_RejectsDuplicateIdentity()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var point = new PointObject();
            var objects = new ObjectCollection();
            objects.Add(point);
            long revision = objects.Revision;
            Assert.ThrowsException<InvalidOperationException>(() => objects.Add(point.Clone()));
            Assert.AreEqual(1, objects.Count);
            Assert.AreEqual(revision, objects.Revision);
        }

        /// <summary>复制对象保留顺序，移动及删除使用稳定 ID。</summary>
        [TestMethod]
        public void Collection_DuplicateAndMove()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var objects = new ObjectCollection();
            var a = new PointObject();
            var b = new RectangleObject();
            objects.Add(a);
            objects.Add(b);
            Guid copy = objects.Duplicate(a.Id);
            Assert.AreNotEqual(a.Id, copy);
            Assert.AreEqual(copy, objects.GetSnapshot()[1].Id);
            Assert.IsTrue(objects.Move(copy, 2));
            Assert.AreEqual(copy, objects.GetSnapshot()[2].Id);
            Assert.IsTrue(objects.Remove(b.Id));
            Assert.IsFalse(objects.Remove(b.Id));
            Assert.AreEqual(2, objects.Count);
        }

        /// <summary>编辑草稿只有应用后进入集合，应用后继续修改草稿不影响集合。</summary>
        [TestMethod]
        public void Session_ApplyIsolatedOnce()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var objects = new ObjectCollection();
            var point = new PointObject();
            objects.Add(point);
            var session = objects.BeginEdit(point.Id);
            var draft = (PointObject)session.Draft;
            draft.SetPosition(1, 2, 3);
            Assert.AreEqual(0.0, ((PointObject)objects.GetSnapshot()[0]).X);
            Assert.IsTrue(objects.TryApply(session));
            Assert.IsTrue(session.IsApplied);
            draft.SetPosition(8, 9, 10);
            Assert.AreEqual(1.0, ((PointObject)objects.GetSnapshot()[0]).X);
            Assert.IsFalse(objects.TryApply(session));
        }

        /// <summary>旧会话和其他集合的会话不得覆盖当前对象。</summary>
        [TestMethod]
        public void Session_RejectsStaleAndForeign()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var objects = new ObjectCollection();
            var other = new ObjectCollection();
            var point = new PointObject();
            objects.Add(point);
            other.Add(point);
            var stale = objects.BeginEdit(point.Id);
            var current = objects.BeginEdit(point.Id);
            current.Draft.Rename("当前");
            Assert.IsTrue(objects.TryApply(current));
            stale.Draft.Rename("旧值");
            Assert.IsFalse(objects.TryApply(stale));
            Assert.IsFalse(other.TryApply(objects.BeginEdit(point.Id)));
            Assert.AreEqual("当前", objects.GetSnapshot()[0].Name);
        }

        /// <summary>删除对象后旧编辑会话不得恢复该对象。</summary>
        [TestMethod]
        public void Session_RejectsRemovedObject()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var objects = new ObjectCollection();
            var point = new PointObject();
            objects.Add(point);
            var draft = objects.BeginEdit(point.Id);
            objects.Remove(point.Id);
            Assert.IsFalse(objects.TryApply(draft));
            Assert.AreEqual(0, objects.Count);
        }

        /// <summary>无效名称拒绝，正常名称去除首尾空白。</summary>
        [TestMethod]
        public void NameValidation_PreservesOriginal()
        {
            // 使用独立的内存图形，检查对象身份、所有权及修改边界。
            var rectangle = new RectangleObject();
            Assert.ThrowsException<ArgumentException>(() => rectangle.Rename("  "));
            Assert.AreEqual("矩形", rectangle.Name);
            rectangle.Rename("  矩形 A  ");
            Assert.AreEqual("矩形 A", rectangle.Name);
        }

        #endregion
    }
}
