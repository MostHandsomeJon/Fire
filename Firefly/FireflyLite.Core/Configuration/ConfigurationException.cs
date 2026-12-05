using System;

namespace FireflyLite.Core.Configuration
{
    /// <summary>
    /// 配置文件读取、校验或保存失败时抛出的异常。
    /// 异常消息会指明出错的文件路径和字段名；发生此异常时不会自动覆盖或回退原文件。
    /// </summary>
    public sealed class ConfigurationException : Exception
    {
        public ConfigurationException(string message, string filePath, string fieldName = null, Exception innerException = null)
            : base(BuildMessage(message, filePath, fieldName), innerException)
        {
            FilePath = filePath;
            FieldName = fieldName;
        }

        /// <summary>
        /// 出错的配置文件路径。
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// 出错的字段名；若是整份文件语法损坏则为 null。
        /// </summary>
        public string FieldName { get; }

        private static string BuildMessage(string message, string filePath, string fieldName)
        {
            string head = string.IsNullOrWhiteSpace(message) ? "配置文件无效。" : message;
            if (!string.IsNullOrWhiteSpace(fieldName))
            {
                return head + " 文件：" + filePath + "；字段：" + fieldName;
            }

            if (!string.IsNullOrWhiteSpace(filePath))
            {
                return head + " 文件：" + filePath;
            }

            return head;
        }
    }
}
