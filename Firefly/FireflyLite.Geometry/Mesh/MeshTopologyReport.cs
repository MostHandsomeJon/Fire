using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 不可变的离线网格拓扑统计。只描述索引共享关系，
    /// 不证明网格没有自交、几何退化或其他空间问题。
    /// </summary>
    public sealed class MeshTopologyReport
    {
        #region 字段与属性

        /// <summary>对应的网格快照标识。</summary>
        public Guid MeshId { get; }

        /// <summary>仅有一个面引用的无向边数量。</summary>
        public int BoundaryEdgeCount { get; }

        /// <summary>恰有两个面引用的无向边数量，不代表绕序必然正确。</summary>
        public int TwoFaceEdgeCount { get; }

        /// <summary>超过两个面引用的无向边数量。</summary>
        public int NonManifoldEdgeCount { get; }

        /// <summary>三个索引中存在重复的面数量；这些面不计入边统计。</summary>
        public int RepeatedIndexFaceCount { get; }

        /// <summary>不被任何面引用的顶点数量。</summary>
        public int UnusedVertexCount { get; }

        /// <summary>按共享显式索引边计算的有效面连通分量数；仅共享顶点不连接。</summary>
        public int IndexFaceComponentCount { get; }

        /// <summary>恰好两面引用且方向相同的边数量；不证明整体可定向性。</summary>
        public int SameDirectionSharedEdgeCount { get; }

        /// <summary>全顶点表中按 Vec3 精确相等语义统计的不同坐标数量。</summary>
        public int DistinctPositionCount { get; }

        /// <summary>全顶点数减去不同坐标数，含未引用顶点；不代表需要焊接的顶点数。</summary>
        public int DuplicatePositionVertexCount { get; }

        #endregion

        #region 构造函数

        /// <summary>保存本次拓扑统计的独立结果。</summary>
        /// <param name="meshId">网格标识。</param>
        /// <param name="boundary">边界边数。</param>
        /// <param name="twoFace">双面共享边数。</param>
        /// <param name="nonManifold">非流形边数。</param>
        /// <param name="repeated">重复索引面数。</param>
        /// <param name="unused">未引用顶点数。</param>
        /// <param name="components">共享索引边的有效面连通分量数。</param>
        /// <param name="windingConflicts">双面共享边同向引用数量。</param>
        /// <param name="distinctPositions">不同坐标数量。</param>
        /// <param name="duplicatePositions">重复坐标产生的额外顶点数量。</param>
        internal MeshTopologyReport(Guid meshId, int boundary, int twoFace,
            int nonManifold, int repeated, int unused, int components, int windingConflicts,
            int distinctPositions, int duplicatePositions)
        {
            MeshId = meshId;
            BoundaryEdgeCount = boundary;
            TwoFaceEdgeCount = twoFace;
            NonManifoldEdgeCount = nonManifold;
            RepeatedIndexFaceCount = repeated;
            UnusedVertexCount = unused;
            IndexFaceComponentCount = components;
            SameDirectionSharedEdgeCount = windingConflicts;
            DistinctPositionCount = distinctPositions;
            DuplicatePositionVertexCount = duplicatePositions;
        }

        #endregion
    }
}
