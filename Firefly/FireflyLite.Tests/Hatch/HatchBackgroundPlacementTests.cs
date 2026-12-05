using System;
using FireflyLite.Model.Hatch;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 背景局部变换的纯计算：包围盒换算、适配、居中、重叠预检查。
    /// </summary>
    [TestClass]
    public class HatchBackgroundPlacementTests
    {
        private const double Epsilon = 1e-9;

        [TestMethod]
        public void HatchBounds_DerivedValues_AreCorrect()
        {
            HatchBounds bounds = new HatchBounds(10, 20, 4, 2);

            Assert.AreEqual(14, bounds.Right, Epsilon);
            Assert.AreEqual(22, bounds.Top, Epsilon);
            Assert.AreEqual(12, bounds.CenterX, Epsilon);
            Assert.AreEqual(21, bounds.CenterY, Epsilon);
        }

        [TestMethod]
        public void HatchBounds_ZeroSize_Allowed()
        {
            HatchBounds bounds = new HatchBounds(1, 2, 0, 0);

            Assert.AreEqual(0, bounds.Width);
        }

        [DataTestMethod]
        [DataRow(0.0, 0.0, -1.0, 1.0)]
        [DataRow(0.0, 0.0, 1.0, -1.0)]
        [DataRow(double.NaN, 0.0, 1.0, 1.0)]
        [DataRow(0.0, double.PositiveInfinity, 1.0, 1.0)]
        public void HatchBounds_InvalidValues_Throw(double x, double y, double width, double height)
        {
            Assert.ThrowsException<ArgumentException>(() => new HatchBounds(x, y, width, height));
        }

        [TestMethod]
        public void IsValid_NullOrBadNumbers_False()
        {
            Assert.IsFalse(HatchBackgroundPlacement.IsValid(null));
            Assert.IsFalse(HatchBackgroundPlacement.IsValid(WithScale(0, 1)));
            Assert.IsFalse(HatchBackgroundPlacement.IsValid(WithScale(-2, 1)));
            Assert.IsFalse(HatchBackgroundPlacement.IsValid(WithScale(double.NaN, 1)));

            HatchBackgroundSource badOffset = Identity();
            badOffset.OffsetX = double.NaN;
            Assert.IsFalse(HatchBackgroundPlacement.IsValid(badOffset));
        }

        [TestMethod]
        public void IsValid_Identity_True()
        {
            Assert.IsTrue(HatchBackgroundPlacement.IsValid(Identity()));
        }

        [TestMethod]
        public void Apply_Identity_ReturnsSource()
        {
            HatchBounds source = new HatchBounds(10, 20, 4, 2);

            HatchBounds result = HatchBackgroundPlacement.Apply(source, Identity());

            AssertBounds(source, result);
        }

        [TestMethod]
        public void Apply_ScaleThenOffset_AroundLowerLeft()
        {
            // 以左下角 (10, 20) 缩放，再平移 (1, -3)。
            HatchBounds source = new HatchBounds(10, 20, 4, 2);
            HatchBackgroundSource placement = Identity();
            placement.ScaleX = 2;
            placement.ScaleY = 0.5;
            placement.OffsetX = 1;
            placement.OffsetY = -3;

            HatchBounds result = HatchBackgroundPlacement.Apply(source, placement);

            AssertBounds(new HatchBounds(11, 17, 8, 1), result);
        }

        [TestMethod]
        public void Apply_InvalidPlacement_Throws()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                HatchBackgroundPlacement.Apply(new HatchBounds(0, 0, 1, 1), WithScale(0, 1)));
        }

        [DataTestMethod]
        [DataRow(10.0, 20.0, 4.0, 2.0, 0.0, 0.0, 4.0, 2.0)]
        [DataRow(10.0, 20.0, 4.0, 2.0, 50.0, 60.0, 8.0, 1.0)]
        [DataRow(0.0, 0.0, 10.0, 10.0, -5.0, -5.0, 1.0, 1.0)]
        [DataRow(-3.0, 7.0, 0.5, 0.25, 2.0, 1.0, 3.0, 0.1)]
        public void PlaceAt_ThenApply_ReturnsDesiredBounds(double sx, double sy, double sw, double sh, double dx, double dy, double dw, double dh)
        {
            HatchBounds source = new HatchBounds(sx, sy, sw, sh);
            HatchBounds desired = new HatchBounds(dx, dy, dw, dh);

            HatchBackgroundSource placement = HatchBackgroundPlacement.PlaceAt(HatchTestData.Id(1), source, desired);
            HatchBounds result = HatchBackgroundPlacement.Apply(source, placement);

            AssertBounds(desired, result);
            Assert.AreEqual(HatchTestData.Id(1), placement.SourceId);
        }

        [TestMethod]
        public void PlaceAt_ZeroAreaSource_Throws()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                HatchBackgroundPlacement.PlaceAt(HatchTestData.Id(1), new HatchBounds(0, 0, 0, 5), new HatchBounds(0, 0, 1, 1)));
        }

        [TestMethod]
        public void PlaceAt_ZeroAreaDesired_Throws()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                HatchBackgroundPlacement.PlaceAt(HatchTestData.Id(1), new HatchBounds(0, 0, 1, 1), new HatchBounds(0, 0, 0, 1)));
        }

        [TestMethod]
        public void Fit_MakesBackgroundEqualTargetBounds()
        {
            HatchBounds source = new HatchBounds(0, 0, 10, 4);
            HatchBounds target = new HatchBounds(30, 40, 5, 8);

            HatchBackgroundSource placement = HatchBackgroundPlacement.Fit(HatchTestData.Id(2), source, target);

            AssertBounds(target, HatchBackgroundPlacement.Apply(source, placement));
        }

        [TestMethod]
        public void Center_KeepsSizeAndCentersOnTarget()
        {
            HatchBounds source = new HatchBounds(0, 0, 10, 4);
            HatchBounds current = new HatchBounds(100, 100, 10, 4);
            HatchBounds target = new HatchBounds(0, 0, 20, 20);

            HatchBackgroundSource placement = HatchBackgroundPlacement.Center(HatchTestData.Id(3), source, current, target);
            HatchBounds result = HatchBackgroundPlacement.Apply(source, placement);

            Assert.AreEqual(target.CenterX, result.CenterX, Epsilon);
            Assert.AreEqual(target.CenterY, result.CenterY, Epsilon);
            Assert.AreEqual(current.Width, result.Width, Epsilon);
            Assert.AreEqual(current.Height, result.Height, Epsilon);
        }

        [DataTestMethod]
        // 包围盒有正面积的交叠。
        [DataRow(0.0, 0.0, 10.0, 10.0, 5.0, 5.0, 10.0, 10.0, HatchBoundsRelation.PossiblyOverlapping)]
        // 一个完全包含另一个。
        [DataRow(0.0, 0.0, 20.0, 20.0, 5.0, 5.0, 2.0, 2.0, HatchBoundsRelation.PossiblyOverlapping)]
        // 只在一条边上接触。
        [DataRow(0.0, 0.0, 10.0, 10.0, 10.0, 0.0, 5.0, 5.0, HatchBoundsRelation.NoOverlap)]
        // 只在一个角上接触。
        [DataRow(0.0, 0.0, 10.0, 10.0, 10.0, 10.0, 5.0, 5.0, HatchBoundsRelation.NoOverlap)]
        // 完全分离。
        [DataRow(0.0, 0.0, 10.0, 10.0, 50.0, 50.0, 5.0, 5.0, HatchBoundsRelation.NoOverlap)]
        // 交叠小于容差（0.001 mm），视为接触。
        [DataRow(0.0, 0.0, 10.0, 10.0, 9.9995, 5.0, 5.0, 5.0, HatchBoundsRelation.NoOverlap)]
        public void Relate_OverlapRules(double ax, double ay, double aw, double ah, double bx, double by, double bw, double bh, HatchBoundsRelation expected)
        {
            HatchBounds current = new HatchBounds(ax, ay, aw, ah);
            HatchBounds target = new HatchBounds(bx, by, bw, bh);

            Assert.AreEqual(expected, HatchBackgroundPlacement.Relate(current, target));
        }

        [TestMethod]
        public void Relate_IsSymmetric()
        {
            HatchBounds a = new HatchBounds(0, 0, 10, 10);
            HatchBounds b = new HatchBounds(5, 5, 10, 10);

            Assert.AreEqual(HatchBackgroundPlacement.Relate(a, b), HatchBackgroundPlacement.Relate(b, a));
        }

        private static HatchBackgroundSource Identity()
        {
            return new HatchBackgroundSource(HatchTestData.Id(9));
        }

        private static HatchBackgroundSource WithScale(double scaleX, double scaleY)
        {
            HatchBackgroundSource placement = Identity();
            placement.ScaleX = scaleX;
            placement.ScaleY = scaleY;
            return placement;
        }

        private static void AssertBounds(HatchBounds expected, HatchBounds actual)
        {
            Assert.AreEqual(expected.X, actual.X, Epsilon, "X");
            Assert.AreEqual(expected.Y, actual.Y, Epsilon, "Y");
            Assert.AreEqual(expected.Width, actual.Width, Epsilon, "Width");
            Assert.AreEqual(expected.Height, actual.Height, Epsilon, "Height");
        }
    }
}
