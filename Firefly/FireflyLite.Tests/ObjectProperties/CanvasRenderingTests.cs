using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线屏幕显示帧及渲染分发契约测试。</summary>
    [TestClass]
    public sealed class CanvasRenderingTests
    {
        private static readonly Size ViewSize = new Size(320, 240);

        #region 测试方法

        /// <summary>显示帧冻结视图和选择，不受后续平移、缩放影响。</summary>
        [TestMethod]
        public void DisplayFrame_RecordsOnlyRenderedVisibleObjects()
        {
            var items=new ObjectCollection();
            var point=new PointObject();
            items.Add(point);
            var scene=CanvasScene.Capture(items);
            var view=new CanvasViewport();
            using(var bitmap=new Bitmap(200,200))
            using(var graphics=Graphics.FromImage(bitmap))
            {
                var frame=new CanvasRenderFrame(scene,view,bitmap.Size,null);
                Assert.IsFalse(frame.TryGetDisplayBounds(point.Id,out var bounds));
                CanvasSceneRenderer.CreateScreenPreview().Draw(graphics,frame,SystemFonts.DefaultFont);
                Assert.IsTrue(frame.TryGetDisplayBounds(point.Id,out bounds));
                Assert.AreEqual(6f,bounds.Width);
                Assert.AreEqual(6f,bounds.Height);
                Assert.AreEqual(point.Id,frame.HitTestDisplay(new PointF(bounds.X+3,bounds.Y+3)).Value);
                Assert.IsNull(frame.HitTestDisplay(new PointF(0,0)));
                Assert.AreEqual(1L,items.Revision);
            }
        }

        [TestMethod]
        public void DisplayFrame_DiagonalLineRejectsEmptyCorner()
        {
            var items=new ObjectCollection();
            var line=new LineObject(new PlanarPoint(0,0),new PlanarPoint(10,10),0);
            items.Add(line);
            var view=new CanvasViewport();
            var scene=CanvasScene.Capture(items);
            using(var bitmap=new Bitmap(200,200))
            using(var g=Graphics.FromImage(bitmap))
            {
                var frame=new CanvasRenderFrame(scene,view,bitmap.Size,null);
                CanvasSceneRenderer.CreateScreenPreview().Draw(g,frame,SystemFonts.DefaultFont);
                Assert.IsTrue(frame.TryGetDisplayBounds(line.Id,out var box));
                Assert.AreEqual(50f,box.Width);
                Assert.AreEqual(50f,box.Height);
                Assert.AreEqual(line.Id,frame.HitTestDisplay(new PointF(125,75)).Value);
                Assert.IsNull(frame.HitTestDisplay(new PointF(105,55)));
            }
        }

        [TestMethod]
        public void DisplayFrame_OverlappingObjectsUseReverseOrderAndIgnoreHidden()
        {
            var items=new ObjectCollection();
            var a=new PointObject();
            var b=new PointObject();
            var hidden=new PointObject();hidden.SetVisible(false);
            items.Add(a);items.Add(b);items.Add(hidden);
            using(var bitmap=new Bitmap(200,200))
            using(var g=Graphics.FromImage(bitmap))
            {
                var frame=new CanvasRenderFrame(CanvasScene.Capture(items),new CanvasViewport(),bitmap.Size,null);
                CanvasSceneRenderer.CreateScreenPreview().Draw(g,frame,SystemFonts.DefaultFont);
                Assert.IsFalse(frame.TryGetDisplayBounds(hidden.Id,out var ignored));
                Assert.AreEqual(b.Id,frame.HitTestDisplay(new PointF(100,100)).Value);
            }
        }

        [TestMethod]
        public void DisplayFrame_ClosedCircleRejectsOutsideCornerAndKeepsInterior()
        {
            var items=new ObjectCollection();
            var circle=new CircleObject(new PlanarPoint(0,0),0,10);
            items.Add(circle);
            using(var bitmap=new Bitmap(200,200))
            using(var g=Graphics.FromImage(bitmap))
            {
                var frame=new CanvasRenderFrame(CanvasScene.Capture(items),new CanvasViewport(),bitmap.Size,null);
                CanvasSceneRenderer.CreateScreenPreview().Draw(g,frame,SystemFonts.DefaultFont);
                Assert.AreEqual(circle.Id,frame.HitTestDisplay(new PointF(100,100)).Value);
                Assert.AreEqual(circle.Id,frame.HitTestDisplay(new PointF(150,100)).Value);
                Assert.IsNull(frame.HitTestDisplay(new PointF(53,53)));
                Assert.IsNull(frame.HitTestDisplay(new PointF(-1,100)));
                Assert.IsTrue(frame.TryGetDisplayBounds(circle.Id,out var box));
                Assert.AreEqual(100f,box.Width,0.6f);
            }
        }

        [TestMethod]
        public void ReferenceMarker_UsesVisibleCrossBounds()
        {
            var items=new ObjectCollection();
            var point=new PointObject();items.Add(point);
            using(var bitmap=new Bitmap(200,200))
            using(var g=Graphics.FromImage(bitmap))
            {
                var frame=new CanvasRenderFrame(CanvasScene.Capture(items),new CanvasViewport(),bitmap.Size,null);
                new CanvasSceneRenderer().Draw(g,frame,SystemFonts.DefaultFont);
                Assert.IsTrue(frame.TryGetDisplayBounds(point.Id,out var box));
                Assert.AreEqual(10f,box.Width);
                Assert.AreEqual(point.Id,frame.HitTestDisplay(new PointF(110,100)).Value);
            }
        }

        [TestMethod]
        public void Frame_FreezesView()
        {
            var items = new ObjectCollection();
            var item = new RectangleObject();
            items.Add(item);
            var scene = CanvasScene.Capture(items);
            var view = new CanvasViewport();
            var frame = new CanvasRenderFrame(scene, view, ViewSize, item.Id);
            var first = frame.GetReferenceFrame(scene.Items[0]);
            view.Pan(20, 30);
            view.Zoom(2, new PointF(100, 100), ViewSize);
            Assert.AreEqual(first, frame.GetReferenceFrame(scene.Items[0]));
            Assert.AreEqual(5.0, frame.Scale);
            Assert.IsTrue(frame.IsSelected(scene.Items[0]));
            Assert.AreEqual(1L, items.Revision);
        }

        /// <summary>非法帧尺寸或缺少场景及视图时拒绝构建。</summary>
        [TestMethod]
        public void Frame_RejectsInvalidInput()
        {
            var scene = CanvasScene.Capture(new ObjectCollection());
            var view = new CanvasViewport();
            Assert.ThrowsException<ArgumentNullException>(() => new CanvasRenderFrame(null, view, ViewSize, null));
            Assert.ThrowsException<ArgumentNullException>(() => new CanvasRenderFrame(scene, null, ViewSize, null));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new CanvasRenderFrame(scene, view, Size.Empty, null));
        }

        /// <summary>类型映射复制且拒绝重复、未知类型及空实现。</summary>
        [TestMethod]
        public void Registry_ValidatesAndCopies()
        {
            var recorder = new Recorder();
            var entry = Pair(GeometryObjectType.Point, recorder);
            Assert.ThrowsException<ArgumentException>(() => new CanvasSceneRenderer(new[] { entry, entry }));
            Assert.ThrowsException<ArgumentException>(() => new CanvasSceneRenderer(new[] { Pair((GeometryObjectType)999, recorder) }));
            Assert.ThrowsException<ArgumentException>(() => new CanvasSceneRenderer(new[] { Pair(GeometryObjectType.Point, null) }));
            var entries = new List<KeyValuePair<GeometryObjectType, ICanvasItemRenderer>> { entry };
            var renderer = new CanvasSceneRenderer(entries);
            entries.Clear();
            var items = new ObjectCollection();
            items.Add(new PointObject());
            using (var bitmap = new Bitmap(ViewSize.Width, ViewSize.Height))
            using (var g = Graphics.FromImage(bitmap))
                renderer.Draw(g, Frame(items), SystemFonts.DefaultFont);
            Assert.AreEqual(1, recorder.Ids.Count);
        }

        /// <summary>按正式显示顺序分发，不将隐藏对象交给渲染器。</summary>
        [TestMethod]
        public void Renderer_VisibleOrder()
        {
            var items = new ObjectCollection();
            var a = new PointObject();
            var b = new RectangleObject();
            var c = new PointObject();
            c.SetVisible(false);
            items.Add(a);
            items.Add(b);
            items.Add(c);
            var recorder = new Recorder();
            var renderer = new CanvasSceneRenderer(new[] {
                Pair(GeometryObjectType.Point, recorder), Pair(GeometryObjectType.Rectangle, recorder) });
            using (var bitmap = new Bitmap(ViewSize.Width, ViewSize.Height))
            using (var g = Graphics.FromImage(bitmap))
            {
                renderer.Draw(g, Frame(items), SystemFonts.DefaultFont);
                CollectionAssert.AreEqual(new[] { a.Id, b.Id }, recorder.Ids);
                recorder.Ids.Clear();
                items.Move(b.Id, 0);
                renderer.Draw(g, Frame(items), SystemFonts.DefaultFont);
                CollectionAssert.AreEqual(new[] { b.Id, a.Id }, recorder.Ids);
            }
        }

        /// <summary>未登记类型仍能使用参考显示，绘制不改变正式原稿修订。</summary>
        [TestMethod]
        public void Renderer_DefaultFallback()
        {
            var items = new ObjectCollection();
            var item = new PointObject();
            items.Add(item);
            var frame = new CanvasRenderFrame(CanvasScene.Capture(items), new CanvasViewport(), ViewSize, item.Id);
            using (var bitmap = new Bitmap(ViewSize.Width, ViewSize.Height))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Black);
                new CanvasSceneRenderer().Draw(g, frame, SystemFonts.DefaultFont);
                var p = frame.GetReferenceFrame(frame.Scene.Items[0]);
                Assert.AreNotEqual(Color.Black.ToArgb(), bitmap.GetPixel((int)p.X, (int)p.Y).ToArgb());
            }
            Assert.AreEqual(1L, items.Revision);
        }

        /// <summary>每个渲染器的平移和抗锯齿设置不会泄漏至后续对象。</summary>
        [TestMethod]
        public void Renderer_IsolatesGraphicsState()
        {
            var items = new ObjectCollection();
            items.Add(new PointObject());
            items.Add(new PointObject());
            var recorder = new Recorder { ChangeState = true };
            var renderer = new CanvasSceneRenderer(new[] { Pair(GeometryObjectType.Point, recorder) });
            using (var bitmap = new Bitmap(ViewSize.Width, ViewSize.Height))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.None;
                renderer.Draw(g, Frame(items), SystemFonts.DefaultFont);
                CollectionAssert.AreEqual(new[] { 0f, 0f }, recorder.Offsets);
                using (var transform = g.Transform)
                    Assert.AreEqual(0f, transform.OffsetX);
                Assert.AreEqual(SmoothingMode.None, g.SmoothingMode);
            }
        }

        /// <summary>绘制异常向调用方传播，仍恢复 Graphics 状态。</summary>
        [TestMethod]
        public void Renderer_RestoresStateOnFailure()
        {
            var items = new ObjectCollection();
            items.Add(new PointObject());
            var recorder = new Recorder { ChangeState = true, Fail = true };
            var renderer = new CanvasSceneRenderer(new[] { Pair(GeometryObjectType.Point, recorder) });
            using (var bitmap = new Bitmap(ViewSize.Width, ViewSize.Height))
            using (var g = Graphics.FromImage(bitmap))
            {
                Assert.ThrowsException<InvalidOperationException>(() => renderer.Draw(g, Frame(items), SystemFonts.DefaultFont));
                using (var transform = g.Transform)
                    Assert.AreEqual(0f, transform.OffsetX);
            }
        }

        #endregion

        #region 私有辅助

        /// <summary>构造只读屏幕测试帧。</summary>
        private static CanvasRenderFrame Frame(ObjectCollection items) =>
            new CanvasRenderFrame(CanvasScene.Capture(items), new CanvasViewport(), ViewSize, null);

        /// <summary>建立单个类型渲染器登记项。</summary>
        private static KeyValuePair<GeometryObjectType, ICanvasItemRenderer> Pair(
            GeometryObjectType type, ICanvasItemRenderer renderer) =>
            new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(type, renderer);

        /// <summary>测试替身仅记录显示分发并修改局部绘图状态。</summary>
        private sealed class Recorder : ICanvasItemRenderer
        {
            public readonly List<Guid> Ids = new List<Guid>();
            public readonly List<float> Offsets = new List<float>();
            public bool ChangeState;
            public bool Fail;

            public void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font)
            {
                Ids.Add(item.Id);
                using (var transform = graphics.Transform) Offsets.Add(transform.OffsetX);
                if (ChangeState)
                {
                    graphics.TranslateTransform(17, 0);
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                }
                if (Fail) throw new InvalidOperationException("测试绘制异常");
            }
        }

        #endregion
    }
}
