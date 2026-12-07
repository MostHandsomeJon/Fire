using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using FireflyLite.Model.Objects;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>正式离线资源的完整元数据及内容摘要声明，不代表实际字节已经核验。</summary>
    public sealed class ProjectPackageResource
    {
        /// <summary>准确资源元数据。</summary>
        public ProjectResourceDescriptor Descriptor { get; }
        /// <summary>声明的原始字节长度及 SHA-256。</summary>
        public ProjectResourceDigest Digest { get; }
        /// <summary>由联合键派生的规范容器条目，不另存路径。</summary>
        public string EntryName => ProjectPackageLayout.GetResourcePath(Descriptor.Key);

        /// <summary>建立完整资源声明。</summary>
        /// <param name="descriptor">不可变资源元数据。</param>
        /// <param name="digest">不可变内容摘要声明。</param>
        public ProjectPackageResource(ProjectResourceDescriptor descriptor, ProjectResourceDigest digest)
        {
            // 两者缺一不可；不得使用空摘要或文件名称代替身份。
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Digest = digest ?? throw new ArgumentNullException(nameof(digest));
        }
    }

    /// <summary>不可变正式包资源清单，包含每个准确版本的摘要声明及领域清单。</summary>
    public sealed class ProjectPackageResources
    {
        /// <summary>按身份、版本稳定排序的资源声明。</summary>
        public IReadOnlyList<ProjectPackageResource> Entries { get; }
        /// <summary>复用已有资源分类及元数据索引。</summary>
        public ProjectResourceManifest Manifest { get; }
        /// <summary>声明的原始资源总字节数。</summary>
        public long TotalBytes { get; }

        /// <summary>校验资源声明集合并冻结独立快照。</summary>
        /// <param name="entries">全部正式资源声明。</param>
        /// <param name="limits">容量策略；为空时沿用统一仓库默认值。</param>
        public ProjectPackageResources(IEnumerable<ProjectPackageResource> entries, ProjectResourceLimits limits = null)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            limits = limits ?? new ProjectResourceLimits();
            var result = new List<ProjectPackageResource>();
            var keys = new HashSet<ProjectResourceKey>();
            var images = new List<ImageAssetReference>();
            var models = new List<ProjectReferenceModel>();
            long total = 0;

            // 1、逐项限制数量、单项长度和合计长度，不先无界复制输入。
            foreach (var entry in entries)
            {
                if (entry == null) throw new InvalidDataException("资源清单包含空记录。");
                if (result.Count >= limits.MaxVersions ||
                    entry.Digest.ByteLength > limits.MaxResourceBytes ||
                    entry.Digest.ByteLength > limits.MaxTotalBytes - total)
                    throw new InvalidDataException("资源清单声明容量超限。");

                // 2、同一联合键只允许一条记录，即使摘要相同也不静默合并。
                if (!keys.Add(entry.Descriptor.Key))
                    throw new InvalidDataException("资源清单包含重复内容版本。");
                if (entry.Descriptor.Kind == ProjectResourceKind.Image)
                    images.Add(entry.Descriptor.Image);
                else
                    models.Add(entry.Descriptor.ReferenceModel);
                total += entry.Digest.ByteLength;
                result.Add(entry);
            }

            // 3、领域清单统一校验跨类别身份冲突，失败时不发布部分候选。
            try { Manifest = new ProjectResourceManifest(images, models); }
            catch (ArgumentException ex) { throw new InvalidDataException("资源清单身份冲突。", ex); }
            Entries = result.OrderBy(item => item.Descriptor.Key.ResourceId)
                .ThenBy(item => item.Descriptor.Key.ContentVersion).ToList().AsReadOnly();
            TotalBytes = total;
        }

        /// <summary>从正式领域清单及仓库中捕获登记的准确摘要声明。</summary>
        /// <param name="manifest">正式资源清单。</param>
        /// <param name="store">离线资源仓库。</param>
        /// <returns>独立声明快照，不复制字节或重新计算摘要。</returns>
        public static ProjectPackageResources Capture(ProjectResourceManifest manifest, ProjectResourceStore store)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (store == null) throw new ArgumentNullException(nameof(store));

            // 1、只枚举正式清单；草稿、历史及其他额外资源不自动进入文件。
            if (manifest.TotalResourceCount > store.Limits.MaxVersions)
                throw new InvalidDataException("正式资源清单数量超限。");
            var entries = new List<ProjectPackageResource>();
            foreach (var resource in manifest.GetResources())
            {
                // 2、复用仓库的准确元数据匹配；绝不回退到同名或其他版本。
                var status = store.TryGetDigest(resource, out var digest);
                if (status != ProjectResourceStoreStatus.Ready)
                    throw ProjectResourceFailure.Create(resource.Key, ProjectResourceFailureStage.Capture,
                        ProjectResourceFailureCode.StoreRejected, status);
                entries.Add(new ProjectPackageResource(resource, digest));
            }
            // 3、仅冻结声明。实际内容校验由后续独立服务负责。
            return new ProjectPackageResources(entries, store.Limits);
        }

        /// <summary>核对容器目录中准确资源集合及声明长度。</summary>
        /// <param name="directory">已通过目录预检的声明快照。</param>
        public void ValidateDirectory(ProjectPackageDirectory directory)
        {
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            // 1、逐项核对准确版本和长度；提供具体缺失键而不是只报告数量差异。
            var lengths = directory.Entries.Where(item => ProjectPackageLayout.GetMetadataLimit(item.Name) == 0)
                .ToDictionary(item => item.Name, item => item.ByteLength, StringComparer.Ordinal);
            foreach (var entry in Entries)
            {
                if (!lengths.TryGetValue(entry.EntryName, out var length))
                    throw ProjectResourceFailure.Create(entry.Descriptor.Key, ProjectResourceFailureStage.Directory,
                        ProjectResourceFailureCode.MissingEntry);
                if (length != entry.Digest.ByteLength)
                    throw ProjectResourceFailure.Create(entry.Descriptor.Key, ProjectResourceFailureStage.Directory,
                        ProjectResourceFailureCode.DirectoryLengthMismatch, ProjectResourceStoreStatus.ContentLengthMismatch);
                lengths.Remove(entry.EntryName);
            }

            // 2、正式清单全部匹配后拒绝任何额外版本；目录预检已保证规范名称。
            foreach (var name in lengths.Keys.OrderBy(item => item, StringComparer.Ordinal))
            {
                if (!ProjectPackageLayout.TryGetResourceKey(name, out var key))
                    throw new InvalidDataException("资源目录条目无效。");
                throw ProjectResourceFailure.Create(key, ProjectResourceFailureStage.Directory,
                    ProjectResourceFailureCode.UnexpectedEntry);
            }
        }
    }

    /// <summary>resources.json 的显式离线声明编解码，不读取实际资源文件。</summary>
    public static class ProjectResourceManifestCodec
    {
        /// <summary>编码正式资源声明快照。</summary>
        /// <param name="resources">完整声明集合。</param>
        /// <returns>有界 UTF-8 JSON 字节。</returns>
        public static byte[] Encode(ProjectPackageResources resources)
        {
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            var items = new JArray();
            foreach (var entry in resources.Entries)
            {
                // 1、资源身份只存在于专属元数据；路径由身份派生，不保存重复字段。
                var resource = entry.Descriptor;
                var metadata = resource.Kind == ProjectResourceKind.Image
                    ? ProjectImageCodec.EncodeAsset(resource.Image)
                    : new JObject(new JProperty("resourceId", resource.Key.ResourceId.ToString("N")),
                        new JProperty("contentVersion", resource.Key.ContentVersion.ToString("N")),
                        new JProperty("fileName", ProjectDescriptionCodec.CheckedString(resource.FileName)));
                // 2、长度使用整数，摘要为规范小写文本。
                items.Add(new JObject(new JProperty("kind", resource.Kind.ToString()),
                    new JProperty("metadata", metadata),
                    new JProperty("byteLength", entry.Digest.ByteLength),
                    new JProperty("sha256", entry.Digest.Sha256)));
            }
            return ProjectDescriptionCodec.Encode(new JObject(new JProperty("resources", items)),
                ProjectPackageLayout.MaxResourcesBytes);
        }

        /// <summary>恢复完整声明候选，不宣称实际文件内容已验证。</summary>
        /// <param name="bytes">实际资源清单 JSON 字节。</param>
        /// <param name="limits">容量策略，默认复用仓库限制。</param>
        /// <returns>独立声明集合及领域清单。</returns>
        public static ProjectPackageResources Decode(byte[] bytes, ProjectResourceLimits limits = null)
        {
            limits = limits ?? new ProjectResourceLimits();
            var root = ProjectDescriptionCodec.ReadObject(bytes, ProjectPackageLayout.MaxResourcesBytes);
            ProjectDescriptionCodec.RequireFields(root, "resources");
            var items = root["resources"] as JArray;
            if (items == null || items.Count > limits.MaxVersions)
                throw new InvalidDataException("资源清单列表无效或超限。");

            // 1、校验每条记录的精确字段、类别及元数据，不依赖任意类型反射。
            var result = new List<ProjectPackageResource>();
            try
            {
                foreach (var token in items)
                {
                    var item = token as JObject;
                    if (item == null) throw new InvalidDataException("资源清单记录必须为对象。");
                    ProjectDescriptionCodec.RequireFields(item, "kind", "metadata", "byteLength", "sha256");
                    var kind = ProjectTextCodec.ReadEnum<ProjectResourceKind>(item, "kind");
                    var meta = ProjectDescriptionCodec.RequireObject(item, "metadata");
                    ProjectResourceDescriptor descriptor;
                    if (kind == ProjectResourceKind.Image)
                        descriptor = new ProjectResourceDescriptor(ProjectImageCodec.DecodeAsset(meta));
                    else
                    {
                        ProjectDescriptionCodec.RequireFields(meta, "resourceId", "contentVersion", "fileName");
                        descriptor = new ProjectResourceDescriptor(new ProjectReferenceModel(
                            ProjectDescriptionCodec.ReadId(meta, "resourceId"),
                            ProjectDescriptionCodec.ReadId(meta, "contentVersion"),
                            ProjectDescriptionCodec.ReadString(meta, "fileName")));
                    }

                    // 2、长度严格为正整数；不允许浮点、字符串或溢出转换。
                    var length = item["byteLength"];
                    if (length.Type != JTokenType.Integer || !long.TryParse(length.ToString(Newtonsoft.Json.Formatting.None),
                        NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count <= 0)
                        throw new InvalidDataException("资源清单字节长度无效。");
                    var hash = ProjectDescriptionCodec.ReadString(item, "sha256");
                    var digest = new ProjectResourceDigest(count, hash);
                    // 摘要领域模型接受大小写；磁盘契约仅接受规范小写。
                    if (digest.Sha256 != hash) throw new InvalidDataException("资源摘要不是规范小写文本。");
                    result.Add(new ProjectPackageResource(descriptor, digest));
                }
                // 3、所有记录完整后统一检查重复身份、类别及容量，再返回。
                return new ProjectPackageResources(result, limits);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException("资源清单字段无效。", ex);
            }
        }
    }
}
