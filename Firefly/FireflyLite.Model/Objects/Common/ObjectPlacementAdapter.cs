using System;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 离线编辑器的位置、显示尺寸适配器。
    /// 保留各对象原稿表达，所有编辑返回同 ID 独立草稿，不修改传入对象。
    /// 不依赖 UI、渲染器或设备；不计算实际轮廓或输出路径。
    /// </summary>
    public static class ObjectPlacementAdapter
    {
        #region 公共方法

        /// <summary>读取原稿能提供的公共属性，不虚构未知边界。</summary>
        /// <param name="item">已登记对象。</param>
        /// <returns>不可变位置快照。</returns>
        public static PlacementSnapshot Read(IGeometryObject item)
        {
            EnsureSupported(item);
            switch (item)
            {
                case PointObject p:
                    return Box(p, p.X, p.Y, p.Z, 0, 0);
                case RectangleObject r:
                    return Box(r, r.X, r.Y, r.Z, r.Width, r.Height, true);
                case LineObject l:
                    return Box(l, Math.Min(l.Start.X, l.End.X), Math.Min(l.Start.Y, l.End.Y), l.Z,
                        Math.Abs(l.End.X - l.Start.X), Math.Abs(l.End.Y - l.Start.Y));
                case CircleObject c:
                    return Box(c, c.Center.X - c.Radius, c.Center.Y - c.Radius, c.Z,
                        c.Diameter, c.Diameter, true, true);
                case EllipseObject e:
                    // 完整且未旋转的椭圆可读取确定边界；其他情况等待渲染测量。
                    return e.IsClosed && e.RotationAngle == 0
                        ? Box(e, e.Center.X - e.RadiusX, e.Center.Y - e.RadiusY, e.Z,
                            2 * e.RadiusX, 2 * e.RadiusY, true)
                        : Reference(e, e.Center);
                case PolygonObject polygon:
                    if (polygon.IsRegular)
                    {
                        return Reference(polygon, polygon.RegularSettings.Center);
                    }

                    double x = polygon.Vertices.Min(v => v.X);
                    double y = polygon.Vertices.Min(v => v.Y);
                    return Box(polygon, x, y, polygon.Z, polygon.Vertices.Max(v => v.X) - x,
                        polygon.Vertices.Max(v => v.Y) - y);
                case CurveObject curve:
                    return Reference(curve, curve.P0);
                case SpiralObject spiral:
                    return Box(spiral, spiral.Center.X - spiral.Width / 2,
                        spiral.Center.Y - spiral.Height / 2, spiral.Z, spiral.Width, spiral.Height,
                        true, spiral.Shape == SpiralShape.Circular, PlacementBoundsKind.DisplayFrame);
                case TextObject text:
                    return Reference(text, text.Position);
                case BarcodeObject barcode:
                    return Reference(barcode, barcode.Position);
                case ImageObject image:
                    return Box(image, image.Position.X, image.Position.Y, image.Z,
                        image.Display.Width, image.Display.Height, true, false, PlacementBoundsKind.DisplayFrame);
                default:
                    throw new NotSupportedException("未登记的位置适配类型。");
            }
        }

        /// <summary>移动独立草稿，使所选参考点到达目标位置。</summary>
        /// <param name="item">原对象。</param>
        /// <param name="anchorIndex">九宫格索引。</param>
        /// <param name="target">目标二维参考点。</param>
        /// <param name="z">目标编辑平面高度。</param>
        /// <returns>同 ID 的独立移动结果；任何失败均不修改原对象。</returns>
        public static IGeometryObject MoveTo(IGeometryObject item, int anchorIndex, PlanarPoint target, double z)
        {
            // 1、读取当前位置并计算离线编辑位移。
            ObjectCoordinateRules.Check(z, nameof(z));
            PlanarPoint anchor = Read(item).GetAnchor(anchorIndex);
            double dx = target.X - anchor.X;
            double dy = target.Y - anchor.Y;
            IGeometryObject copy = item.CloneForEdit();

            // 2、只修改副本的原始位置字段，保留各对象专属数据结构。
            switch (copy)
            {
                case PointObject p:
                    p.SetPosition(p.X + dx, p.Y + dy, z);
                    break;
                case RectangleObject r:
                    r.SetBounds(r.X + dx, r.Y + dy, z, r.Width, r.Height);
                    break;
                case LineObject l:
                    l.SetEndpoints(Shift(l.Start, dx, dy), Shift(l.End, dx, dy), z);
                    break;
                case CircleObject c:
                    c.SetGeometry(Shift(c.Center, dx, dy), z, c.Radius);
                    break;
                case EllipseObject e:
                    e.SetGeometry(Shift(e.Center, dx, dy), z, e.RadiusX, e.RadiusY);
                    break;
                case PolygonObject polygon:
                    if (polygon.IsRegular)
                    {
                        RegularPolygonSettings old = polygon.RegularSettings;
                        polygon.SetRegular(new RegularPolygonSettings(Shift(old.Center, dx, dy),
                            old.SideCount, old.Radius, old.ReferenceCircle, old.RotationAngle), z);
                    }
                    else
                    {
                        polygon.SetVertices(polygon.Vertices.Select(v => Shift(v, dx, dy)), z);
                    }

                    break;
                case CurveObject curve:
                    curve.SetSegments(curve.Segments.Select(s => new BezierSegment(Shift(s.P0, dx, dy),
                        Shift(s.P1, dx, dy), Shift(s.P2, dx, dy), Shift(s.P3, dx, dy))), z);
                    break;
                case SpiralObject spiral:
                    spiral.SetAppearance(Shift(spiral.Center, dx, dy), z,
                        spiral.Width, spiral.Height, spiral.Turns, spiral.Shape);
                    break;
                case TextObject text:
                    text.SetPosition(Shift(text.Position, dx, dy), z);
                    break;
                case BarcodeObject barcode:
                    barcode.SetPosition(Shift(barcode.Position, dx, dy), z);
                    break;
                case ImageObject image:
                    image.SetPosition(Shift(image.Position, dx, dy), z);
                    break;
                default:
                    throw new NotSupportedException("未登记的位置适配类型。");
            }

            // 3、返回可供编辑会话提交的独立副本。
            return copy;
        }

        /// <summary>调整已支持对象的显示尺寸，保持选定九宫格参考点不动。</summary>
        /// <param name="item">原对象。</param>
        /// <param name="anchorIndex">固定参考点。</param>
        /// <param name="width">目标宽度。</param>
        /// <param name="height">目标高度。</param>
        /// <returns>同 ID 独立草稿；不支持的对象明确拒绝。</returns>
        public static IGeometryObject Resize(IGeometryObject item, int anchorIndex, double width, double height)
        {
            // 1、验证尺寸及支持能力，不将圆隐式转换为椭圆。
            ObjectCoordinateRules.Check(width, nameof(width), true);
            ObjectCoordinateRules.Check(height, nameof(height), true);
            PlacementSnapshot state = Read(item);
            if (!state.CanResize)
            {
                throw new NotSupportedException("当前对象尚不支持公共尺寸编辑。");
            }

            if (state.AspectForced && width != height)
            {
                throw new ArgumentException("该对象要求宽高相等。");
            }

            PlanarPoint anchor = state.GetAnchor(anchorIndex);
            double x = anchor.X - width * (anchorIndex % 3) / 2;
            double y = anchor.Y - height * (2 - anchorIndex / 3) / 2;
            var copy = item.CloneForEdit();

            // 2、直接生成以同一参考点放置的独立草稿；原始对象不变。
            switch (copy)
            {
                case RectangleObject r:
                    r.SetBounds(x, y, r.Z, width, height);
                    break;
                case CircleObject c:
                    c.SetGeometry(new PlanarPoint(x + width / 2, y + height / 2), c.Z, width / 2);
                    break;
                case EllipseObject e:
                    e.SetGeometry(new PlanarPoint(x + width / 2, y + height / 2), e.Z, width / 2, height / 2);
                    break;
                case SpiralObject spiral:
                    spiral.SetAppearance(new PlanarPoint(x + width / 2, y + height / 2), spiral.Z,
                        width, height, spiral.Turns, spiral.Shape);
                    break;
                case ImageObject image:
                    image.SetDisplay(new ImageDisplaySettings(width, height,
                        image.Display.LockAspectRatio, image.Display.Opacity));
                    image.SetPosition(new PlanarPoint(x, y), image.Z);
                    break;
                default:
                    throw new NotSupportedException("当前对象尚不支持公共尺寸编辑。");
            }

            return copy;
        }

        #endregion

        #region 私有方法

        /// <summary>创建由原稿直接定义或名义定义的尺寸快照。</summary>
        /// <param name="item">对象。</param>
        /// <param name="x">左下角 X。</param>
        /// <param name="y">左下角 Y。</param>
        /// <param name="z">平面高度。</param>
        /// <param name="width">宽度。</param>
        /// <param name="height">高度。</param>
        /// <param name="canResize">是否支持调整尺寸。</param>
        /// <param name="forced">是否强制等宽高。</param>
        /// <param name="kind">边界来源。</param>
        /// <returns>位置快照。</returns>
        private static PlacementSnapshot Box(IGeometryObject item, double x, double y, double z,
            double width, double height, bool canResize = false, bool forced = false,
            PlacementBoundsKind kind = PlacementBoundsKind.DefinedBounds)
        {
            return new PlacementSnapshot(item.Id, kind, x, y, z, width, height, canResize, forced);
        }

        /// <summary>生成仅有原稿参考点的快照。</summary>
        /// <param name="item">平面图元。</param>
        /// <param name="point">原稿参考点。</param>
        /// <returns>无已知尺寸的快照。</returns>
        private static PlacementSnapshot Reference(PlanarObject item, PlanarPoint point)
        {
            return new PlacementSnapshot(item.Id, PlacementBoundsKind.ReferenceOnly,
                point.X, point.Y, item.Z, null, null, false, false);
        }

        /// <summary>移动一个离线编辑坐标。</summary>
        /// <param name="point">原坐标。</param>
        /// <param name="dx">横向位移。</param>
        /// <param name="dy">纵向位移。</param>
        /// <returns>新坐标。</returns>
        private static PlanarPoint Shift(PlanarPoint point, double dx, double dy)
        {
            return new PlanarPoint(point.X + dx, point.Y + dy);
        }

        /// <summary>限制为已登记对象。</summary>
        /// <param name="item">待检查对象。</param>
        private static void EnsureSupported(IGeometryObject item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (!ObjectFactory.IsSupported(item))
            {
                throw new ArgumentException("对象类型未登记。", nameof(item));
            }
        }

        #endregion
    }
}
