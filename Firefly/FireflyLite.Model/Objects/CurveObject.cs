using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>单段三次贝塞尔曲线的离线控制点数据，不执行曲线离散或路径生成。</summary>
    public sealed class CurveObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Curve;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.ControlPoints;

        /// <summary>起点。</summary>
        public PlanarPoint P0 { get; private set; }

        /// <summary>第一控制点。</summary>
        public PlanarPoint P1 { get; private set; }

        /// <summary>第二控制点。</summary>
        public PlanarPoint P2 { get; private set; }

        /// <summary>终点。</summary>
        public PlanarPoint P3 { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认曲线示例。</summary>
        public CurveObject() : this(new PlanarPoint(0, 0), new PlanarPoint(0, 10),
            new PlanarPoint(10, 10), new PlanarPoint(10, 0), 0)
        {
        }

        /// <summary>创建指定控制点与平面的曲线。</summary>
        /// <param name="p0">起点。</param>
        /// <param name="p1">第一控制点。</param>
        /// <param name="p2">第二控制点。</param>
        /// <param name="p3">终点。</param>
        /// <param name="z">平面高度。</param>
        public CurveObject(PlanarPoint p0, PlanarPoint p1, PlanarPoint p2, PlanarPoint p3, double z) : base("曲线")
        {
            SetControlPoints(p0, p1, p2, p3, z);
        }

        #endregion

        #region 公共方法

        /// <summary>整体更新四个控制点及高度；允许闭合及部分控制点重合。</summary>
        /// <param name="p0">起点。</param>
        /// <param name="p1">第一控制点。</param>
        /// <param name="p2">第二控制点。</param>
        /// <param name="p3">终点。</param>
        /// <param name="z">平面高度。</param>
        public void SetControlPoints(PlanarPoint p0, PlanarPoint p1, PlanarPoint p2, PlanarPoint p3, double z)
        {
            // 1、拒绝全部控制点相同的常量曲线。
            ObjectCoordinateRules.Check(z, nameof(z));
            if (p0.Equals(p1) && p0.Equals(p2) && p0.Equals(p3))
            {
                throw new ArgumentException("曲线控制点不能全部相同。");
            }

            // 2、全部输入合法后一次性更新。
            P0 = p0;
            P1 = p1;
            P2 = p2;
            P3 = p3;
            Z = z;
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            return new CurveObject(P0, P1, P2, P3, Z);
        }

        #endregion
    }
}
