using System;
using System.IO;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 普通离线模型基本文件约束；不替代原生解析器或网格有效性验证。
    /// </summary>
    internal static class ModelFilePolicy
    {
        #region 文件限制

        /// <summary>
        /// 基础文件字节上限，不等同解码后内存上限。
        /// </summary>
        public const long MaxModelBytes = 128L * 1024 * 1024;

        #endregion

        #region 文件校验

        /// <summary>
        /// 检查本地文件后缀、存在性、非空及大小限制。
        /// </summary>
        /// <param name="path">用户选定的本地普通模型路径。</param>
        /// <returns>通过基本文件约束的 FileInfo；不代表文件已被原生解析。</returns>
        public static FileInfo ValidateModel(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("请选择模型文件。", nameof(path));
            }
            // 后缀比较不区分大小写；先检查文件属性，不在此方法读取模型内容。
            var file = new FileInfo(path);
            bool supported = string.Equals(file.Extension, ".stl", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(file.Extension, ".ply", StringComparison.OrdinalIgnoreCase);
            if (!file.Exists || !supported || file.Length == 0 || file.Length > MaxModelBytes)
            {
                throw new InvalidDataException("请选择非空且不超过 128 MiB 的 STL 或 PLY 文件。");
            }
            return file;
        }

        #endregion
    }
}
