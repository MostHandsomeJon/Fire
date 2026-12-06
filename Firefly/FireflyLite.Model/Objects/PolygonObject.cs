using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>闭合多边形的离线编辑模型，支持自定义顶点或规则参数两种互斥来源。</summary>
    public sealed class PolygonObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>具体图元类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Polygon;

        /// <summary>当前模型提供的离线编辑能力。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.ControlPoints;

        /// <summary>自定义模式的只读顶点序列；规则模式为空集合，尚未生成显示几何。</summary>
        public IReadOnlyList<PlanarPoint> Vertices { get; private set; }

        /// <summary>规则模式的不可变参数；自定义模式为空。</summary>
        public RegularPolygonSettings RegularSettings { get; private set; }

        /// <summary>是否使用规则多边形参数作为原稿。</summary>
        public bool IsRegular => RegularSettings != null;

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
            RegularSettings = null;
            Z = z;
        }

        /// <summary>切换为规则多边形原稿，不保留第二份可能冲突的顶点数据。</summary>
        /// <param name="settings">完整规则参数。</param>
        /// <param name="z">平面高度。</param>
        public void SetRegular(RegularPolygonSettings settings, double z)
        {
            // 1、验证参数引用与高度。
            ObjectCoordinateRules.Check(z, nameof(z));
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            // 2、只保存一种原稿表达；显示层根据规则参数创建预览。
            Vertices = Array.AsReadOnly(new PlanarPoint[0]);
            RegularSettings = settings;
            Z = z;
        }

        #endregion

        #region 保护方法

        /// <summary>复制当前图元的全部专属数据。</summary>
        /// <returns>独立图元实例。</returns>
        protected override PlanarObject CopyGeometry()
        {
            if (IsRegular)
            {
                var copy = new PolygonObject();
                copy.SetRegular(RegularSettings, Z);
                return copy;
            }

            return new PolygonObject(Vertices, Z);
        }

        #endregion
    }
}
