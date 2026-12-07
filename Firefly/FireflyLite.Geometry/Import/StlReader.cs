using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 通用离线 STL 显示文件读取器。支持二进制及单 solid ASCII 文件。
    /// 保留每个面的三个顶点，不焊接、不换算单位、不使用文件法线。
    /// 不关闭调用方提供的流；不访问设备、外部 SDK 或文件系统。
    /// </summary>
    public static class StlReader
    {
        #region 字段与属性

        /// <summary>默认文件字节上限，防止无限读取；调用方可明确调整。</summary>
        public const int DefaultMaxBytes = 64 * 1024 * 1024;

        /// <summary>默认三角面数量上限。</summary>
        public const int DefaultMaxFaces = 1000000;

        #endregion

        #region 公共方法

        /// <summary>从流的当前位置读取离线 STL，解析失败不返回部分文档。</summary>
        /// <param name="stream">可读流，所有权归调用方。</param>
        /// <param name="resourceId">资源稳定标识。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="source">来源分类。</param>
        /// <param name="unit">调用方声明的单位；默认未知。</param>
        /// <param name="maxBytes">允许的最大输入字节数。</param>
        /// <param name="maxFaces">允许的最大三角面数。</param>
        /// <returns>独立导入结果及诊断。</returns>
        public static MeshImportResult Read(Stream stream, string resourceId, string name,
            MeshSourceKind source = MeshSourceKind.ExternalFile, MeshLengthUnit unit = MeshLengthUnit.Unknown,
            int maxBytes = DefaultMaxBytes, int maxFaces = DefaultMaxFaces)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (!stream.CanRead)
            {
                throw new ArgumentException("流不可读。", nameof(stream));
            }

            if (maxBytes <= 0 || maxFaces <= 0 || maxFaces > int.MaxValue / 3)
            {
                throw new ArgumentOutOfRangeException("文件或面数量上限无效。");
            }

            try
            {
                // 1、限制输入大小，并复制到内部缓冲区。支持不可寻址流。
                byte[] bytes = ReadBounded(stream, maxBytes);
                if (bytes.Length == 0)
                {
                    throw new FormatException("STL 文件为空。");
                }

                // 2、先根据标准二进制长度识别格式，而不是仅凭 solid 前缀。
                //    二进制头同样可能以 solid 开头。
                var points = new List<Vec3>();
                var faces = new List<Triangle>();
                uint count = bytes.Length >= 84 ? ReadCount(bytes) : 0;
                bool binary = bytes.Length >= 84 && 84L + 50L * count == bytes.Length;
                if (binary)
                {
                    ReadBinary(bytes, count, maxFaces, points, faces);
                }
                else
                {
                    ReadAscii(bytes, maxFaces, points, faces);
                }

                if (faces.Count == 0)
                {
                    throw new FormatException("STL 不含三角面。");
                }

                // 3、全部解析后构造统一网格及文档，失败时不发布部分数据。
                var mesh = new TriangleMesh(points, faces);
                return MeshImportResult.Success(new MeshDocument(resourceId, name, source, unit, mesh));
            }
            catch (FormatException ex)
            {
                return MeshImportResult.Failure(ex.Message);
            }
            catch (IOException ex)
            {
                return MeshImportResult.Failure("STL 读取失败：" + ex.Message);
            }
            catch (ArgumentException ex)
            {
                return MeshImportResult.Failure("STL 数据或资源信息无效：" + ex.Message);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>分块读取并限制总字节数，不释放输入流。</summary>
        /// <param name="stream">调用方输入流。</param>
        /// <param name="limit">字节上限。</param>
        /// <returns>完整输入缓冲区。</returns>
        private static byte[] ReadBounded(Stream stream, int limit)
        {
            using (var buffer = new MemoryStream())
            {
                byte[] chunk = new byte[8192];
                int read;
                while ((read = stream.Read(chunk, 0, chunk.Length)) != 0)
                {
                    if (buffer.Length + read > limit)
                    {
                        throw new FormatException("STL 超出文件大小上限。");
                    }

                    buffer.Write(chunk, 0, read);
                }

                return buffer.ToArray();
            }
        }

        /// <summary>读取二进制 STL 的小端无符号面数量。</summary>
        /// <param name="bytes">至少包含 84 字节的缓冲区。</param>
        /// <returns>声明面数。</returns>
        private static uint ReadCount(byte[] bytes)
        {
            return (uint)bytes[80] | ((uint)bytes[81] << 8) |
                ((uint)bytes[82] << 16) | ((uint)bytes[83] << 24);
        }

        /// <summary>读取标准固定长度二进制三角面记录。</summary>
        /// <param name="bytes">完整输入。</param>
        /// <param name="count">声明面数。</param>
        /// <param name="limit">面数量上限。</param>
        /// <param name="points">顶点输出。</param>
        /// <param name="faces">面输出。</param>
        private static void ReadBinary(byte[] bytes, uint count, int limit, List<Vec3> points, List<Triangle> faces)
        {
            if (count > (uint)limit)
            {
                throw new FormatException("STL 超出三角面数量上限。");
            }

            using (var stream = new MemoryStream(bytes, false))
            using (var reader = new BinaryReader(stream))
            {
                stream.Position = 84;
                for (uint i = 0; i < count; i++)
                {
                    // 跳过存储法线；它不参与当前离线显示网格的构建。
                    stream.Position += 12;
                    Vec3 a = ReadPoint(reader);
                    Vec3 b = ReadPoint(reader);
                    Vec3 c = ReadPoint(reader);
                    reader.ReadUInt16(); // 属性字段暂不解释。
                    AppendFace(points, faces, a, b, c);
                }
            }
        }

        /// <summary>读取三个小端单精度坐标并扩展为双精度。</summary>
        /// <param name="reader">内部二进制读取器。</param>
        /// <returns>原始坐标。</returns>
        private static Vec3 ReadPoint(BinaryReader reader)
        {
            return new Vec3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        /// <summary>按标准逐行语法读取单 solid 文本文件。</summary>
        /// <param name="bytes">完整输入缓冲区。</param>
        /// <param name="limit">面数量上限。</param>
        /// <param name="points">顶点输出。</param>
        /// <param name="faces">面输出。</param>
        private static void ReadAscii(byte[] bytes, int limit, List<Vec3> points, List<Triangle> faces)
        {
            // 1、严格 UTF-8 解码；损坏的二进制文件不能作为有效文本悄悄通过。
            using (var stream = new MemoryStream(bytes, false))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), false))
            {
                string[] tokens = NextTokens(reader);
                if (tokens == null || !Word(tokens[0].TrimStart('\uFEFF'), "solid"))
                {
                    throw new FormatException("无法识别 STL 格式或二进制长度不一致。");
                }

                // 2、逐面检查完整 facet / outer loop / vertex / endloop / endfacet 结构。
                while (true)
                {
                    tokens = NextTokens(reader);
                    if (tokens == null)
                    {
                        throw new FormatException("ASCII STL 缺少 endsolid。");
                    }

                    if (Word(tokens[0], "endsolid"))
                    {
                        if (NextTokens(reader) != null)
                        {
                            throw new FormatException("ASCII STL 包含额外内容；当前仅支持单 solid。");
                        }

                        return;
                    }

                    if (faces.Count >= limit)
                    {
                        throw new FormatException("STL 超出三角面数量上限。");
                    }

                    if (tokens.Length != 5 || !Word(tokens[0], "facet") || !Word(tokens[1], "normal"))
                    {
                        throw new FormatException("ASCII STL facet normal 语法无效。");
                    }

                    // 法线不用于显示模型，但文本数值语法必须完整。
                    ParseNumber(tokens[2]);
                    ParseNumber(tokens[3]);
                    ParseNumber(tokens[4]);
                    Expect(reader, "outer", "loop");
                    Vec3 a = ReadVertex(reader);
                    Vec3 b = ReadVertex(reader);
                    Vec3 c = ReadVertex(reader);
                    Expect(reader, "endloop");
                    Expect(reader, "endfacet");
                    AppendFace(points, faces, a, b, c);
                }
            }
        }

        /// <summary>读取下一个非空行的字段，使用空白分隔。</summary>
        /// <param name="reader">内部文本读取器。</param>
        /// <returns>字段数组；文件结束时为空引用。</returns>
        private static string[] NextTokens(StreamReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length > 0)
                {
                    return tokens;
                }
            }

            return null;
        }

        /// <summary>检查下一行是否与指定关键字序列完全一致。</summary>
        /// <param name="reader">文本读取器。</param>
        /// <param name="expected">关键字序列。</param>
        private static void Expect(StreamReader reader, params string[] expected)
        {
            string[] tokens = NextTokens(reader);
            if (tokens == null || tokens.Length != expected.Length)
            {
                throw new FormatException("ASCII STL 缺少：" + string.Join(" ", expected));
            }

            for (int i = 0; i < expected.Length; i++)
            {
                if (!Word(tokens[i], expected[i]))
                {
                    throw new FormatException("ASCII STL 关键字错误：" + string.Join(" ", expected));
                }
            }
        }

        /// <summary>读取完整顶点行。</summary>
        /// <param name="reader">文本读取器。</param>
        /// <returns>有限三维坐标。</returns>
        private static Vec3 ReadVertex(StreamReader reader)
        {
            string[] tokens = NextTokens(reader);
            if (tokens == null || tokens.Length != 4 || !Word(tokens[0], "vertex"))
            {
                throw new FormatException("ASCII STL vertex 语法无效。");
            }

            return new Vec3(ParseNumber(tokens[1]), ParseNumber(tokens[2]), ParseNumber(tokens[3]));
        }

        /// <summary>使用固定区域语言解析有限数值，不接受千位分隔符。</summary>
        /// <param name="token">数值字段。</param>
        /// <returns>有限数值。</returns>
        private static double ParseNumber(string token)
        {
            double value;
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new FormatException("ASCII STL 包含非法数值。");
            }

            return value;
        }

        /// <summary>比较关键字，兼容大小写差异。</summary>
        /// <param name="actual">实际字段。</param>
        /// <param name="expected">期望关键字。</param>
        /// <returns>相等时为 true。</returns>
        private static bool Word(string actual, string expected)
        {
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>追加一个三角面，保留 STL 面内坐标和原始顺序。</summary>
        /// <param name="points">顶点列表。</param>
        /// <param name="faces">面列表。</param>
        /// <param name="a">第一个顶点。</param>
        /// <param name="b">第二个顶点。</param>
        /// <param name="c">第三个顶点。</param>
        private static void AppendFace(List<Vec3> points, List<Triangle> faces, Vec3 a, Vec3 b, Vec3 c)
        {
            if (!a.IsFinite || !b.IsFinite || !c.IsFinite)
            {
                throw new FormatException("STL 顶点非有限，面索引：" + faces.Count);
            }

            int first = points.Count;
            points.Add(a);
            points.Add(b);
            points.Add(c);
            faces.Add(new Triangle(first, first + 1, first + 2));
        }

        #endregion
    }
}
