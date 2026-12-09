using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定示例的本地显示偏好存储；不访问工程文件、模型或设备数据。</summary>
    internal static class PreviewPreferencesStore
    {
        #region 格式与路径

        /// <summary>固定配置格式标识；不兼容格式不自动覆盖或迁移。</summary>
        private const string Header = "FireflyOfflineUvPreferences:1";

        /// <summary>配置文件允许的最大字节数。</summary>
        private const int MaxBytes = 4096;

        /// <summary>严格 UTF-8 编码，拒绝无效字节序列。</summary>
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        /// <summary>取得当前 Windows 用户的独立预览配置文件路径。</summary>
        /// <returns>LocalApplicationData 下的普通显示配置路径。</returns>
        internal static string DefaultPath()
        {
            string directory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(directory)) throw new InvalidOperationException("本地用户配置目录不可用。");
            return Path.Combine(directory, "FireflyLite", "OfflineUvViewer", "display.preferences");
        }

        #endregion

        #region 配置读取

        /// <summary>读取完整配置；缺失或无效时返回默认值，并明确说明回退原因。</summary>
        /// <param name="path">独立显示配置路径。</param>
        /// <param name="message">返回可显示的加载状态。</param>
        /// <returns>完整有效快照，或独立默认快照。</returns>
        internal static PreviewDisplayPreferences Load(string path, out string message)
        {
            try
            {
                // 1、限制读取字节数；解析成功前不向窗口发布部分配置。
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length > MaxBytes) throw new InvalidDataException("配置文件过大。");
                    var bytes = new byte[(int)stream.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int count = stream.Read(bytes, offset, bytes.Length - offset);
                        if (count == 0) throw new InvalidDataException("配置文件读取不完整。");
                        offset += count;
                    }
                    if (stream.ReadByte() != -1) throw new InvalidDataException("配置文件读取期间发生变化。");
                    var result = Parse(Utf8.GetString(bytes));
                    message = "已恢复显示配置";
                    return result;
                }
            }
            catch (FileNotFoundException) { message = "未保存显示配置，使用默认值"; }
            catch (DirectoryNotFoundException) { message = "未保存显示配置，使用默认值"; }
            catch (Exception ex) when (IsExpected(ex))
            {
                message = "显示配置读取失败，使用默认值：" + ex.Message;
            }
            return PreviewDisplayPreferences.Defaults();
        }

        /// <summary>严格解析固定格式；字段缺失、未知版本、重复或非法值均整体拒绝。</summary>
        /// <param name="content">完整配置文本。</param>
        /// <returns>验证后的独立显示偏好。</returns>
        private static PreviewDisplayPreferences Parse(string content)
        {
            using (var reader = new StringReader(content))
            {
                if (reader.ReadLine() != Header) throw new InvalidDataException("不支持的显示配置格式。");
                bool mesh = ReadBool(reader, "Mesh");
                bool labels = ReadBool(reader, "Labels");
                bool checker = ReadBool(reader, "Checker");
                bool opposite = ReadBool(reader, "Opposite");
                string sampleText = ReadValue(reader, "SampleIndex");
                if (!int.TryParse(sampleText, NumberStyles.None, CultureInfo.InvariantCulture, out int sample)
                    || sample < 0 || sample > 5)
                    throw new InvalidDataException("固定样本编号无效。");
                bool all = ReadBool(reader, "AllSamples");
                if (reader.ReadLine() != null) throw new InvalidDataException("显示配置包含额外字段。");
                return new PreviewDisplayPreferences(mesh, labels, checker, opposite, sample, all);
            }
        }

        /// <summary>读取一行固定名称的键值，不允许字段顺序或名称不匹配。</summary>
        /// <param name="reader">配置文本读取器。</param>
        /// <param name="key">预期字段名。</param>
        /// <returns>字段值。</returns>
        private static string ReadValue(StringReader reader, string key)
        {
            string line = reader.ReadLine();
            string prefix = key + "=";
            if (line == null || !line.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("显示配置缺少或错置字段：" + key);
            return line.Substring(prefix.Length);
        }

        /// <summary>读取固定布尔值，拒绝其他文本。</summary>
        /// <param name="reader">配置文本读取器。</param>
        /// <param name="key">预期字段名。</param>
        /// <returns>布尔值。</returns>
        private static bool ReadBool(StringReader reader, string key)
        {
            string value = ReadValue(reader, key);
            if (value == "True") return true;
            if (value == "False") return false;
            throw new InvalidDataException("显示配置开关无效：" + key);
        }

        #endregion

        #region 配置保存

        /// <summary>主动保存完整偏好，先写同目录临时文件，再替换目标。</summary>
        /// <param name="path">独立显示配置路径。</param>
        /// <param name="value">待保存的只读偏好。</param>
        /// <param name="message">返回成功或失败的状态说明。</param>
        /// <returns>文件提交成功为 true；普通 I/O 失败为 false。</returns>
        internal static bool Save(string path, PreviewDisplayPreferences value, out string message)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            string temporary = null;
            bool ownsTemporary = false;
            try
            {
                // 1、先在相同目录建立独占临时文件；失败不直接截断旧配置。
                string target = Path.GetFullPath(path);
                string directory = Path.GetDirectoryName(target);
                Directory.CreateDirectory(directory);
                temporary = Path.Combine(directory, ".display-" + Guid.NewGuid().ToString("N") + ".tmp");
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsTemporary = true;
                    byte[] bytes = Utf8.GetBytes(Serialize(value));
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                // 2、已有文件使用系统替换操作；首次保存使用同目录移动。
                //    不使用先删除旧配置的回退路径；并发冲突由普通 I/O 失败报告。
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
                ownsTemporary = false;
                message = "显示配置已保存";
                return true;
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                message = "显示配置保存失败：" + ex.Message;
                return false;
            }
            finally
            {
                // 3、只清理本次成功创建的临时文件；清理失败保留诊断而不覆盖原错误。
                if (ownsTemporary)
                    try { File.Delete(temporary); }
                    catch (Exception ex) when (IsExpected(ex)) { System.Diagnostics.Trace.TraceWarning(ex.ToString()); }
            }
        }

        /// <summary>生成固定顺序、固定文化的纯显示配置文本。</summary>
        /// <param name="value">待保存的只读偏好。</param>
        /// <returns>完整文本，不含任何几何或报告正文。</returns>
        private static string Serialize(PreviewDisplayPreferences value)
        {
            return string.Join("\n", Header, "Mesh=" + value.Mesh, "Labels=" + value.Labels,
                "Checker=" + value.Checker, "Opposite=" + value.Opposite,
                "SampleIndex=" + value.SampleIndex.ToString(CultureInfo.InvariantCulture),
                "AllSamples=" + value.AllSamples) + "\n";
        }

        /// <summary>判断可由配置窗口报告并安全回退的常见异常。</summary>
        /// <param name="error">捕获的异常。</param>
        /// <returns>属于普通配置读取或写入错误时为 true。</returns>
        private static bool IsExpected(Exception error) =>
            error is IOException || error is InvalidDataException || error is UnauthorizedAccessException ||
            error is SecurityException || error is DecoderFallbackException ||
            error is ArgumentException || error is NotSupportedException;

        #endregion
    }
}
