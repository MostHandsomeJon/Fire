using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>同一文字对象的离线造型类型。</summary>
    public enum TextShapeKind
    {
        /// <summary>普通平面文字。</summary>
        Plain = 0,
        /// <summary>圆弧排版文字。</summary>
        Arc = 1,
        /// <summary>沿参考曲线排版的文字，仅预留配置。</summary>
        AlongCurve = 2
    }

    /// <summary>不可变圆弧文字外观配置，不生成轮廓。</summary>
    public sealed class ArcTextSettings
    {
        #region 字段与属性

        /// <summary>对齐参考圆直径，毫米。</summary>
        public double Diameter { get; }

        /// <summary>基准角度，度，规范化至 0（含）到 360（不含）。</summary>
        public double ReferenceAngle { get; }

        /// <summary>可选角度限制；空值表示不限角度。</summary>
        public double? AngleLimit { get; }

        /// <summary>是否反转字符排列次序。</summary>
        public bool ReverseOrder { get; }

        /// <summary>是否反转字符上下朝向。</summary>
        public bool FlipVertical { get; }

        #endregion

        #region 构造函数

        /// <summary>创建合法的圆弧文字设计配置。</summary>
        /// <param name="diameter">正参考圆直径。</param>
        /// <param name="referenceAngle">基准角。</param>
        /// <param name="angleLimit">可选角度限制，范围 (0,360]。</param>
        /// <param name="reverseOrder">是否反转排序。</param>
        /// <param name="flipVertical">是否反转上下朝向。</param>
        public ArcTextSettings(double diameter, double referenceAngle = 0, double? angleLimit = null,
            bool reverseOrder = false, bool flipVertical = false)
        {
            // 1、检查圆直径、角度范围及有限性。
            ObjectCoordinateRules.Check(diameter, nameof(diameter), true);
            double angle = PlanarAngleRules.Normalize(referenceAngle);
            if (angleLimit.HasValue && (double.IsNaN(angleLimit.Value) ||
                double.IsInfinity(angleLimit.Value) || angleLimit.Value <= 0 || angleLimit.Value > 360))
            {
                throw new ArgumentOutOfRangeException(nameof(angleLimit));
            }

            // 2、只记录设计参数，实际排版效果由离线渲染层负责。
            Diameter = diameter;
            ReferenceAngle = angle;
            AngleLimit = angleLimit;
            ReverseOrder = reverseOrder;
            FlipVertical = flipVertical;
        }

        #endregion
    }

    /// <summary>参考曲线文字的预留属性，只保存对象标识，不访问或解析曲线。</summary>
    public sealed class CurveTextSettings
    {
        #region 字段与属性

        /// <summary>参考曲线对象的稳定编号。</summary>
        public Guid ReferenceObjectId { get; }

        /// <summary>是否反转沿参考曲线的视觉排列顺序。</summary>
        public bool ReverseOrder { get; }

        #endregion

        #region 构造函数

        /// <summary>保存非空参考对象标识。</summary>
        /// <param name="referenceObjectId">参考对象 ID。</param>
        /// <param name="reverseOrder">是否反转排列顺序。</param>
        public CurveTextSettings(Guid referenceObjectId, bool reverseOrder = false)
        {
            if (referenceObjectId == Guid.Empty)
            {
                throw new ArgumentException("参考对象编号不能为空。", nameof(referenceObjectId));
            }

            ReferenceObjectId = referenceObjectId;
            ReverseOrder = reverseOrder;
        }

        #endregion
    }

    /// <summary>不可变且互斥的造型配置，避免普通、圆弧、参考曲线模式同时生效。</summary>
    public sealed class TextShapeSettings
    {
        #region 字段与属性

        /// <summary>当前造型。</summary>
        public TextShapeKind Kind { get; }

        /// <summary>仅圆弧模式非空。</summary>
        public ArcTextSettings Arc { get; }

        /// <summary>仅参考曲线模式非空，当前不验证引用是否存在。</summary>
        public CurveTextSettings Curve { get; }

        #endregion

        #region 构造函数

        /// <summary>内部构造，公共工厂保证参数与模式一致。</summary>
        /// <param name="kind">造型类型。</param>
        /// <param name="arc">圆弧配置。</param>
        /// <param name="curve">参考曲线配置。</param>
        private TextShapeSettings(TextShapeKind kind, ArcTextSettings arc, CurveTextSettings curve)
        {
            Kind = kind;
            Arc = arc;
            Curve = curve;
        }

        #endregion

        #region 公共方法

        /// <summary>创建普通文字造型。</summary>
        /// <returns>普通文字配置。</returns>
        public static TextShapeSettings Plain()
        {
            return new TextShapeSettings(TextShapeKind.Plain, null, null);
        }

        /// <summary>创建圆弧文字造型。</summary>
        /// <param name="settings">圆弧属性。</param>
        /// <returns>圆弧造型配置。</returns>
        public static TextShapeSettings ForArc(ArcTextSettings settings)
        {
            return new TextShapeSettings(TextShapeKind.Arc,
                settings ?? throw new ArgumentNullException(nameof(settings)), null);
        }

        /// <summary>创建参考曲线文字预留配置，不执行引用解析。</summary>
        /// <param name="settings">参考曲线属性。</param>
        /// <returns>参考曲线造型配置。</returns>
        public static TextShapeSettings AlongCurve(CurveTextSettings settings)
        {
            return new TextShapeSettings(TextShapeKind.AlongCurve, null,
                settings ?? throw new ArgumentNullException(nameof(settings)));
        }

        #endregion
    }
}
