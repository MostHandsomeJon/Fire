using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 通用离线模型数据诊断。结构错误已由 TriangleMesh 构造函数拒绝；
    /// 本类只检查可显示数据的基础问题，不修复原始网格。
    /// </summary>
    public static class MeshValidator
    {
        #region 公共方法

        /// <summary>汇总索引拓扑与坐标重合问题。</summary>
        /// <param name="mesh">不可变网格。</param>
        /// <returns>独立诊断报告。</returns>
        public static MeshValidationReport Validate(TriangleMesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            // 1、复用原有拓扑统计，不建立第二套索引合法性规则。
            MeshTopologyReport topology = MeshTopologyAnalyzer.Analyze(mesh);

            // 2、检查不同索引对应相同坐标的情况，不隐式焊接或删除面。
            int coincident = 0;
            foreach (Triangle face in mesh.Faces)
            {
                if (face.A == face.B || face.B == face.C || face.C == face.A)
                {
                    continue;
                }

                Vec3 a = mesh.Vertices[face.A];
                Vec3 b = mesh.Vertices[face.B];
                Vec3 c = mesh.Vertices[face.C];
                if (a == b || b == c || c == a)
                {
                    coincident++;
                }
            }

            // 3、返回诊断，不将开放边界或重复坐标自动认定为导入失败。
            return new MeshValidationReport(topology, coincident, mesh.FaceCount == 0);
        }

        #endregion
    }
}
