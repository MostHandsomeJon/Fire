using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>连续多段三次贝塞尔曲线的离线控制点数据，不执行曲线离散或路径生成。</summary>
    public sealed class CurveObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Curve;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.ControlPoints;

        /// <summary>兼容原单段接口：第一段起点。</summary>
        public PlanarPoint P0 => Segments[0].P0;

        /// <summary>兼容原接口：第一段第一控制点。</summary>
        public PlanarPoint P1 => Segments[0].P1;

        /// <summary>兼容原接口：第一段第二控制点。</summary>
        public PlanarPoint P2 => Segments[0].P2;

        /// <summary>兼容原接口：第一段终点；整条曲线终点请读取最后一段。</summary>
        public PlanarPoint P3 => Segments[0].P3;

        /// <summary>完整只读段序列，相邻段端点须一致。</summary>
        public IReadOnlyList<BezierSegment> Segments { get; private set; }

        /// <summary>首尾闭合状态，由实际端点相等确定。</summary>
        public bool IsClosed => Segments[0].P0.Equals(Segments[Segments.Count - 1].P3);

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
            // 兼容原 API：整体替换为单段，而不是修改多段数据中的一部分。
            SetSegments(new[] { new BezierSegment(p0, p1, p2, p3) }, z);
        }

        /// <summary>整体替换连续曲线段序列，不隐式补线或合并控制点。</summary>
        /// <param name="segments">非空连续曲线段集合。</param>
        /// <param name="z">平面高度。</param>
        public void SetSegments(IEnumerable<BezierSegment> segments, double z)
        {
            // 1、复制输入，并检查每段的结构与相邻端点连续性。
            ObjectCoordinateRules.Check(z, nameof(z));
            if (segments == null)
            {
                throw new ArgumentNullException(nameof(segments));
            }

            BezierSegment[] copy = segments.ToArray();
            if (copy.Length == 0)
            {
                throw new ArgumentException("曲线至少需要一段。", nameof(segments));
            }

            for (int i = 0; i < copy.Length; i++)
            {
                if (!copy[i].IsValid || (i > 0 && !copy[i - 1].P3.Equals(copy[i].P0)))
                {
                    throw new ArgumentException("曲线段无效或相邻端点不连续。", nameof(segments));
                }
            }

            // 2、全部合法后发布只读副本，不暴露原始集合。
            Segments = Array.AsReadOnly(copy);
            Z = z;
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            var copy = new CurveObject(P0, P1, P2, P3, Z);
            copy.SetSegments(Segments, Z);
            return copy;
        }

        #endregion
    }
}
