using System;
using System.Security.Cryptography;

namespace FireflyLite.Model.Project
{
    /// <summary>不可变原始字节长度和 SHA-256 摘要；不包含文件路径或资源身份。</summary>
    public sealed class ProjectResourceDigest
    {
        /// <summary>原始内容字节长度，必须为正。</summary>
        public long ByteLength { get; }

        /// <summary>64 位小写十六进制 SHA-256 文本。</summary>
        public string Sha256 { get; }

        /// <summary>建立外部声明的内容摘要，不代表内容已验证。</summary>
        /// <param name="byteLength">声明的原始字节长度。</param>
        /// <param name="sha256">64 个十六进制字符，大小写均可。</param>
        public ProjectResourceDigest(long byteLength, string sha256)
        {
            // 1、拒绝无效长度及摘要格式，不接受截断值或隐式补齐。
            if (byteLength <= 0) throw new ArgumentOutOfRangeException(nameof(byteLength));
            if (sha256 == null || sha256.Length != 64)
                throw new ArgumentException("SHA-256 摘要必须为 64 个十六进制字符。", nameof(sha256));
            foreach (char c in sha256)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                    throw new ArgumentException("SHA-256 摘要含有非法字符。", nameof(sha256));

            // 2、规范化文本表现形式，不改变摘要所代表的内容。
            ByteLength = byteLength;
            Sha256 = sha256.ToLowerInvariant();
        }

        /// <summary>对已有内存字节计算 SHA-256 摘要，不访问文件。</summary>
        /// <param name="bytes">非空原始内容；调用期间不得并发修改。</param>
        /// <returns>长度和摘要组成的不可变记录。</returns>
        public static ProjectResourceDigest Compute(byte[] bytes)
        {
            // 1、资源仓库不接受空内容，摘要计算沿用相同边界。
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length == 0) throw new ArgumentException("原始内容不能为空。", nameof(bytes));

            // 2、使用框架 SHA-256 实现，不使用资源键的内存哈希作为内容摘要。
            using (var algorithm = SHA256.Create())
            {
                var hash = algorithm.ComputeHash(bytes);
                return new ProjectResourceDigest(bytes.LongLength, BitConverter.ToString(hash).Replace("-", string.Empty));
            }
        }

        /// <summary>比较长度和规范化 SHA-256 文本。</summary>
        /// <param name="other">另一份内容摘要。</param>
        /// <returns>两个字段均一致时返回 true；不表示来源身份相同。</returns>
        public bool HasSameContent(ProjectResourceDigest other)
        {
            // 资源身份和版本仍由独立的 ProjectResourceKey 管理。
            return other != null && ByteLength == other.ByteLength &&
                string.Equals(Sha256, other.Sha256, StringComparison.Ordinal);
        }
    }
}
