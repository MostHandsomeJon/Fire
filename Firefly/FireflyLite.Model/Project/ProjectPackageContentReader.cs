using System;
using System.IO;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 通用离线归档内容候选，独占已经核验的原始字节仓库。
    /// 不持有归档、源流或运行时对象；尚不代表跨模块一致性已验收。
    /// </summary>
    public sealed class ProjectPackageContentCandidate : IDisposable
    {
        /// <summary>候选独占的仓库，不向外部暴露登记或覆盖接口。</summary>
        private readonly ProjectResourceStore _store;

        /// <summary>已恢复的独立元数据。</summary>
        public ProjectPackageMetadata Metadata { get; }

        /// <summary>已核验的资源版本数量；释放后不可访问。</summary>
        public int ResourceCount => _store.VersionCount;

        /// <summary>已核验的原始字节总量；释放后不可访问。</summary>
        public long ResourceBytes => _store.TotalBytes;

        /// <summary>接受完整候选及仓库所有权，仅由内部读取入口构造。</summary>
        /// <param name="metadata">已读取的元数据。</param>
        /// <param name="store">完整且独立的已核验仓库。</param>
        internal ProjectPackageContentCandidate(ProjectPackageMetadata metadata, ProjectResourceStore store)
        {
            Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>按准确元数据打开独立只读字节流，不查询外部文件。</summary>
        /// <param name="descriptor">资源准确身份、版本及元数据。</param>
        /// <param name="stream">成功时交付独立只读流，由调用方释放。</param>
        /// <returns>既有仓库状态；候选已释放时抛出对象释放异常。</returns>
        public ProjectResourceStoreStatus TryOpen(ProjectResourceDescriptor descriptor, out Stream stream)
        {
            // 仓库统一验证准确元数据，不允许按同名或其他版本回退。
            return _store.TryOpen(descriptor, out stream);
        }

        /// <summary>释放独占仓库；已交付的独立只读流沿用原仓库生命周期契约。</summary>
        public void Dispose()
        {
            // 仓库自身保证重复释放安全，元数据快照不持有非托管资源。
            _store.Dispose();
        }
    }

    /// <summary>通用离线 ZIP 内容读取，恢复元数据及不透明原始字节，不解释资源内容。</summary>
    public static class ProjectPackageContentReader
    {
        /// <summary>读取并核验整个离线归档的元数据及声明资源，交付独立候选。</summary>
        /// <param name="source">位于起点的稳定可读可定位输入，由调用方拥有。</param>
        /// <param name="limits">资源容量策略。</param>
        /// <param name="maxArchiveBytes">物理归档容量限制。</param>
        /// <returns>独立候选，由调用方释放；尚未执行完整文档跨模块校验。</returns>
        public static ProjectPackageContentCandidate Read(Stream source, ProjectResourceLimits limits = null,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            return ReadCore(source, limits, maxArchiveBytes, null);
        }

        /// <summary>共享离线读取入口，可在读取原始资源前进行内部元数据一致性审查。</summary>
        /// <param name="source">调用方拥有的稳定归档流。</param>
        /// <param name="limits">资源容量策略。</param>
        /// <param name="maxArchiveBytes">物理容量限制。</param>
        /// <param name="inspectMetadata">可选内部审查回调；失败时不读取资源。</param>
        /// <returns>独立内容候选，由调用方释放。</returns>
        internal static ProjectPackageContentCandidate ReadCore(Stream source, ProjectResourceLimits limits,
            long maxArchiveBytes, Action<ProjectPackageMetadata> inspectMetadata)
        {
            limits = limits ?? new ProjectResourceLimits();
            ProjectPackageMetadata metadata;
            ProjectResourceStore store = null;
            try
            {
                // 1、复用同一已预检归档，先恢复四项固定元数据。
                // 元数据或目录声明错误时不得打开任何原始资源条目。
                using (var archive = ProjectPackageZipDirectory.OpenValidated(source, limits, maxArchiveBytes, out var directory))
                {
                    metadata = ProjectPackageMetadataReader.ReadValidated(archive, directory, limits);
                    // 在分配原始资源数组之前完成可选内部文档一致性审查。
                    inspectMetadata?.Invoke(metadata);

                    // 2、仅通过规范条目名称打开独立解压流。
                    // 复用既有传输服务的容量、实际长度、摘要、准确版本及异常诊断。
                    store = ProjectPackageResourceContent.ReadEntries(metadata.Resources, directory,
                        name => archive.GetEntry(name)?.Open(), limits);
                }

                // 3、归档及全部条目关闭成功后才交付仓库所有权。
                // 不持有源流，不构造正式工程或修改任何现有会话。
                return new ProjectPackageContentCandidate(metadata, store);
            }
            catch
            {
                // 4、如果候选仓库已经完成但归档关闭或交付失败，仍需释放该仓库。
                // ReadEntries 内部失败时已自行释放其部分候选。
                store?.Dispose();
                throw;
            }
        }
    }
}
