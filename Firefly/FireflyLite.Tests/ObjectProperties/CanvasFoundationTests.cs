using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线二维参考显示、坐标及宿主选择契约测试。</summary>
    [TestClass]
    public sealed class CanvasFoundationTests
    {
        private static readonly Size ViewSize = new Size(800, 600);

        #region 测试方法

        /// <summary>世界 Y 向上，屏幕 Y 向下，正反转换一致。</summary>
        [TestMethod]
        public void Viewport_CoordinatesRoundTrip()
        {
            var view = new CanvasViewport();
            view.Set(10, 20, 4);
            var screen = view.ToScreen(13, 25, ViewSize);
            Assert.AreEqual(412f, screen.X);
            Assert.AreEqual(280f, screen.Y);
            view.ToWorld(screen, ViewSize, out double x, out double y);
            Assert.AreEqual(13.0, x, 1e-9);
            Assert.AreEqual(25.0, y, 1e-9);
        }

        /// <summary>围绕光标缩放不改变光标下的世界坐标，缩放有界。</summary>
        [TestMethod]
        public void Viewport_ZoomKeepsPivot()
        {
            var view = new CanvasViewport();
            var pivot = new PointF(123, 456);
            view.ToWorld(pivot, ViewSize, out double x, out double y);
            view.Zoom(2.5, pivot, ViewSize);
            view.ToWorld(pivot, ViewSize, out double a, out double b);
            Assert.AreEqual(x, a, 1e-9);
            Assert.AreEqual(y, b, 1e-9);
            view.Zoom(1e6, pivot, ViewSize);
            Assert.AreEqual(CanvasViewport.MaximumScale, view.Scale);
            view.Zoom(1e-12, pivot, ViewSize);
            Assert.AreEqual(CanvasViewport.MinimumScale, view.Scale);
        }

        /// <summary>平移与鼠标同向，非法视图输入不破坏已知状态。</summary>
        [TestMethod]
        public void Viewport_PanAndReject()
        {
            var view = new CanvasViewport();
            view.Pan(40, -20);
            var p = view.ToScreen(0, 0, ViewSize);
            Assert.AreEqual(440f, p.X);
            Assert.AreEqual(280f, p.Y);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => view.Set(0, double.NaN, 5));
            Assert.AreEqual(-8.0, view.CenterX);
            Assert.AreEqual(-4.0, view.CenterY);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => view.Zoom(0, p, ViewSize));
            Assert.AreEqual(5.0, view.Scale);
        }

        /// <summary>适配已知范围和单点，网格间距随缩放变化。</summary>
        [TestMethod]
        public void Viewport_FitAndGrid()
        {
            var view = new CanvasViewport();
            view.Fit(-40, -20, 40, 20, ViewSize);
            Assert.AreEqual(9.0, view.Scale, 1e-9);
            Assert.AreEqual(0.0, view.CenterX);
            Assert.IsTrue(view.GridStep() * view.Scale >= 65);
            view.Fit(15, 25, 15, 25, ViewSize);
            Assert.AreEqual(15.0, view.CenterX);
            Assert.AreEqual(25.0, view.CenterY);
            Assert.AreEqual(5.0, view.Scale);
        }

        /// <summary>重叠参考框按反向列表顺序命中；隐藏对象不命中。</summary>
        [TestMethod]
        public void Scene_HitOrderAndVisibility()
        {
            var items = new ObjectCollection();
            var a = new RectangleObject();
            var b = new RectangleObject();
            items.Add(a);
            items.Add(b);
            var view = new CanvasViewport();
            var scene = CanvasScene.Capture(items);
            var frame = scene.Items[0].ScreenFrame(view, ViewSize);
            var p = new PointF(frame.Left + frame.Width / 2, frame.Top + frame.Height / 2);
            Assert.AreEqual(b.Id, scene.HitTest(view, ViewSize, p).Value);
            items.Move(a.Id, 1);
            Assert.AreEqual(a.Id, CanvasScene.Capture(items).HitTest(view, ViewSize, p).Value);
            var edit = items.BeginEdit(a.Id);
            edit.Draft.SetVisible(false);
            Assert.IsTrue(items.TryApply(edit));
            Assert.AreEqual(b.Id, CanvasScene.Capture(items).HitTest(view, ViewSize, p).Value);
            Assert.AreEqual(b.Id, scene.HitTest(view, ViewSize, p).Value);
            Assert.IsNull(CanvasScene.Capture(items).HitTest(view, ViewSize, new PointF(0, 0)));
        }

        /// <summary>未知文字边界使用参考点，名义图片框保持独立语义。</summary>
        [TestMethod]
        public void Scene_ReferenceAndDisplayFrame()
        {
            var items = new ObjectCollection();
            var text = new TextObject();
            var image = new ImageObject();
            items.Add(text);
            items.Add(image);
            var scene = CanvasScene.Capture(items);
            Assert.AreEqual(PlacementBoundsKind.ReferenceOnly, scene.Items[0].Placement.BoundsKind);
            Assert.IsNull(scene.Items[0].Placement.Width);
            Assert.AreEqual(PlacementBoundsKind.DisplayFrame, scene.Items[1].Placement.BoundsKind);
            var frame = scene.Items[0].ScreenFrame(new CanvasViewport(), ViewSize);
            Assert.AreEqual(0f, frame.Width);
            Assert.AreEqual(0f, frame.Height);
            Assert.IsTrue(scene.FitVisible(new CanvasViewport(), ViewSize));
            var empty = CanvasScene.Capture(new ObjectCollection());
            Assert.IsFalse(empty.FitVisible(new CanvasViewport(), ViewSize));
        }

        /// <summary>三处选择一致，非法或未提交草稿拦截画布选择。</summary>
        [TestMethod]
        public void Bridge_SelectionAndPending()
        {
            using (var list = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var canvas = new DrawingCanvasControl())
            using (var objects = new ObjectListCoordinator(new ObjectCollection(), list, panel))
            using (var bridge = new CanvasSelectionCoordinator(canvas, objects))
            {
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var a = objects.SelectedId.Value;
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Point));
                var b = objects.SelectedId.Value;
                Assert.AreEqual(b, canvas.SelectedId.Value);
                panel.ObjectName = "草稿";
                Request(canvas, a);
                Assert.AreEqual(b, canvas.SelectedId.Value);
                Assert.AreEqual(b, list.SelectedId.Value);
                Assert.AreEqual("草稿", panel.ObjectName);
                Assert.IsTrue(objects.TrySelect(a, true));
                Request(canvas, null);
                Assert.IsNull(canvas.SelectedId);
                Assert.IsNull(list.SelectedId);
                Assert.IsNull(objects.Properties.ObjectId);
            }
        }

        /// <summary>正式属性提交、列表排序及外部显式刷新更新画布快照。</summary>
        [TestMethod]
        public void Bridge_RefreshRevisions()
        {
            var items = new ObjectCollection();
            using (var list = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var canvas = new DrawingCanvasControl())
            using (var objects = new ObjectListCoordinator(items, list, panel))
            using (var bridge = new CanvasSelectionCoordinator(canvas, objects))
            {
                Assert.AreEqual(0L, canvas.SceneRevision.Value);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                panel.ObjectName = "新名称";
                objects.Properties.GetType().GetMethod("OnBasicApply", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(objects.Properties, new object[] { null, EventArgs.Empty });
                Assert.AreEqual(items.Revision, canvas.SceneRevision.Value);
                items.Add(new PointObject());
                Assert.AreNotEqual(items.Revision, canvas.SceneRevision.Value);
                Assert.IsTrue(objects.TryRefresh());
                Assert.AreEqual(items.Revision, canvas.SceneRevision.Value);
                Assert.IsTrue(objects.TryMove(1));
                Assert.AreEqual(items.Revision, canvas.SceneRevision.Value);
                Assert.AreEqual(2, objects.CaptureCanvasScene().Items.Count);
            }
        }

        /// <summary>画布独占协调器，列表协调器先释放后不再持有连接。</summary>
        [TestMethod]
        public void Bridge_ExclusiveAndLifetime()
        {
            using (var list = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var canvas = new DrawingCanvasControl())
            using (var objects = new ObjectListCoordinator(new ObjectCollection(), list, panel))
            using (var bridge = new CanvasSelectionCoordinator(canvas, objects))
            {
                Assert.ThrowsException<InvalidOperationException>(() => new CanvasSelectionCoordinator(canvas, objects));
                objects.Dispose();
                Request(canvas, null);
                bridge.Dispose();
                using (var next = new ObjectListCoordinator(new ObjectCollection(), list, panel))
                using (var nextBridge = new CanvasSelectionCoordinator(canvas, next))
                    Assert.IsTrue(next.TryAdd(GeometryObjectType.Point));
            }
        }

        #endregion

        /// <summary>模拟画布选择意图；不替代实际鼠标消息循环测试。</summary>
        private static void Request(DrawingCanvasControl canvas, Guid? id) =>
            canvas.GetType().GetMethod("RequestSelection", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(canvas, new object[] { id });
    }
}
