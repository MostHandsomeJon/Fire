using System;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线基础图元扩展属性及复制契约测试。</summary>
    [TestClass]
    public sealed class PrimitiveAppearanceTests
    {
        #region 测试方法

        /// <summary>四角属性独立保存，非法输入不改变原值。</summary>
        [TestMethod]
        public void Rectangle_RoundnessIsAtomic()
        {
            // 验证属性更新、非法输入及副本隔离。
            var r = new RectangleObject();
            r.SetRoundness(10, 20, 30, 40);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => r.SetRoundness(5, 6, 101, 8));
            Assert.AreEqual(10.0, r.TopLeftRoundness);
            Assert.AreEqual(40.0, r.BottomLeftRoundness);
            var copy = (RectangleObject)r.CloneForEdit();
            copy.SetUniformRoundness(50);
            Assert.AreEqual(20.0, r.TopRightRoundness);
            Assert.AreEqual(50.0, copy.BottomRightRoundness);
        }

        /// <summary>圆的直径是派生属性，角度规范化并保留在副本中。</summary>
        [TestMethod]
        public void Circle_AngleAndDiameter()
        {
            // 验证属性更新、非法输入及副本隔离。
            var c = new CircleObject();
            c.SetStartAngle(-90);
            Assert.AreEqual(270.0, c.StartAngle);
            Assert.AreEqual(10.0, c.Diameter);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => c.SetStartAngle(double.NaN));
            Assert.AreEqual(270.0, ((CircleObject)c.Duplicate()).StartAngle);
        }

        /// <summary>完整椭圆与开放椭圆弧保持明确区别。</summary>
        [TestMethod]
        public void Ellipse_ArcAndClone()
        {
            // 验证属性更新、非法输入及副本隔离。
            var e = new EllipseObject();
            Assert.IsTrue(e.IsClosed);
            e.SetArc(450, 350, 30);
            Assert.AreEqual(90.0, e.RotationAngle);
            Assert.AreEqual(380.0, e.EndAngle);
            Assert.IsFalse(e.IsClosed);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => e.SetArc(0, 0, 0));
            Assert.AreEqual(30.0, ((EllipseObject)e.CloneForEdit()).SweepAngle);
        }

        /// <summary>连续多段曲线复制完整，并拒绝不连续或默认无效段。</summary>
        [TestMethod]
        public void Curve_MultipleSegmentsAndIsolation()
        {
            // 验证属性更新、非法输入及副本隔离。
            var c = new CurveObject();
            var a = c.Segments[0];
            var b = new BezierSegment(a.P3, new PlanarPoint(15, 5), new PlanarPoint(20, 5), a.P0);
            var segments = new[] { a, b };
            c.SetSegments(segments, 2);
            segments[1] = default(BezierSegment);
            Assert.IsTrue(c.IsClosed);
            Assert.AreEqual(2, ((CurveObject)c.Duplicate()).Segments.Count);
            Assert.ThrowsException<ArgumentException>(() => c.SetSegments(segments, 3));
            Assert.ThrowsException<ArgumentException>(() => c.SetSegments(new[] { a, a }, 3));
            Assert.AreEqual(2.0, c.Z);
            Assert.AreEqual(2, c.Segments.Count);
        }

        /// <summary>规则和自定义原稿互斥，复制保留规则参数。</summary>
        [TestMethod]
        public void Polygon_ExclusiveSources()
        {
            // 验证属性更新、非法输入及副本隔离。
            var p = new PolygonObject();
            var original = p.Vertices;
            p.SetRegular(new RegularPolygonSettings(default(PlanarPoint), 6, 5,
                PolygonReferenceCircle.Incircle, -30), 2);
            Assert.IsTrue(p.IsRegular);
            Assert.AreEqual(0, p.Vertices.Count);
            var copy = (PolygonObject)p.CloneForEdit();
            Assert.AreEqual(330.0, copy.RegularSettings.RotationAngle);
            Assert.AreEqual(6, copy.RegularSettings.SideCount);
            p.SetVertices(original, 0);
            Assert.IsFalse(p.IsRegular);
            Assert.IsTrue(copy.IsRegular);
        }

        /// <summary>非法边数及半径不能进入规则参数。</summary>
        [TestMethod]
        public void Polygon_InvalidRuleRejected()
        {
            // 验证属性更新、非法输入及副本隔离。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new RegularPolygonSettings(
                default(PlanarPoint), 2, 5, PolygonReferenceCircle.Circumcircle, 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new RegularPolygonSettings(
                default(PlanarPoint), 6, 0, PolygonReferenceCircle.Circumcircle, 0));
        }

        /// <summary>螺旋线由统一工厂创建且外观数据独立复制。</summary>
        [TestMethod]
        public void Spiral_FactoryAndAppearance()
        {
            // 验证属性更新、非法输入及副本隔离。
            var s = (SpiralObject)ObjectFactory.Create(GeometryObjectType.Spiral);
            s.SetAppearance(default(PlanarPoint), 1, 12, 8, 4, SpiralShape.Rectangular);
            var copy = (SpiralObject)s.Duplicate();
            Assert.AreNotEqual(s.Id, copy.Id);
            Assert.AreEqual(SpiralShape.Rectangular, copy.Shape);
            Assert.ThrowsException<ArgumentException>(() => s.SetAppearance(default(PlanarPoint), 0, 12, 8, 4, SpiralShape.Circular));
            Assert.AreEqual(8.0, s.Height);
        }

        #endregion
    }
}
