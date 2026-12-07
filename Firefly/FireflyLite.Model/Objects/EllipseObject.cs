using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>椭圆的离线编辑模型。中心和半径为唯一数据来源，不重复保存宽高；支持完整椭圆与开放椭圆弧的离线参数。</summary>
    public sealed class EllipseObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Ellipse;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.Position;

        /// <summary>中心坐标。</summary>
        public PlanarPoint Center { get; private set; }

        /// <summary>X 向半轴，毫米。</summary>
        public double RadiusX { get; private set; }

        /// <summary>Y 向半轴，毫米。</summary>
        public double RadiusY { get; private set; }

        /// <summary>椭圆局部 X 轴相对编辑平面 X 轴的旋转角。</summary>
        public double RotationAngle { get; private set; }

        /// <summary>局部参数起始角，度。</summary>
        public double StartAngle { get; private set; }

        /// <summary>局部参数扫掠角，度；360 表示完整闭合椭圆。</summary>
        public double SweepAngle { get; private set; } = 360;

        /// <summary>局部参数终止角，保留跨越零度的含义。</summary>
        public double EndAngle => StartAngle + SweepAngle;

        /// <summary>当前为完整椭圆。</summary>
        public bool IsClosed => SweepAngle == 360;

        #endregion

        #region 构造函数

        /// <summary>创建默认椭圆。</summary>
        public EllipseObject() : this(new PlanarPoint(0, 0), 0, 5, 3)
        {
        }

        /// <summary>创建中心及尺寸明确的椭圆。</summary>
        /// <param name="center">中心。</param>
        /// <param name="z">平面高度。</param>
        /// <param name="radiusX">X 向正半轴。</param>
        /// <param name="radiusY">Y 向正半轴。</param>
        public EllipseObject(PlanarPoint center, double z, double radiusX, double radiusY) : base("椭圆")
        {
            SetGeometry(center, z, radiusX, radiusY);
        }

        #endregion

        #region 公共方法

        /// <summary>原子更新中心、高度及半径；非法输入保留原数据。</summary>
        /// <param name="center">中心。</param>
        /// <param name="z">平面高度。</param>
        /// <param name="radiusX">X 向正半轴。</param>
        /// <param name="radiusY">Y 向正半轴。</param>
        public void SetGeometry(PlanarPoint center, double z, double radiusX, double radiusY)
        {
            // 1、核对高度和正半径；不隐式修正用户输入。
            ObjectCoordinateRules.Check(z, nameof(z));
            ObjectCoordinateRules.Check(radiusX, nameof(radiusX), true);
            ObjectCoordinateRules.Check(radiusY, nameof(radiusY), true);

            // 2、完整验证后提交全部属性。
            Center = center;
            Z = z;
            RadiusX = radiusX;
            RadiusY = radiusY;
        }

        /// <summary>整体设置离线椭圆弧属性，采用局部参数角而非世界极角。</summary>
        /// <param name="rotation">局部轴旋转角，度。</param>
        /// <param name="start">局部参数起点，度。</param>
        /// <param name="sweep">正扫掠角，范围 (0,360]。</param>
        public void SetArc(double rotation, double start, double sweep)
        {
            // 1、先将角度规范化，并区分完整椭圆和零长度弧。
            double normalizedRotation = PlanarAngleRules.Normalize(rotation);
            double normalizedStart = PlanarAngleRules.Normalize(start);
            if (double.IsNaN(sweep) || double.IsInfinity(sweep) || sweep <= 0 || sweep > 360)
            {
                throw new ArgumentOutOfRangeException(nameof(sweep));
            }

            // 2、全部输入合法后提交；不隐式修改中心和半轴。
            RotationAngle = normalizedRotation;
            StartAngle = normalizedStart;
            SweepAngle = sweep;
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            return new EllipseObject(Center, Z, RadiusX, RadiusY)
            {
                RotationAngle = RotationAngle,
                StartAngle = StartAngle,
                SweepAngle = SweepAngle
            };
        }

        #endregion
    }
}
