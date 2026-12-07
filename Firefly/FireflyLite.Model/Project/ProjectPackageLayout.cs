using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>离线工程容器逻辑布局，仅定义包内名称和声明边界，不执行压缩或文件访问。</summary>
    public static class ProjectPackageLayout
    {
        /// <summary>离线工程文件扩展名，不作为文件内容识别的唯一依据。</summary>
        public const string Extension = ".firefly";

        /// <summary>格式标识，独立于普通 ODOC 文档；后续读取器必须核对实际内容。</summary>
        public const string FormatId = "firefly.offline-project";

        /// <summary>内部存储契约修订号，不属于用户可编辑的工程版本信息。</summary>
        public const int SchemaRevision = 1;

        /// <summary>格式声明条目。</summary>
        public const string FormatEntry = "format.json";
        /// <summary>工程基础描述条目。</summary>
        public const string ProjectEntry = "project.json";
        /// <summary>有序离线对象原稿条目。</summary>
        public const string ObjectsEntry = "objects.json";
        /// <summary>正式资源元数据与摘要清单条目。</summary>
        public const string ResourcesEntry = "resources.json";

        /// <summary>格式声明的解压字节上限。</summary>
        public const int MaxFormatBytes = 4 * 1024;
        /// <summary>工程描述的解压字节上限。</summary>
        public const int MaxProjectBytes = 1024 * 1024;
        /// <summary>对象原稿的解压字节上限。</summary>
        public const int MaxObjectsBytes = 16 * 1024 * 1024;
        /// <summary>资源清单的解压字节上限。</summary>
        public const int MaxResourcesBytes = 4 * 1024 * 1024;

        /// <summary>从准确资源联合键生成唯一规范包内名称。</summary>
        /// <param name="key">有效资源键。</param>
        /// <returns>仅含固定前缀及小写 GUID 的包内名称，不是操作系统路径。</returns>
        public static string GetResourcePath(ProjectResourceKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));

            // 不使用原始显示文件名、扩展名或用户输入的目录，避免命名冲突和路径歧义。
            return "assets/" + key.ResourceId.ToString("N") + "/" +
                key.ContentVersion.ToString("N") + ".bin";
        }

        /// <summary>识别严格规范的资源条目名称，不修正外部名称。</summary>
        /// <param name="name">容器中实际声明的名称。</param>
        /// <param name="key">成功时返回准确资源键，否则为空。</param>
        /// <returns>完全符合规范时返回 true。</returns>
        public static bool TryGetResourceKey(string name, out ProjectResourceKey key)
        {
            key = null;

            // 1、只接受固定长度和固定层级，拒绝绝对路径、反斜杠及任意额外段。
            if (name == null || name.Length != 76 ||
                !name.StartsWith("assets/", StringComparison.Ordinal) ||
                name[39] != '/' || !name.EndsWith(".bin", StringComparison.Ordinal))
                return false;

            // 2、双标识必须合法且非空；不接受其他 GUID 文本格式。
            if (!Guid.TryParseExact(name.Substring(7, 32), "N", out var id) ||
                !Guid.TryParseExact(name.Substring(40, 32), "N", out var version) ||
                id == Guid.Empty || version == Guid.Empty)
                return false;

            // 3、重新生成规范名称并逐字符比较，拒绝大小写别名及隐式规范化。
            var candidate = new ProjectResourceKey(id, version);
            if (!string.Equals(name, GetResourcePath(candidate), StringComparison.Ordinal))
                return false;
            key = candidate;
            return true;
        }

        /// <summary>查询固定元数据条目的解压长度上限。</summary>
        /// <param name="name">准确条目名称。</param>
        /// <returns>已知元数据条目上限；其他名称返回零。</returns>
        internal static int GetMetadataLimit(string name)
        {
            // 固定名称区分大小写，不进行路径修复或后缀推断。
            switch (name)
            {
                case FormatEntry: return MaxFormatBytes;
                case ProjectEntry: return MaxProjectBytes;
                case ObjectsEntry: return MaxObjectsBytes;
                case ResourcesEntry: return MaxResourcesBytes;
                default: return 0;
            }
        }
    }

    /// <summary>容器目录中单个条目的不可变名称和声明解压长度。</summary>
    public sealed class ProjectPackageEntry
    {
        /// <summary>实际声明的包内名称，不进行自动修正。</summary>
        public string Name { get; }
        /// <summary>声明的解压字节数，不代表实际内容已经验证。</summary>
        public long ByteLength { get; }

        /// <summary>构造单个目录声明。</summary>
        /// <param name="name">原始包内名称。</param>
        /// <param name="byteLength">正的声明解压长度。</param>
        public ProjectPackageEntry(string name, long byteLength)
        {
            // 仅验证基本参数；规范名称及分类容量由完整目录统一核对。
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("条目名称不能为空。", nameof(name));
            if (byteLength <= 0) throw new ArgumentOutOfRangeException(nameof(byteLength));
            Name = name;
            ByteLength = byteLength;
        }
    }

    /// <summary>
    /// 离线工程目录的只读预检结果。仅检查声明名称、长度、数量及清单匹配，
    /// 不证明实际解压内容、JSON、摘要或文件来源有效。
    /// </summary>
    public sealed class ProjectPackageDirectory
    {
        /// <summary>已验证名称的目录快照。</summary>
        public IReadOnlyList<ProjectPackageEntry> Entries { get; }
        /// <summary>资源条目数量，不含四个元数据条目。</summary>
        public int ResourceCount { get; }
        /// <summary>资源条目声明的合计解压字节数，不含元数据。</summary>
        public long ResourceBytes { get; }
        /// <summary>所有元数据条目声明的合计解压字节数。</summary>
        public long MetadataBytes { get; }

        /// <summary>验证目录并冻结声明快照；未知或重复条目直接拒绝。</summary>
        /// <param name="entries">容器的全部目录条目，包括任何未知或重复项。</param>
        /// <param name="limits">可选资源容量策略，默认沿用工程仓库策略。</param>
        public ProjectPackageDirectory(IEnumerable<ProjectPackageEntry> entries, ProjectResourceLimits limits = null)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            limits = limits ?? new ProjectResourceLimits();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<ProjectPackageEntry>();
            int resourceCount = 0;
            long resourceBytes = 0;
            long metadataBytes = 0;

            // 1、逐项检查，拒绝非法名称和重复项；不先无界复制输入集合。
            foreach (var entry in entries)
            {
                if (entry == null) throw new InvalidDataException("工程目录含空条目。");
                if (!names.Add(entry.Name)) throw new InvalidDataException("工程目录存在重复条目。");

                // 2、四个元数据条目各自具有固定容量，不计入原始资源容量。
                int metadataLimit = ProjectPackageLayout.GetMetadataLimit(entry.Name);
                if (metadataLimit != 0)
                {
                    if (entry.ByteLength > metadataLimit)
                        throw new InvalidDataException("工程元数据声明长度超限。");
                    metadataBytes += entry.ByteLength;
                }
                else
                {
                    // 3、其他条目必须是准确资源路径；不接受目录占位、未知扩展或名称别名。
                    if (!ProjectPackageLayout.TryGetResourceKey(entry.Name, out var ignored))
                        throw new InvalidDataException("工程目录存在未知或非规范条目。");

                    // 4、按声明解压长度校验单项、总量和数量，使用剩余容量避免溢出。
                    if (resourceCount >= limits.MaxVersions ||
                        entry.ByteLength > limits.MaxResourceBytes ||
                        entry.ByteLength > limits.MaxTotalBytes - resourceBytes)
                        throw new InvalidDataException("工程资源声明容量超限。");
                    resourceCount++;
                    resourceBytes += entry.ByteLength;
                }
                result.Add(entry);
            }

            // 5、四个固定条目缺一不可，即使对象或资源列表为空，也必须有明确的文档表示。
            if (!names.Contains(ProjectPackageLayout.FormatEntry) ||
                !names.Contains(ProjectPackageLayout.ProjectEntry) ||
                !names.Contains(ProjectPackageLayout.ObjectsEntry) ||
                !names.Contains(ProjectPackageLayout.ResourcesEntry))
                throw new InvalidDataException("工程目录缺少必需元数据条目。");

            // 6、以确定顺序发布只读快照，不改变对象原稿内部顺序。
            Entries = result.OrderBy(item => item.Name, StringComparer.Ordinal).ToList().AsReadOnly();
            ResourceCount = resourceCount;
            ResourceBytes = resourceBytes;
            MetadataBytes = metadataBytes;
        }

        /// <summary>在资源清单解析完成后核对准确资源集合。</summary>
        /// <param name="manifest">已验证的正式资源元数据清单。</param>
        public void ValidateManifest(ProjectResourceManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));

            // 1、先比较数量，再比较每个准确资源键生成的规范路径。
            // 数量相同并不表示资源版本相同；不能按文件名或最新版本补齐。
            if (manifest.TotalResourceCount != ResourceCount)
                throw new InvalidDataException("工程目录与资源清单数量不一致。");
            var actual = new HashSet<string>(Entries.Where(item =>
                ProjectPackageLayout.GetMetadataLimit(item.Name) == 0).Select(item => item.Name), StringComparer.Ordinal);
            foreach (var resource in manifest.GetResources())
                if (!actual.Remove(ProjectPackageLayout.GetResourcePath(resource.Key)))
                    throw new InvalidDataException("工程目录缺少清单指定的准确资源版本。");

            // 2、未声明资源不进入正式文档；实际长度、摘要和内容由后续读取服务核对。
            if (actual.Count != 0) throw new InvalidDataException("工程目录存在清单外资源。");
        }
    }
}
