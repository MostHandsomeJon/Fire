using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 独立的不可变索引三角网格，用于离线模型管理与显示。
    /// 构造时复制调用方的数据，不引用 VTK、相机或其他外部资源。
    /// 坐标采用调用方约定的统一单位；不会自动焊接、转换或修复网格。
    /// </summary>
    public sealed class TriangleMesh
    {
        #region 字段与属性

        /// <summary>当前不可变网格实例的标识；重新构建会产生新标识。</summary>
        public Guid MeshId { get; }

        /// <summary>只读顶点表，保留输入顺序及重复坐标。</summary>
        public IReadOnlyList<Vec3> Vertices { get; }

        /// <summary>只读三角面索引表，保留输入顺序及绕序。</summary>
        public IReadOnlyList<Triangle> Faces { get; }

        /// <summary>顶点表中的总顶点数，包括未引用顶点。</summary>
        public int VertexCount => Vertices.Count;

        /// <summary>三角面数量。</summary>
        public int FaceCount => Faces.Count;

        /// <summary>全部顶点的包围盒，空顶点表时为空盒。</summary>
        public Aabb3 Bounds { get; }

        #endregion

        #region 构造函数

        /// <summary>
        /// 创建网格快照。非法索引或非有限坐标会拒绝整个网格；
        /// 重复索引及其他拓扑问题保留供诊断，不静默删除。
        /// </summary>
        /// <param name="vertices">顶点序列。</param>
        /// <param name="faces">三角面索引序列。</param>
        /// <exception cref="ArgumentNullException">输入序列为空引用。</exception>
        /// <exception cref="ArgumentException">坐标非有限或索引越界。</exception>
        public TriangleMesh(IEnumerable<Vec3> vertices, IEnumerable<Triangle> faces)
        {
            if (vertices == null)
            {
                throw new ArgumentNullException(nameof(vertices));
            }

            if (faces == null)
            {
                throw new ArgumentNullException(nameof(faces));
            }

            // 1、复制数据后再校验，避免外部后续修改破坏快照。
            //    调用方须保证复制期间不并发修改输入集合。
            Vec3[] points = vertices.ToArray();
            Triangle[] triangles = faces.ToArray();

            // 2、检查坐标并统计全部顶点范围；非法值不能进入显示模型。
            Aabb3 bounds = Aabb3.Empty;
            for (int i = 0; i < points.Length; i++)
            {
                if (!points[i].IsFinite)
                {
                    throw new ArgumentException("顶点坐标非有限，索引：" + i, nameof(vertices));
                }

                bounds = bounds.Encapsulate(points[i]);
            }

            // 3、逐面检查引用；不丢弃错误面，也不使用零坐标代替无效顶点。
            for (int i = 0; i < triangles.Length; i++)
            {
                Triangle face = triangles[i];
                if (!IsIndexValid(face.A, points.Length) ||
                    !IsIndexValid(face.B, points.Length) ||
                    !IsIndexValid(face.C, points.Length))
                {
                    throw new ArgumentException("三角面顶点索引越界，面索引：" + i, nameof(faces));
                }
            }

            // 4、完成全部检查后发布独立、不可修改的快照。
            MeshId = Guid.NewGuid();
            Vertices = Array.AsReadOnly(points);
            Faces = Array.AsReadOnly(triangles);
            Bounds = bounds;
        }

        #endregion

        #region 私有方法

        /// <summary>检查索引是否处于当前顶点表范围。</summary>
        /// <param name="index">待检查的顶点索引。</param>
        /// <param name="count">顶点总数。</param>
        /// <returns>索引有效时为 true。</returns>
        private static bool IsIndexValid(int index, int count)
        {
            return index >= 0 && index < count;
        }

        #endregion
    }
}
