using System;
using System.IO;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 工程窗口的独立离线编辑草稿；各模块采用不可变快照。
    /// 允许暂时缺少模块，只有会话应用入口可以发布正式数据。
    /// </summary>
    public sealed class ProjectEditDraft
    {
        /// <summary>草稿建立时的正式工程快照，用于比较变更及固定工程身份。</summary>
        internal FireflyProject BaseSnapshot { get; }

        /// <summary>草稿是否已经应用、放弃或随所属会话释放。</summary>
        public bool IsClosed { get; private set; }

        /// <summary>待应用的工程基础信息；工程身份不得修改。</summary>
        public ProjectInfo Info { get; set; }

        /// <summary>待应用的对象文档；对象编辑器应交付独立快照。</summary>
        public ProjectObjectDocument Objects { get; set; }

        /// <summary>待应用的正式资源清单；原始字节由所属会话管理。</summary>
        public ProjectResourceManifest Resources { get; set; }

        /// <summary>待应用的工作区显示选项。</summary>
        public ProjectWorkspaceSettings Workspace { get; set; }

        /// <summary>待应用的工件描述。</summary>
        public WorkpieceInfo Workpiece { get; set; }

        /// <summary>是否更换了任一模块快照；采用保守的引用比较，不执行深度序列化。</summary>
        public bool HasChanges => !ReferenceEquals(Info, BaseSnapshot.Info) ||
            !ReferenceEquals(Objects, BaseSnapshot.Objects) ||
            !ReferenceEquals(Resources, BaseSnapshot.Resources) ||
            !ReferenceEquals(Workspace, BaseSnapshot.Workspace) ||
            !ReferenceEquals(Workpiece, BaseSnapshot.Workpiece);

        /// <summary>依据当前正式数据建立独立草稿。</summary>
        /// <param name="source">当前不可变正式快照。</param>
        internal ProjectEditDraft(FireflyProject source)
        {
            // 只共享不可变模块；对象可编辑副本由 GetSnapshot 提供。
            BaseSnapshot = source;
            Info = source.Info;
            Objects = source.Objects;
            Resources = source.Resources;
            Workspace = source.Workspace;
            Workpiece = source.Workpiece;
        }

        /// <summary>
        /// 更新普通文档的名称及说明；固定原始文档身份，
        /// 规范化后的值与原始配置一致时复用基线快照。
        /// </summary>
        /// <param name="name">非空文档显示名称，不作为文件路径。</param>
        /// <param name="description">可选说明，保留原文；空引用表示空说明。</param>
        public void SetProjectInfo(string name, string description)
        {
            // 1、结束的草稿不再接受此入口的修改；不发布正式数据或写盘。
            if (IsClosed) throw new InvalidOperationException("工程草稿已结束。");

            // 2、复用既有名称校验和规范化规则；校验失败保持当前草稿原样。
            // 工程身份来自草稿基线，调用方无需提供或重新生成标识。
            var baseline = BaseSnapshot.Info;
            var candidate = new ProjectInfo(baseline.Id, name, description);

            // 3、恢复原始值时复用基线引用，保留其他模块独立的变更状态。
            if (SameProjectInfo(baseline, candidate))
            {
                Info = baseline;
                return;
            }

            // 4、重复提交相同的规范化值时保留当前引用；其他情况才替换快照。
            if (!SameProjectInfo(Info, candidate))
                Info = candidate;
        }

        /// <summary>比较普通文档基础信息的准确值，不依赖当前语言或大小写规则。</summary>
        /// <param name="first">当前或基线信息，允许为空。</param>
        /// <param name="second">已经校验的候选信息。</param>
        /// <returns>身份、规范化名称及原文说明均一致时为 true。</returns>
        private static bool SameProjectInfo(ProjectInfo first, ProjectInfo second)
        {
            return first != null && first.Id == second.Id &&
                string.Equals(first.Name, second.Name, StringComparison.Ordinal) &&
                string.Equals(first.Description, second.Description, StringComparison.Ordinal);
        }

        /// <summary>
        /// 更新普通工作区的显示选项；与原始值一致时复用原快照，
        /// 避免仅显示选项往返修改造成虚假的未保存状态。
        /// </summary>
        /// <param name="showGrid">是否显示编辑网格。</param>
        /// <param name="showAxes">是否显示坐标轴。</param>
        public void SetWorkspaceDisplayOptions(bool showGrid, bool showAxes)
        {
            // 1、此入口仅接受活动草稿的显示配置，不发布正式文档或写入文件。
            if (IsClosed) throw new InvalidOperationException("工程草稿已结束。");

            // 2、恢复原始选项时优先复用基线引用，其他模块的编辑状态不受影响。
            var baseline = BaseSnapshot.Workspace;
            if (baseline.ShowGrid == showGrid && baseline.ShowAxes == showAxes)
            {
                Workspace = baseline;
                return;
            }

            // 3、重复提交相同选项不生成新的配置实例；缺失配置可通过明确输入恢复。
            if (Workspace != null && Workspace.ShowGrid == showGrid && Workspace.ShowAxes == showAxes)
                return;

            Workspace = new ProjectWorkspaceSettings(showGrid, showAxes);
        }

        /// <summary>更新用户填写的工件描述，保留已有参考资料引用；恢复原值复用基线。</summary>
        /// <param name="name">可选名称。</param>
        /// <param name="material">可选材质。</param>
        /// <param name="color">可选颜色。</param>
        /// <param name="lengthMm">可选描述长度。</param>
        /// <param name="widthMm">可选描述宽度。</param>
        /// <param name="heightMm">可选描述高度。</param>
        public void SetWorkpieceDescription(string name, string material, string color,
            double? lengthMm, double? widthMm, double? heightMm)
        {
            if (IsClosed) throw new InvalidOperationException("工程草稿已结束。");
            // 1、只处理文档描述；参考资料引用与资源清单均保持当前值。
            var candidate = new WorkpieceInfo(name, material, color, lengthMm, widthMm, heightMm,
                Workpiece?.ReferenceModel);
            // 2、候选校验成功后再替换；恢复原始描述不制造虚假修改状态。
            if (BaseSnapshot.Workpiece.HasSameDescription(candidate)) Workpiece = BaseSnapshot.Workpiece;
            else if (Workpiece == null || !Workpiece.HasSameDescription(candidate)) Workpiece = candidate;
        }

        /// <summary>标记草稿结束；即使外部仍持有草稿也不能再次发布。</summary>
        internal void Close()
        {
            IsClosed = true;
        }
    }

    /// <summary>
    /// 普通离线工程的单一会话，拥有独立资源仓库及正式、已保存数据基线。
    /// 由宿主在同一编辑线程使用，不依赖窗口、Presenter 或设备。
    /// </summary>
    public sealed class ProjectSession : IDisposable
    {
        /// <summary>会话独占的原始字节仓库，不向调用方交付仓库所有权。</summary>
        private readonly ProjectResourceStore _resources;
        /// <summary>当前正式工程快照。</summary>
        private FireflyProject _current;
        /// <summary>当前独占编辑草稿；未进入编辑时为空。</summary>
        private ProjectEditDraft _activeDraft;
        /// <summary>最近已验证的磁盘快照；新建会话尚无保存基线。</summary>
        private FireflyProject _savedBaseline;
        /// <summary>当前已保存路径；新建会话不绑定虚构路径。</summary>
        private string _filePath;
        /// <summary>最近实际读取或提交的归档物理指纹；未保存时为空。</summary>
        private ProjectResourceDigest _savedFingerprint;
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
        /// <param name="savedFingerprint">最近读取的归档指纹，或空值。</param>
        private ProjectSession(FireflyProject current, FireflyProject savedBaseline,
            string filePath, ProjectResourceStore resources, ProjectResourceDigest savedFingerprint = null)
        {
            _current = current;
            _savedBaseline = savedBaseline;
            _filePath = filePath;
            _resources = resources;
            _savedFingerprint = savedFingerprint;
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
            // 打开与保存采用同一扩展名契约，避免建立无法按原路径正常保存的会话。
            // 仅检查路径，不读取文件；扩展名正确仍须通过完整归档验证。
            if (!string.Equals(Path.GetExtension(fullPath), ProjectPackageLayout.Extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("工程文件必须使用离线工程扩展名。", nameof(path));
            limits = limits ?? new ProjectResourceLimits();

            // 1、复用现有完整读取和引用校验；旧 XML 或损坏文件不会被自动转换。
            using (var input = File.OpenRead(fullPath))
            using (var candidate = ProjectPackageDocumentReader.Read(input, limits, maxArchiveBytes))
            {
                // 在原始输入流仍保持打开时获取实际读取文件的物理指纹。
                var fingerprint = ProjectPackageFileSaver.ComputeFingerprint(input);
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
                    return new ProjectSession(candidate.Document, candidate.Document, fullPath, resources, fingerprint);
                }
                catch
                {
                    // 4、失败只清理本次创建的仓库，不改变原文件或任何现有会话。
                    resources.Dispose();
                    throw;
                }
            }
        }

        /// <summary>当前是否存在尚未结束的独占编辑草稿。</summary>
        public bool HasActiveDraft
        {
            get { ThrowIfDisposed(); return _activeDraft != null; }
        }

        /// <summary>活动草稿是否更换了至少一个模块快照。</summary>
        public bool HasDraftChanges
        {
            get { ThrowIfDisposed(); return _activeDraft != null && _activeDraft.HasChanges; }
        }

        /// <summary>开启一次独占编辑；已有草稿必须先应用或明确放弃。</summary>
        /// <returns>与当前正式快照关联的编辑草稿。</returns>
        public ProjectEditDraft BeginDraft()
        {
            ThrowIfDisposed();
            // 不隐式丢弃现有草稿，也不允许并行窗口覆盖同一正式数据。
            if (_activeDraft != null)
                throw new InvalidOperationException("工程已存在活动编辑草稿。");
            _activeDraft = new ProjectEditDraft(_current);
            return _activeDraft;
        }

        /// <summary>审查并应用活动草稿，不写磁盘、不改变已保存基线。</summary>
        /// <param name="draft">本会话当前活动草稿。</param>
        /// <param name="validation">文档审查报告；无效草稿身份时为空。</param>
        /// <returns>应用成功为 true；非活动、身份不符或文档校验失败为 false。</returns>
        /// <exception cref="InvalidDataException">编码或原始资源预检失败，保留现有结构化诊断。</exception>
        public bool TryApplyDraft(ProjectEditDraft draft, out ProjectValidationResult validation)
        {
            ThrowIfDisposed();
            validation = null;

            // 1、拒绝其他会话、已关闭或过期草稿，禁止借编辑入口替换工程身份。
            if (draft == null || !ReferenceEquals(draft, _activeDraft) || draft.IsClosed ||
                !ReferenceEquals(draft.BaseSnapshot, _current))
                return false;
            if (draft.Info != null && draft.Info.Id != _current.Info.Id)
                return false;

            // 2、先返回完整文档审查诊断；允许用户修正失败草稿后再次应用。
            validation = ProjectValidator.InspectCandidate(draft.Info, draft.Objects, draft.Resources,
                draft.Workspace, draft.Workpiece);
            if (validation.HasErrors) return false;

            // 3、未修改的草稿不创建新正式快照，避免把已保存工程误标为未保存。
            if (!draft.HasChanges)
            {
                EndDraft();
                return true;
            }

            // 4、复用正式聚合与保存预检，核对编码、容量及准确资源字节。
            // 预检异常保留原诊断；正式快照、路径、保存基线及草稿均保持不变。
            var candidate = new FireflyProject(draft.Info, draft.Objects, draft.Resources,
                draft.Workspace, draft.Workpiece);
            var plan = ProjectPackageSavePreflight.Prepare(candidate, _resources, _resources.Limits);

            // 5、全部检查成功后一次发布，关闭草稿；此处没有磁盘写入。
            validation = plan.Validation;
            _current = candidate;
            EndDraft();
            return true;
        }

        /// <summary>将活动草稿直接保存为正式归档；磁盘提交成功前不发布正式数据。</summary>
        /// <param name="draft">本会话持有的活动草稿。</param>
        /// <param name="newPath">空值表示原路径保存；非空表示仅创建新的目标归档。</param>
        /// <param name="validation">候选工程校验报告。</param>
        /// <returns>成功提交并结束草稿为 true；身份或校验失败为 false。</returns>
        public bool TrySaveDraft(ProjectEditDraft draft, string newPath, out ProjectValidationResult validation)
        {
            ThrowIfDisposed();
            validation = null;
            // 1、只接受本会话当前草稿，不能借保存入口替换工程身份。
            if (draft == null || !ReferenceEquals(draft, _activeDraft) || draft.IsClosed ||
                !ReferenceEquals(draft.BaseSnapshot, _current) ||
                (draft.Info != null && draft.Info.Id != _current.Info.Id)) return false;

            validation = ProjectValidator.InspectCandidate(draft.Info, draft.Objects, draft.Resources,
                draft.Workspace, draft.Workpiece);
            if (validation.HasErrors) return false;

            // 2、原路径保存沿用已有文件指纹；另存仅创建新文件，不隐式覆盖。
            var target = newPath == null ? _filePath : Path.GetFullPath(newPath);
            if (string.IsNullOrWhiteSpace(target) ||
                !string.Equals(Path.GetExtension(target), ProjectPackageLayout.Extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("请选择有效的 .firefly 工程路径。", nameof(newPath));
            if (newPath != null && string.Equals(target, _filePath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("当前工程路径请使用普通保存。");
            if (newPath == null && _savedFingerprint == null)
                throw new InvalidOperationException("新建工程必须选择保存路径。");

            // 3、完整验证与磁盘提交均在候选上执行；异常保留旧快照、路径及活动草稿。
            var candidate = draft.HasChanges ? new FireflyProject(draft.Info, draft.Objects, draft.Resources,
                draft.Workspace, draft.Workpiece) : _current;
            var plan = ProjectPackageSavePreflight.Prepare(candidate, _resources, _resources.Limits);
            ProjectPackageFileSaver.SaveChecked(target, plan, _resources,
                newPath == null ? ProjectPackageFileSaveMode.ReplaceExisting : ProjectPackageFileSaveMode.CreateNew,
                newPath == null ? _savedFingerprint : null, out var fingerprint);

            // 4、磁盘事务完成才同步发布正式快照、保存基线与文件身份。
            validation = plan.Validation;
            _current = _savedBaseline = candidate;
            _filePath = target;
            _savedFingerprint = fingerprint;
            EndDraft();
            return true;
        }

        /// <summary>明确放弃本次活动草稿，不恢复磁盘、不删除已登记资源。</summary>
        /// <param name="draft">本会话当前活动草稿。</param>
        /// <returns>成功结束活动草稿为 true；其他草稿不产生任何修改。</returns>
        public bool DiscardDraft(ProjectEditDraft draft)
        {
            ThrowIfDisposed();
            if (draft == null || !ReferenceEquals(draft, _activeDraft) || draft.IsClosed)
                return false;
            // 正式快照和保存基线保持原样；资源回收属于后续显式审查。
            EndDraft();
            return true;
        }

        /// <summary>结束活动草稿，解除会话引用并防止再次应用。</summary>
        private void EndDraft()
        {
            _activeDraft?.Close();
            _activeDraft = null;
        }

        /// <summary>保存当前正式工程到已有路径，禁止静默覆盖外部修改。</summary>
        /// <returns>本次实际提交的归档目录。</returns>
        public ProjectPackageDirectory Save()
        {
            EnsureCanSave();
            if (_filePath == null || _savedFingerprint == null)
                throw new InvalidOperationException("新建工程必须先选择另存路径。");
            // 已有文件必须仍与上次实际读取或提交的指纹匹配。
            return SaveTo(_filePath, ProjectPackageFileSaveMode.ReplaceExisting, _savedFingerprint);
        }

        /// <summary>另存正式工程；默认仅新建，覆盖其他有效新格式文件必须明确选择。</summary>
        /// <param name="path">新的目标文件路径，不得等于当前路径。</param>
        /// <param name="mode">明确新建或覆盖其他有效新格式工程。</param>
        /// <returns>本次实际提交的归档目录。</returns>
        public ProjectPackageDirectory SaveAs(string path,
            ProjectPackageFileSaveMode mode = ProjectPackageFileSaveMode.CreateNew)
        {
            EnsureCanSave();
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("工程文件路径不能为空。", nameof(path));
            if (mode != ProjectPackageFileSaveMode.CreateNew && mode != ProjectPackageFileSaveMode.ReplaceExisting)
                throw new ArgumentOutOfRangeException(nameof(mode));

            // 1、同一路径必须走普通保存，不能通过另存为绕过旧指纹检查。
            var target = Path.GetFullPath(path);
            if (string.Equals(target, _filePath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("当前工程路径请使用普通保存。");
            if (!string.Equals(Path.GetExtension(target), ProjectPackageLayout.Extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("目标必须使用离线工程扩展名。", nameof(path));

            ProjectResourceDigest expected = null;
            if (mode == ProjectPackageFileSaveMode.ReplaceExisting)
            {
                // 2、只接受明确授权且可完整验证的新格式工程，不覆盖旧 XML 或损坏资料。
                // 使用同一输入流获取目标指纹，写入前仍须再次检查。
                using (var input = File.OpenRead(target))
                using (var candidate = ProjectPackageDocumentReader.Read(input, _resources.Limits))
                    expected = ProjectPackageFileSaver.ComputeFingerprint(input);
            }
            // 3、全部提交成功后才切换路径与保存基线；原路径文件保持不变。
            return SaveTo(target, mode, expected);
        }

        /// <summary>确保当前正式快照可保存，不隐式应用或放弃活动草稿。</summary>
        private void EnsureCanSave()
        {
            ThrowIfDisposed();
            if (_activeDraft != null)
                throw new InvalidOperationException("请先应用或放弃活动工程草稿。");
        }

        /// <summary>统一正式数据预检、磁盘事务和成功后的会话状态发布。</summary>
        /// <param name="target">已确定的完整目标路径。</param>
        /// <param name="mode">明确保存方式。</param>
        /// <param name="expected">替换目标必须匹配的归档指纹。</param>
        /// <returns>实际提交的归档目录。</returns>
        private ProjectPackageDirectory SaveTo(string target, ProjectPackageFileSaveMode mode,
            ProjectResourceDigest expected)
        {
            // 1、冻结当前正式快照。失败保持旧路径、基线及未保存状态，不删除资源。
            var snapshot = _current;
            var plan = ProjectPackageSavePreflight.Prepare(snapshot, _resources, _resources.Limits);
            var directory = ProjectPackageFileSaver.SaveChecked(target, plan, _resources, mode,
                expected, out var fingerprint);

            // 2、只有系统提交返回成功才发布保存状态；不重新读取可能被外部修改的目标。
            _savedBaseline = snapshot;
            _filePath = target;
            _savedFingerprint = fingerprint;
            return directory;
        }

        /// <summary>登记会话内的原始资源，不修改正式清单或保存基线。</summary>
        /// <param name="descriptor">准确资源描述。</param>
        /// <param name="bytes">原始资料字节，登记期间不得并发修改。</param>
        /// <returns>既有资源登记状态；重复版本不会覆盖。</returns>
        public ProjectResourceStoreStatus RegisterResource(ProjectResourceDescriptor descriptor, byte[] bytes)
        {
            ThrowIfDisposed();
            // 资源先登记、后由草稿应用入口明确纳入正式清单。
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
            EndDraft();
            _resources.Dispose();
        }

        /// <summary>拒绝已释放会话继续提供状态或访问资源。</summary>
        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ProjectSession));
        }
    }
}
