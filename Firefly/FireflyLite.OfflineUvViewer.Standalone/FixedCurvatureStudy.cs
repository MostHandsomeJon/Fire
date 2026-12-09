using System;
using System.Globalization;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定数学教学样本的角亏对照；不读取网格、坐标或外部参数，不生成展开图。</summary>
    internal static class FixedCurvatureStudy
    {
        #region 固定理论验证

        /// <summary>对照平面邻域及三种正多面体的已知角度，输出无量纲教学结果。</summary>
        /// <returns>固定理论断言全部通过返回 0，否则返回 1。</returns>
        internal static int Run()
        {
            try
            {
                // 1、平面内部顶点的六个等边三角形：角度和为 360 度。
                CheckExample("flat fan", 6, 60, 360, 0, 0, 0);

                // 2、只使用正多面体的固定理论数据，不读取任何真实几何。
                //    四面体、立方体、八面体的闭合表面总角亏均为 720 度。
                CheckExample("regular tetrahedron", 3, 60, 180, 180, 4, 720);
                CheckExample("cube", 3, 90, 270, 90, 8, 720);
                CheckExample("regular octahedron", 4, 60, 240, 120, 6, 720);
                Console.WriteLine("Fixed curvature study: 4 / 4");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        /// <summary>仅核对内部固定例子的角度算术与预期，不计算实际曲面或生成映射。</summary>
        /// <param name="name">固定教学样本名称。</param>
        /// <param name="faceCount">固定样本中每个顶点的相邻面数。</param>
        /// <param name="angle">每个相邻面在该顶点的已知理论角度（度）。</param>
        /// <param name="expectedSum">预设角度和（度）。</param>
        /// <param name="expectedDefect">预设局部角亏（度）。</param>
        /// <param name="vertexCount">正多面体的固定顶点数；局部平面样本为 0。</param>
        /// <param name="expectedTotal">预设闭合表面总角亏（度）；局部平面样本不适用。</param>
        private static void CheckExample(string name, int faceCount, int angle, int expectedSum,
            int expectedDefect, int vertexCount, int expectedTotal)
        {
            // 1、样本角度均为预先给定的整数，不包含模型解析或浮点几何计算。
            int sum = faceCount * angle;
            int defect = 360 - sum;
            if (sum != expectedSum || defect != expectedDefect)
                throw new InvalidOperationException("Unexpected fixed angle result: " + name);

            // 2、闭合正多面体的顶点对称性允许直接核对总角亏。
            //    平面邻域仅作局部对照，不宣称其闭合表面总曲率。
            string totalText = "N/A";
            if (vertexCount > 0)
            {
                int total = vertexCount * defect;
                if (total != expectedTotal)
                    throw new InvalidOperationException("Unexpected fixed total: " + name);
                totalText = total.ToString(CultureInfo.InvariantCulture);
            }
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "PASS {0}: sum={1} deg, defect={2} deg, closed-total={3}", name, sum, defect, totalText));
        }

        #endregion
    }
}
