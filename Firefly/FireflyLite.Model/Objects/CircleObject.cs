using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>圆的离线编辑模型。中心和半径为唯一数据来源，不重复保存宽高；起始角仅描述离线图形参数。</summary>
    public sealed class CircleObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Circle;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.Position;

        /// <summary>中心坐标。</summary>
        public PlanarPoint Center { get; private set; }

        /// <summary>圆半径，毫米。</summary>
        public double Radius { get; private set; }

        /// <summary>由半径计算的直径，不重复存储。</summary>
        public double Diameter => Radius * 2;

        /// <summary>圆的参考起始角，度，逆时针为正。</summary>
        public double StartAngle { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认圆。</summary>
        public CircleObject() : this(new PlanarPoint(0, 0), 0, 5)
        {
        }

        /// <summary>创建中心及尺寸明确的圆。</summary>
        /// <param name="center">中心。</param>
        /// <param name="z">平面高度。</param>
        /// <param name="radius">正半径。</param>
        public CircleObject(PlanarPoint center, double z, double radius) : base("圆")
        {
            SetGeometry(center, z, radius);
        }

        #endregion

        #region 公共方法

        /// <summary>原子更新中心、高度及半径；非法输入保留原数据。</summary>
        /// <param name="center">中心。</param>
        /// <param name="z">平面高度。</param>
        /// <param name="radius">正半径。</param>
        public void SetGeometry(PlanarPoint center, double z, double radius)
        {
            // 1、核对高度和正半径；不隐式修正用户输入。
            ObjectCoordinateRules.Check(z, nameof(z));
            ObjectCoordinateRules.Check(radius, nameof(radius), true);

            // 2、完整验证后提交全部属性。
            Center = center;
            Z = z;
            Radius = radius;
        }

        /// <summary>设置离线显示参考角度，不改变圆的中心或半径。</summary>
        /// <param name="degrees">参考角度，单位度。</param>
        public void SetStartAngle(double degrees)
        {
            StartAngle = PlanarAngleRules.Normalize(degrees);
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            return new CircleObject(Center, Z, Radius) { StartAngle = StartAngle };
        }

        #endregion
    }
}
