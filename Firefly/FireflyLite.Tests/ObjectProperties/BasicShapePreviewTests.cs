using System;
using System.Drawing;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>基础图形离线位图预览测试，不读取图形路径或设备数据。</summary>
    [TestClass]
    public sealed class BasicShapePreviewTests
    {
        private static readonly Size ViewSize = new Size(320, 240);

        #region 测试方法

        /// <summary>默认画布分发器对点使用像素标记。</summary>
        [TestMethod]
        public void Point_ShowsAtReference()
        {
            var items = new ObjectCollection();
            items.Add(new PointObject());
            using (var bitmap = Render(CanvasScene.Capture(items)))
                Assert.IsTrue(HasInk(bitmap, 160, 120, 2));
        }

        /// <summary>直线显示沿两个端点，而非包围框边缘。</summary>
        [TestMethod]
        public void Line_ShowsDiagonalNotBox()
        {
            var items = new ObjectCollection();
            items.Add(new LineObject(new PlanarPoint(-10, -10), new PlanarPoint(10, 10), 0));
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(bitmap, 160, 120, 2));
                Assert.IsFalse(HasInk(bitmap, 110, 70, 2));
            }
        }

        /// <summary>独立圆角在屏幕上区分直角与圆角。</summary>
        [TestMethod]
        public void Rectangle_IndependentCornerPreview()
        {
            var items = new ObjectCollection();
            var item = new RectangleObject();
            item.SetRoundness(100, 0, 0, 0);
            items.Add(item);
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsFalse(HasInk(bitmap, 160, 70, 2));
                Assert.IsTrue(HasInk(bitmap, 210, 70, 2));
                Assert.IsTrue(HasInk(bitmap, 210, 120, 2));
            }
        }

        /// <summary>完整圆显示外周而非参考框角或填充中心。</summary>
        [TestMethod]
        public void Circle_OutlinePreview()
        {
            var items = new ObjectCollection();
            items.Add(new CircleObject());
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(bitmap, 185, 120, 2));
                Assert.IsFalse(HasInk(bitmap, 185, 95, 2));
                Assert.IsFalse(HasInk(bitmap, 160, 120, 2));
            }
        }

        /// <summary>完整椭圆与旋转开放弧采用不同显示，不绘制闭合填充。</summary>
        [TestMethod]
        public void Ellipse_FullAndOpenPreview()
        {
            var items = new ObjectCollection();
            var item = new EllipseObject();
            items.Add(item);
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(bitmap, 185, 120, 2));
                Assert.IsTrue(HasInk(bitmap, 160, 105, 2));
                Assert.IsFalse(HasInk(bitmap, 160, 120, 2));
            }
            var edit = items.BeginEdit(item.Id);
            ((EllipseObject)edit.Draft).SetArc(35, 20, 120);
            Assert.IsTrue(items.TryApply(edit));
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(bitmap, 160, 120, 35));
                Assert.IsFalse(HasInk(bitmap, 160, 120, 2));
            }
        }

        /// <summary>旧显示快照不受正式位置修改影响。</summary>
        [TestMethod]
        public void Preview_SnapshotIsolation()
        {
            var items = new ObjectCollection();
            var item = new PointObject();
            items.Add(item);
            var before = CanvasScene.Capture(items);
            var edit = items.BeginEdit(item.Id);
            ((PointObject)edit.Draft).SetPosition(20, 0, 0);
            Assert.IsTrue(items.TryApply(edit));
            using (var oldBitmap = Render(before))
            using (var newBitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(oldBitmap, 160, 120, 2));
                Assert.IsFalse(HasInk(newBitmap, 160, 120, 2));
                Assert.IsTrue(HasInk(newBitmap, 260, 120, 2));
            }
            Assert.AreEqual(2L, items.Revision);
        }

        /// <summary>隐藏对象不绘制；未实现类别保留参考点显示。</summary>
        [TestMethod]
        public void Preview_HiddenAndFallback()
        {
            var items = new ObjectCollection();
            var item = new PointObject(20, 0, 0);
            item.SetVisible(false);
            items.Add(item);
            items.Add(new TextObject());
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsFalse(HasInk(bitmap, 260, 120, 2));
                Assert.IsTrue(HasInk(bitmap, 160, 120, 2));
            }
        }

        #endregion

        #region 私有方法

        /// <summary>创建仅供测试断言的屏幕位图；调用方负责释放。</summary>
        private static Bitmap Render(CanvasScene scene)
        {
            var bitmap = new Bitmap(ViewSize.Width, ViewSize.Height);
            try
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.Black);
                    CanvasSceneRenderer.CreateScreenPreview().Draw(g,
                        new CanvasRenderFrame(scene, new CanvasViewport(), ViewSize, null), SystemFonts.DefaultFont);
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        /// <summary>在指定小范围判断是否存在非背景像素。</summary>
        private static bool HasInk(Bitmap bitmap, int x, int y, int radius)
        {
            for (int py = Math.Max(0, y - radius); py <= Math.Min(bitmap.Height - 1, y + radius); py++)
                for (int px = Math.Max(0, x - radius); px <= Math.Min(bitmap.Width - 1, x + radius); px++)
                    if (bitmap.GetPixel(px, py).ToArgb() != Color.Black.ToArgb()) return true;
            return false;
        }

        #endregion
    }
}
