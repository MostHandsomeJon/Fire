using System;
using System.IO;
using System.Text;
using FireflyLite.Geometry;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Geometry
{
    /// <summary>离线 STL 解析、资源元数据及快照替换测试。</summary>
    [TestClass]
    public sealed class MeshImportTests
    {
        #region 字段与属性

        /// <summary>最小的单面 ASCII STL 示例。</summary>
        private const string Sample = "solid sample\nfacet normal 0 0 1\nouter loop\n" +
            "vertex 0 0 0\nvertex 1 0 0\nvertex 0 1 0\nendloop\nendfacet\nendsolid sample\n";

        #endregion

        #region 测试方法

        /// <summary>正常 ASCII 文件保留原坐标，默认单位未知。</summary>
        [TestMethod]
        public void Ascii_PreservesCoordinatesAndUnit()
        {
            var result = ReadText(Sample);
            Assert.IsTrue(result.Succeeded, result.Error);
            Assert.AreEqual(MeshLengthUnit.Unknown, result.Document.Unit);
            Assert.AreEqual(3, result.Document.Mesh.VertexCount);
            Assert.AreEqual(1, result.Document.Mesh.FaceCount);
            Assert.AreEqual(Vec3.UnitX, result.Document.Mesh.Vertices[1]);
            Assert.AreEqual(3, result.Validation.Topology.BoundaryEdgeCount);
        }

        /// <summary>二进制头以 solid 开始时仍正确识别为二进制。</summary>
        [TestMethod]
        public void Binary_SolidHeader()
        {
            using (var stream = MakeBinary())
            {
                var result = StlReader.Read(stream, "asset", "example", unit: MeshLengthUnit.Centimeter);
                Assert.IsTrue(result.Succeeded, result.Error);
                Assert.AreEqual(MeshLengthUnit.Centimeter, result.Document.Unit);
                Assert.AreEqual(Vec3.UnitY, result.Document.Mesh.Vertices[2]);
                Assert.IsTrue(stream.CanRead);
            }
        }

        /// <summary>截断二进制记录时整体失败。</summary>
        [TestMethod]
        public void Binary_Truncated()
        {
            using (var stream = MakeBinary())
            {
                stream.SetLength(stream.Length - 1);
                Assert.IsFalse(StlReader.Read(stream, "asset", "example").Succeeded);
            }
        }

        /// <summary>缺少结束语法时拒绝部分模型。</summary>
        [TestMethod]
        public void Ascii_MissingEnd()
        {
            var result = ReadText(Sample.Replace("endsolid sample", ""));
            Assert.IsFalse(result.Succeeded);
            Assert.IsNull(result.Document);
            Assert.IsNull(result.Validation);
        }

        /// <summary>非法数值不会进入网格。</summary>
        [TestMethod]
        public void Ascii_InvalidNumber()
        {
            Assert.IsFalse(ReadText(Sample.Replace("vertex 1 0 0", "vertex NaN 0 0")).Succeeded);
        }

        /// <summary>资源字节及面数量上限均生效。</summary>
        [TestMethod]
        public void Read_Limits()
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(Sample)))
            {
                Assert.IsFalse(StlReader.Read(stream, "asset", "example", maxBytes: 16).Succeeded);
            }

            string second = Sample.Replace("endsolid sample", Sample.Substring(Sample.IndexOf("facet", StringComparison.Ordinal),
                Sample.IndexOf("endsolid", StringComparison.Ordinal) - Sample.IndexOf("facet", StringComparison.Ordinal)) + "endsolid sample");
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(second)))
            {
                Assert.IsFalse(StlReader.Read(stream, "asset", "example", maxFaces: 1).Succeeded);
            }
        }

        /// <summary>空模型不能作为成功导入结果。</summary>
        [TestMethod]
        public void Ascii_Empty()
        {
            Assert.IsFalse(ReadText("solid sample\nendsolid sample\n").Succeeded);
        }

        /// <summary>不同索引的重合坐标面保留并记录诊断。</summary>
        [TestMethod]
        public void Validate_CoincidentVertices()
        {
            var result = ReadText(Sample.Replace("vertex 1 0 0", "vertex 0 0 0"));
            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual(1, result.Validation.CoincidentVertexFaceCount);
            Assert.AreEqual(0, result.Validation.Topology.RepeatedIndexFaceCount);
        }

        /// <summary>失败导入与过期结果均不覆盖当前快照。</summary>
        [TestMethod]
        public void Store_RejectsFailureAndStaleResult()
        {
            var store = new MeshSnapshotStore();
            long initial = store.Revision;
            var valid = ReadText(Sample);
            Assert.IsTrue(store.TryReplace(initial, valid));
            long current = store.Revision;
            Assert.IsFalse(store.TryReplace(current, ReadText("invalid")));
            Assert.IsFalse(store.TryReplace(initial, ReadText(Sample)));
            Assert.AreSame(valid.Document, store.Current);
            Assert.AreEqual(current, store.Revision);
        }

        /// <summary>清空资源后旧导入请求不得重新恢复显示。</summary>
        [TestMethod]
        public void Store_ClearInvalidatesOldRequest()
        {
            var store = new MeshSnapshotStore();
            long initial = store.Revision;
            store.Clear();
            Assert.IsFalse(store.TryReplace(initial, ReadText(Sample)));
            Assert.IsNull(store.Current);
        }

        #endregion

        #region 私有方法

        /// <summary>读取独立内存文本，不访问文件系统。</summary>
        /// <param name="text">测试 STL。</param>
        /// <returns>解析结果。</returns>
        private static MeshImportResult ReadText(string text)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(text)))
            {
                return StlReader.Read(stream, "asset", "example");
            }
        }

        /// <summary>构造一面标准二进制 STL 测试缓冲区。</summary>
        /// <returns>调用方负责释放的内存流。</returns>
        private static MemoryStream MakeBinary()
        {
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                byte[] header = new byte[80];
                Encoding.ASCII.GetBytes("solid binary example").CopyTo(header, 0);
                writer.Write(header);
                writer.Write(1U);
                foreach (float value in new float[] { 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0 })
                {
                    writer.Write(value);
                }
                writer.Write((ushort)0);
            }

            stream.Position = 0;
            return stream;
        }

        #endregion
    }
}
