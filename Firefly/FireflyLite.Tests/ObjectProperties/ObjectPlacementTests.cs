using System;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>公共离线位置与尺寸适配契约测试。</summary>
    [TestClass]
    public sealed class ObjectPlacementTests
    {
        #region 测试方法

        /// <summary>十一种已登记对象均有离线位置参考。</summary>
        [TestMethod]
        public void AllTypes_HaveReadableReference()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            foreach (var type in ObjectFactory.SupportedTypes)
            {
                var item = ObjectFactory.Create(type);
                var state = ObjectPlacementAdapter.Read(item);
                Assert.AreEqual(item.Id, state.ObjectId);
                var moved = ObjectPlacementAdapter.MoveTo(item, 6, new PlanarPoint(20, 30), 2);
                Assert.AreEqual(item.Id, moved.Id);
                Assert.AreEqual(new PlanarPoint(20, 30), ObjectPlacementAdapter.Read(moved).GetAnchor(6));
                Assert.AreEqual(2.0, ObjectPlacementAdapter.Read(moved).Z);
            }
        }

        /// <summary>九宫格读数采用 Y 向上，切换参考点不修改原对象。</summary>
        [TestMethod]
        public void Rectangle_AnchorReadDoesNotMove()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var item = new RectangleObject(10, 20, 0, 40, 10);
            var state = ObjectPlacementAdapter.Read(item);
            Assert.AreEqual(new PlanarPoint(10, 30), state.GetAnchor(0));
            Assert.AreEqual(new PlanarPoint(30, 25), state.GetAnchor(4));
            Assert.AreEqual(new PlanarPoint(50, 20), state.GetAnchor(8));
            Assert.AreEqual(10.0, item.X);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => state.GetAnchor(9));
        }

        /// <summary>零尺寸与未知边界不能混淆。</summary>
        [TestMethod]
        public void Point_NoSizeAndTextUnknownBounds()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var point = ObjectPlacementAdapter.Read(new PointObject(1, 2, 3));
            var text = ObjectPlacementAdapter.Read(new TextObject());
            Assert.AreEqual(0.0, point.Width.Value);
            Assert.IsFalse(point.HasAnchors);
            Assert.IsFalse(point.CanResize);
            Assert.IsFalse(text.Width.HasValue);
            Assert.AreEqual(PlacementBoundsKind.ReferenceOnly, text.BoundsKind);
            Assert.ThrowsException<NotSupportedException>(() => ObjectPlacementAdapter.Resize(new TextObject(), 4, 10, 10));
        }

        /// <summary>尺寸修改保持右上参考点和原圆角配置。</summary>
        [TestMethod]
        public void Rectangle_ResizeKeepsAnchor()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var item = new RectangleObject(10, 20, 0, 40, 10);
            item.SetUniformRoundness(25);
            var old = ObjectPlacementAdapter.Read(item).GetAnchor(2);
            var copy = (RectangleObject)ObjectPlacementAdapter.Resize(item, 2, 20, 30);
            Assert.AreEqual(old, ObjectPlacementAdapter.Read(copy).GetAnchor(2));
            Assert.AreEqual(25.0, copy.TopLeftRoundness);
            Assert.AreEqual(40.0, item.Width);
        }

        /// <summary>圆只能等宽高，中心定位尺寸修改不改变中心。</summary>
        [TestMethod]
        public void Circle_ForcedAspect()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var c = new CircleObject(new PlanarPoint(5, 6), 0, 4);
            Assert.IsTrue(ObjectPlacementAdapter.Read(c).AspectForced);
            Assert.ThrowsException<ArgumentException>(() => ObjectPlacementAdapter.Resize(c, 4, 10, 8));
            var copy = (CircleObject)ObjectPlacementAdapter.Resize(c, 4, 12, 12);
            Assert.AreEqual(c.Center, copy.Center);
            Assert.AreEqual(6.0, copy.Radius);
        }

        /// <summary>旋转或开放椭圆暂不宣称可用公共尺寸。</summary>
        [TestMethod]
        public void Ellipse_RotatedOrOpenUnknown()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var e = new EllipseObject();
            Assert.IsTrue(ObjectPlacementAdapter.Read(e).CanResize);
            e.SetArc(30, 0, 360);
            Assert.IsFalse(ObjectPlacementAdapter.Read(e).Width.HasValue);
            e.SetArc(0, 0, 90);
            Assert.IsFalse(ObjectPlacementAdapter.Read(e).CanResize);
            var copy = (EllipseObject)ObjectPlacementAdapter.MoveTo(e, 4, new PlanarPoint(2, 3), 0);
            Assert.AreEqual(90.0, copy.SweepAngle);
        }

        /// <summary>图片显示框不是实测轮廓，调整尺寸保留资源引用。</summary>
        [TestMethod]
        public void Image_DisplayFrameAndResource()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var image = new ImageObject();
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            image.ReplaceAsset(asset);
            var copy = (ImageObject)ObjectPlacementAdapter.Resize(image, 6, 20, 30);
            Assert.AreSame(asset, copy.Asset);
            Assert.AreEqual(PlacementBoundsKind.DisplayFrame, ObjectPlacementAdapter.Read(copy).BoundsKind);
            Assert.AreEqual(image.Position, copy.Position);
        }

        /// <summary>适配结果可替换编辑草稿，正式数据只有应用后才变更。</summary>
        [TestMethod]
        public void Session_ReplaceDraftAndIsolation()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var item = new PointObject();
            var collection = new ObjectCollection();
            collection.Add(item);
            var session = collection.BeginEdit(item.Id);
            var candidate = (PointObject)ObjectPlacementAdapter.MoveTo(session.Draft, 4, new PlanarPoint(3, 4), 5);
            session.ReplaceDraft(candidate);
            candidate.SetPosition(7, 8, 9);
            Assert.AreEqual(0.0, ((PointObject)collection.GetSnapshot()[0]).X);
            Assert.ThrowsException<ArgumentException>(() => session.ReplaceDraft(new PointObject()));
            Assert.IsTrue(collection.TryApply(session));
            Assert.AreEqual(3.0, ((PointObject)collection.GetSnapshot()[0]).X);
            Assert.ThrowsException<InvalidOperationException>(() => session.ReplaceDraft(candidate));
        }

        /// <summary>移动副本失败不改变原对象。</summary>
        [TestMethod]
        public void Move_OutOfRangeLeavesOriginal()
        {
            // 验证独立编辑副本及属性读数，不访问渲染器或设备。
            var item = new LineObject(new PlanarPoint(0, 0), new PlanarPoint(10, 0), 0);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => ObjectPlacementAdapter.MoveTo(item, 6,
                new PlanarPoint(PointObject.MaxCoordinate, 0), 0));
            Assert.AreEqual(new PlanarPoint(10, 0), item.End);
        }

        #endregion
    }
}
