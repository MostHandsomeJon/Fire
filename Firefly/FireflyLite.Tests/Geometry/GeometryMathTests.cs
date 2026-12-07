using System;
using FireflyLite.Geometry;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Geometry
{
    /// <summary>通用离线数学类型的回归测试，不使用任何设备。</summary>
    [TestClass]
    public sealed class GeometryMathTests
    {
        #region 测试方法

        /// <summary>验证基本向量运算与右手系外积。</summary>
        [TestMethod]
        public void VectorArithmetic()
        {
            // 验证数值契约与边界行为。
            var a = new Vec3(1, 2, 3);
            Assert.AreEqual(new Vec3(5, 7, 9), a + new Vec3(4, 5, 6));
            Assert.AreEqual(new Vec3(2, 4, 6), a * 2);
            Assert.AreEqual(32.0, Vec3.Dot(a, new Vec3(4, 5, 6)), 1e-12);
            Assert.AreEqual(Vec3.UnitZ, Vec3.Cross(Vec3.UnitX, Vec3.UnitY));
        }

        /// <summary>验证正常向量归一化。</summary>
        [TestMethod]
        public void NormalizeFinite()
        {
            // 验证数值契约与边界行为。
            Vec3 unit;
            Assert.IsTrue(new Vec3(3, 4, 0).TryNormalize(out unit));
            Assert.AreEqual(1.0, unit.Length, 1e-12);
        }

        /// <summary>拒绝零、近零及非有限输入。</summary>
        [TestMethod]
        public void NormalizeInvalid()
        {
            // 验证数值契约与边界行为。
            foreach (Vec3 v in new[] { Vec3.Zero, new Vec3(1e-12, 0, 0), new Vec3(double.NaN, 0, 0), new Vec3(double.PositiveInfinity, 0, 0) })
            {
                Vec3 unit;
                Assert.IsFalse(v.TryNormalize(out unit));
                Assert.AreEqual(Vec3.Zero, unit);
            }
        }

        /// <summary>极大有限向量不会因平方溢出而归一化失败。</summary>
        [TestMethod]
        public void NormalizeLarge()
        {
            // 验证数值契约与边界行为。
            Vec3 unit;
            Assert.IsTrue(new Vec3(double.MaxValue, double.MaxValue, 0).TryNormalize(out unit));
            Assert.AreEqual(1.0, unit.Length, 1e-12);
        }

        /// <summary>无有效方向时不伪造夹角。</summary>
        [TestMethod]
        public void CosineInvalid()
        {
            // 验证数值契约与边界行为。
            double cosine;
            Assert.IsFalse(Vec3.TryCosAngle(Vec3.Zero, Vec3.UnitX, out cosine));
            Assert.IsTrue(double.IsNaN(cosine));
            Assert.IsTrue(Vec3.TryCosAngle(Vec3.UnitX, -Vec3.UnitX, out cosine));
            Assert.AreEqual(-1.0, cosine, 1e-12);
        }

        /// <summary>空盒和原点单点盒语义不同。</summary>
        [TestMethod]
        public void BoundsEmpty()
        {
            // 验证数值契约与边界行为。
            Assert.IsFalse(default(Aabb3).IsValid);
            Assert.IsFalse(Aabb3.Empty.Contains(Vec3.Zero));
            Assert.ThrowsException<InvalidOperationException>(() => { var center = Aabb3.Empty.Center; });
            var point = Aabb3.Empty.Encapsulate(Vec3.Zero);
            Assert.IsTrue(point.IsValid);
            Assert.IsTrue(point.Contains(Vec3.Zero));
        }

        /// <summary>扩展返回新盒，原盒不变且包含边界。</summary>
        [TestMethod]
        public void BoundsExpansion()
        {
            // 验证数值契约与边界行为。
            var a = Aabb3.Empty.Encapsulate(new Vec3(0, 0, 0));
            var b = a.Encapsulate(new Vec3(2, 4, 6));
            Assert.AreEqual(Vec3.Zero, a.Extent);
            Assert.AreEqual(new Vec3(2, 4, 6), b.Extent);
            Assert.AreEqual(new Vec3(1, 2, 3), b.Center);
            Assert.IsTrue(b.Contains(b.Max));
            Assert.IsFalse(b.Contains(new Vec3(3, 0, 0)));
        }

        /// <summary>拒绝颠倒和非有限角点。</summary>
        [TestMethod]
        public void BoundsInvalid()
        {
            // 验证数值契约与边界行为。
            Assert.ThrowsException<ArgumentException>(() => new Aabb3(Vec3.UnitX, Vec3.Zero));
            Assert.ThrowsException<ArgumentException>(() => Aabb3.Empty.Encapsulate(new Vec3(double.NaN, 0, 0)));
        }

        /// <summary>同号极大边界的中心仍为有限值。</summary>
        [TestMethod]
        public void BoundsLargeCenter()
        {
            // 验证数值契约与边界行为。
            var v = new Vec3(double.MaxValue, 0, 0);
            Assert.AreEqual(v, new Aabb3(v, v).Center);
        }

        /// <summary>参数射线保留方向长度，不隐式单位化。</summary>
        [TestMethod]
        public void RayParameter()
        {
            // 验证数值契约与边界行为。
            var ray = new Ray3(Vec3.UnitX, new Vec3(0, 2, 0));
            Assert.IsTrue(ray.IsValid);
            Assert.AreEqual(new Vec3(1, 6, 0), ray.PointAt(3));
        }

        /// <summary>拒绝默认射线、零方向及非法参数。</summary>
        [TestMethod]
        public void RayInvalid()
        {
            // 验证数值契约与边界行为。
            Assert.IsFalse(default(Ray3).IsValid);
            Assert.ThrowsException<InvalidOperationException>(() => default(Ray3).PointAt(0));
            Assert.ThrowsException<ArgumentException>(() => new Ray3(Vec3.Zero, Vec3.Zero));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Ray3(Vec3.Zero, Vec3.UnitX).PointAt(-1));
        }

        #endregion
    }
}
