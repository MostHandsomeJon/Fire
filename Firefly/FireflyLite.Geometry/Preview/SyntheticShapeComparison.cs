using System;
using System.Collections.Generic;

namespace FireflyLite.Geometry.Preview
{
    /// <summary>
    /// 固定二维形状对比样本及其无量纲变形统计。
    /// 仅供普通图形教学演示，不接受外部模型、真实曲面或物理坐标。
    /// </summary>
    public sealed class SyntheticShapeComparison
    {
        #region 属性

        /// <summary>固定演示名称。</summary>
        public string Name { get; }
        /// <summary>固定参考三角形，Z 恒为零。</summary>
        public IReadOnlyList<Vec3> Reference { get; }
        /// <summary>固定对比三角形，Z 恒为零。</summary>
        public IReadOnlyList<Vec3> Example { get; }
        /// <summary>按 AB、BC、CA 顺序排列的无量纲边长比例。</summary>
        public IReadOnlyList<double> EdgeRatios { get; }
        /// <summary>绝对面积与参考面积的比例。</summary>
        public double AreaRatio { get; }
        /// <summary>最大对应内角差（度）；退化时无有效结果。</summary>
        public double? MaxAngleChangeDegrees { get; }
        /// <summary>是否存在反向绕序；退化图形不归为反向。</summary>
        public bool IsReversed { get; }
        /// <summary>固定示例是否为零面积图形。</summary>
        public bool IsDegenerate { get; }

        #endregion

        #region 固定示例工厂

        /// <summary>返回六个独立固定图形：原形、拉伸、压缩、剪切、镜像、退化。</summary>
        /// <returns>只读的固定示例集合。</returns>
        public static IReadOnlyList<SyntheticShapeComparison> CreateExamples()
        {
            // 使用固定无量纲图形，不从 STL、UV 或设备数据生成。
            return Array.AsReadOnly(new[]
            {
                new SyntheticShapeComparison("原形", new Vec3(1, 0, 0), new Vec3(0, 1, 0)),
                new SyntheticShapeComparison("横向拉伸", new Vec3(1.5, 0, 0), new Vec3(0, 1, 0)),
                new SyntheticShapeComparison("横向压缩", new Vec3(.5, 0, 0), new Vec3(0, 1, 0)),
                new SyntheticShapeComparison("剪切", new Vec3(1, 0, 0), new Vec3(.5, 1, 0)),
                new SyntheticShapeComparison("镜像", new Vec3(-1, 0, 0), new Vec3(0, 1, 0)),
                new SyntheticShapeComparison("退化", new Vec3(1, 0, 0), new Vec3(.5, 0, 0))
            });
        }

        #endregion

        #region 私有计算

        /// <summary>计算固定图形的边长、面积、内角与方向差异。</summary>
        /// <param name="name">固定示例名称。</param>
        /// <param name="b">固定第二角点。</param>
        /// <param name="c">固定第三角点。</param>
        private SyntheticShapeComparison(string name, Vec3 b, Vec3 c)
        {
            Name = name;
            var reference = new[] { Vec3.Zero, Vec3.UnitX, Vec3.UnitY };
            var example = new[] { Vec3.Zero, b, c };

            // 1、复制固定数据为只读集合；边按对应角点顺序进行比较。
            Reference = Array.AsReadOnly(reference);
            Example = Array.AsReadOnly(example);
            var ratios = new double[3];
            for (int i = 0; i < 3; i++)
            {
                int next = (i + 1) % 3;
                ratios[i] = (example[next] - example[i]).Length /
                    (reference[next] - reference[i]).Length;
            }
            EdgeRatios = Array.AsReadOnly(ratios);

            // 2、参考三角形的有向双倍面积恰为 1，故绝对值即面积比例。
            double signed = Vec3.Cross(b, c).Z;
            AreaRatio = Math.Abs(signed);
            IsDegenerate = signed == 0;
            IsReversed = signed < 0;

            // 3、退化图形没有有效三角形内角统计，不以零误差冒充有效结果。
            if (IsDegenerate) return;
            double maximum = 0;
            for (int i = 0; i < 3; i++)
                maximum = Math.Max(maximum, Math.Abs(Angle(reference, i) - Angle(example, i)));
            MaxAngleChangeDegrees = maximum;
        }

        /// <summary>计算固定非退化三角形指定角点的内角。</summary>
        /// <param name="points">固定三角形三个角点。</param>
        /// <param name="index">角点编号。</param>
        /// <returns>内角度数。</returns>
        private static double Angle(Vec3[] points, int index)
        {
            Vec3 a = points[(index + 1) % 3] - points[index];
            Vec3 b = points[(index + 2) % 3] - points[index];
            if (!Vec3.TryCosAngle(a, b, out double cosine))
                throw new InvalidOperationException("固定图形的角度无效。");
            return Math.Acos(cosine) * 180 / Math.PI;
        }

        #endregion
    }
}
