using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 离线图元创建与类型白名单的统一入口。
    /// 明确登记实际可用模型，不通过反射加载未知实现。
    /// </summary>
    public static class ObjectFactory
    {
        #region 字段与属性

        /// <summary>已实现模型的类型列表，顺序用于未来图元工具箱。</summary>
        public static IReadOnlyList<GeometryObjectType> SupportedTypes { get; } =
            Array.AsReadOnly(new[] { GeometryObjectType.Point,
                GeometryObjectType.Rectangle,
                GeometryObjectType.Line,
                GeometryObjectType.Circle,
                GeometryObjectType.Ellipse,
                GeometryObjectType.Polygon,
                GeometryObjectType.Curve,
                GeometryObjectType.Spiral,
                GeometryObjectType.Text,
                GeometryObjectType.Barcode,
                GeometryObjectType.Image });

        #endregion

        #region 公共方法

        /// <summary>创建具有独立 ID 的默认图元。</summary>
        /// <param name="type">已实现的类型。</param>
        /// <returns>独立对象。</returns>
        public static IGeometryObject Create(GeometryObjectType type)
        {
            // 按稳定枚举显式选择构造器；未知类型不可静默退化为点。
            switch (type)
            {
                case GeometryObjectType.Point:
                    return new PointObject();
                case GeometryObjectType.Rectangle:
                    return new RectangleObject();
                case GeometryObjectType.Line:
                    return new LineObject();
                case GeometryObjectType.Circle:
                    return new CircleObject();
                case GeometryObjectType.Ellipse:
                    return new EllipseObject();
                case GeometryObjectType.Polygon:
                    return new PolygonObject();
                case GeometryObjectType.Curve:
                    return new CurveObject();
                case GeometryObjectType.Spiral:
                    return new SpiralObject();
                case GeometryObjectType.Text:
                    return new TextObject();
                case GeometryObjectType.Barcode:
                    return new BarcodeObject();
                case GeometryObjectType.Image:
                    return new ImageObject();
                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        /// <summary>检查具体实例是否为当前已登记且封闭的模型类型。</summary>
        /// <param name="item">待检查对象。</param>
        /// <returns>支持时为 true。</returns>
        public static bool IsSupported(IGeometryObject item)
        {
            // 不仅检查枚举值，避免第三方实现伪装成受支持类型。
            return item is PointObject ||
                item is RectangleObject ||
                item is LineObject ||
                item is CircleObject ||
                item is EllipseObject ||
                item is PolygonObject ||
                item is CurveObject ||
                item is SpiralObject ||
                item is TextObject ||
                item is BarcodeObject ||
                item is ImageObject;
        }

        #endregion
    }
}
