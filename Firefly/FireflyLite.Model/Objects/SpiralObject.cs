using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>离线螺旋图形的外观类型。</summary>
    public enum SpiralShape
    {
        /// <summary>圆形外观。</summary>
        Circular,
        /// <summary>矩形外观。</summary>
        Rectangular
    }

    /// <summary>
    /// 螺旋图元的基础离线设计数据。只保存中心、外观尺寸及圈数，
    /// 不生成曲线，不包含工艺、设备方向或设备执行语义。
    /// </summary>
    public sealed class SpiralObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>统一对象类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Spiral;

        /// <summary>当前提供中心位置及二维外观尺寸。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.Position | ObjectCapabilities.Size2D;

        /// <summary>中心坐标。</summary>
        public PlanarPoint Center { get; private set; }

        /// <summary>外观宽度，毫米。</summary>
        public double Width { get; private set; }

        /// <summary>外观高度，毫米。</summary>
        public double Height { get; private set; }

        /// <summary>离线外观圈数。</summary>
        public double Turns { get; private set; }

        /// <summary>圆形或矩形外观。</summary>
        public SpiralShape Shape { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认螺旋图形。</summary>
        public SpiralObject() : base("螺旋线")
        {
            SetAppearance(default(PlanarPoint), 0, 10, 10, 3, SpiralShape.Circular);
        }

        #endregion

        #region 公共方法

        /// <summary>整体更新离线外观属性，所有参数通过后才提交。</summary>
        /// <param name="center">中心。</param>
        /// <param name="z">平面高度。</param>
        /// <param name="width">正外观宽度。</param>
        /// <param name="height">正外观高度，圆形时须等于宽度。</param>
        /// <param name="turns">正圈数，不超过 1000。</param>
        /// <param name="shape">外观类型。</param>
        public void SetAppearance(PlanarPoint center, double z, double width, double height,
            double turns, SpiralShape shape)
        {
            // 1、检查输入值及形态约束，不自动拉伸圆形或修正非法尺寸。
            ObjectCoordinateRules.Check(z, nameof(z));
            ObjectCoordinateRules.Check(width, nameof(width), true);
            ObjectCoordinateRules.Check(height, nameof(height), true);
            if (double.IsNaN(turns) || double.IsInfinity(turns) || turns <= 0 || turns > 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(turns));
            }

            if (!Enum.IsDefined(typeof(SpiralShape), shape) ||
                (shape == SpiralShape.Circular && width != height))
            {
                throw new ArgumentException("螺旋外观类型或尺寸不一致。", nameof(shape));
            }

            // 2、完整验证后更新模型数据。
            Center = center;
            Z = z;
            Width = width;
            Height = height;
            Turns = turns;
            Shape = shape;
        }

        #endregion

        #region 保护方法

        /// <summary>复制完整离线外观数据。</summary>
        /// <returns>独立对象。</returns>
        protected override PlanarObject CopyGeometry()
        {
            var copy = new SpiralObject();
            copy.SetAppearance(Center, Z, Width, Height, Turns, Shape);
            return copy;
        }

        #endregion
    }
}
