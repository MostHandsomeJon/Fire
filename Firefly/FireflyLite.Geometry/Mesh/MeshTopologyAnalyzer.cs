using System;
using System.Collections.Generic;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 离线模型拓扑诊断。按显式顶点索引统计边引用次数；
    /// 不按坐标合并顶点，不生成路径，不修改模型。
    /// </summary>
    public static class MeshTopologyAnalyzer
    {
        #region 公共方法

        /// <summary>统计网格中的边界边、双面共享边、非流形边和未引用顶点。</summary>
        /// <param name="mesh">已经完成结构校验的不可变网格。</param>
        /// <returns>对应本次网格标识的拓扑报告。</returns>
        /// <exception cref="ArgumentNullException">网格为空引用。</exception>
        public static MeshTopologyReport Analyze(TriangleMesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            // 1、记录显式索引使用情况。重复索引面保留在网格中，但不计入边统计。
            bool[] used = new bool[mesh.VertexCount];
            var counts = new Dictionary<Tuple<int, int>, int>();
            int repeated = 0;
            foreach (Triangle face in mesh.Faces)
            {
                used[face.A] = true;
                used[face.B] = true;
                used[face.C] = true;

                if (face.A == face.B || face.B == face.C || face.C == face.A)
                {
                    repeated++;
                    continue;
                }

                // 2、累积无向边的引用次数，不在第二次出现时提前确定最终分类。
                AddEdge(counts, face.A, face.B);
                AddEdge(counts, face.B, face.C);
                AddEdge(counts, face.C, face.A);
            }

            // 3、遍历完成后再分类，第三个面加入时不会被误报为双面共享。
            int boundary = 0;
            int twoFace = 0;
            int nonManifold = 0;
            foreach (int count in counts.Values)
            {
                if (count == 1)
                {
                    boundary++;
                }
                else if (count == 2)
                {
                    twoFace++;
                }
                else
                {
                    nonManifold++;
                }
            }

            int unused = 0;
            foreach (bool value in used)
            {
                if (!value)
                {
                    unused++;
                }
            }

            // 4、返回纯统计结果，不改变输入顶点、面或绕序。
            return new MeshTopologyReport(mesh.MeshId, boundary, twoFace, nonManifold, repeated, unused);
        }

        #endregion

        #region 私有方法

        /// <summary>以排序后的索引对表示无向边，累积其引用次数。</summary>
        /// <param name="counts">无向边计数表。</param>
        /// <param name="a">第一个顶点索引。</param>
        /// <param name="b">第二个顶点索引。</param>
        private static void AddEdge(Dictionary<Tuple<int, int>, int> counts, int a, int b)
        {
            var key = Tuple.Create(Math.Min(a, b), Math.Max(a, b));
            int count;
            counts.TryGetValue(key, out count);
            counts[key] = checked(count + 1);
        }

        #endregion
    }
}
