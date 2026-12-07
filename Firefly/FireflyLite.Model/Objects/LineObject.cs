using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>独立直线段数据。保存两个不同端点，不重复保存宽高。</summary>
    public sealed class LineObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Line;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.ControlPoints;

        /// <summary>起点。</summary>
        public PlanarPoint Start { get; private set; }

        /// <summary>终点。</summary>
        public PlanarPoint End { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认离线直线段。</summary>
        public LineObject() : this(new PlanarPoint(0, 0), new PlanarPoint(10, 0), 0)
        {
        }

        /// <summary>创建指定端点及平面的直线段。</summary>
        /// <param name="start">起点。</param>
        /// <param name="end">终点。</param>
        /// <param name="z">平面高度。</param>
        public LineObject(PlanarPoint start, PlanarPoint end, double z) : base("直线")
        {
            SetEndpoints(start, end, z);
        }

        #endregion

        #region 公共方法

        /// <summary>整体更新端点和高度，拒绝相同端点。</summary>
        /// <param name="start">起点。</param>
        /// <param name="end">终点。</param>
        /// <param name="z">平面高度。</param>
        public void SetEndpoints(PlanarPoint start, PlanarPoint end, double z)
        {
            // 1、先检查所有输入；PlanarPoint 自身已保证坐标合法。
            ObjectCoordinateRules.Check(z, nameof(z));
            if (start.Equals(end))
            {
                throw new ArgumentException("直线的两个端点不能相同。");
            }

            // 2、全部合法后统一写入。
            Start = start;
            End = end;
            Z = z;
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            return new LineObject(Start, End, Z);
        }

        #endregion
    }
}
