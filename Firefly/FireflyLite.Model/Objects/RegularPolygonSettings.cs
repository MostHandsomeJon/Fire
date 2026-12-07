using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>规则多边形参考圆的语义。</summary>
    public enum PolygonReferenceCircle
    {
        /// <summary>外接圆，顶点位于参考圆上。</summary>
        Circumcircle,
        /// <summary>内切圆，边与参考圆相切。</summary>
        Incircle
    }

    /// <summary>不可变规则多边形的离线设计参数，不重复保存自定义顶点。</summary>
    public sealed class RegularPolygonSettings
    {
        #region 字段与属性

        /// <summary>多边形中心。</summary>
        public PlanarPoint Center { get; }

        /// <summary>边数，至少三边；上限用于限制界面输入资源。</summary>
        public int SideCount { get; }

        /// <summary>参考圆半径，毫米。</summary>
        public double Radius { get; }

        /// <summary>内切或外接参考圆。</summary>
        public PolygonReferenceCircle ReferenceCircle { get; }

        /// <summary>第一顶点参考角，度。</summary>
        public double RotationAngle { get; }

        #endregion

        #region 构造函数

        /// <summary>创建完整且不可变的规则多边形参数。</summary>
        /// <param name="center">中心。</param>
        /// <param name="sideCount">边数，3 至 1024。</param>
        /// <param name="radius">正参考半径。</param>
        /// <param name="referenceCircle">参考圆语义。</param>
        /// <param name="rotationAngle">第一顶点参考角。</param>
        public RegularPolygonSettings(PlanarPoint center, int sideCount, double radius,
            PolygonReferenceCircle referenceCircle, double rotationAngle)
        {
            // 先验证数值与枚举，避免未定义的模式进入正式文档。
            if (sideCount < 3 || sideCount > 1024)
            {
                throw new ArgumentOutOfRangeException(nameof(sideCount));
            }

            if (!Enum.IsDefined(typeof(PolygonReferenceCircle), referenceCircle))
            {
                throw new ArgumentOutOfRangeException(nameof(referenceCircle));
            }

            ObjectCoordinateRules.Check(radius, nameof(radius), true);
            RotationAngle = PlanarAngleRules.Normalize(rotationAngle);
            Center = center;
            SideCount = sideCount;
            Radius = radius;
            ReferenceCircle = referenceCircle;
        }

        #endregion
    }
}
