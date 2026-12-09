using System;
using FireflyLite.Geometry;

namespace FireflyLite.Geometry.Checks
{
    /// <summary>普通合成网格的独立拓扑诊断回归，不引用设备、UI 或原生 SDK。</summary>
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
                Console.WriteLine("Geometry topology checks: 7 / 7");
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

        #region 测试辅助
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
