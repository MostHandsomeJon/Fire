using System;
using System.IO;
using System.Text;

namespace FireflyLite.Core.Helpers
{
    /// <summary>
    /// 文件操作辅助类
    /// </summary>
    public static class FileHelper
    {
        /// <summary>
        /// 读取文本文件内容
        /// </summary>
        public static string ReadText(string filePath, Encoding encoding = null)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"文件不存在: {filePath}");

            encoding = encoding ?? Encoding.UTF8;
            return File.ReadAllText(filePath, encoding);
        }

        /// <summary>
        /// 写入文本文件
        /// </summary>
        public static void WriteText(string filePath, string content, Encoding encoding = null)
        {
            encoding = encoding ?? Encoding.UTF8;

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(filePath, content, encoding);
        }

        /// <summary>
        /// 追加文本到文件
        /// </summary>
        public static void AppendText(string filePath, string content, Encoding encoding = null)
        {
            encoding = encoding ?? Encoding.UTF8;

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.AppendAllText(filePath, content, encoding);
        }

        /// <summary>
        /// 删除文件（如果存在）
        /// </summary>
        public static void DeleteIfExists(string filePath)
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// 确保目录存在
        /// </summary>
        public static void EnsureDirectoryExists(string directoryPath)
        {
            if (!string.IsNullOrEmpty(directoryPath) && !Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
        }
    }
}
