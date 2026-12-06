using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 扩展图形的私有屏幕显示快照。仅在 GDI+ 绘图调用内使用屏幕坐标，
    /// 不保存或输出派生轮廓、加工轨迹或设备数据。
    /// </summary>
    internal sealed class ExtendedShapePreview
    {
        #region 字段与属性

        /// <summary>限制单对象预览输入量，超限使用参考标记。</summary>
        private const int MaxEntries = 4096;
        /// <summary>限制传递给 GDI+ 的屏幕坐标。</summary>
        private const float ScreenLimit = 1000000;
        /// <summary>连续曲线的私有控制点副本。</summary>
        private readonly BezierSegment[] _segments;
        /// <summary>自定义多边形的私有顶点副本。</summary>
        private readonly PlanarPoint[] _vertices;
        /// <summary>不可变规则多边形参数。</summary>
        private readonly RegularPolygonSettings _regular;
        /// <summary>是否为螺旋外观示意。</summary>
        private readonly bool _spiral;
        /// <summary>螺旋外观类别及圈数标签，不作为路径参数使用。</summary>
        private readonly SpiralShape _shape;
        private readonly double _turns;

        #endregion

        #region 构造函数

        /// <summary>冻结支持的屏幕参数。</summary>
        private ExtendedShapePreview(BezierSegment[] segments = null, PlanarPoint[] vertices = null,
            RegularPolygonSettings regular = null, bool spiral = false, SpiralShape shape = SpiralShape.Circular,
            double turns = 0)
        {
            _segments = segments;
            _vertices = vertices;
            _regular = regular;
            _spiral = spiral;
            _shape = shape;
            _turns = turns;
        }

        #endregion

        #region 公共方法

        /// <summary>捕获支持的对象显示属性；超限或其他类别使用默认参考显示。</summary>
        /// <param name="item">正式原稿副本。</param>
        /// <returns>私有显示快照或空。</returns>
        internal static ExtendedShapePreview Capture(IGeometryObject item)
        {
            switch (item)
            {
                case CurveObject c when c.Segments.Count <= MaxEntries:
                    return new ExtendedShapePreview(segments: c.Segments.ToArray());
                case PolygonObject p when p.IsRegular:
                    return new ExtendedShapePreview(regular: p.RegularSettings);
                case PolygonObject custom when custom.Vertices.Count <= MaxEntries:
                    return new ExtendedShapePreview(vertices: custom.Vertices.ToArray());
                case SpiralObject s:
                    return new ExtendedShapePreview(spiral: true, shape: s.Shape, turns: s.Turns);
                default:
                    return null;
            }
        }

        /// <summary>绘制屏幕预览，失败时由调用方统一参考降级。</summary>
        /// <param name="g">调用方持有的绘图上下文。</param>
        /// <param name="item">当前只读参考对象。</param>
        /// <param name="frame">冻结显示帧。</param>
        /// <param name="pen">当前显示样式。</param>
        /// <param name="font">共享字体。</param>
        /// <returns>已处理显示时为 true。</returns>
        internal bool TryDraw(Graphics g, CanvasReference item, CanvasRenderFrame frame, Pen pen, Font font)
        {
            // 1、所有输入先校验，再调用原生贝塞尔屏幕绘制；不离散曲线。
            if (_segments != null)
            {
                foreach (var s in _segments)
                    if (!Safe(Screen(frame, s.P0)) || !Safe(Screen(frame, s.P1)) ||
                        !Safe(Screen(frame, s.P2)) || !Safe(Screen(frame, s.P3))) return false;
                foreach(var s in _segments)
                using(var path=new GraphicsPath())
                {
                    path.AddBezier(Screen(frame,s.P0),Screen(frame,s.P1),
                        Screen(frame,s.P2),Screen(frame,s.P3));
                    g.DrawPath(pen,path);
                    frame.RecordBounds(path.GetBounds());
                }
                return true;
            }

            // 2、自定义多边形直接显示原稿；规则模式仅创建临时屏幕像素顶点。
            if (_vertices != null || _regular != null)
            {
                PointF[] points;
                if (_vertices != null)
                    points = _vertices.Select(p => Screen(frame, p)).ToArray();
                else
                {
                    var center = Screen(frame, _regular.Center);
                    double radius = _regular.Radius * frame.Scale;
                    if (_regular.ReferenceCircle == PolygonReferenceCircle.Incircle)
                        radius /= Math.Cos(Math.PI / _regular.SideCount);
                    if (!Safe(center) || radius > ScreenLimit || radius < 0.25) return false;
                    points = new PointF[_regular.SideCount];
                    for (int i = 0; i < points.Length; i++)
                    {
                        double angle = _regular.RotationAngle * Math.PI / 180 + 2 * Math.PI * i / points.Length;
                        points[i] = new PointF((float)(center.X + radius * Math.Cos(angle)),
                            (float)(center.Y - radius * Math.Sin(angle)));
                    }
                }
                if (points.Any(p => !Safe(p))) return false;
                g.DrawPolygon(pen, points);
                frame.RecordBounds(RectangleF.FromLTRB(points.Min(p=>p.X),points.Min(p=>p.Y),points.Max(p=>p.X),points.Max(p=>p.Y)));
                return true;
            }

            // 3、螺旋采用固定屏幕图标及圈数标签，不生成实际螺旋几何。
            if (_spiral)
            {
                var box = frame.GetReferenceFrame(item);
                if (!Safe(new PointF(box.Left, box.Top)) ||
                    !Safe(new PointF(box.Right, box.Bottom))) return false;
                if (box.Width < 12 || box.Height < 12) return false;
                DrawSpiralSymbol(g, box, pen, font);
                frame.RecordBounds(box);
                return true;
            }
            return false;
        }

        #endregion

        #region 私有方法

        /// <summary>绘制名义显示框、固定类别符号与圈数文字；不是实际螺旋线。</summary>
        private void DrawSpiralSymbol(Graphics g, RectangleF box, Pen pen, Font font)
        {
            using (var dotted = new Pen(pen.Color) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
                g.DrawRectangle(dotted, box.X, box.Y, box.Width, box.Height);
            float x = box.X + box.Width / 2, y = box.Y + box.Height / 2;
            float r = Math.Min(12, Math.Min(box.Width, box.Height) / 3);
            if (_shape == SpiralShape.Circular)
            {
                g.DrawArc(pen, x-r, y-r, 2*r, 2*r, 15, 305);
                g.DrawArc(pen, x-r/2, y-r/2, r, r, 195, 295);
            }
            else
            {
                g.DrawRectangle(pen, x-r, y-r, 2*r, 2*r);
                g.DrawRectangle(pen, x-r/2, y-r/2, r, r);
            }
            using (var ink = new SolidBrush(pen.Color))
                g.DrawString((_shape == SpiralShape.Circular ? "圆形" : "矩形") + "螺旋示意 / " +
                    _turns.ToString("G6", CultureInfo.CurrentCulture) + " 圈", font, ink, box.Left+3, box.Top+3);
        }

        /// <summary>转换为当前显示帧中的屏幕像素。</summary>
        private static PointF Screen(CanvasRenderFrame frame, PlanarPoint p) => frame.ToScreen(p.X, p.Y);

        /// <summary>拒绝过大及非有限的屏幕位置。</summary>
        private static bool Safe(PointF p) => !float.IsNaN(p.X) && !float.IsNaN(p.Y) &&
            Math.Abs(p.X) <= ScreenLimit && Math.Abs(p.Y) <= ScreenLimit;

        #endregion
    }
}
