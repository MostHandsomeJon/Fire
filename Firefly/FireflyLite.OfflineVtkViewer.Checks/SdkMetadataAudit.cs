using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security;
using System.Xml;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>只检查独立浏览项目声明的托管程序集身份，不执行 SDK 或设备代码。</summary>
    internal static class SdkMetadataAudit
    {
        /// <summary>保存一次元数据审查结果；匹配不等于可加载、可渲染或可信签名。</summary>
        internal sealed class Result
        {
            public string FileName { get; }
            public string Status { get; }
            public string Detail { get; }
            public bool Matches => Status == "MATCH";
            public Result(string fileName, string status, string detail)
            {
                FileName = fileName;
                Status = status;
                Detail = detail;
            }
        }

        /// <summary>从独立项目文件读取两个明确声明的程序集，避免维护第二份版本常量。</summary>
        public static AssemblyName[] ReadDeclarations(string projectPath)
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            var document = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(projectPath, settings))
                document.Load(reader);

            // 只读取指定的两个托管依赖；不解释 MSBuild 表达式、不执行项目文件。
            var found = new Dictionary<string, AssemblyName>(StringComparer.OrdinalIgnoreCase);
            foreach (XmlNode node in document.SelectNodes("//*[local-name()='Reference']"))
            {
                var include = node.Attributes?["Include"]?.Value;
                if (string.IsNullOrWhiteSpace(include)) continue;
                var simpleName = include.Split(',')[0].Trim();
                if (!string.Equals(simpleName, "Kitware.VTK", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(simpleName, "Kitware.mummy.Runtime", StringComparison.OrdinalIgnoreCase)) continue;
                if (found.ContainsKey(simpleName)) throw new InvalidDataException("重复程序集声明：" + simpleName);

                var identity = new AssemblyName(include);
                // .NET Framework 的架构字段单独解析，避免依赖显示名称格式的隐含行为。
                foreach (string part in include.Split(','))
                {
                    string[] pair = part.Split(new[] { '=' }, 2);
                    if (pair.Length == 2 && string.Equals(pair[0].Trim(), "processorArchitecture", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!Enum.TryParse(pair[1].Trim(), true, out ProcessorArchitecture architecture) ||
                            architecture == ProcessorArchitecture.None || !Enum.IsDefined(typeof(ProcessorArchitecture), architecture))
                            throw new InvalidDataException("无效的架构声明：" + simpleName);
                        identity.ProcessorArchitecture = architecture;
                    }
                }
                if (identity.Version == null || identity.GetPublicKeyToken() == null ||
                    identity.GetPublicKeyToken().Length != 8 ||
                    identity.ProcessorArchitecture == ProcessorArchitecture.None)
                    throw new InvalidDataException("程序集声明缺少版本、标识或架构：" + simpleName);
                found.Add(simpleName, identity);
            }
            if (found.Count != 2) throw new InvalidDataException("独立浏览项目必须恰好声明两项指定依赖。");
            return new[] { found["Kitware.VTK"], found["Kitware.mummy.Runtime"] };
        }

        /// <summary>逐项比较声明与实际程序集身份，不验证强名称签名或原生依赖。</summary>
        public static string[] Compare(AssemblyName expected, AssemblyName actual)
        {
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (actual == null) throw new ArgumentNullException(nameof(actual));
            var differences = new List<string>();
            if (!string.Equals(expected.Name, actual.Name, StringComparison.OrdinalIgnoreCase))
                differences.Add("Name");
            if (!Equals(expected.Version, actual.Version)) differences.Add("Version");
            if (!string.Equals(expected.CultureName ?? "", actual.CultureName ?? "", StringComparison.OrdinalIgnoreCase))
                differences.Add("Culture");
            if (!string.Equals(Token(expected), Token(actual), StringComparison.Ordinal))
                differences.Add("PublicKeyToken");
            if (expected.ProcessorArchitecture != actual.ProcessorArchitecture)
                differences.Add("ProcessorArchitecture");
            return differences.ToArray();
        }

        /// <summary>从既有文件读取程序集标识；缺失、无效及读取错误分别报告。</summary>
        public static Result Inspect(string directory, AssemblyName expected)
        {
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("目录不能为空。", nameof(directory));
            string fileName = expected.Name + ".dll";
            // 只允许普通文件名，不将项目声明解释为外部路径。
            if (fileName != Path.GetFileName(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidDataException("无效程序集文件名。");
            string path = Path.Combine(directory, fileName);
            try
            {
                var actual = AssemblyName.GetAssemblyName(path);
                var differences = Compare(expected, actual);
                return new Result(fileName, differences.Length == 0 ? "MATCH" : "MISMATCH",
                    differences.Length == 0 ? actual.FullName : string.Join(", ", differences) + " | " + actual.FullName);
            }
            catch (FileNotFoundException ex) { return new Result(fileName, "MISSING", ex.Message); }
            catch (DirectoryNotFoundException ex) { return new Result(fileName, "MISSING", ex.Message); }
            catch (BadImageFormatException ex) { return new Result(fileName, "INVALID_IMAGE", ex.Message); }
            catch (IOException ex) { return new Result(fileName, "READ_ERROR", ex.Message); }
            catch (UnauthorizedAccessException ex) { return new Result(fileName, "READ_ERROR", ex.Message); }
            catch (SecurityException ex) { return new Result(fileName, "READ_ERROR", ex.Message); }
        }

        /// <summary>统一公钥标识格式，空标识不与有效标识匹配。</summary>
        private static string Token(AssemblyName identity)
        {
            var token = identity.GetPublicKeyToken();
            return token == null ? "" : BitConverter.ToString(token);
        }
    }
}
