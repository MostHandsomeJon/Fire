using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Devices
{
    /// <summary>离线资源类别，仅用于清单展示，不代表设备支持的功能。</summary>
    public enum OfflineDeviceKind
    {
        /// <summary>相机配置条目。</summary>
        Camera,
        /// <summary>振镜配置条目。</summary>
        Galvo
    }

    /// <summary>
    /// 单个离线清单条目的不可变展示数据。
    /// 仅复制配置标识与描述字段，不持有设备实例或可变配置对象。
    /// </summary>
    public sealed class OfflineDeviceInventoryItem
    {
        /// <summary>资源类别。</summary>
        public OfflineDeviceKind Kind { get; }
        /// <summary>本次装配结果内同类列表的索引，不是原始 JSON 索引或持久化身份。</summary>
        public int AssemblyIndex { get; }
        /// <summary>装配项原始 Key，保持大小写及空白，不自动归一化。</summary>
        public string Key { get; }
        /// <summary>已读取设备文件中的 Key；缺失时为空。</summary>
        public string FileKey { get; }
        /// <summary>设备配置中的显示名称；未知时为空。</summary>
        public string Name { get; }
        /// <summary>相机配置中声明的品牌；现有振镜模型无品牌字段，因此为空。</summary>
        public string Brand { get; }
        /// <summary>相机配置中声明的单目或双目类型；不推断真实设备能力。</summary>
        public string CameraType { get; }
        /// <summary>配置中的启用标记；无法读取设备文件时为 null，不等同于禁用或在线。</summary>
        public bool? ConfiguredEnabled { get; }
        /// <summary>设备配置对象是否存在；不表示配置已通过校验。</summary>
        public bool HasDeviceFile { get; }
        /// <summary>装配项是否缺少非空 Key，仅描述原始配置身份。</summary>
        public bool HasMissingKey => string.IsNullOrWhiteSpace(Key);

        /// <summary>已读取文件的 Key 与装配项 Key 是否存在精确文本差异。</summary>
        /// <remarks>文件缺失时没有可比较的声明；保留大小写及空白，不归一化。</remarks>
        public bool HasFileKeyMismatch => HasDeviceFile && !string.Equals(Key, FileKey, StringComparison.Ordinal);

        /// <summary>相同非空 Key 是否在当前清单中出现多次，按 Ordinal 比较。</summary>
        public bool HasDuplicateKey { get; }
        /// <summary>
        /// 按原始 Key 关联的诊断；重复 Key 的多个条目可能共享同一诊断。
        /// 不表示已准确定位到某个列表行。
        /// </summary>
        public IReadOnlyList<AssemblyIssue> KeyIssues { get; }

        /// <summary>从投影过程中已复制的字段创建只读条目。</summary>
        /// <param name="kind">资源类别。</param>
        /// <param name="assemblyIndex">装配结果内索引。</param>
        /// <param name="key">装配项 Key。</param>
        /// <param name="fileKey">文件 Key。</param>
        /// <param name="name">配置名称。</param>
        /// <param name="brand">配置品牌。</param>
        /// <param name="cameraType">相机类型。</param>
        /// <param name="configuredEnabled">配置启用标记。</param>
        /// <param name="hasDeviceFile">配置对象存在标记。</param>
        /// <param name="hasDuplicateKey">重复 Key 标记。</param>
        /// <param name="keyIssues">按 Key 关联的诊断集合。</param>
        internal OfflineDeviceInventoryItem(OfflineDeviceKind kind, int assemblyIndex, string key,
            string fileKey, string name, string brand, string cameraType, bool? configuredEnabled,
            bool hasDeviceFile, bool hasDuplicateKey, IEnumerable<AssemblyIssue> keyIssues)
        {
            Kind = kind;
            AssemblyIndex = assemblyIndex;
            Key = key;
            FileKey = fileKey;
            Name = name;
            Brand = brand;
            CameraType = cameraType;
            ConfiguredEnabled = configuredEnabled;
            HasDeviceFile = hasDeviceFile;
            HasDuplicateKey = hasDuplicateKey;
            // 复制集合并包装成只读列表；AssemblyIssue 为仅构造时赋值的 sealed 类型。
            KeyIssues = Array.AsReadOnly(keyIssues.ToArray());
        }
    }

    /// <summary>
    /// 一次离线装配的只读展示清单。
    /// 不重新读取文件，不判断实时连接状态，不创建或管理设备实例。
    /// </summary>
    public sealed class OfflineDeviceInventory
    {
        /// <summary>本次配置来源路径。</summary>
        public string ConfigFilePath { get; }
        /// <summary>相机在前、振镜在后的只读清单，保留原始列表顺序及重复项。</summary>
        public IReadOnlyList<OfflineDeviceInventoryItem> Items { get; }
        /// <summary>完整的装配诊断集合；重复 Key 的诊断只在此集合中保留原始次数。</summary>
        public IReadOnlyList<AssemblyIssue> Issues { get; }
        /// <summary>无法按非空设备 Key 关联到清单条目的诊断。</summary>
        public IReadOnlyList<AssemblyIssue> UnassignedIssues { get; }

        /// <summary>构造独立的只读展示快照。</summary>
        private OfflineDeviceInventory(string configFilePath, List<OfflineDeviceInventoryItem> items,
            AssemblyIssue[] issues, AssemblyIssue[] unassignedIssues)
        {
            ConfigFilePath = configFilePath;
            Items = Array.AsReadOnly(items.ToArray());
            Issues = Array.AsReadOnly(issues);
            UnassignedIssues = Array.AsReadOnly(unassignedIssues);
        }

        /// <summary>
        /// 将已完成的离线装配结果投影为只读清单。
        /// 调用方须在装配结果不被并发修改时调用；不替代原装配校验器。
        /// </summary>
        /// <param name="assembly">已装配的配置结果。</param>
        /// <returns>独立的只读展示快照。</returns>
        /// <exception cref="ArgumentNullException">装配结果为空。</exception>
        /// <exception cref="ArgumentException">装配列表或诊断包含空条目，无法生成完整快照。</exception>
        public static OfflineDeviceInventory FromAssembly(DeviceAssembly assembly)
        {
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));

            // 1、保留完整诊断与原始列表位置；拒绝异常的空条目，避免静默丢失信息。
            if (assembly.Cameras.Any(x => x == null) || assembly.Galvos.Any(x => x == null)
                || assembly.Issues.Any(x => x == null))
                throw new ArgumentException("装配结果包含空条目。", nameof(assembly));

            var issues = assembly.Issues.ToArray();
            // 2、两类资源共享同一 Key 空间；重复项不覆盖、不合并。
            var keys = assembly.Cameras.Select(x => x.Key).Concat(assembly.Galvos.Select(x => x.Key))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .GroupBy(x => x, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.Count(), StringComparer.Ordinal);
            var issuesByKey = issues.Where(x => !string.IsNullOrWhiteSpace(x.DeviceKey))
                .ToLookup(x => x.DeviceKey, StringComparer.Ordinal);
            var items = new List<OfflineDeviceInventoryItem>();

            // 3、仅复制用于资源展示的描述字段。缺文件时保留装配 Key，未知状态保留 null。
            for (int i = 0; i < assembly.Cameras.Count; i++)
            {
                var camera = assembly.Cameras[i];
                var file = camera.Device;
                items.Add(new OfflineDeviceInventoryItem(OfflineDeviceKind.Camera, i, camera.Key,
                    file?.Key, file?.Name, file?.Brand, file?.CameraType, file?.Enabled,
                    file != null, IsDuplicate(camera.Key, keys), IssuesFor(camera.Key, issuesByKey)));
            }
            for (int i = 0; i < assembly.Galvos.Count; i++)
            {
                var galvo = assembly.Galvos[i];
                var file = galvo.Device;
                // 当前模型没有振镜品牌字段，不从名称或资源文件扩展名猜测品牌。
                items.Add(new OfflineDeviceInventoryItem(OfflineDeviceKind.Galvo, i, galvo.Key,
                    file?.Key, file?.Name, null, null, file?.Enabled,
                    file != null, IsDuplicate(galvo.Key, keys), IssuesFor(galvo.Key, issuesByKey)));
            }

            // 4、未归属诊断依然保留，例如全局配置问题、无法装配的条目或空 Key。
            var unassigned = issues.Where(x => string.IsNullOrWhiteSpace(x.DeviceKey)
                || !keys.ContainsKey(x.DeviceKey)).ToArray();
            return new OfflineDeviceInventory(assembly.ConfigFilePath, items, issues, unassigned);
        }

        /// <summary>判断原始非空 Key 在本次清单中是否出现多次。</summary>
        /// <param name="key">原始 Key。</param>
        /// <param name="counts">按 Ordinal 生成的计数字典。</param>
        /// <returns>出现次数大于一时为 true。</returns>
        private static bool IsDuplicate(string key, Dictionary<string, int> counts)
        {
            int count;
            return !string.IsNullOrWhiteSpace(key) && counts.TryGetValue(key, out count) && count > 1;
        }

        /// <summary>返回按原始 Key 关联的诊断，不为缺失 Key 猜测归属。</summary>
        /// <param name="key">原始 Key。</param>
        /// <param name="issues">按 Key 建立的诊断索引。</param>
        /// <returns>匹配诊断或空集合。</returns>
        private static IEnumerable<AssemblyIssue> IssuesFor(string key, ILookup<string, AssemblyIssue> issues)
        {
            return string.IsNullOrWhiteSpace(key) ? Enumerable.Empty<AssemblyIssue>() : issues[key];
        }
    }
}
