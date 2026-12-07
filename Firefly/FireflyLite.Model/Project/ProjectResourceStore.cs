using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>离线原始资料仓库的操作结果，不代表文件格式解析结果。</summary>
    public enum ProjectResourceStoreStatus
    {
        /// <summary>操作成功。</summary>
        Ready = 0,
        /// <summary>原始字节为空。</summary>
        InvalidContent = 1,
        /// <summary>超过单项、总字节或版本数量限制。</summary>
        LimitExceeded = 2,
        /// <summary>同一内容版本已登记，禁止覆盖。</summary>
        VersionConflict = 3,
        /// <summary>同一资源身份不能跨资料类别。</summary>
        KindConflict = 4,
        /// <summary>资源身份尚未登记。</summary>
        NotFound = 5,
        /// <summary>资源存在，但指定内容版本不存在。</summary>
        VersionNotFound = 6,
        /// <summary>准确版本存在，但元数据不一致。</summary>
        MetadataMismatch = 7,
        /// <summary>实际字节长度与声明不一致。</summary>
        ContentLengthMismatch = 8,
        /// <summary>实际 SHA-256 摘要与声明不一致。</summary>
        ContentDigestMismatch = 9
    }

    /// <summary>不可变内存资源容量策略；不包含磁盘或解析器限制。</summary>
    public sealed class ProjectResourceLimits
    {
        /// <summary>默认单项字节数：64 MiB。</summary>
        public const int DefaultMaxResourceBytes = 64 * 1024 * 1024;
        /// <summary>默认登记总字节数：256 MiB。</summary>
        public const long DefaultMaxTotalBytes = 256L * 1024 * 1024;
        /// <summary>默认最大内容版本数。</summary>
        public const int DefaultMaxVersions = 1024;
        /// <summary>单个内容版本的字节上限。</summary>
        public int MaxResourceBytes { get; }
        /// <summary>所有已登记版本的总字节上限。</summary>
        public long MaxTotalBytes { get; }
        /// <summary>已登记内容版本数量上限。</summary>
        public int MaxVersions { get; }

        /// <summary>建立明确且可配置的容量约束。</summary>
        /// <param name="maxResourceBytes">单项字节上限。</param>
        /// <param name="maxTotalBytes">登记总字节上限。</param>
        /// <param name="maxVersions">版本数量上限。</param>
        public ProjectResourceLimits(int maxResourceBytes = DefaultMaxResourceBytes,
            long maxTotalBytes = DefaultMaxTotalBytes, int maxVersions = DefaultMaxVersions)
        {
            // 1、全部限制必须为正，单项容量不得超过整个仓库。
            if (maxResourceBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxResourceBytes));
            if (maxTotalBytes < maxResourceBytes) throw new ArgumentOutOfRangeException(nameof(maxTotalBytes));
            if (maxVersions <= 0) throw new ArgumentOutOfRangeException(nameof(maxVersions));

            // 2、构造后固定策略，避免运行过程中改变既有登记条件。
            MaxResourceBytes = maxResourceBytes;
            MaxTotalBytes = maxTotalBytes;
            MaxVersions = maxVersions;
        }
    }

    /// <summary>
    /// 工程离线原始字节仓库。资源以稳定身份和版本精确定位，登记后内容不可修改。
    /// 不读取外部路径、不解析资源、不生成派生数据；暂不提供删除或清理接口。
    /// </summary>
    public sealed class ProjectResourceStore : IDisposable
    {
        /// <summary>单项已登记资料的私有不可变内容。</summary>
        private sealed class Entry
        {
            /// <summary>原始不可变元数据。</summary>
            public ProjectResourceDescriptor Descriptor { get; }
            /// <summary>私有字节副本，仅由仓库创建只读流。</summary>
            public byte[] Bytes { get; }
            /// <summary>从仓库独占字节计算的不可变摘要。</summary>
            public ProjectResourceDigest Digest { get; }

            /// <summary>接收仓库独占的字节副本。</summary>
            /// <param name="descriptor">原始元数据。</param>
            /// <param name="bytes">已经复制的字节。</param>
            /// <param name="digest">从同一独占字节计算的摘要。</param>
            public Entry(ProjectResourceDescriptor descriptor, byte[] bytes, ProjectResourceDigest digest)
            {
                // 不再次复制；字节和摘要均在发布前由仓库取得。
                Descriptor = descriptor;
                Bytes = bytes;
                Digest = digest;
            }
        }

        /// <summary>串行化登记、读取和释放，保证索引与计数一致。</summary>
        private readonly object _gate = new object();
        /// <summary>按准确版本索引原始内容。</summary>
        private readonly Dictionary<ProjectResourceKey, Entry> _entries =
            new Dictionary<ProjectResourceKey, Entry>();
        /// <summary>资源身份对应类别，禁止跨类别复用。</summary>
        private readonly Dictionary<Guid, ProjectResourceKind> _kinds =
            new Dictionary<Guid, ProjectResourceKind>();
        /// <summary>当前登记的原始字节总数。</summary>
        private long _totalBytes;
        /// <summary>释放状态。</summary>
        private bool _disposed;
        /// <summary>创建时确定的容量策略。</summary>
        public ProjectResourceLimits Limits { get; }

        /// <summary>当前登记字节数，不含调用者持有的流或外部缓冲区。</summary>
        public long TotalBytes
        {
            get
            {
                lock (_gate)
                {
                    ThrowIfDisposed();
                    return _totalBytes;
                }
            }
        }

        /// <summary>当前登记的内容版本数，而非资源身份数。</summary>
        public int VersionCount
        {
            get
            {
                lock (_gate)
                {
                    ThrowIfDisposed();
                    return _entries.Count;
                }
            }
        }

        /// <summary>创建空的独立工程资源仓库。</summary>
        /// <param name="limits">可选容量策略；空值使用默认策略。</param>
        public ProjectResourceStore(ProjectResourceLimits limits = null)
        {
            // 仓库不建立虚构资源，不自动加载磁盘上的任何内容。
            Limits = limits ?? new ProjectResourceLimits();
        }

        /// <summary>登记原始字节快照，拒绝覆盖任何已登记版本。</summary>
        /// <param name="descriptor">准确的资源元数据。</param>
        /// <param name="bytes">待复制的原始字节；调用期间不得并发修改。</param>
        /// <returns>登记状态；失败时不会改变现有内容或计数。</returns>
        public ProjectResourceStoreStatus Register(ProjectResourceDescriptor descriptor, byte[] bytes)
        {
            // 普通新登记没有外部摘要声明，仍计算并保存实际内容摘要。
            return RegisterCore(descriptor, bytes, null);
        }

        /// <summary>登记具有外部摘要声明的资源，长度及摘要匹配后才发布。</summary>
        /// <param name="descriptor">准确资源元数据。</param>
        /// <param name="bytes">原始字节，调用期间不得并发修改。</param>
        /// <param name="expected">必需的外部内容摘要声明。</param>
        /// <returns>操作状态；摘要不匹配时不登记任何内容。</returns>
        public ProjectResourceStoreStatus RegisterVerified(ProjectResourceDescriptor descriptor,
            byte[] bytes, ProjectResourceDigest expected)
        {
            // 禁止恢复入口在缺少摘要时静默退化为普通登记。
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            return RegisterCore(descriptor, bytes, expected);
        }

        /// <summary>统一普通登记和带摘要登记的事务边界。</summary>
        /// <param name="descriptor">资源元数据。</param>
        /// <param name="bytes">原始字节。</param>
        /// <param name="expected">可选外部声明。</param>
        /// <returns>登记状态。</returns>
        private ProjectResourceStoreStatus RegisterCore(ProjectResourceDescriptor descriptor,
            byte[] bytes, ProjectResourceDigest expected)
        {
            lock (_gate)
            {
                ThrowIfDisposed();
                if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

                // 1、先检查数据和身份冲突；即使字节相同，也不覆盖旧版本。
                if (bytes == null || bytes.Length == 0)
                    return ProjectResourceStoreStatus.InvalidContent;
                if (_kinds.TryGetValue(descriptor.Key.ResourceId, out var kind) && kind != descriptor.Kind)
                    return ProjectResourceStoreStatus.KindConflict;
                if (_entries.ContainsKey(descriptor.Key))
                    return ProjectResourceStoreStatus.VersionConflict;

                // 2、检查全部容量限制。使用剩余容量比较，避免加法溢出。
                // 只有通过检查后才复制输入，失败不会占用仓库的登记容量。
                if (bytes.Length > Limits.MaxResourceBytes ||
                    bytes.LongLength > Limits.MaxTotalBytes - _totalBytes ||
                    _entries.Count >= Limits.MaxVersions)
                    return ProjectResourceStoreStatus.LimitExceeded;

                // 3、先检查声明长度，再复制输入。摘要必须基于将实际登记的独占副本，
                // 而不是先计算外部数组的摘要后再复制，避免摘要和保存内容不一致。
                if (expected != null && expected.ByteLength != bytes.LongLength)
                    return ProjectResourceStoreStatus.ContentLengthMismatch;
                var copy = (byte[])bytes.Clone();
                var digest = ProjectResourceDigest.Compute(copy);
                if (expected != null && !digest.HasSameContent(expected))
                    return ProjectResourceStoreStatus.ContentDigestMismatch;
                var entry = new Entry(descriptor, copy, digest);

                // 4、所有检查通过后才在同一锁内发布索引、摘要及统计。
                _entries.Add(descriptor.Key, entry);
                _kinds[descriptor.Key.ResourceId] = descriptor.Kind;
                _totalBytes += entry.Bytes.LongLength;
                return ProjectResourceStoreStatus.Ready;
            }
        }

        /// <summary>精确读取指定版本，返回独立只读流。</summary>
        /// <param name="descriptor">调用者要求的完整资源元数据。</param>
        /// <param name="stream">成功时返回起点处的独立可定位只读流，由调用方释放。</param>
        /// <returns>读取状态；失败时流为空。</returns>
        public ProjectResourceStoreStatus TryOpen(ProjectResourceDescriptor descriptor, out Stream stream)
        {
            lock (_gate)
            {
                stream = null;
                ThrowIfDisposed();
                if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

                // 1、统一检查准确版本和完整元数据。
                var status = FindEntry(descriptor, out var entry);
                if (status != ProjectResourceStoreStatus.Ready) return status;

                // 2、每次创建独立游标，禁止写入及取得内部缓冲区。
                // 已打开流持有字节引用，不会因仓库释放而失效。
                stream = new MemoryStream(entry.Bytes, 0, entry.Bytes.Length, false, false);
                return ProjectResourceStoreStatus.Ready;
            }
        }

        /// <summary>读取登记时保存的摘要，不重新计算内容。</summary>
        /// <param name="descriptor">要求的准确元数据。</param>
        /// <param name="digest">成功时返回不可变摘要，失败时为空。</param>
        /// <returns>查找状态。</returns>
        public ProjectResourceStoreStatus TryGetDigest(ProjectResourceDescriptor descriptor,
            out ProjectResourceDigest digest)
        {
            lock (_gate)
            {
                digest = null;
                ThrowIfDisposed();
                if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

                // 只有身份及元数据完整匹配才返回对应摘要。
                var status = FindEntry(descriptor, out var entry);
                if (status == ProjectResourceStoreStatus.Ready) digest = entry.Digest;
                return status;
            }
        }

        /// <summary>重新计算准确版本的实际字节摘要，并与登记摘要及可选外部声明核对。</summary>
        /// <param name="descriptor">要求的完整资源元数据。</param>
        /// <param name="expected">可选的独立外部摘要声明；为空时仅核对登记摘要。</param>
        /// <returns>明确的定位或完整性状态；不会改变仓库。</returns>
        public ProjectResourceStoreStatus VerifyContent(ProjectResourceDescriptor descriptor,
            ProjectResourceDigest expected = null)
        {
            lock (_gate)
            {
                ThrowIfDisposed();
                if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

                // 1、必须先定位正确版本，不能用其他版本的相同字节代替。
                var status = FindEntry(descriptor, out var entry);
                if (status != ProjectResourceStoreStatus.Ready) return status;

                // 2、先检查长度，避免对长度已不一致的候选进行无意义计算。
                if (entry.Bytes.LongLength != entry.Digest.ByteLength ||
                    (expected != null && entry.Bytes.LongLength != expected.ByteLength))
                    return ProjectResourceStoreStatus.ContentLengthMismatch;

                // 3、重新计算实际字节，分别与登记摘要及外部声明比较。
                // 普通读取不重复散列，完整性检查由调用方显式触发。
                var actual = ProjectResourceDigest.Compute(entry.Bytes);
                if (!actual.HasSameContent(entry.Digest) ||
                    (expected != null && !actual.HasSameContent(expected)))
                    return ProjectResourceStoreStatus.ContentDigestMismatch;
                return ProjectResourceStoreStatus.Ready;
            }
        }

        /// <summary>在持有仓库锁时定位准确资源及元数据。</summary>
        /// <param name="descriptor">非空资源元数据。</param>
        /// <param name="entry">成功时返回私有内容记录；失败时为空。</param>
        /// <returns>精确查找状态。</returns>
        private ProjectResourceStoreStatus FindEntry(ProjectResourceDescriptor descriptor, out Entry entry)
        {
            // 1、先检查身份和类别，明确区分不存在和类型冲突。
            entry = null;
            if (!_kinds.TryGetValue(descriptor.Key.ResourceId, out var kind))
                return ProjectResourceStoreStatus.NotFound;
            if (kind != descriptor.Kind)
                return ProjectResourceStoreStatus.KindConflict;

            // 2、只接受准确内容版本及全部元数据，不根据文件名回退。
            if (!_entries.TryGetValue(descriptor.Key, out var candidate))
                return ProjectResourceStoreStatus.VersionNotFound;
            if (!candidate.Descriptor.HasSameMetadata(descriptor))
                return ProjectResourceStoreStatus.MetadataMismatch;

            // 3、全部通过才发布内部记录，失败路径不泄露其他版本的内容。
            entry = candidate;
            return ProjectResourceStoreStatus.Ready;
        }

        /// <summary>一次性核对正式清单及仓库额外版本，显式重新计算已定位内容的摘要。</summary>
        /// <param name="manifest">不可变正式资源清单。</param>
        /// <returns>独立完整性报告；不读取外部文件、不删除资料。</returns>
        public ProjectResourceIntegrityReport InspectManifest(ProjectResourceManifest manifest)
        {
            lock (_gate)
            {
                ThrowIfDisposed();
                if (manifest == null) throw new ArgumentNullException(nameof(manifest));

                // 1、先获取正式清单的稳定顺序和准确版本集合。
                // 同一仓库锁贯穿检查，避免并发登记改变本次检查范围。
                var listed = manifest.GetResources();
                var keys = new HashSet<ProjectResourceKey>(listed.Select(item => item.Key));
                var results = new List<ProjectResourceIntegrityEntry>();

                // 2、每个正式版本都独立检查；缺失或元数据错误不会中断其他检查。
                // VerifyContent 复用同一可重入锁及既有定位、长度和摘要校验规则。
                foreach (var resource in listed)
                    results.Add(new ProjectResourceIntegrityEntry(resource, true, VerifyContent(resource)));

                // 3、检查未列入正式清单的仓库版本；它们可能仍属于草稿或历史。
                // 只报告内容状态，不据此判断资源可删除。
                foreach (var resource in GetResources())
                    if (!keys.Contains(resource.Key))
                        results.Add(new ProjectResourceIntegrityEntry(resource, false, VerifyContent(resource)));

                // 4、冻结结果，之后发生登记或释放也不改变本次报告。
                return new ProjectResourceIntegrityReport(results);
            }
        }

        /// <summary>获取同一锁内的只读资源元数据快照，不复制原始字节。</summary>
        /// <returns>按资源身份及内容版本稳定排序的独立列表。</returns>
        public IReadOnlyList<ProjectResourceDescriptor> GetResources()
        {
            lock (_gate)
            {
                ThrowIfDisposed();

                // 在锁内完成枚举及复制，避免与并发登记产生不一致的遍历结果。
                // 返回项自身不可变；不公开内部 Entry、字节或可变索引。
                return _entries.Values.Select(item => item.Descriptor)
                    .OrderBy(item => item.Key.ResourceId)
                    .ThenBy(item => item.Key.ContentVersion).ToList().AsReadOnly();
            }
        }

        /// <summary>释放仓库持有的索引和字节引用；允许重复释放。</summary>
        public void Dispose()
        {
            lock (_gate)
            {
                // 已打开的流仍由调用者管理，不在此强制关闭。
                if (_disposed) return;
                _entries.Clear();
                _kinds.Clear();
                _totalBytes = 0;
                _disposed = true;
            }
        }

        /// <summary>拒绝已经释放的仓库继续读写。</summary>
        private void ThrowIfDisposed()
        {
            // 调用者必须处于同一同步锁内，避免与释放过程发生竞争。
            if (_disposed) throw new ObjectDisposedException(nameof(ProjectResourceStore));
        }
    }
}
