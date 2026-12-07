using System;
using System.IO;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 普通离线工程的单一会话，拥有独立资源仓库及正式、已保存数据基线。
    /// 由宿主在同一编辑线程使用，不依赖窗口、Presenter 或设备。
    /// </summary>
    public sealed class ProjectSession : IDisposable
    {
        /// <summary>会话独占的原始字节仓库，不向调用方交付仓库所有权。</summary>
        private readonly ProjectResourceStore _resources;
        /// <summary>当前正式工程快照。</summary>
        private readonly FireflyProject _current;
        /// <summary>最近已验证的磁盘快照；新建会话尚无保存基线。</summary>
        private readonly FireflyProject _savedBaseline;
        /// <summary>当前已保存路径；新建会话不绑定虚构路径。</summary>
        private readonly string _filePath;
        /// <summary>会话资源是否已释放。</summary>
        private bool _disposed;

        /// <summary>当前正式工程；返回不可变快照而非可变编辑集合。</summary>
        public FireflyProject Current
        {
            get { ThrowIfDisposed(); return _current; }
        }

        /// <summary>最近已保存的快照；未保存时为空。</summary>
        public FireflyProject SavedBaseline
        {
            get { ThrowIfDisposed(); return _savedBaseline; }
        }

        /// <summary>实际已保存文件的完整路径；未保存时为空。</summary>
        public string FilePath
        {
            get { ThrowIfDisposed(); return _filePath; }
        }

        /// <summary>是否仍有需要保存的正式数据；未应用资源登记不计入正式修改。</summary>
        public bool IsDirty
        {
            get { ThrowIfDisposed(); return !ReferenceEquals(_current, _savedBaseline); }
        }

        /// <summary>会话仓库中的资源内容版本数，包括尚未进入正式清单的版本。</summary>
        public int ResourceCount
        {
            get { ThrowIfDisposed(); return _resources.VersionCount; }
        }

        /// <summary>创建已完整初始化的会话，接收仓库所有权。</summary>
        /// <param name="current">正式不可变工程快照。</param>
        /// <param name="savedBaseline">实际读取的保存基线，或空值。</param>
        /// <param name="filePath">已读取的完整路径，或空值。</param>
        /// <param name="resources">独占资源仓库。</param>
        private ProjectSession(FireflyProject current, FireflyProject savedBaseline,
            string filePath, ProjectResourceStore resources)
        {
            _current = current;
            _savedBaseline = savedBaseline;
            _filePath = filePath;
            _resources = resources;
        }

        /// <summary>建立新的独立工程会话；不创建或覆盖磁盘文件。</summary>
        /// <param name="name">工程显示名称。</param>
        /// <param name="limits">可选资源容量策略。</param>
        /// <returns>具有独立工程身份和空资源仓库的未保存会话。</returns>
        public static ProjectSession CreateNew(string name, ProjectResourceLimits limits = null)
        {
            // 1、先验证工程名称并生成新身份，失败时不创建仓库。
            var project = FireflyProject.CreateNew(name);
            // 2、尚无磁盘路径与保存基线，新建会话明确处于未保存状态。
            return new ProjectSession(project, null, null, new ProjectResourceStore(limits));
        }

        /// <summary>从已存在的新格式离线文件建立独立会话，不修改文件。</summary>
        /// <param name="path">已存在的 ZIP 工程文件路径。</param>
        /// <param name="limits">可选资源容量策略，与读取及会话仓库一致。</param>
        /// <param name="maxArchiveBytes">物理归档容量限制。</param>
        /// <returns>完整验证成功的会话；失败不返回部分会话。</returns>
        public static ProjectSession OpenSaved(string path, ProjectResourceLimits limits = null,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("工程文件路径不能为空。", nameof(path));
            var fullPath = Path.GetFullPath(path);
            limits = limits ?? new ProjectResourceLimits();

            // 1、复用现有完整读取和引用校验；旧 XML 或损坏文件不会被自动转换。
            using (var input = File.OpenRead(fullPath))
            using (var candidate = ProjectPackageDocumentReader.Read(input, limits, maxArchiveBytes))
            {
                var resources = new ProjectResourceStore(limits);
                try
                {
                    // 2、仅复制已核验的正式资源，按准确版本和摘要重新登记。
                    // 读取候选与会话独立拥有仓库，不共享释放责任。
                    foreach (var item in candidate.Metadata.Resources.Entries)
                    {
                        var status = candidate.TryOpen(item.Descriptor, out var resource);
                        if (status != ProjectResourceStoreStatus.Ready)
                            throw new InvalidDataException("工程会话资源读取失败：" + status);
                        using (resource)
                        using (var buffer = new MemoryStream())
                        {
                            resource.CopyTo(buffer);
                            status = resources.RegisterVerified(item.Descriptor, buffer.ToArray(), item.Digest);
                            if (status != ProjectResourceStoreStatus.Ready)
                                throw new InvalidDataException("工程会话资源登记失败：" + status);
                        }
                    }
                    // 3、全部成功才发布会话；正式与保存基线指向同一不可变快照。
                    return new ProjectSession(candidate.Document, candidate.Document, fullPath, resources);
                }
                catch
                {
                    // 4、失败只清理本次创建的仓库，不改变原文件或任何现有会话。
                    resources.Dispose();
                    throw;
                }
            }
        }

        /// <summary>登记会话内的原始资源，不修改正式清单或保存基线。</summary>
        /// <param name="descriptor">准确资源描述。</param>
        /// <param name="bytes">原始资料字节，登记期间不得并发修改。</param>
        /// <returns>既有资源登记状态；重复版本不会覆盖。</returns>
        public ProjectResourceStoreStatus RegisterResource(ProjectResourceDescriptor descriptor, byte[] bytes)
        {
            ThrowIfDisposed();
            // 资源先登记、后由未来草稿应用阶段明确纳入正式清单。
            return _resources.Register(descriptor, bytes);
        }

        /// <summary>按准确身份、内容版本及元数据打开会话原始资源。</summary>
        /// <param name="descriptor">准确资源描述。</param>
        /// <param name="stream">成功时返回独立只读流，由调用方释放。</param>
        /// <returns>资源读取状态。</returns>
        public ProjectResourceStoreStatus TryOpenResource(ProjectResourceDescriptor descriptor, out Stream stream)
        {
            ThrowIfDisposed();
            return _resources.TryOpen(descriptor, out stream);
        }

        /// <summary>释放独占仓库；已交付只读流保持既有仓库生命周期契约。</summary>
        public void Dispose()
        {
            // 幂等释放，不重复清理，也不主动关闭其他调用方持有的流。
            if (_disposed) return;
            _disposed = true;
            _resources.Dispose();
        }

        /// <summary>拒绝已释放会话继续提供状态或访问资源。</summary>
        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ProjectSession));
        }
    }
}
