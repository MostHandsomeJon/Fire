using System;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>独立二维显示变换及预览草稿的离线测试。</summary>
    [TestClass]
    public sealed class DisplayTransformTests
    {
        #region 测试方法

        /// <summary>逆时针旋转，固定参考点不动。</summary>
        [TestMethod]
        public void Rotate_CounterClockwiseAndPivot()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var pivot = new PlanarPoint(2, 3);
            var m = PreviewTransform2D.Rotate(90, pivot);
            Near(pivot, m.Map(pivot));
            Near(new PlanarPoint(2, 4), m.Map(new PlanarPoint(3, 3)));
        }

        /// <summary>先移动后旋转与先旋转后移动结果不同。</summary>
        [TestMethod]
        public void Sequence_OrderMatters()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var p = new PlanarPoint(1, 0);
            var move = PreviewTransform2D.Move(2, 0);
            var rotate = PreviewTransform2D.Rotate(90, default(PlanarPoint));
            Near(new PlanarPoint(0, 3), move.Then(rotate).Map(p));
            Near(new PlanarPoint(2, 1), rotate.Then(move).Map(p));
        }

        /// <summary>百分比缩放围绕指定参考点。</summary>
        [TestMethod]
        public void Scale_PercentAndFixedPivot()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var pivot = new PlanarPoint(5, 6);
            var scale = PreviewTransform2D.Scale(200, 50, pivot);
            Near(pivot, scale.Map(pivot));
            Near(new PlanarPoint(9, 7), scale.Map(new PlanarPoint(7, 8)));
        }

        /// <summary>左右与上下镜像含义独立。</summary>
        [TestMethod]
        public void Mirror_Directions()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var p = new PlanarPoint(3, 4);
            var pivot = new PlanarPoint(1, 2);
            Near(new PlanarPoint(-1, 4), PreviewTransform2D.Mirror(true, pivot).Map(p));
            Near(new PlanarPoint(3, 0), PreviewTransform2D.Mirror(false, pivot).Map(p));
        }

        /// <summary>X 与 Y 倾斜分别修改对应坐标。</summary>
        [TestMethod]
        public void Skew_Directions()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var p = new PlanarPoint(2, 3);
            Near(new PlanarPoint(5, 3), PreviewTransform2D.Skew(true, 45, default(PlanarPoint)).Map(p));
            Near(new PlanarPoint(2, 5), PreviewTransform2D.Skew(false, 45, default(PlanarPoint)).Map(p));
        }

        /// <summary>拒绝非法角度、非正百分比及非有限值。</summary>
        [TestMethod]
        public void Inputs_RejectInvalid()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => PreviewTransform2D.Scale(0, 100, default(PlanarPoint)));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => PreviewTransform2D.Skew(true, 90, default(PlanarPoint)));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => PreviewTransform2D.Rotate(double.NaN, default(PlanarPoint)));
        }

        /// <summary>累计草稿可重置，不修改原对象或旧草稿。</summary>
        [TestMethod]
        public void Draft_ResetAndOriginalIsolation()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var item = new RectangleObject(10, 20, 0, 40, 10);
            var draft = new DisplayTransformDraft(ObjectPlacementAdapter.Read(item));
            var moved = draft.Move(5, 8);
            Near(new PlanarPoint(35, 33), moved.GetPivot(4));
            Near(new PlanarPoint(30, 25), draft.GetPivot(4));
            Near(draft.GetPivot(4), moved.Reset().GetPivot(4));
            Assert.AreEqual(item.Id, moved.ObjectId);
            Assert.AreEqual(10.0, item.X);
        }

        /// <summary>反向旋转后恢复原始框，而非累计外框膨胀。</summary>
        [TestMethod]
        public void Draft_RotationDoesNotInflateBaseline()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var d = new DisplayTransformDraft(ObjectPlacementAdapter.Read(new RectangleObject(0, 0, 0, 40, 10)));
            var pivot = d.GetPivot(4);
            var restored = d.Rotate(45, pivot).Rotate(-45, pivot);
            for (int i = 0; i < 4; i++)
            {
                Near(d.GetFramePoints()[i], restored.GetFramePoints()[i]);
            }
        }

        /// <summary>未测量边界不虚构中心或九宫格。</summary>
        [TestMethod]
        public void Draft_UnknownBoundsAndRelativeCenter()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var draft = new DisplayTransformDraft(ObjectPlacementAdapter.Read(new TextObject()));
            Assert.AreEqual(1, draft.GetFramePoints().Count);
            Assert.IsFalse(draft.HasAnchors);
            Assert.ThrowsException<InvalidOperationException>(() => draft.GetPivot(0));
            Assert.ThrowsException<InvalidOperationException>(() => draft.ResolveRelativeCenter(new PlanarPoint(1, 2)));
            var box = new DisplayTransformDraft(ObjectPlacementAdapter.Read(new RectangleObject(10, 20, 0, 40, 10)));
            Near(new PlanarPoint(32, 22), box.ResolveRelativeCenter(new PlanarPoint(2, -3)));
        }

        /// <summary>圆的非等比及倾斜被拒绝，超界候选不污染草稿。</summary>
        [TestMethod]
        public void Draft_ForcedAspectAndInvalidCandidate()
        {
            // 仅核对参考框坐标和草稿隔离，不访问外部设备。
            var d = new DisplayTransformDraft(ObjectPlacementAdapter.Read(new CircleObject()));
            var center = d.GetPivot(4);
            Assert.ThrowsException<ArgumentException>(() => d.Scale(100, 200, center));
            Assert.ThrowsException<NotSupportedException>(() => d.Skew(true, 10, center));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => d.Move(PointObject.MaxCoordinate, 0));
            Near(center, d.GetPivot(4));
        }

        #endregion

        #region 私有方法

        /// <summary>采用容差比较三角函数计算后的二维坐标。</summary>
        /// <param name="expected">预期坐标。</param>
        /// <param name="actual">实际坐标。</param>
        private static void Near(PlanarPoint expected, PlanarPoint actual)
        {
            Assert.AreEqual(expected.X, actual.X, 1e-8);
            Assert.AreEqual(expected.Y, actual.Y, 1e-8);
        }

        #endregion
    }
}
