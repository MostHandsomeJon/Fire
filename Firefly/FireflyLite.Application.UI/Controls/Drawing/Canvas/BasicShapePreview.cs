using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 基础图形的私有屏幕显示参数快照。只调用 GDI+ 屏幕图元绘制，
    /// 不输出轮廓点列、路径、采样结果或设备数据。
    /// </summary>
    internal sealed class BasicShapePreview
    {
        #region 字段与属性

        /// <summary>屏幕显示类别。</summary>
        private readonly GeometryObjectType _kind;

        /// <summary>位置或中心；直线时为首端。</summary>
        private readonly double _x, _y;

        /// <summary>矩形宽高、椭圆半轴或直线另一端。</summary>
        private readonly double _a, _b;

        /// <summary>四角百分比，仅供矩形屏幕预览。</summary>
        private readonly double _tl, _tr, _br, _bl;

        /// <summary>椭圆显示角度；完整圆不依赖起始角。</summary>
        private readonly double _rotation, _start, _sweep;

        /// <summary>保守限制 GDI+ 屏幕坐标，超出时交回参考显示。</summary>
        private const double ScreenLimit = 1000000;

        #endregion

        #region 构造函数

        /// <summary>复制标量参数，不保存可修改的对象引用。</summary>
        private BasicShapePreview(GeometryObjectType kind, double x, double y,
            double a = 0, double b = 0, double tl = 0, double tr = 0,
            double br = 0, double bl = 0, double rotation = 0,
            double start = 0, double sweep = 360)
        {
            _kind = kind; _x = x; _y = y; _a = a; _b = b;
            _tl = tl; _tr = tr; _br = br; _bl = bl;
            _rotation = rotation; _start = start; _sweep = sweep;
        }

        #endregion

        #region 公共方法

        /// <summary>复制五类基础对象的屏幕预览参数；其他类别返回空。</summary>
        /// <param name="item">已取得的正式原稿副本。</param>
        /// <returns>私有只读屏幕参数。</returns>
        internal static BasicShapePreview Capture(IGeometryObject item)
        {
            switch (item)
            {
                case PointObject p:
                    return new BasicShapePreview(p.ObjectType, p.X, p.Y);
                case LineObject l:
                    return new BasicShapePreview(l.ObjectType, l.Start.X, l.Start.Y, l.End.X, l.End.Y);
                case RectangleObject r:
                    return new BasicShapePreview(r.ObjectType, r.X, r.Y, r.Width, r.Height,
                        r.TopLeftRoundness, r.TopRightRoundness, r.BottomRightRoundness, r.BottomLeftRoundness);
                case CircleObject c:
                    return new BasicShapePreview(c.ObjectType, c.Center.X, c.Center.Y, c.Radius, c.Radius);
                case EllipseObject e:
                    return new BasicShapePreview(e.ObjectType, e.Center.X, e.Center.Y, e.RadiusX, e.RadiusY,
                        rotation: e.RotationAngle, start: e.StartAngle, sweep: e.SweepAngle);
                default: return null;
            }
        }

        internal bool TryGetLineEndpoints(out PlanarPoint start,out PlanarPoint end)
        {
            start=default(PlanarPoint);end=default(PlanarPoint);
            if(_kind!=GeometryObjectType.Line)return false;
            start=new PlanarPoint(_x,_y);end=new PlanarPoint(_a,_b);return true;
        }

        /// <summary>仅在当前屏幕绘制上下文中显示基础形状。</summary>
        /// <param name="g">调用方持有的屏幕上下文。</param>
        /// <param name="frame">冻结视图。</param>
        /// <param name="pen">显示样式。</param>
        /// <returns>已处理显示时为 true；超出保守屏幕范围时为 false。</returns>
        internal bool TryDraw(Graphics g, CanvasRenderFrame frame, Pen pen)
        {
            var p = frame.ToScreen(_x, _y);
            if (!Safe(p.X) || !Safe(p.Y)) return false;

            // 1、点是固定像素大小的屏幕标记，不表示物理点尺寸。
            if (_kind == GeometryObjectType.Point)
            {
                using (var brush = new SolidBrush(pen.Color))
                    g.FillEllipse(brush, p.X - 3, p.Y - 3, 6, 6);
                frame.RecordBounds(new RectangleF(p.X-3,p.Y-3,6,6));
                return true;
            }

            // 2、直线使用原稿两个端点的屏幕位置。
            if (_kind == GeometryObjectType.Line)
            {
                var q = frame.ToScreen(_a, _b);
                if (!Safe(q.X) || !Safe(q.Y)) return false;
                g.DrawLine(pen, p, q);
                frame.RecordStroke(p,q);
                return true;
            }

            double w = _a * frame.Scale, h = _b * frame.Scale;
            if (!Safe(w) || !Safe(h) || w < 0.25 || h < 0.25 ||
                !Safe(Math.Abs(p.X) + 2 * Math.Max(w, h)) ||
                !Safe(Math.Abs(p.Y) + 2 * Math.Max(w, h))) return false;

            // 3、矩形沿用现有四角预览约定，绘制屏幕圆角。
            if (_kind == GeometryObjectType.Rectangle)
            {
                var bounds=new RectangleF(p.X,p.Y-(float)h,(float)w,(float)h);
                DrawBox(g,pen,bounds);
                frame.RecordBounds(bounds);
                return true;
            }

            // 4、圆与椭圆直接调用原生 GDI+ 图元；开放弧不闭合。
            //    角度采用原生屏幕弧语义，尚未验证与局部参数角完全一致。
            var state = g.Save();
            try
            {
                g.TranslateTransform(p.X, p.Y);
                g.RotateTransform((float)-_rotation);
                var box = new RectangleF((float)-w, (float)-h, (float)(2*w), (float)(2*h));
                using(var path=new GraphicsPath())
                {
                    if(_sweep==360)path.AddEllipse(box);
                    else path.AddArc(box,(float)-_start,(float)-_sweep);
                    g.DrawPath(pen,path);
                    using(var transform=g.Transform)
                    {
                        if(_sweep==360)frame.RecordBounds(path.GetBounds(transform));
                        else frame.RecordStrokePath(path,transform);
                    }
                }
            }
            finally { g.Restore(state); }
            return true;
        }

        #endregion

        #region 私有方法

        /// <summary>仅绘制圆角矩形的屏幕边线与原生圆角图元。</summary>
        private void DrawBox(Graphics g, Pen pen, RectangleF b)
        {
            float half = Math.Min(b.Width, b.Height) / 2f;
            float tl = Radius(half, _tl), tr = Radius(half, _tr);
            float br = Radius(half, _br), bl = Radius(half, _bl);
            g.DrawLine(pen, b.Left + tl, b.Top, b.Right - tr, b.Top);
            g.DrawLine(pen, b.Right, b.Top + tr, b.Right, b.Bottom - br);
            g.DrawLine(pen, b.Right - br, b.Bottom, b.Left + bl, b.Bottom);
            g.DrawLine(pen, b.Left, b.Bottom - bl, b.Left, b.Top + tl);
            Corner(g, pen, b.Left, b.Top, tl, 180);
            Corner(g, pen, b.Right - 2 * tr, b.Top, tr, 270);
            Corner(g, pen, b.Right - 2 * br, b.Bottom - 2 * br, br, 0);
            Corner(g, pen, b.Left, b.Bottom - 2 * bl, bl, 90);
        }

        /// <summary>小于半像素的圆角按直角显示。</summary>
        private static float Radius(float half, double percent)
        {
            float r = half * (float)(percent / 100);
            return r < 0.5f ? 0 : r;
        }

        /// <summary>绘制一个原生屏幕圆角，不生成可复用路径。</summary>
        private static void Corner(Graphics g, Pen pen, float x, float y, float r, float angle)
        {
            if (r > 0) g.DrawArc(pen, x, y, 2*r, 2*r, angle, 90);
        }

        /// <summary>检查屏幕坐标有限且在保守绘制范围内。</summary>
        private static bool Safe(double value) => !double.IsNaN(value) &&
            !double.IsInfinity(value) && Math.Abs(value) <= ScreenLimit;

        #endregion
    }
}
