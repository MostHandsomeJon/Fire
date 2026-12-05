using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;

namespace FireflyLite.Core.Configuration
{
    /// <summary>
    /// 配置文件的严格 JSON 读写。程序里所有配置文件都走这一个入口。
    /// 读取失败一律抛 <see cref="ConfigurationException"/>，不吞异常、不回退默认值、不改动损坏的文件；
    /// 写入先落临时文件再替换，避免写到一半把原配置写坏。
    /// </summary>
    public static class JsonConfigFile
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include
        };

        /// <summary>
        /// 读取必须存在的配置文件。文件不存在、内容为空或 JSON 损坏都会抛 <see cref="ConfigurationException"/>。
        /// </summary>
        /// <typeparam name="T">配置内容对应的类型。</typeparam>
        /// <param name="filePath">配置文件完整路径。</param>
        public static T Read<T>(string filePath) where T : class
        {
            // 1、文件必须存在。是否允许不存在由调用方先用 File.Exists 判断。
            if (!File.Exists(filePath))
            {
                throw new ConfigurationException("配置文件不存在。", filePath);
            }

            // 2、读出文本。被占用或没有权限时带上文件路径再抛。
            string json;
            try
            {
                json = File.ReadAllText(filePath, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new ConfigurationException("无法读取配置文件：" + ex.Message, filePath, null, ex);
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ConfigurationException("配置文件内容为空。", filePath);
            }

            // 3、解析。语法错误、类型不符都算损坏。
            try
            {
                T value = JsonConvert.DeserializeObject<T>(json, Settings);
                if (value == null)
                {
                    throw new ConfigurationException("配置文件内容为 null。", filePath);
                }

                return value;
            }
            catch (JsonException ex)
            {
                throw new ConfigurationException("配置文件 JSON 格式损坏：" + ex.Message, filePath, null, ex);
            }
        }

        /// <summary>
        /// 保存配置文件。目录不存在时自动创建；先写同目录临时文件，再替换目标文件。
        /// </summary>
        /// <typeparam name="T">配置内容对应的类型。</typeparam>
        /// <param name="filePath">配置文件完整路径。</param>
        /// <param name="value">要保存的内容。</param>
        public static void Write<T>(string filePath, T value) where T : class
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("文件路径不能为空。", nameof(filePath));
            }

            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            // 1、先序列化。序列化失败时磁盘上什么都不会动。
            string content = JsonConvert.SerializeObject(value, Settings);

            // 2、目录不存在就建。
            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // 3、写临时文件，成功后再替换目标；任何一步失败都清掉临时文件。
            string tempFile = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tempFile, content, Utf8NoBom);
                if (File.Exists(filePath))
                {
                    File.Replace(tempFile, filePath, null);
                }
                else
                {
                    File.Move(tempFile, filePath);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                TryDelete(tempFile);
                throw new ConfigurationException("保存配置文件失败：" + ex.Message, filePath, null, ex);
            }
            catch
            {
                TryDelete(tempFile);
                throw;
            }
        }

        /// <summary>
        /// 删除临时文件。删不掉也不影响上面要抛的异常。
        /// </summary>
        private static void TryDelete(string file)
        {
            try
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
            catch
            {
                // 临时文件残留不影响配置本身。
            }
        }
    }
}
