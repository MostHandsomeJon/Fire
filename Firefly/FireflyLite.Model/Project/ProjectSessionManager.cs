using System;
using System.IO;

namespace FireflyLite.Model.Project
{
    /// <summary>宿主明确提供的工程离开决策，不负责显示对话框。</summary>
    public enum ProjectLeaveDecision
    {
        /// <summary>仅在不存在未保存数据和活动草稿时允许离开。</summary>
        RequireClean = 0,
        /// <summary>取消本次操作，不读取目标或改变当前会话。</summary>
        Cancel = 1,
        /// <summary>保存当前正式数据后离开；活动草稿必须先显式处理。</summary>
        Save = 2,
        /// <summary>明确放弃当前未保存数据及活动草稿，但仅在目标准备成功后释放旧会话。</summary>
        Discard = 3
    }

    /// <summary>工程生命周期操作的正常业务结果；文件异常沿用原有诊断。</summary>
    public enum ProjectTransitionResult
    {
        /// <summary>已经成功完成新建、打开或关闭。</summary>
        Completed = 0,
        /// <summary>宿主取消操作。</summary>
        Cancelled = 1,
        /// <summary>存在未保存数据，需要宿主给出明确决策。</summary>
        RequiresDecision = 2,
        /// <summary>存在活动草稿，需要先应用或放弃。</summary>
        RequiresDraftResolution = 3,
        /// <summary>未保存工程需要宿主选择新文件路径。</summary>
        RequiresSavePath = 4
    }

    /// <summary>
    /// 当前工程会话的独立只读状态快照，供 Presenter 更新标题、按钮及离开提示。
    /// 不持有会话、草稿、资源仓库或界面对象，切换后原快照仍可用于比较。
    /// </summary>
    public sealed class ProjectSessionStatus
    {
        /// <summary>是否存在当前工程。</summary>
        public bool HasProject => ProjectId.HasValue;
        /// <summary>当前工程稳定身份；无工程时为空。</summary>
        public Guid? ProjectId { get; }
        /// <summary>当前正式工程名称；无工程时为空。</summary>
        public string Name { get; }
        /// <summary>最近成功读取或保存的完整路径；新建或无工程时为空。</summary>
        public string FilePath { get; }
        /// <summary>正式数据是否尚未保存，不包含未应用的草稿。</summary>
        public bool IsDirty { get; }
        /// <summary>是否存在活动编辑草稿。</summary>
        public bool HasActiveDraft { get; }
        /// <summary>活动草稿是否存在模块快照变更。</summary>
        public bool HasDraftChanges { get; }
        /// <summary>离开工程是否必须由宿主取得明确决策。</summary>
        public bool RequiresLeaveDecision => HasProject && (IsDirty || HasActiveDraft);

        /// <summary>从稳定的当前会话捕获状态；不保存任何可变引用。</summary>
        /// <param name="session">当前会话，或无工程时的空值。</param>
        internal ProjectSessionStatus(ProjectSession session)
        {
            // 1、无工程保持真实空状态，不生成占位名称、路径或身份。
            if (session == null) return;

            // 2、宿主在同一编辑线程查询，复制标量而非长期持有会话。
            var document = session.Current;
            ProjectId = document.Info.Id;
            Name = document.Info.Name;
            FilePath = session.FilePath;
            IsDirty = session.IsDirty;
            HasActiveDraft = session.HasActiveDraft;
            HasDraftChanges = session.HasDraftChanges;
        }
    }

    /// <summary>
    /// 管理单个当前离线工程会话的生命周期，供 WinForms Presenter 协调新建、打开和关闭。
    /// 同一编辑线程使用，不持有窗口或显示对话框，不允许回调式重入。
    /// </summary>
    public sealed class ProjectSessionManager : IDisposable
    {
        /// <summary>管理器独占所有权的当前会话；无工程时为空。</summary>
        private ProjectSession _current;
        /// <summary>统一的离线资源容量策略。</summary>
        private readonly ProjectResourceLimits _limits;
        /// <summary>管理器是否已释放。</summary>
        private bool _disposed;

        /// <summary>当前工程会话的借用引用；调用方不得独立释放或转移所有权。</summary>
        public ProjectSession Current
        {
            get { ThrowIfDisposed(); return _current; }
        }

        /// <summary>当前是否存在工程会话。</summary>
        public bool HasProject
        {
            get { ThrowIfDisposed(); return _current != null; }
        }

        /// <summary>是否需要处理当前未保存数据或活动草稿后才能离开。</summary>
        public bool RequiresLeaveDecision
        {
            get
            {
                ThrowIfDisposed();
                return _current != null && (_current.IsDirty || _current.HasActiveDraft);
            }
        }

        /// <summary>读取供 Presenter 使用的独立状态快照，不触发保存、验证或资源读取。</summary>
        /// <returns>当前工程状态；没有工程时返回真实空状态。</returns>
        public ProjectSessionStatus GetStatus()
        {
            ThrowIfDisposed();
            // 统一查询入口，避免 View 分散读取路径、草稿与未保存状态。
            return new ProjectSessionStatus(_current);
        }

        /// <summary>创建尚未打开工程的生命周期管理器。</summary>
        /// <param name="limits">可选资源容量策略，应用于后续新建和打开。</param>
        public ProjectSessionManager(ProjectResourceLimits limits = null)
        {
            _limits = limits ?? new ProjectResourceLimits();
        }

        /// <summary>新建独立工程；先准备候选，再根据明确决策处理旧会话。</summary>
        /// <param name="name">新工程名称。</param>
        /// <param name="decision">当前工程离开决策，默认只允许干净会话离开。</param>
        /// <param name="saveAsPath">可选的新保存路径，仅用于明确保存未保存数据，不覆盖已有文件。</param>
        /// <returns>正常业务结果；候选或保存异常保持原样抛出。</returns>
        public ProjectTransitionResult NewProject(string name,
            ProjectLeaveDecision decision = ProjectLeaveDecision.RequireClean, string saveAsPath = null)
        {
            return Transition(() => ProjectSession.CreateNew(name, _limits), decision, saveAsPath);
        }

        /// <summary>打开完整有效的离线工程；读取失败时不改变旧会话。</summary>
        /// <param name="path">待打开的工程路径。</param>
        /// <param name="decision">当前工程离开决策。</param>
        /// <param name="saveAsPath">可选新保存路径，仅允许新建。</param>
        /// <returns>正常业务结果；读取和保存异常保持原诊断。</returns>
        public ProjectTransitionResult OpenProject(string path,
            ProjectLeaveDecision decision = ProjectLeaveDecision.RequireClean, string saveAsPath = null)
        {
            return Transition(() => ProjectSession.OpenSaved(path, _limits), decision, saveAsPath);
        }

        /// <summary>根据明确决策关闭当前工程，不建立替代会话。</summary>
        /// <param name="decision">当前工程离开决策。</param>
        /// <param name="saveAsPath">可选新保存路径，仅允许新建。</param>
        /// <returns>正常业务结果；保存失败保留当前会话。</returns>
        public ProjectTransitionResult CloseProject(
            ProjectLeaveDecision decision = ProjectLeaveDecision.RequireClean, string saveAsPath = null)
        {
            return Transition(null, decision, saveAsPath);
        }

        /// <summary>在读取候选和写盘之前检查离开授权及草稿、路径前置条件。</summary>
        /// <param name="decision">明确离开决策。</param>
        /// <param name="saveAsPath">可选新保存路径。</param>
        /// <returns>可继续时返回 Completed，否则返回需要宿主处理的结果。</returns>
        private ProjectTransitionResult CheckLeave(ProjectLeaveDecision decision, string saveAsPath)
        {
            ThrowIfDisposed();
            if (decision != ProjectLeaveDecision.RequireClean && decision != ProjectLeaveDecision.Cancel &&
                decision != ProjectLeaveDecision.Save && decision != ProjectLeaveDecision.Discard)
                throw new ArgumentOutOfRangeException(nameof(decision));

            // 1、取消和无授权状态都不尝试打开目标或写入文件。
            if (decision == ProjectLeaveDecision.Cancel)
                return ProjectTransitionResult.Cancelled;
            if (_current == null)
                return ProjectTransitionResult.Completed;
            if (decision == ProjectLeaveDecision.RequireClean && RequiresLeaveDecision)
                return ProjectTransitionResult.RequiresDecision;

            // 2、保存不自动应用或丢弃草稿；保持现有 ProjectSession 保存契约。
            if (decision == ProjectLeaveDecision.Save)
            {
                if (_current.HasActiveDraft)
                    return ProjectTransitionResult.RequiresDraftResolution;
                if (_current.IsDirty && _current.FilePath == null && string.IsNullOrWhiteSpace(saveAsPath))
                    return ProjectTransitionResult.RequiresSavePath;
            }
            return ProjectTransitionResult.Completed;
        }

        /// <summary>统一新建、打开和关闭事务，仅在成功后转移当前会话所有权。</summary>
        /// <param name="prepare">创建独立目标候选；关闭工程时为空。</param>
        /// <param name="decision">明确离开决策。</param>
        /// <param name="saveAsPath">可选的新保存路径，不允许覆盖。</param>
        /// <returns>正常业务结果；异常不被转换成虚假的成功状态。</returns>
        private ProjectTransitionResult Transition(Func<ProjectSession> prepare,
            ProjectLeaveDecision decision, string saveAsPath)
        {
            var result = CheckLeave(decision, saveAsPath);
            if (result != ProjectTransitionResult.Completed) return result;

            ProjectSession candidate = null;
            try
            {
                // 1、先完整准备目标。即使授权放弃旧工程，读取失败也不关闭旧草稿。
                if (prepare != null) candidate = prepare();

                // 2、只有明确保存且正式数据有变化时才写盘。
                // 避免先读取目标、随后又覆盖该目标，导致发布已经过期的候选。
                if (_current != null && decision == ProjectLeaveDecision.Save && _current.IsDirty)
                {
                    var target = string.IsNullOrWhiteSpace(saveAsPath)
                        ? _current.FilePath : Path.GetFullPath(saveAsPath);
                    if (candidate != null && candidate.FilePath != null &&
                        string.Equals(candidate.FilePath, target, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("打开目标与待保存路径相同，请先独立保存后重新打开。");

                    // 3、保存异常不改变管理器当前会话，也不吞掉原有文件冲突及失败阶段诊断。
                    if (string.IsNullOrWhiteSpace(saveAsPath))
                        _current.Save();
                    else
                        _current.SaveAs(saveAsPath);
                }

                // 4、准备和保存全部完成后才发布新会话，并释放旧会话资源。
                // 明确放弃时不单独执行任何磁盘修改；释放会结束旧活动草稿。
                var previous = _current;
                _current = candidate;
                candidate = null;
                previous?.Dispose();
                return ProjectTransitionResult.Completed;
            }
            finally
            {
                // 5、失败仅清理尚未发布的目标候选；旧工程仍由管理器拥有。
                candidate?.Dispose();
            }
        }

        /// <summary>宿主已完成关闭决策后的最终资源释放；不用于交互式关闭请求。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            // 强制资源释放不执行保存；交互层必须先使用 CloseProject 处理未保存内容。
            _current?.Dispose();
            _current = null;
        }

        /// <summary>拒绝已释放管理器继续执行工程操作。</summary>
        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ProjectSessionManager));
        }
    }
}
