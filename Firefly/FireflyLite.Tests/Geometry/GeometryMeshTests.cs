using System;
using System.Collections.Generic;
using FireflyLite.Geometry;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Geometry
{
    /// <summary>离线索引网格所有权、结构校验及拓扑统计测试。</summary>
    [TestClass]
    public sealed class GeometryMeshTests
    {
        #region 测试方法

        /// <summary>输入数组后续变化不会污染网格快照。</summary>
        [TestMethod]
        public void Mesh_CopiesInput()
        {
            // 构造独立示例，检查契约及异常边界。
            var vertices = new[] { Vec3.Zero, Vec3.UnitX, Vec3.UnitY };
            var faces = new[] { new Triangle(0, 1, 2) };
            var mesh = new TriangleMesh(vertices, faces);
            vertices[0] = Vec3.UnitZ;
            faces[0] = new Triangle(2, 2, 2);
            Assert.AreEqual(Vec3.Zero, mesh.Vertices[0]);
            Assert.AreEqual(0, mesh.Faces[0].A);
            Assert.AreNotEqual(mesh.MeshId, new TriangleMesh(vertices, faces).MeshId);
        }

        /// <summary>对只读视图的修改被拒绝。</summary>
        [TestMethod]
        public void Mesh_ReadOnlyViews()
        {
            // 构造独立示例，检查契约及异常边界。
            var mesh = MakeMesh(new Triangle(0, 1, 2));
            Assert.ThrowsException<NotSupportedException>(() => ((IList<Vec3>)mesh.Vertices)[0] = Vec3.UnitZ);
            Assert.ThrowsException<NotSupportedException>(() => ((IList<Triangle>)mesh.Faces)[0] = new Triangle(0, 0, 0));
        }

        /// <summary>负索引、越界索引拒绝整个网格。</summary>
        [TestMethod]
        public void Mesh_InvalidIndex()
        {
            // 构造独立示例，检查契约及异常边界。
            Assert.ThrowsException<ArgumentException>(() => MakeMesh(new Triangle(-1, 1, 2)));
            Assert.ThrowsException<ArgumentException>(() => MakeMesh(new Triangle(0, 1, 5)));
        }

        /// <summary>非有限坐标被拒绝，即使未被任何面引用。</summary>
        [TestMethod]
        public void Mesh_NonFinite()
        {
            // 构造独立示例，检查契约及异常边界。
            Assert.ThrowsException<ArgumentException>(() => new TriangleMesh(
                new[] { new Vec3(double.NaN, 0, 0) }, new Triangle[0]));
        }

        /// <summary>空网格具有明确的空边界和零统计。</summary>
        [TestMethod]
        public void Mesh_Empty()
        {
            // 构造独立示例，检查契约及异常边界。
            var mesh = new TriangleMesh(new Vec3[0], new Triangle[0]);
            Assert.IsFalse(mesh.Bounds.IsValid);
            Assert.AreEqual(0, mesh.VertexCount);
            Assert.AreEqual(0, MeshTopologyAnalyzer.Analyze(mesh).BoundaryEdgeCount);
        }

        /// <summary>边界定义包含全部顶点而非仅引用顶点。</summary>
        [TestMethod]
        public void Mesh_BoundsIncludesUnused()
        {
            // 构造独立示例，检查契约及异常边界。
            var mesh = MakeMesh(new Triangle(0, 1, 2));
            Assert.AreEqual(new Vec3(1, 1, 1), mesh.Bounds.Max);
            Assert.AreEqual(2, MeshTopologyAnalyzer.Analyze(mesh).UnusedVertexCount);
        }

        /// <summary>两个三角面共享一条无向边。</summary>
        [TestMethod]
        public void Topology_SharedEdge()
        {
            // 构造独立示例，检查契约及异常边界。
            var mesh = MakeMesh(new Triangle(0, 1, 2), new Triangle(1, 0, 3));
            var report = MeshTopologyAnalyzer.Analyze(mesh);
            Assert.AreEqual(mesh.MeshId, report.MeshId);
            Assert.AreEqual(4, report.BoundaryEdgeCount);
            Assert.AreEqual(1, report.TwoFaceEdgeCount);
            Assert.AreEqual(0, report.NonManifoldEdgeCount);
        }

        /// <summary>第三个面引用同一边时必须归为非流形。</summary>
        [TestMethod]
        public void Topology_ThreeFaces()
        {
            // 构造独立示例，检查契约及异常边界。
            var report = MeshTopologyAnalyzer.Analyze(MakeMesh(
                new Triangle(0, 1, 2), new Triangle(1, 0, 3), new Triangle(0, 1, 4)));
            Assert.AreEqual(6, report.BoundaryEdgeCount);
            Assert.AreEqual(0, report.TwoFaceEdgeCount);
            Assert.AreEqual(1, report.NonManifoldEdgeCount);
        }

        /// <summary>重复索引面保留用于诊断，不计入边统计。</summary>
        [TestMethod]
        public void Topology_RepeatedIndex()
        {
            // 构造独立示例，检查契约及异常边界。
            var mesh = MakeMesh(new Triangle(0, 0, 1));
            var report = MeshTopologyAnalyzer.Analyze(mesh);
            Assert.AreEqual(1, mesh.FaceCount);
            Assert.AreEqual(1, report.RepeatedIndexFaceCount);
            Assert.AreEqual(0, report.BoundaryEdgeCount);
            Assert.AreEqual(3, report.UnusedVertexCount);
        }

        /// <summary>坐标相同但索引不同的顶点不自动合并。</summary>
        [TestMethod]
        public void Topology_DoesNotWeld()
        {
            // 构造独立示例，检查契约及异常边界。
            var vertices = new[] { Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.Zero, Vec3.UnitX, Vec3.UnitZ };
            var mesh = new TriangleMesh(vertices, new[] { new Triangle(0, 1, 2), new Triangle(3, 4, 5) });
            var report = MeshTopologyAnalyzer.Analyze(mesh);
            Assert.AreEqual(6, mesh.VertexCount);
            Assert.AreEqual(6, report.BoundaryEdgeCount);
            Assert.AreEqual(0, report.TwoFaceEdgeCount);
        }

        #endregion

        #region 私有方法

        /// <summary>创建固定五顶点的离线测试网格。</summary>
        /// <param name="faces">三角面索引。</param>
        /// <returns>独立网格实例。</returns>
        private static TriangleMesh MakeMesh(params Triangle[] faces)
        {
            return new TriangleMesh(new[] { Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ,
                new Vec3(1, 1, 1) }, faces);
        }

        #endregion
    }
}
