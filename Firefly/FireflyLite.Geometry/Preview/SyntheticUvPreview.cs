using System;
using System.Collections.Generic;

namespace FireflyLite.Geometry.Preview
{
    /// <summary>
    /// 固定合成立方体的普通纹理图集演示快照。每个三角面角点有独立 UV，
    /// 因而同一三维顶点可以在不同图集区域出现。仅支持内置示例，
    /// 不接受外部 STL，不执行曲面参数化求解。
    /// </summary>
    public sealed class SyntheticUvPreview
    {
        #region 属性

        /// <summary>无物理单位的合成立方体网格。</summary>
        public TriangleMesh Mesh { get; }

        /// <summary>
        /// 按三角面顺序保存 A、B、C 三个角点的纹理坐标，
        /// 每个面占用连续三项，不按三维顶点索引直接寻址。
        /// </summary>
        public IReadOnlyList<UvPreviewCoordinate> CornerCoordinates { get; }

        /// <summary>每个示例三角面所属的固定图集区域编号，范围为 0 至 5。</summary>
        public IReadOnlyList<int> FaceCharts { get; }

        /// <summary>固定示例包含的图集区域数。</summary>
        public int ChartCount => 6;

        #endregion

        #region 构造方法

        /// <summary>接收私有工厂构造的固定演示数据并复制为只读快照。</summary>
        /// <param name="mesh">内置三维网格。</param>
        /// <param name="corners">内置面角点的 UV 数据。</param>
        /// <param name="charts">内置面区域表。</param>
        private SyntheticUvPreview(TriangleMesh mesh, UvPreviewCoordinate[] corners, int[] charts)
        {
            Mesh = mesh;
            CornerCoordinates = Array.AsReadOnly((UvPreviewCoordinate[])corners.Clone());
            FaceCharts = Array.AsReadOnly((int[])charts.Clone());
        }

        #endregion

        #region 固定合成示例

        /// <summary>
        /// 创建八个共享顶点、十二个三角面、六个相互分离的矩形纹理区域。
        /// 每次调用产生独立网格快照；该示例不是通用展开算法。
        /// </summary>
        /// <returns>内置普通纹理演示快照。</returns>
        public static SyntheticUvPreview CreateCube()
        {
            // 1、定义固定的单位立方体。六组四边形采用一致的外向绕序；
            //    共享三维顶点只用于普通显示拓扑，不携带设备或物理语义。
            var vertices = new[]
            {
                new Vec3(0, 0, 0), new Vec3(1, 0, 0),
                new Vec3(1, 1, 0), new Vec3(0, 1, 0),
                new Vec3(0, 0, 1), new Vec3(1, 0, 1),
                new Vec3(1, 1, 1), new Vec3(0, 1, 1)
            };
            int[,] quads =
            {
                { 0, 3, 2, 1 }, { 4, 5, 6, 7 },
                { 0, 1, 5, 4 }, { 1, 2, 6, 5 },
                { 2, 3, 7, 6 }, { 3, 0, 4, 7 }
            };
            var faces = new Triangle[12];
            var corners = new UvPreviewCoordinate[36];
            var charts = new int[12];

            // 2、使用固定的三列两行图集示意。每格为正方形且留有间隔；
            //    这是预先定义的图形演示布局，不从输入网格计算展开坐标。
            for (int chart = 0; chart < 6; chart++)
            {
                double u = 0.02 + (chart % 3) * 0.33;
                double v = 0.18 + (chart / 3) * 0.33;
                const double side = 0.29;
                var a = new UvPreviewCoordinate(u, v);
                var b = new UvPreviewCoordinate(u + side, v);
                var c = new UvPreviewCoordinate(u + side, v + side);
                var d = new UvPreviewCoordinate(u, v + side);

                // 3、两个面共享对角线上的 UV 值；跨区域允许不同 UV，
                //    因而图集边界不要求复制或修改原始三维顶点表。
                int f = chart * 2;
                faces[f] = new Triangle(quads[chart, 0], quads[chart, 1], quads[chart, 2]);
                faces[f + 1] = new Triangle(quads[chart, 0], quads[chart, 2], quads[chart, 3]);
                int k = f * 3;
                corners[k] = a;
                corners[k + 1] = b;
                corners[k + 2] = c;
                corners[k + 3] = a;
                corners[k + 4] = c;
                corners[k + 5] = d;
                charts[f] = charts[f + 1] = chart;
            }

            // 4、统一发布不可变示例，显示层无须持有原生对象或可写数组。
            return new SyntheticUvPreview(new TriangleMesh(vertices, faces), corners, charts);
        }

        #endregion
    }
}
