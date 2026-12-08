using System;
using System.IO;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>普通离线模型基本文件约束；不替代原生解析器或网格有效性验证。</summary>
    internal static class OfflineFilePolicy
    {
        public const long MaxModelBytes = 128L * 1024 * 1024;

        /// <summary>检查本地文件后缀、存在性、非空及大小限制。</summary>
        public static FileInfo ValidateModel(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("请选择模型文件。", nameof(path));
            var file = new FileInfo(path);
            bool supported = string.Equals(file.Extension, ".stl", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(file.Extension, ".ply", StringComparison.OrdinalIgnoreCase);
            if (!file.Exists || !supported || file.Length == 0 || file.Length > MaxModelBytes)
                throw new InvalidDataException("请选择非空且不超过 128 MiB 的 STL 或 PLY 文件。");
            return file;
        }
    }

    /// <summary>仅用于离线普通模型显示的表示方式。</summary>
    internal enum OfflineDisplayMode { Surface, Wireframe, Points }
}
