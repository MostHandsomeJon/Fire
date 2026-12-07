using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>已读取的普通离线文档元数据候选，不持有归档流或原始资源字节。</summary>
    public sealed class ProjectPackageMetadata
    {
        /// <summary>经过预检的独立目录声明。</summary>
        public ProjectPackageDirectory Directory { get; }
        /// <summary>离线基础描述。</summary>
        public ProjectDescriptionSnapshot Description { get; }
        /// <summary>有序普通图形原稿文档。</summary>
        public ProjectObjectDocument Objects { get; }
        /// <summary>正式资源元数据及摘要声明，尚未验证实际资源内容。</summary>
        public ProjectPackageResources Resources { get; }

        /// <summary>构造全部元数据均成功读取后的独立候选。</summary>
        /// <param name="directory">目录声明。</param>
        /// <param name="description">基础描述。</param>
        /// <param name="objects">有序原稿。</param>
        /// <param name="resources">资源声明。</param>
        internal ProjectPackageMetadata(ProjectPackageDirectory directory, ProjectDescriptionSnapshot description,
            ProjectObjectDocument objects, ProjectPackageResources resources)
        {
            Directory = directory ?? throw new ArgumentNullException(nameof(directory));
            Description = description ?? throw new ArgumentNullException(nameof(description));
            Objects = objects ?? throw new ArgumentNullException(nameof(objects));
            Resources = resources ?? throw new ArgumentNullException(nameof(resources));
        }
    }

    /// <summary>通用离线文档 ZIP 元数据读取，仅恢复独立描述、原稿及资源声明。</summary>
    public static class ProjectPackageMetadataReader
    {
        /// <summary>单次解压读取请求上限，避免按完整元数据长度请求读取。</summary>
        private const int BufferSize = 64 * 1024;

        /// <summary>读取四项固定 JSON 元数据，不打开原始资源条目。</summary>
        /// <param name="source">位于起点的稳定可读可定位归档流，调用期间不得并发修改。</param>
        /// <param name="limits">资源声明容量。</param>
        /// <param name="maxArchiveBytes">物理归档容量。</param>
        /// <returns>完整元数据候选，尚不代表完整文档或资源已经验收。</returns>
        public static ProjectPackageMetadata Read(Stream source, ProjectResourceLimits limits = null,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            limits = limits ?? new ProjectResourceLimits();

            // 1、同一次打开完成目录预检及后续读取，避免重复创建归档对象。
            using (var archive = ProjectPackageZipDirectory.OpenValidated(source, limits, maxArchiveBytes, out var directory))
                return ReadValidated(archive, directory, limits);
        }

        /// <summary>复用同一个已预检的内部归档读取全部元数据。</summary>
        /// <param name="archive">已预检且未被修改的只读归档。</param>
        /// <param name="directory">与该归档对应的目录快照。</param>
        /// <param name="limits">资源声明容量。</param>
        /// <returns>完整独立候选。</returns>
        internal static ProjectPackageMetadata ReadValidated(ZipArchive archive,
            ProjectPackageDirectory directory, ProjectResourceLimits limits)
        {
            // 2、先识别明确的格式和内部修订号；不支持时不再读取其他元数据。
            ProjectPackageReadFailure.Run(ProjectPackageReadStage.Format, ProjectPackageLayout.FormatEntry, () =>
            {
                ProjectDescriptionCodec.ValidateFormat(ReadEntry(archive, directory, ProjectPackageLayout.FormatEntry));
                return true;
            });

            // 3、逐项有界读取并立即交给已有严格 JSON 编解码器。
            // 不将原始字节或 ZIP 句柄存入领域模型，不恢复实际资源内容。
            var description = ProjectPackageReadFailure.Run(ProjectPackageReadStage.Description,
                ProjectPackageLayout.ProjectEntry, () => ProjectDescriptionCodec.DecodeDescription(
                    ReadEntry(archive, directory, ProjectPackageLayout.ProjectEntry)));
            var objects = ProjectPackageReadFailure.Run(ProjectPackageReadStage.Objects,
                ProjectPackageLayout.ObjectsEntry, () => ProjectObjectCodec.Decode(
                    ReadEntry(archive, directory, ProjectPackageLayout.ObjectsEntry)));
            var resources = ProjectPackageReadFailure.Run(ProjectPackageReadStage.Resources,
                ProjectPackageLayout.ResourcesEntry, () => ProjectResourceManifestCodec.Decode(
                    ReadEntry(archive, directory, ProjectPackageLayout.ResourcesEntry), limits));

            // 4、资源声明与归档目录必须精确匹配，包括每个版本的声明长度。
            // 实际资源字节、跨模块引用审查及完整文档构造属于后续阶段。
            ProjectPackageReadFailure.Run(ProjectPackageReadStage.ResourceDirectory,
                ProjectPackageLayout.ResourcesEntry, () =>
                {
                    resources.ValidateDirectory(directory);
                    return true;
                });
            return new ProjectPackageMetadata(directory, description, objects, resources);
        }

        /// <summary>按准确名称读取固定元数据条目并核对实际解压字节数。</summary>
        /// <param name="archive">预检通过的归档。</param>
        /// <param name="directory">独立目录声明。</param>
        /// <param name="name">固定元数据名称。</param>
        /// <returns>与声明长度完全一致的独立字节数组。</returns>
        internal static byte[] ReadEntry(ZipArchive archive, ProjectPackageDirectory directory, string name)
        {
            // 1、仅允许固定元数据名称；不通过外部文件名或任意路径寻找条目。
            int limit = ProjectPackageLayout.GetMetadataLimit(name);
            var declaration = directory.Entries.SingleOrDefault(item => item.Name == name);
            var entry = archive.GetEntry(name);
            if (limit == 0 || declaration == null || entry == null ||
                declaration.ByteLength <= 0 || declaration.ByteLength > limit ||
                entry.Length != declaration.ByteLength)
                throw new InvalidDataException("离线元数据条目声明不一致：" + name);

            try
            {
                // 2、先确认声明容量，再分配有界内容数组。允许正常短读取。
                using (var input = entry.Open())
                {
                    var bytes = new byte[checked((int)declaration.ByteLength)];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int requested = Math.Min(BufferSize, bytes.Length - offset);
                        int count = input.Read(bytes, offset, requested);
                        if (count <= 0 || count > requested)
                            throw new InvalidDataException("离线元数据实际读取长度无效：" + name);
                        offset += count;
                    }

                    // 3、额外探测一个字节，拒绝超出声明的实际解压内容。
                    if (input.ReadByte() != -1)
                        throw new InvalidDataException("离线元数据存在额外解压字节：" + name);

                    // 4、关闭条目后才返回，不宣称 ZIP CRC 已由框架验证。
                    return bytes;
                }
            }
            catch (IOException ex)
            {
                throw new InvalidDataException("离线元数据条目读取失败：" + name, ex);
            }
        }
    }
}
