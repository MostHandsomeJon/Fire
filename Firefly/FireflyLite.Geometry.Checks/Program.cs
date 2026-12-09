using System;
using System.Collections.Generic;
using FireflyLite.Geometry.Preview;
using FireflyLite.Geometry;

namespace FireflyLite.Geometry.Checks
{
    /// <summary>普通合成网格的独立拓扑及纹理展示数据回归，不引用设备、UI 或原生 SDK。</summary>
    internal static class Program
    {
        #region 程序入口
        /// <summary>运行全部固定检查，任一断言失败即返回非零退出码。</summary>
        /// <returns>全部通过为 0，否则为 1。</returns>
        private static int Main()
        {
            try
            {
                Run("empty", Empty);
                Run("opposite winding", SharedOpposite);
                Run("same winding", SharedSame);
                Run("vertex-only contact", VertexOnly);
                Run("non-manifold", NonManifold);
                Run("repeated index", RepeatedIndex);
                Run("duplicate coordinates and immutability", DuplicatePositions);
                Run("uv coordinate bounds", UvBounds);
                Run("synthetic cube topology", CubeTopology);
                Run("synthetic chart continuity", ChartContinuity);
                Run("synthetic preview isolation", PreviewIsolation);
                Run("shape reference and stretch", ShapeStretch);
                Run("shape compression and shear", ShapeCompressShear);
                Run("shape reversal and degeneration", ShapeInvalidOrientation);
                Run("shape snapshot isolation", ShapeIsolation);
                Console.WriteLine("Geometry offline checks: 15 / 15");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }
        #endregion

        #region 固定检查
        /// <summary>空网格的四项新增统计均为零。</summary>
        private static void Empty()
        {
            var report = MeshTopologyAnalyzer.Analyze(new TriangleMesh(new Vec3[0], new Triangle[0]));
            Equal(0, report.IndexFaceComponentCount, "empty components");
            Equal(0, report.SameDirectionSharedEdgeCount, "empty conflicts");
            Equal(0, report.DistinctPositionCount, "empty positions");
            Equal(0, report.DuplicatePositionVertexCount, "empty duplicates");
        }

        /// <summary>反向共享边连接两个面，但不计为同向冲突。</summary>
        private static void SharedOpposite()
        {
            var report = Inspect(new Triangle(0, 1, 2), new Triangle(1, 0, 3));
            Equal(1, report.IndexFaceComponentCount, "opposite components");
            Equal(0, report.SameDirectionSharedEdgeCount, "opposite conflicts");
            Equal(4, report.BoundaryEdgeCount, "boundary");
            Equal(1, report.TwoFaceEdgeCount, "shared edge");
        }

        /// <summary>同向共享边仍连接两个面，同时报告一个绕序冲突。</summary>
        private static void SharedSame()
        {
            var report = Inspect(new Triangle(0, 1, 2), new Triangle(0, 1, 3));
            Equal(1, report.IndexFaceComponentCount, "same components");
            Equal(1, report.SameDirectionSharedEdgeCount, "same conflict");
        }

        /// <summary>仅共享一个顶点的两个面不属于同一边连通分量。</summary>
        private static void VertexOnly()
        {
            var report = Inspect(new Triangle(0, 1, 2), new Triangle(0, 3, 4));
            Equal(2, report.IndexFaceComponentCount, "vertex-only components");
            Equal(6, report.BoundaryEdgeCount, "vertex-only boundaries");
        }

        /// <summary>三面共享边归类为非流形，不误报为恰好两面的同向冲突。</summary>
        private static void NonManifold()
        {
            var report = Inspect(new Triangle(0, 1, 2), new Triangle(0, 1, 3), new Triangle(1, 0, 4));
            Equal(1, report.IndexFaceComponentCount, "non-manifold components");
            Equal(1, report.NonManifoldEdgeCount, "non-manifold edges");
            Equal(0, report.SameDirectionSharedEdgeCount, "non-manifold excluded");
            Equal(0, report.TwoFaceEdgeCount, "not two-face");
        }

        /// <summary>重复索引面不能建立连通分量或边。</summary>
        private static void RepeatedIndex()
        {
            var report = Inspect(new Triangle(0, 0, 1), new Triangle(2, 3, 4));
            Equal(1, report.RepeatedIndexFaceCount, "repeated index");
            Equal(1, report.IndexFaceComponentCount, "valid component only");
            Equal(3, report.BoundaryEdgeCount, "valid edges only");
            Equal(0, report.UnusedVertexCount, "references include repeated face");
        }

        /// <summary>精确重复坐标只用于统计；原始顶点、索引及快照标识保持不变。</summary>
        private static void DuplicatePositions()
        {
            var mesh = new TriangleMesh(new[] { Vec3.Zero, Vec3.UnitX, Vec3.UnitY,
                Vec3.Zero, Vec3.UnitX, Vec3.UnitZ, Vec3.Zero, new Vec3(0, 0, 0.00001) },
                new[] { new Triangle(0, 1, 2), new Triangle(3, 4, 5) });
            Guid id = mesh.MeshId;
            // 模拟 STL 三角面保留独立顶点；即使坐标相同也不隐式合并。
            var report = MeshTopologyAnalyzer.Analyze(mesh);
            Equal(5, report.DistinctPositionCount, "distinct including unused");
            Equal(3, report.DuplicatePositionVertexCount, "duplicate count");
            Equal(2, report.IndexFaceComponentCount, "no index welding");
            Equal(2, report.UnusedVertexCount, "unused");
            Equal(6, report.BoundaryEdgeCount, "independent edges");
            Equal(8, mesh.VertexCount, "unchanged vertex count");
            Equal(3, mesh.Faces[1].A, "unchanged index");
            if (id != report.MeshId || id != mesh.MeshId || mesh.Vertices[3] != Vec3.Zero)
                throw new InvalidOperationException("Mesh snapshot changed.");
            Equal(report.IndexFaceComponentCount, MeshTopologyAnalyzer.Analyze(mesh).IndexFaceComponentCount,
                "repeat deterministic count");
        }
        #endregion

        #region 固定纹理展示检查

        /// <summary>归一化纹理坐标接受边界，拒绝越界及非有限值。</summary>
        private static void UvBounds()
        {
            var coordinate = new UvPreviewCoordinate(0, 1);
            if (coordinate.U != 0 || coordinate.V != 1)
                throw new InvalidOperationException("UV boundary changed.");
            RejectUv(-0.01, 0);
            RejectUv(0, 1.01);
            RejectUv(double.NaN, 0);
            RejectUv(0, double.PositiveInfinity);
        }

        /// <summary>立方体保留共享三维顶点，普通索引拓扑闭合且局部绕序一致。</summary>
        private static void CubeTopology()
        {
            var preview = SyntheticUvPreview.CreateCube();
            Equal(8, preview.Mesh.VertexCount, "cube vertices");
            Equal(12, preview.Mesh.FaceCount, "cube triangles");
            Equal(36, preview.CornerCoordinates.Count, "cube UV corners");
            Equal(12, preview.FaceCharts.Count, "chart assignments");
            Equal(6, preview.ChartCount, "chart count");
            var topology = MeshTopologyAnalyzer.Analyze(preview.Mesh);
            Equal(0, topology.BoundaryEdgeCount, "cube boundaries");
            Equal(18, topology.TwoFaceEdgeCount, "cube shared edges");
            Equal(0, topology.NonManifoldEdgeCount, "cube non-manifold edges");
            Equal(0, topology.SameDirectionSharedEdgeCount, "cube winding");
            Equal(1, topology.IndexFaceComponentCount, "cube components");
        }

        /// <summary>固定图集区域内对角线连续、区域间 UV 分离，原始三维顶点仍共享。</summary>
        private static void ChartContinuity()
        {
            var preview = SyntheticUvPreview.CreateCube();
            // 每个正方形由两个三角面组成；对角线两端在同一区域内具有完全相同的 UV。
            for (int chart = 0; chart < preview.ChartCount; chart++)
            {
                int face = chart * 2;
                int k = face * 3;
                Equal(chart, preview.FaceCharts[face], "first triangle chart");
                Equal(chart, preview.FaceCharts[face + 1], "second triangle chart");
                if (!SameUv(preview.CornerCoordinates[k], preview.CornerCoordinates[k + 3]) ||
                    !SameUv(preview.CornerCoordinates[k + 2], preview.CornerCoordinates[k + 4]))
                    throw new InvalidOperationException("Shared diagonal UV differs.");

                // 检查本区域边界与其他固定区域的包围盒没有交叠。
                var min = preview.CornerCoordinates[k];
                var max = preview.CornerCoordinates[k + 2];
                if (min.U >= max.U || min.V >= max.V)
                    throw new InvalidOperationException("Empty UV chart.");
                for (int other = 0; other < chart; other++)
                {
                    var lo = preview.CornerCoordinates[other * 6];
                    var hi = preview.CornerCoordinates[other * 6 + 2];
                    if (min.U < hi.U && max.U > lo.U && min.V < hi.V && max.V > lo.V)
                        throw new InvalidOperationException("Synthetic charts overlap.");
                }
            }
            // 底面与前侧面的首角点都引用顶点 0，却位于不同的 UV 区域。
            Equal(preview.Mesh.Faces[0].A, preview.Mesh.Faces[4].A, "shared 3D vertex");
            if (SameUv(preview.CornerCoordinates[0], preview.CornerCoordinates[12]))
                throw new InvalidOperationException("Chart seam lost.");
        }

        /// <summary>演示快照之间不共享可写状态，返回的面角点及区域表不可修改。</summary>
        private static void PreviewIsolation()
        {
            var first = SyntheticUvPreview.CreateCube();
            var second = SyntheticUvPreview.CreateCube();
            if (first.Mesh.MeshId == second.Mesh.MeshId ||
                !SameUv(first.CornerCoordinates[0], second.CornerCoordinates[0]))
                throw new InvalidOperationException("Synthetic snapshot identity or repeatability failed.");
            RejectWrite(() => ((IList<UvPreviewCoordinate>)first.CornerCoordinates)[0] = new UvPreviewCoordinate(0, 0));
            RejectWrite(() => ((IList<int>)first.FaceCharts)[0] = 5);
        }

        #endregion

        #region 固定形状比较检查

        /// <summary>原形的比例为 1，固定拉伸的面积与对应边长有解析预期。</summary>
        private static void ShapeStretch()
        {
            var samples = SyntheticShapeComparison.CreateExamples();
            Equal(6, samples.Count, "fixed sample count");
            Near(1, samples[0].AreaRatio, "reference area");
            foreach (double ratio in samples[0].EdgeRatios) Near(1, ratio, "reference edge");
            Near(0, samples[0].MaxAngleChangeDegrees.Value, "reference angle");
            Near(1.5, samples[1].AreaRatio, "stretch area");
            Near(1.5, samples[1].EdgeRatios[0], "stretch AB");
            Near(1, samples[1].EdgeRatios[2], "stretch CA");
            Near(Math.Atan(1.5) * 180 / Math.PI - 45, samples[1].MaxAngleChangeDegrees.Value, "stretch angle");
        }

        /// <summary>压缩和剪切具有不同的面积及角度变化，不将等面积误认为无变形。</summary>
        private static void ShapeCompressShear()
        {
            var samples = SyntheticShapeComparison.CreateExamples();
            Near(.5, samples[2].AreaRatio, "compression area");
            Near(.5, samples[2].EdgeRatios[0], "compression edge");
            Near(1, samples[3].AreaRatio, "shear area");
            Near(Math.Atan(.5) * 180 / Math.PI, samples[3].MaxAngleChangeDegrees.Value, "shear angle");
            if (samples[3].IsReversed || samples[3].IsDegenerate)
                throw new InvalidOperationException("Valid shear incorrectly classified.");
        }

        /// <summary>镜像保持长度及面积却改变方向，退化角度明确不可用。</summary>
        private static void ShapeInvalidOrientation()
        {
            var samples = SyntheticShapeComparison.CreateExamples();
            Near(1, samples[4].AreaRatio, "mirror area");
            Near(0, samples[4].MaxAngleChangeDegrees.Value, "mirror angle");
            if (!samples[4].IsReversed || samples[4].IsDegenerate)
                throw new InvalidOperationException("Mirror orientation lost.");
            Near(0, samples[5].AreaRatio, "degenerate area");
            if (!samples[5].IsDegenerate || samples[5].IsReversed || samples[5].MaxAngleChangeDegrees.HasValue)
                throw new InvalidOperationException("Degenerate result incorrectly classified.");
        }

        /// <summary>固定样本集合、角点与统计值不可写，重复工厂调用独立。</summary>
        private static void ShapeIsolation()
        {
            var first = SyntheticShapeComparison.CreateExamples();
            var second = SyntheticShapeComparison.CreateExamples();
            if (ReferenceEquals(first[0], second[0])) throw new InvalidOperationException("Shared sample.");
            RejectWrite(() => ((IList<SyntheticShapeComparison>)first)[0] = second[1]);
            RejectWrite(() => ((IList<Vec3>)first[0].Example)[0] = Vec3.UnitZ);
            RejectWrite(() => ((IList<double>)first[0].EdgeRatios)[0] = 0);
        }

        #endregion

        #region 测试辅助
        /// <summary>比较固定解析预期与有限浮点结果。</summary>
        /// <param name="expected">预期数值。</param>
        /// <param name="actual">实际数值。</param>
        /// <param name="name">断言名称。</param>
        private static void Near(double expected, double actual, string name)
        {
            if (double.IsNaN(actual) || double.IsInfinity(actual) || Math.Abs(expected - actual) > 1e-10)
                throw new InvalidOperationException(name + ": expected " + expected + ", actual " + actual);
        }

        /// <summary>使用固定的五个合成顶点执行普通索引诊断。</summary>
        /// <param name="faces">测试使用的三角面。</param>
        /// <returns>本次独立统计报告。</returns>
        private static MeshTopologyReport Inspect(params Triangle[] faces)
        {
            return MeshTopologyAnalyzer.Analyze(new TriangleMesh(new[] {
                Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ, new Vec3(1, 1, 1) }, faces));
        }

        /// <summary>执行单组检查；仅全部断言返回后打印通过标记。</summary>
        /// <param name="name">检查名称。</param>
        /// <param name="check">待执行的检查。</param>
        private static void Run(string name, Action check)
        {
            check();
            Console.WriteLine("PASS " + name);
        }

        /// <summary>检查两个示例角点的精确 UV 值是否一致。</summary>
        /// <param name="a">第一个角点。</param>
        /// <param name="b">第二个角点。</param>
        /// <returns>两个分量均相同时为 true。</returns>
        private static bool SameUv(UvPreviewCoordinate a, UvPreviewCoordinate b)
        {
            return a.U == b.U && a.V == b.V;
        }

        /// <summary>断言非法纹理坐标被拒绝。</summary>
        /// <param name="u">待检查横坐标。</param>
        /// <param name="v">待检查纵坐标。</param>
        private static void RejectUv(double u, double v)
        {
            try { new UvPreviewCoordinate(u, v); }
            catch (ArgumentOutOfRangeException) { return; }
            throw new InvalidOperationException("Invalid UV accepted.");
        }

        /// <summary>断言对只读集合的写入被拒绝。</summary>
        /// <param name="write">测试写入动作。</param>
        private static void RejectWrite(Action write)
        {
            try { write(); }
            catch (NotSupportedException) { return; }
            throw new InvalidOperationException("Read-only preview was writable.");
        }

        /// <summary>比较预期与实际计数。</summary>
        /// <param name="expected">预期值。</param>
        /// <param name="actual">实际值。</param>
        /// <param name="name">失败时报告的检查项。</param>
        private static void Equal(int expected, int actual, string name)
        {
            if (expected != actual)
                throw new InvalidOperationException(name + ": expected " + expected + ", actual " + actual);
        }
        #endregion
    }
}
