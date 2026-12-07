using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 离线模型显示前的诊断结果。不代表完整空间几何或其他业务验收。
    /// </summary>
    public sealed class MeshValidationReport
    {
        #region 字段与属性

        /// <summary>原网格的索引拓扑统计。</summary>
        public MeshTopologyReport Topology { get; }

        /// <summary>不同索引但至少两个顶点坐标相同的面数，不重复统计重复索引面。</summary>
        public int CoincidentVertexFaceCount { get; }

        /// <summary>网格是否没有三角面。</summary>
        public bool IsEmpty { get; }

        /// <summary>是否存在可供离线显示的三角面；不代表每个面均有效。</summary>
        public bool HasFaces => !IsEmpty;

        #endregion

        #region 构造函数

        /// <summary>保存本次诊断的独立统计。</summary>
        /// <param name="topology">拓扑报告。</param>
        /// <param name="coincident">坐标重合面数。</param>
        /// <param name="empty">是否无三角面。</param>
        internal MeshValidationReport(MeshTopologyReport topology, int coincident, bool empty)
        {
            Topology = topology ?? throw new ArgumentNullException(nameof(topology));
            CoincidentVertexFaceCount = coincident;
            IsEmpty = empty;
        }

        #endregion
    }
}
