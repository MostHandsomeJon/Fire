using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线基础图元的参数契约、创建和编辑隔离测试。</summary>
    [TestClass]
    public sealed class PrimitiveObjectTests
    {
        #region 测试方法

        /// <summary>所有登记类型均能创建、克隆和复制。</summary>
        [TestMethod]
        public void Factory_AllTypesHaveUniqueIdentity()
        {
            var collection = new ObjectCollection();
            foreach (var type in ObjectFactory.SupportedTypes)
            {
                var item = ObjectFactory.Create(type);
                Assert.AreEqual(type, item.ObjectType);
                Assert.AreNotEqual(Guid.Empty, item.Id);
                Assert.AreEqual(item.Id, item.CloneForEdit().Id);
                Assert.AreNotEqual(item.Id, item.Duplicate().Id);
                collection.Add(item);
            }
            Assert.AreEqual(11, collection.Count);
            Assert.AreEqual(11, collection.GetSnapshot().Select(x => x.Id).Distinct().Count());
        }

        /// <summary>未知图元类型不能被工厂静默替代。</summary>
        [TestMethod]
        public void Factory_RejectsUnknownType()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => ObjectFactory.Create((GeometryObjectType)999));
        }

        /// <summary>二维坐标拒绝非有限数值。</summary>
        [TestMethod]
        public void Coordinates_RejectNonFinite()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new PlanarPoint(double.NaN, 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new PlanarPoint(0, double.PositiveInfinity));
        }

        /// <summary>相同端点拒绝，旧端点和高度保持不变。</summary>
        [TestMethod]
        public void Line_RejectsEqualEndpoints()
        {
            var line = new LineObject();
            var end = line.End;
            Assert.ThrowsException<ArgumentException>(() => line.SetEndpoints(line.Start, line.Start, 7));
            Assert.AreEqual(end, line.End);
            Assert.AreEqual(0.0, line.Z);
        }

        /// <summary>圆的半径非法时整体拒绝。</summary>
        [TestMethod]
        public void Circle_InvalidRadiusKeepsOriginal()
        {
            var circle = new CircleObject();
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => circle.SetGeometry(new PlanarPoint(5, 6), 3, 0));
            Assert.AreEqual(new PlanarPoint(0, 0), circle.Center);
            Assert.AreEqual(5.0, circle.Radius);
        }

        /// <summary>椭圆任一半轴非法时保留两个旧值。</summary>
        [TestMethod]
        public void Ellipse_InvalidAxisKeepsOriginal()
        {
            var ellipse = new EllipseObject();
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => ellipse.SetGeometry(default(PlanarPoint), 0, 8, -1));
            Assert.AreEqual(5.0, ellipse.RadiusX);
            Assert.AreEqual(3.0, ellipse.RadiusY);
        }

        /// <summary>多边形输入、只读集合和编辑副本相互隔离。</summary>
        [TestMethod]
        public void Polygon_CopiesVertices()
        {
            var points = new[] { new PlanarPoint(0, 0), new PlanarPoint(10, 0), new PlanarPoint(0, 10) };
            var polygon = new PolygonObject(points, 0);
            points[0] = new PlanarPoint(2, 2);
            Assert.AreEqual(new PlanarPoint(0, 0), polygon.Vertices[0]);
            Assert.ThrowsException<NotSupportedException>(() => ((IList<PlanarPoint>)polygon.Vertices)[0] = points[0]);
            var copy = (PolygonObject)polygon.CloneForEdit();
            copy.SetVertices(points, 2);
            Assert.AreEqual(new PlanarPoint(0, 0), polygon.Vertices[0]);
            Assert.AreEqual(0.0, polygon.Z);
        }

        /// <summary>重复顶点或少于三个顶点不进入模型。</summary>
        [TestMethod]
        public void Polygon_RejectsDuplicateVertices()
        {
            var p = new PolygonObject();
            Assert.ThrowsException<ArgumentException>(() => p.SetVertices(new[] { p.Vertices[0], p.Vertices[1], p.Vertices[0] }, 9));
            Assert.AreEqual(3, p.Vertices.Count);
            Assert.AreEqual(0.0, p.Z);
        }

        /// <summary>拒绝所有控制点重合，允许闭合曲线。</summary>
        [TestMethod]
        public void Curve_AllEqualRejected()
        {
            var curve = new CurveObject();
            var a = new PlanarPoint(0, 0);
            var b = new PlanarPoint(1, 2);
            Assert.ThrowsException<ArgumentException>(() => curve.SetControlPoints(a, a, a, a, 0));
            curve.SetControlPoints(a, b, b, a, 0);
            Assert.AreEqual(curve.P0, curve.P3);
        }

        /// <summary>新增图元通过集合草稿提交，旧草稿不污染正式对象。</summary>
        [TestMethod]
        public void Collection_NewModelEditIsolated()
        {
            var collection = new ObjectCollection();
            var circle = new CircleObject();
            collection.Add(circle);
            var session = collection.BeginEdit(circle.Id);
            var draft = (CircleObject)session.Draft;
            draft.SetGeometry(new PlanarPoint(1, 2), 3, 6);
            Assert.AreEqual(5.0, ((CircleObject)collection.GetSnapshot()[0]).Radius);
            Assert.IsTrue(collection.TryApply(session));
            draft.SetGeometry(default(PlanarPoint), 0, 7);
            Assert.AreEqual(6.0, ((CircleObject)collection.GetSnapshot()[0]).Radius);
        }

        #endregion
    }
}
