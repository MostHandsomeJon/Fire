using System;
using System.Collections.Generic;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 普通离线网格的显式索引拓扑诊断。统计边引用、绕序冲突、
    /// 面连通分量与精确坐标重复；不焊接、不修复、不修改原始网格。
    /// </summary>
    public static class MeshTopologyAnalyzer
    {
        #region 公共方法

        /// <summary>统计本次不可变网格的索引拓扑及精确坐标重复情况。</summary>
        /// <param name="mesh">已通过结构校验的网格快照。</param>
        /// <returns>与 MeshId 绑定的独立诊断报告。</returns>
        /// <exception cref="ArgumentNullException">网格为空引用。</exception>
        public static MeshTopologyReport Analyze(TriangleMesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));

            // 1、每个有效索引面初始化为独立分量；重复索引面仍计入顶点引用，
            //    但不加入边及面连通统计，避免退化索引人为连接其他面。
            var used = new bool[mesh.VertexCount];
            var edges = new Dictionary<Tuple<int, int>, EdgeUsage>();
            var components = new FaceComponents(mesh.FaceCount);
            int repeated = 0;
            for (int i = 0; i < mesh.FaceCount; i++)
            {
                Triangle face = mesh.Faces[i];
                used[face.A] = used[face.B] = used[face.C] = true;
                if (face.A == face.B || face.B == face.C || face.C == face.A)
                {
                    repeated++;
                    continue;
                }

                // 2、每条无向边记录首个面的索引及方向；共享该边的面合并为一个分量。
                //    非流形边上的全部引用面也属于同一索引连通分量。
                components.Add();
                AddEdge(edges, components, i, face.A, face.B);
                AddEdge(edges, components, i, face.B, face.C);
                AddEdge(edges, components, i, face.C, face.A);
            }

            // 3、所有引用完成后再判定边类型；只检查恰好两面共享边的同向绕序。
            int boundary = 0, twoFace = 0, nonManifold = 0, windingConflict = 0;
            foreach (EdgeUsage edge in edges.Values)
            {
                if (edge.Count == 1) boundary++;
                else if (edge.Count == 2)
                {
                    twoFace++;
                    if (edge.SameDirection) windingConflict++;
                }
                else nonManifold++;
            }

            // 4、全顶点精确坐标去重仅用于计数。保留不同索引的相同坐标，
            //    不将其解释为共享边，也不假定空间中实际相连。
            int unused = 0;
            var positions = new HashSet<Vec3>();
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                if (!used[i]) unused++;
                positions.Add(mesh.Vertices[i]);
            }

            // 5、只发布统计，不生成新的网格、坐标或其他派生几何。
            return new MeshTopologyReport(mesh.MeshId, boundary, twoFace, nonManifold,
                repeated, unused, components.Count, windingConflict, positions.Count,
                mesh.VertexCount - positions.Count);
        }

        #endregion

        #region 边引用统计

        /// <summary>记录无向边引用次数及首个面的方向，合并显式共享边的面分量。</summary>
        /// <param name="edges">边引用表，键为从小到大排序的顶点索引对。</param>
        /// <param name="components">本次计算的面连通分量计数器。</param>
        /// <param name="faceIndex">当前有效索引面的编号。</param>
        /// <param name="a">有向边起点索引。</param>
        /// <param name="b">有向边终点索引。</param>
        private static void AddEdge(Dictionary<Tuple<int, int>, EdgeUsage> edges,
            FaceComponents components, int faceIndex, int a, int b)
        {
            var key = Tuple.Create(Math.Min(a, b), Math.Max(a, b));
            bool forward = a < b;
            EdgeUsage usage;
            if (!edges.TryGetValue(key, out usage))
            {
                // 首次出现只登记；没有第二个引用面时不判断绕序。
                edges.Add(key, new EdgeUsage(faceIndex, forward));
                return;
            }

            // 保留第一个面作为连通代表；第三次及以后不参与双面绕序分类。
            components.Union(usage.FirstFace, faceIndex);
            usage.Count = checked(usage.Count + 1);
            if (usage.Count == 2) usage.SameDirection = usage.FirstForward == forward;
            edges[key] = usage;
        }

        /// <summary>单条无向边的局部累计状态，不对外暴露。</summary>
        private struct EdgeUsage
        {
            #region 字段
            /// <summary>首个引用面的编号。</summary>
            public readonly int FirstFace;
            /// <summary>首个面是否沿排序索引的正向引用该边。</summary>
            public readonly bool FirstForward;
            /// <summary>引用该边的有效索引面数量。</summary>
            public int Count;
            /// <summary>前两个面的边方向是否一致；仅 Count 为 2 时有效。</summary>
            public bool SameDirection;
            #endregion

            #region 构造方法
            /// <summary>登记首次边引用。</summary>
            /// <param name="face">首个面编号。</param>
            /// <param name="forward">首个面引用边的方向。</param>
            public EdgeUsage(int face, bool forward)
            {
                FirstFace = face;
                FirstForward = forward;
                Count = 1;
                SameDirection = false;
            }
            #endregion
        }

        #endregion

        #region 面连通分量统计

        /// <summary>使用并查集计算共享索引边的面连通数量，不返回空间分区。</summary>
        private sealed class FaceComponents
        {
            #region 字段与属性
            /// <summary>每个面对应的父节点编号。</summary>
            private readonly int[] _parent;
            /// <summary>根节点的秩，用于限制树的深度。</summary>
            private readonly byte[] _rank;
            /// <summary>已登记有效面的当前连通分量数量。</summary>
            public int Count { get; private set; }
            #endregion

            #region 构造方法
            /// <summary>为所有原始面预分配索引空间。</summary>
            /// <param name="capacity">原始面数量，含待排除的重复索引面。</param>
            public FaceComponents(int capacity)
            {
                _parent = new int[capacity];
                _rank = new byte[capacity];
                for (int i = 0; i < capacity; i++) _parent[i] = i;
            }
            #endregion

            #region 连通计数
            /// <summary>登记一个有效索引面；尚未合并时自成分量。</summary>
            public void Add() { Count++; }

            /// <summary>合并共享显式索引边的两个有效面分量。</summary>
            /// <param name="a">第一个有效面编号。</param>
            /// <param name="b">第二个有效面编号。</param>
            public void Union(int a, int b)
            {
                int first = Find(a), second = Find(b);
                if (first == second) return;
                // 按秩合并，避免长链；重复连接不会再次减少分量数。
                if (_rank[first] < _rank[second]) _parent[first] = second;
                else
                {
                    _parent[second] = first;
                    if (_rank[first] == _rank[second]) _rank[first]++;
                }
                Count--;
            }

            /// <summary>查找面所属根，并在迭代过程中压缩路径。</summary>
            /// <param name="face">有效面编号。</param>
            /// <returns>该面当前所属的根编号。</returns>
            private int Find(int face)
            {
                while (_parent[face] != face)
                {
                    _parent[face] = _parent[_parent[face]];
                    face = _parent[face];
                }
                return face;
            }
            #endregion
        }

        #endregion
    }
}
