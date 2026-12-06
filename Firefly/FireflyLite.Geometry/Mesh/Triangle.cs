using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 离线显示网格的三角面索引。三个索引引用同一顶点表，保留原始绕序。
    /// 本类型只表达拓扑，索引范围由 TriangleMesh 构造时统一检查。
    /// </summary>
    public readonly struct Triangle
    {
        #region 字段与属性

        /// <summary>第一个顶点索引。</summary>
        public int A { get; }

        /// <summary>第二个顶点索引。</summary>
        public int B { get; }

        /// <summary>第三个顶点索引。</summary>
        public int C { get; }

        #endregion

        #region 构造函数

        /// <summary>创建保留绕序的三角面索引。</summary>
        /// <param name="a">第一个顶点索引。</param>
        /// <param name="b">第二个顶点索引。</param>
        /// <param name="c">第三个顶点索引。</param>
        public Triangle(int a, int b, int c)
        {
            A = a;
            B = b;
            C = c;
        }

        #endregion
    }
}
