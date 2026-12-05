using System;
using FireflyLite.Application.UI.Controls.Hatch;
using FireflyLite.Model.Hatch;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 背景配置面板的编辑状态：可编辑条件、位置尺寸联动、锁定比例、居中、适配、重置、重叠提示。
    /// </summary>
    [TestClass]
    public class HatchBackgroundEditStateTests
    {
        private const double Epsilon = 1e-9;

        [TestMethod]
        public void NoSourceBounds_NothingEditable_RelationUnknown()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), null, Target(), null);

            Assert.IsFalse(state.HasSource);
            Assert.IsFalse(state.CanEditSize);
            Assert.IsFalse(state.CanCenter);
            Assert.IsFalse(state.CanFit);
            Assert.AreEqual(HatchBoundsRelation.Unknown, state.Relation);
            Assert.ThrowsException<InvalidOperationException>(() => { HatchBounds b = state.Current; });
            Assert.ThrowsException<InvalidOperationException>(() => state.SetX(1));
            Assert.ThrowsException<InvalidOperationException>(() => state.Reset());
        }

        [TestMethod]
        public void SourceWithoutTarget_CanEditButCannotCenterOrFit()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), null, null);

            Assert.IsTrue(state.CanEditSize);
            Assert.IsFalse(state.HasTarget);
            Assert.IsFalse(state.CanCenter);
            Assert.IsFalse(state.CanFit);
            Assert.AreEqual(HatchBoundsRelation.Unknown, state.Relation);
        }

        [TestMethod]
        public void ZeroAreaSource_CannotEditSize()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), new HatchBounds(0, 0, 0, 5), Target(), null);

            Assert.IsFalse(state.CanEditSize);
            Assert.ThrowsException<InvalidOperationException>(() => state.SetWidth(3));
        }

        [TestMethod]
        public void InitialState_FollowsGivenPlacement()
        {
            HatchBackgroundSource placement = PlacementFor(1, 2, 2, 0.5, 0.5);

            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), placement);

            AssertBounds(HatchBackgroundPlacement.Apply(Source(), placement), state.Current);
        }

        [TestMethod]
        public void InvalidPlacement_FallsBackToIdentity()
        {
            HatchBackgroundSource broken = new HatchBackgroundSource(HatchTestData.Id(1));
            broken.ScaleX = 0;

            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), null, broken);

            AssertBounds(Source(), state.Current);
            AssertBounds(Source(), Apply(state.Placement));
        }

        [TestMethod]
        public void PlacementIdMismatch_Throws()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                new HatchBackgroundEditState(HatchTestData.Id(1), Source(), null, new HatchBackgroundSource(HatchTestData.Id(2))));
        }

        [TestMethod]
        public void SetX_OnlyMovesX()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.SetX(50);

            Assert.AreEqual(50, state.Current.X, Epsilon);
            Assert.AreEqual(Source().Y, state.Current.Y, Epsilon);
            Assert.AreEqual(Source().Width, state.Current.Width, Epsilon);
            Assert.AreEqual(Source().Height, state.Current.Height, Epsilon);
        }

        [TestMethod]
        public void SetY_OnlyMovesY()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.SetY(-7);

            Assert.AreEqual(Source().X, state.Current.X, Epsilon);
            Assert.AreEqual(-7, state.Current.Y, Epsilon);
        }

        [TestMethod]
        public void SetWidth_WithoutLock_OnlyChangesWidth()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.SetWidth(30);

            Assert.AreEqual(30, state.Current.Width, Epsilon);
            Assert.AreEqual(Source().Height, state.Current.Height, Epsilon);
        }

        [TestMethod]
        public void SetWidth_WithLock_ScalesHeightProportionally()
        {
            // 源 10 x 4，比例 0.4；宽度改为 20，高度应为 8。
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);
            state.LockAspect = true;

            state.SetWidth(20);

            Assert.AreEqual(20, state.Current.Width, Epsilon);
            Assert.AreEqual(8, state.Current.Height, Epsilon);
        }

        [TestMethod]
        public void SetHeight_WithLock_ScalesWidthProportionally()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);
            state.LockAspect = true;

            state.SetHeight(2);

            Assert.AreEqual(5, state.Current.Width, Epsilon);
            Assert.AreEqual(2, state.Current.Height, Epsilon);
        }

        [TestMethod]
        public void LockAspect_KeepsRatioAfterAnotherEdit()
        {
            // 先手动把宽高改成不等比，再锁定：之后的宽度修改按当前比例联动。
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);
            state.SetBounds(0, 0, 10, 10);
            state.LockAspect = true;

            state.SetWidth(4);

            Assert.AreEqual(4, state.Current.Width, Epsilon);
            Assert.AreEqual(4, state.Current.Height, Epsilon);
        }

        [TestMethod]
        public void SetBounds_NonPositiveSize_Throws()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            Assert.ThrowsException<ArgumentException>(() => state.SetBounds(0, 0, 0, 1));
            Assert.ThrowsException<ArgumentException>(() => state.SetWidth(-1));
        }

        [TestMethod]
        public void Center_KeepsSizeAndCentersOnTarget()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);
            state.SetBounds(100, 100, 6, 2);

            state.Center();

            Assert.AreEqual(6, state.Current.Width, Epsilon);
            Assert.AreEqual(2, state.Current.Height, Epsilon);
            Assert.AreEqual(Target().CenterX, state.Current.CenterX, Epsilon);
            Assert.AreEqual(Target().CenterY, state.Current.CenterY, Epsilon);
        }

        [TestMethod]
        public void FitToTarget_MakesBoundsEqualTarget()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.FitToTarget();

            AssertBounds(Target(), state.Current);
            Assert.AreEqual(HatchBoundsRelation.PossiblyOverlapping, state.Relation);
        }

        [TestMethod]
        public void FitToTarget_ZeroAreaTarget_NotAllowed()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), new HatchBounds(0, 0, 0, 5), null);

            Assert.IsFalse(state.CanFit);
            Assert.ThrowsException<InvalidOperationException>(() => state.FitToTarget());
        }

        [TestMethod]
        public void Reset_RestoresOriginalBounds()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);
            state.FitToTarget();

            state.Reset();

            AssertBounds(Source(), state.Current);
            AssertBounds(Source(), Apply(state.Placement));
        }

        [TestMethod]
        public void Relation_NoOverlap_WhenMovedAway()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.SetBounds(500, 500, 10, 4);

            Assert.AreEqual(HatchBoundsRelation.NoOverlap, state.Relation);
        }

        [TestMethod]
        public void Placement_IsCopy_ChangingItDoesNotAffectState()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);
            state.SetX(20);

            HatchBackgroundSource copy = state.Placement;
            copy.OffsetX = 999;

            Assert.AreEqual(20, state.Current.X, Epsilon);
        }

        [TestMethod]
        public void Placement_CarriesSourceId()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(7), Source(), Target(), null);

            Assert.AreEqual(HatchTestData.Id(7), state.Placement.SourceId);
        }

        [TestMethod]
        public void TargetBounds_Exposed()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            Assert.IsTrue(state.TargetBounds.HasValue);
            AssertBounds(Target(), state.TargetBounds.Value);
        }

        /// <summary>
        /// 工程中背景曲线的示例包围盒：左下角 (0, 0)，10 x 4。
        /// </summary>
        private static HatchBounds Source()
        {
            return new HatchBounds(0, 0, 10, 4);
        }

        /// <summary>
        /// 被填充对象的示例包围盒：左下角 (2, 1)，8 x 6，与背景实例有正面积交叠。
        /// </summary>
        private static HatchBounds Target()
        {
            return new HatchBounds(2, 1, 8, 6);
        }

        private static HatchBackgroundSource PlacementFor(int id, double offsetX, double offsetY, double scaleX, double scaleY)
        {
            HatchBackgroundSource placement = new HatchBackgroundSource(HatchTestData.Id(id));
            placement.OffsetX = offsetX;
            placement.OffsetY = offsetY;
            placement.ScaleX = scaleX;
            placement.ScaleY = scaleY;
            return placement;
        }

        private static HatchBounds Apply(HatchBackgroundSource placement)
        {
            return HatchBackgroundPlacement.Apply(Source(), placement);
        }

        private static void AssertBounds(HatchBounds expected, HatchBounds actual)
        {
            Assert.AreEqual(expected.X, actual.X, Epsilon, "X");
            Assert.AreEqual(expected.Y, actual.Y, Epsilon, "Y");
            Assert.AreEqual(expected.Width, actual.Width, Epsilon, "Width");
            Assert.AreEqual(expected.Height, actual.Height, Epsilon, "Height");
        }

        [TestMethod]
        public void LockAspect_AtUpperLimit_PreservesRatio()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), new HatchBounds(0, 0, 10, 1), Target(), null);
            state.LockAspect = true;

            state.SetHeight(1000000);

            Assert.AreEqual(HatchBackgroundEditState.MaxCoordinate / 10, state.Current.Height, Epsilon);
            Assert.AreEqual(HatchBackgroundEditState.MaxCoordinate, state.Current.Width, Epsilon);
        }

        [TestMethod]
        public void LoadFitCenterAndReset_KeepBoundsAndPlacementWithinLimits()
        {
            var source = new HatchBounds(200000, 0, 200000, 10);
            var target = new HatchBounds(300000, 0, 300000, 20);
            var state = new HatchBackgroundEditState(HatchTestData.Id(1), source, target, null);

            Action[] operations = { () => { }, state.Center, state.FitToTarget, state.Reset };
            foreach (Action operation in operations)
            {
                operation();
                Assert.AreEqual(HatchBackgroundEditState.MaxCoordinate, state.Current.X, Epsilon);
                Assert.AreEqual(HatchBackgroundEditState.MaxCoordinate, state.Current.Width, Epsilon);
                AssertBounds(state.Current, HatchBackgroundPlacement.Apply(source, state.Placement));
            }
        }

        [TestMethod]
        public void SetX_OutOfRange_IsClamped()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.SetX(1e9);

            Assert.AreEqual(HatchBackgroundEditState.MaxCoordinate, state.Current.X, Epsilon);
        }

        [TestMethod]
        public void SetWidth_BelowMinSize_IsClampedToMinSize()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            state.SetWidth(0.0000001);

            Assert.AreEqual(HatchBackgroundEditState.MinSize, state.Current.Width, Epsilon);
        }

        [TestMethod]
        public void SetX_NaN_Throws()
        {
            HatchBackgroundEditState state = new HatchBackgroundEditState(HatchTestData.Id(1), Source(), Target(), null);

            Assert.ThrowsException<ArgumentException>(() => state.SetX(double.NaN));
        }
    }
}
