using System;
using System.Collections.Generic;
using System.IO;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Project;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 将统一离线资源仓库适配为已有图片读取接口。
    /// 不拥有仓库生命周期，不复制常规读取的资源字节，不解析图片。
    /// </summary>
    public sealed class ProjectImageAssetAdapter : IImageAssetResolver
    {
        /// <summary>由工程宿主拥有和释放的统一资源仓库。</summary>
        private readonly ProjectResourceStore _store;

        /// <summary>会话模式下借用宿主的正式资源。</summary>
        private readonly ProjectSession _session;

        /// <summary>仅供读取新导入的临时图片；由窗口拥有。</summary>
        private readonly ImageAssetStore _pending;

        /// <summary>建立非拥有型图片读取适配器。</summary>
        /// <param name="store">工程资源仓库，不能为空。</param>
        public ProjectImageAssetAdapter(ProjectResourceStore store)
        {
            // 只保存已有仓库引用，不建立第二套长期字节索引。
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>建立会话图片适配器，正式资源不复制到旧临时仓库。</summary>
        /// <param name="session">宿主拥有的工程会话。</param>
        /// <param name="pending">窗口拥有的临时图片仓库。</param>
        public ProjectImageAssetAdapter(ProjectSession session, ImageAssetStore pending)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _pending = pending ?? throw new ArgumentNullException(nameof(pending));
        }

        /// <summary>通过现有图片接口读取准确的资源版本。</summary>
        /// <param name="asset">原始图片引用，可为空。</param>
        /// <param name="stream">成功时返回独立只读流，由调用者释放。</param>
        /// <returns>兼容已有预览接口的资源读取状态。</returns>
        public ImagePreviewStatus TryOpen(ImageAssetReference asset, out Stream stream)
        {
            // 1、保留旧接口的无资源语义；非空引用交给统一仓库完整校验。
            stream = null;
            if (asset == null) return ImagePreviewStatus.NoAsset;

            // 2、统一仓库直接提供只读流，不经过旧仓库再次登记。
            var descriptor = new ProjectResourceDescriptor(asset);
            var status = _session == null ? _store.TryOpen(descriptor, out stream) :
                _session.TryOpenResource(descriptor, out stream);

            // 仅准确版本缺失才查询临时仓库；元数据冲突不得被旧接口掩盖。
            if (_pending != null && (status == ProjectResourceStoreStatus.NotFound ||
                status == ProjectResourceStoreStatus.VersionNotFound))
                return _pending.TryOpen(asset, out stream);
            return MapStatus(status);
        }

        /// <summary>采集本次对象快照所需图片，保留所有已有正式资源及参考资料。</summary>
        /// <param name="baseline">原正式资源清单。</param>
        /// <param name="objects">当前独立对象快照。</param>
        /// <returns>用于草稿应用的完整正式清单；不直接发布工程。</returns>
        public ProjectResourceManifest CaptureManifest(ProjectResourceManifest baseline, ProjectObjectDocument objects)
        {
            if (_session == null) throw new InvalidOperationException("仅会话模式可采集工程资源。");
            if (baseline == null) throw new ArgumentNullException(nameof(baseline));
            if (objects == null) throw new ArgumentNullException(nameof(objects));

            // 1、先建立完整引用集合并核对准确元数据，不因删除对象擅自删除正式资源。
            var images = new List<ImageAssetReference>(baseline.GetImages());
            var known = new Dictionary<ProjectResourceKey, ProjectResourceDescriptor>();
            foreach (var asset in images)
            {
                var descriptor = new ProjectResourceDescriptor(asset);
                known.Add(descriptor.Key, descriptor);
            }
            foreach (var asset in objects.GetImageReferences())
            {
                var descriptor = new ProjectResourceDescriptor(asset);
                if (known.TryGetValue(descriptor.Key, out var previous))
                {
                    if (!previous.HasSameMetadata(descriptor))
                        throw new InvalidDataException("同一图片版本的元数据冲突。");
                    continue;
                }
                known.Add(descriptor.Key, descriptor);
                images.Add(asset);
            }
            var manifest = new ProjectResourceManifest(images, baseline.GetReferenceModels());

            // 2、已核验会话资源直接复用；仅将实际被正式对象引用的临时图片登记。
            foreach (var asset in objects.GetImageReferences())
            {
                var descriptor = new ProjectResourceDescriptor(asset);
                var status = _session.TryOpenResource(descriptor, out var stream);
                using (stream)
                {
                    if (status == ProjectResourceStoreStatus.Ready) continue;
                    if (status != ProjectResourceStoreStatus.NotFound &&
                        status != ProjectResourceStoreStatus.VersionNotFound)
                        throw new InvalidDataException("工程图片资源冲突：" + status);
                }

                // 3、临时仓库本身有容量边界；复用准确原始字节读取及会话登记。
                // 若后续应用失败，已登记版本仍为非正式资源，不修改原清单。
                var bytes = ReadSource(_pending, asset, ImageAssetStore.MaxAssetBytes,
                    ImageAssetStore.MaxTotalBytes);
                status = _session.RegisterResource(descriptor, bytes);
                if (status != ProjectResourceStoreStatus.Ready)
                    throw new InvalidDataException("工程图片资源登记失败：" + status);
            }
            return manifest;
        }

        /// <summary>将工程仓库状态映射到已有图片接口状态。</summary>
        /// <param name="status">统一仓库返回值。</param>
        /// <returns>现有图片状态；未知状态按失败处理。</returns>
        private static ImagePreviewStatus MapStatus(ProjectResourceStoreStatus status)
        {
            // 旧接口没有独立的元数据和摘要错误码，映射为最接近的既有状态。
            // 工程宿主需要精确诊断时应直接读取统一仓库状态。
            switch (status)
            {
                case ProjectResourceStoreStatus.Ready: return ImagePreviewStatus.Ready;
                case ProjectResourceStoreStatus.NotFound: return ImagePreviewStatus.AssetNotFound;
                case ProjectResourceStoreStatus.VersionNotFound: return ImagePreviewStatus.AssetVersionMismatch;
                case ProjectResourceStoreStatus.VersionConflict: return ImagePreviewStatus.AssetVersionConflict;
                case ProjectResourceStoreStatus.KindConflict:
                case ProjectResourceStoreStatus.MetadataMismatch: return ImagePreviewStatus.FormatMismatch;
                case ProjectResourceStoreStatus.InvalidContent:
                case ProjectResourceStoreStatus.ContentLengthMismatch:
                case ProjectResourceStoreStatus.ContentDigestMismatch: return ImagePreviewStatus.InvalidContent;
                case ProjectResourceStoreStatus.LimitExceeded: return ImagePreviewStatus.ResourceLimitExceeded;
                default: return ImagePreviewStatus.Failed;
            }
        }

        /// <summary>
        /// 将明确提供的旧图片引用及内容捕获到独立候选仓库。
        /// 全部成功才返回仓库；失败时释放候选，不修改源仓库。
        /// </summary>
        /// <param name="references">必须完整提供的引用集合，允许重复的相同引用，不允许空元素。</param>
        /// <param name="source">现有原始图片读取接口。</param>
        /// <param name="limits">可选工程容量策略；默认采用旧图片仓库限制。</param>
        /// <returns>独立候选仓库，由调用者拥有及释放。</returns>
        public static ProjectResourceStore Capture(IEnumerable<ImageAssetReference> references,
            IImageAssetResolver source, ProjectResourceLimits limits = null)
        {
            if (references == null) throw new ArgumentNullException(nameof(references));
            if (source == null) throw new ArgumentNullException(nameof(source));

            // 1、迁移默认沿用旧仓库容量；明确传入策略时由工程宿主决定上限。
            // 不枚举未知源资源、不读取磁盘，也不擅自清理历史记录。
            var candidate = new ProjectResourceStore(limits ?? new ProjectResourceLimits(
                ImageAssetStore.MaxAssetBytes, ImageAssetStore.MaxTotalBytes, ImageAssetStore.MaxVersions));
            var seen = new Dictionary<ProjectResourceKey, ProjectResourceDescriptor>();
            try
            {
                foreach (var asset in references)
                {
                    // 2、同一版本只捕获一次；同键不同元数据必须拒绝整个候选。
                    if (asset == null) throw new InvalidDataException("图片资源引用不能为空。");
                    var descriptor = new ProjectResourceDescriptor(asset);
                    if (seen.TryGetValue(descriptor.Key, out var existing))
                    {
                        if (!existing.HasSameMetadata(descriptor))
                            throw new InvalidDataException("同一图片版本的元数据冲突。");
                        continue;
                    }

                    // 3、在打开和分配前检查版本数量；流长度检查在读取方法内完成。
                    if (candidate.VersionCount >= candidate.Limits.MaxVersions)
                        throw new InvalidDataException("图片资源版本数量超限。");
                    var bytes = ReadSource(source, asset, candidate.Limits.MaxResourceBytes,
                        candidate.Limits.MaxTotalBytes - candidate.TotalBytes);

                    // 4、统一仓库负责复制、计算摘要和登记，失败不得发布部分仓库。
                    var status = candidate.Register(descriptor, bytes);
                    if (status != ProjectResourceStoreStatus.Ready)
                        throw new InvalidDataException("图片资源登记失败：" + status);
                    seen.Add(descriptor.Key, descriptor);
                }

                // 5、仅全部通过时转移仓库所有权，源仓库保持不变。
                return candidate;
            }
            catch
            {
                candidate.Dispose();
                throw;
            }
        }

        /// <summary>从旧接口读取一份准确、受容量约束的原始字节。</summary>
        /// <param name="source">已有图片读取接口。</param>
        /// <param name="asset">准确资源引用。</param>
        /// <param name="maxBytes">单项容量上限。</param>
        /// <param name="remaining">仓库剩余容量。</param>
        /// <returns>独立字节数组。</returns>
        private static byte[] ReadSource(IImageAssetResolver source, ImageAssetReference asset,
            int maxBytes, long remaining)
        {
            // 先建立输出流变量再进入保护范围；即使读取器赋值后抛出异常，
            // finally 也能释放已取得的流，不能只依赖正常返回后的 using。
            Stream stream = null;
            try
            {
                var status = source.TryOpen(asset, out stream);
                // 1、仅接收旧接口约定的完整起点流，失败也释放已返回的流。
                if (status != ImagePreviewStatus.Ready || stream == null ||
                    !stream.CanRead || !stream.CanSeek || stream.Position != 0)
                    throw new InvalidDataException("图片资源不可读取：" + status);

                // 2、先检查正长度、单项容量和剩余总容量，再分配数组。
                long length = stream.Length;
                if (length <= 0 || length > maxBytes || length > remaining)
                    throw new InvalidDataException("图片资源长度无效或超出容量。");
                var bytes = new byte[(int)length];

                // 3、处理短读取；提前结束或声明长度之外的内容均拒绝。
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int remainingBytes = bytes.Length - offset;
                    int count = stream.Read(bytes, offset, remainingBytes);
                    if (count == 0) throw new EndOfStreamException("图片资源提前结束。");

                    // 防御违反 Stream.Read 约定的实现，拒绝负数、超额返回或错误游标。
                    // 先校验计数再更新偏移，避免溢出或误将未读字节当作有效内容。
                    if (count < 0 || count > remainingBytes || stream.Position != (long)offset + count)
                        throw new InvalidDataException("图片资源读取计数或位置异常。");
                    offset += count;
                }
                if (stream.ReadByte() != -1 || stream.Length != length)
                    throw new InvalidDataException("图片资源长度发生变化。");
                return bytes;
            }
            finally
            {
                // 无论打开、长度查询、读取还是内容校验失败，均释放已取得的流。
                if (stream != null) stream.Dispose();
            }
        }
    }
}
