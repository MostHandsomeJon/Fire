using System;
using System.Drawing;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>扩展图形离线屏幕位图测试，不输出图形点列。</summary>
    [TestClass]
    public sealed class ExtendedShapePreviewTests
    {
        #region 测试方法

        /// <summary>多段曲线的两段均显示，原稿修订不变。</summary>
        [TestMethod]
        public void Curve_MultipleSegments()
        {
            var item = new CurveObject();
            item.SetSegments(new[]
            {
                new BezierSegment(P(-20,0),P(-20,10),P(-10,10),P(-10,0)),
                new BezierSegment(P(-10,0),P(-10,-10),P(0,-10),P(0,0))
            },0);
            var items = new ObjectCollection();
            items.Add(item);
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(bitmap, 85, 83, 3));
                Assert.IsTrue(HasInk(bitmap, 135, 158, 3));
            }
            Assert.AreEqual(1L,items.Revision);
        }

        /// <summary>自定义三角形显示斜边而非包围框。</summary>
        [TestMethod]
        public void Polygon_CustomPreview()
        {
            var items = new ObjectCollection();
            items.Add(new PolygonObject());
            using (var bitmap = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(bitmap,185,95,2));
                Assert.IsFalse(HasInk(bitmap,210,70,2));
            }
        }

        /// <summary>内切和外接参考圆的屏幕显示尺寸不同。</summary>
        [TestMethod]
        public void Polygon_ReferenceCirclePreview()
        {
            var items = new ObjectCollection();
            var item = new PolygonObject();
            item.SetRegular(new RegularPolygonSettings(P(0,0),4,10,PolygonReferenceCircle.Circumcircle,0),0);
            items.Add(item);
            var before = CanvasScene.Capture(items);
            var edit = items.BeginEdit(item.Id);
            ((PolygonObject)edit.Draft).SetRegular(new RegularPolygonSettings(P(0,0),4,10,PolygonReferenceCircle.Incircle,0),0);
            Assert.IsTrue(items.TryApply(edit));
            using (var outer = Render(before))
            using (var inner = Render(CanvasScene.Capture(items)))
            {
                Assert.IsTrue(HasInk(outer,210,120,2));
                Assert.IsFalse(HasInk(outer,231,120,2));
                Assert.IsTrue(HasInk(inner,231,120,2));
                Assert.IsFalse(HasInk(inner,210,120,2));
            }
        }

        /// <summary>螺旋两种类别均显示名义框与示意符号。</summary>
        [TestMethod]
        public void Spiral_SymbolOnly()
        {
            var items = new ObjectCollection();
            var item = new SpiralObject();
            items.Add(item);
            using (var bitmap = Render(CanvasScene.Capture(items)))
                Assert.IsTrue(HasInk(bitmap,172,120,3));
            var edit = items.BeginEdit(item.Id);
            ((SpiralObject)edit.Draft).SetAppearance(P(0,0),0,20,10,8,SpiralShape.Rectangular);
            Assert.IsTrue(items.TryApply(edit));
            using (var bitmap = Render(CanvasScene.Capture(items)))
                Assert.IsTrue(HasInk(bitmap,172,132,3));
        }

        /// <summary>隐藏扩展对象不进入绘制。</summary>
        [TestMethod]
        public void Preview_Hidden()
        {
            var items = new ObjectCollection();
            var item = new PolygonObject();
            item.SetVisible(false);
            items.Add(item);
            using (var bitmap = Render(CanvasScene.Capture(items)))
                Assert.IsFalse(HasInk(bitmap,160,120,4));
        }

        /// <summary>超限曲线不执行逐段绘制，回退参考点。</summary>
        [TestMethod]
        public void Curve_OverLimitFallsBack()
        {
            var segments = new BezierSegment[4097];
            var s = new BezierSegment(P(0,0),P(0,10),P(10,10),P(0,0));
            for (int i=0;i<segments.Length;i++) segments[i]=s;
            var item = new CurveObject();
            item.SetSegments(segments,0);
            var items = new ObjectCollection();
            items.Add(item);
            using (var bitmap = Render(CanvasScene.Capture(items)))
                Assert.IsTrue(HasInk(bitmap,160,120,3));
        }

        #endregion

        #region 私有方法

        /// <summary>构建测试原稿坐标。</summary>
        private static PlanarPoint P(double x,double y) => new PlanarPoint(x,y);

        /// <summary>生成仅供测试的屏幕位图，调用方释放。</summary>
        private static Bitmap Render(CanvasScene scene)
        {
            var bitmap = new Bitmap(320,240);
            try
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.Black);
                    CanvasSceneRenderer.CreateScreenPreview().Draw(g,
                        new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null),SystemFonts.DefaultFont);
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        /// <summary>检查指定屏幕像素附近是否存在非背景颜色。</summary>
        private static bool HasInk(Bitmap bitmap,int x,int y,int radius)
        {
            for (int py=Math.Max(0,y-radius);py<=Math.Min(bitmap.Height-1,y+radius);py++)
                for (int px=Math.Max(0,x-radius);px<=Math.Min(bitmap.Width-1,x+radius);px++)
                    if (bitmap.GetPixel(px,py).ToArgb()!=Color.Black.ToArgb()) return true;
            return false;
        }

        #endregion
    }
}
