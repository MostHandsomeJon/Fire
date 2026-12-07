using System;
using System.IO;
using System.Security.Cryptography;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 通用离线文档字节流完整性检查。支持不可定位的顺序流，
    /// 不访问文件路径、不解析内容、不改变资源身份或版本。
    /// </summary>
    public static class ProjectResourceStreamIntegrity
    {
        /// <summary>固定读取缓冲区容量，独立于声明内容长度。</summary>
        private const int BufferSize = 64 * 1024;

        /// <summary>独立验证实际流长度及 SHA-256，消费流但不负责释放。</summary>
        /// <param name="source">位于起点的可读流；调用期间不得并发访问。</param>
        /// <param name="expected">预期长度和摘要。</param>
        /// <param name="maxBytes">允许读取的声明字节上限，不含一个末尾探测字节。</param>
        /// <returns>完整性状态；流契约错误或底层 I/O 异常直接抛出。</returns>
        public static ProjectResourceStoreStatus Verify(Stream source, ProjectResourceDigest expected,
            int maxBytes = ProjectResourceLimits.DefaultMaxResourceBytes)
        {
            return ReadCore(source, expected, maxBytes, false, out var ignored);
        }

        /// <summary>读取并验证原始字节，失败时不返回部分数组。</summary>
        /// <param name="source">独立可读流。</param>
        /// <param name="expected">预期长度和摘要。</param>
        /// <param name="maxBytes">单项容量上限。</param>
        /// <param name="bytes">成功时为已验证的独立内容，失败时为空。</param>
        /// <returns>完整性状态。</returns>
        internal static ProjectResourceStoreStatus ReadVerified(Stream source, ProjectResourceDigest expected,
            int maxBytes, out byte[] bytes)
        {
            return ReadCore(source, expected, maxBytes, true, out bytes);
        }

        /// <summary>统一实现有界读取、逐块散列、末尾探测及可选内容保留。</summary>
        /// <param name="source">源内容流。</param>
        /// <param name="expected">摘要声明。</param>
        /// <param name="maxBytes">容量限制。</param>
        /// <param name="retain">是否保留完整独立字节数组。</param>
        /// <param name="bytes">仅完整验证成功时发布。</param>
        /// <returns>长度、摘要或容量检查状态。</returns>
        private static ProjectResourceStoreStatus ReadCore(Stream source, ProjectResourceDigest expected,
            int maxBytes, bool retain, out byte[] bytes)
        {
            bytes = null;
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (maxBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxBytes));

            // 1、先验证容量及流起点，超限时不分配内容数组或读取流。
            if (expected.ByteLength > maxBytes) return ProjectResourceStoreStatus.LimitExceeded;
            if (!source.CanRead) throw new InvalidDataException("资源流不可读。");
            bool seekable = source.CanSeek;
            if (seekable && source.Position != 0)
                throw new InvalidDataException("资源流不位于起点。");
            if (seekable && source.Length != expected.ByteLength)
                return ProjectResourceStoreStatus.ContentLengthMismatch;

            // 2、仅使用固定大小的中间缓冲区与可选独立内容数组。
            // 不把完整候选数组交给外部 Stream.Read，避免暴露其写入范围。
            int length = checked((int)expected.ByteLength);
            var buffer = new byte[Math.Min(BufferSize, length)];
            var result = retain ? new byte[length] : null;
            int offset = 0;
            using (var algorithm = SHA256.Create())
            {
                while (offset < length)
                {
                    int requested = Math.Min(buffer.Length, length - offset);
                    int count = ReadChecked(source, buffer, requested, seekable, offset);
                    if (count == 0) return ProjectResourceStoreStatus.ContentLengthMismatch;

                    // 3、按实际读取数量更新摘要及内容，合法短读取不视为截断。
                    algorithm.TransformBlock(buffer, 0, count, buffer, 0);
                    if (retain) Buffer.BlockCopy(buffer, 0, result, offset, count);
                    offset += count;
                }

                // 4、只额外探测一个字节；使用同一 Read 契约，不依赖自定义 ReadByte。
                // 可定位流还需重新核对长度，防止读取期间长度发生变化。
                if (ReadChecked(source, buffer, 1, seekable, offset) != 0 ||
                    (seekable && source.Length != length))
                    return ProjectResourceStoreStatus.ContentLengthMismatch;

                // 5、全部长度检查通过后结束散列，与预期摘要精确比较。
                algorithm.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                var actual = new ProjectResourceDigest(length,
                    BitConverter.ToString(algorithm.Hash).Replace("-", string.Empty));
                if (!actual.HasSameContent(expected)) return ProjectResourceStoreStatus.ContentDigestMismatch;

                // 6、仅成功时交付完整独立内容；验证模式始终不分配完整内容数组。
                bytes = result;
                return ProjectResourceStoreStatus.Ready;
            }
        }

        /// <summary>读取一段内容，检查实际计数及可定位流游标。</summary>
        /// <param name="source">源流。</param>
        /// <param name="buffer">固定中间缓冲区。</param>
        /// <param name="requested">最大读取数量。</param>
        /// <param name="seekable">是否支持定位。</param>
        /// <param name="offset">读取前预期游标。</param>
        /// <returns>实际读取数量，零表示流末尾。</returns>
        private static int ReadChecked(Stream source, byte[] buffer, int requested, bool seekable, long offset)
        {
            int count = source.Read(buffer, 0, requested);
            // 拒绝负数、超额返回及错误游标；不将流实现错误解释为有效内容。
            if (count < 0 || count > requested || (seekable && source.Position != offset + count))
                throw new InvalidDataException("资源流读取计数或位置无效。");
            return count;
        }
    }
}
