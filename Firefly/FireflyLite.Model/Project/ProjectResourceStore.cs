using System;
using System.Collections.Generic;
using System.IO;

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
        MetadataMismatch = 7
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

            /// <summary>接收仓库独占的字节副本。</summary>
            /// <param name="descriptor">原始元数据。</param>
            /// <param name="bytes">已经复制的字节。</param>
            public Entry(ProjectResourceDescriptor descriptor, byte[] bytes)
            {
                // 不再次复制，调用方必须已取得独占缓冲区。
                Descriptor = descriptor;
                Bytes = bytes;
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

                // 3、复制原始字节，隔离调用方后续修改；不根据文件名读取文件。
                var entry = new Entry(descriptor, (byte[])bytes.Clone());

                // 4、在同一锁内发布索引和统计；本阶段没有自动删除或版本替换。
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

                // 1、分别检查身份、类别及准确版本，不自动回退到最新或同名资料。
                if (!_kinds.TryGetValue(descriptor.Key.ResourceId, out var kind))
                    return ProjectResourceStoreStatus.NotFound;
                if (kind != descriptor.Kind)
                    return ProjectResourceStoreStatus.KindConflict;
                if (!_entries.TryGetValue(descriptor.Key, out var entry))
                    return ProjectResourceStoreStatus.VersionNotFound;

                // 2、即使联合键一致，仍必须验证完整元数据。
                if (!entry.Descriptor.HasSameMetadata(descriptor))
                    return ProjectResourceStoreStatus.MetadataMismatch;

                // 3、每次创建独立游标，禁止写入及取得内部缓冲区。
                // 已打开流持有字节引用，不会因仓库释放而失效。
                stream = new MemoryStream(entry.Bytes, 0, entry.Bytes.Length, false, false);
                return ProjectResourceStoreStatus.Ready;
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
