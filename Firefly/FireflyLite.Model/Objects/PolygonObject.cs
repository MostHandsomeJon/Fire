using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>闭合多边形的离线编辑模型。闭合是隐式的，不重复存储首点；当前仅校验顶点结构，不判定自交。</summary>
    public sealed class PolygonObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Polygon;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.ControlPoints;

        /// <summary>独立只读顶点序列，顺序由用户决定。</summary>
        public IReadOnlyList<PlanarPoint> Vertices { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认三角形。</summary>
        public PolygonObject() : this(new[] { new PlanarPoint(0, 0), new PlanarPoint(10, 0),
            new PlanarPoint(0, 10) }, 0)
        {
        }

        /// <summary>创建指定顶点序列的闭合多边形。</summary>
        /// <param name="vertices">至少三个不同顶点，不重复首点。</param>
        /// <param name="z">平面高度。</param>
        public PolygonObject(IEnumerable<PlanarPoint> vertices, double z) : base("多边形")
        {
            SetVertices(vertices, z);
        }

        #endregion

        #region 公共方法

        /// <summary>复制并整体替换顶点序列，不共享可变集合。</summary>
        /// <param name="vertices">至少三个不同顶点。</param>
        /// <param name="z">平面高度。</param>
        public void SetVertices(IEnumerable<PlanarPoint> vertices, double z)
        {
            // 1、复制外部数据，检查结构与平面高度。
            ObjectCoordinateRules.Check(z, nameof(z));
            if (vertices == null)
            {
                throw new ArgumentNullException(nameof(vertices));
            }

            PlanarPoint[] copy = vertices.ToArray();
            if (copy.Length < 3 || copy.Distinct().Count() != copy.Length)
            {
                throw new ArgumentException("多边形至少需要三个不同顶点，且不能重复首点。", nameof(vertices));
            }

            // 2、只发布完整只读副本；不判断共线、自交或绕序。
            Vertices = Array.AsReadOnly(copy);
            Z = z;
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            return new PolygonObject(Vertices, Z);
        }

        #endregion
    }
}
