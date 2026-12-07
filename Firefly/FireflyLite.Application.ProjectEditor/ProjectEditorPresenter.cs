using System;
using FireflyLite.Model.Project;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 工程编辑窗口的 MVP 视图契约。视图只负责显示及采集离线编辑数据，
    /// 不创建会话、不保存磁盘文件，不持有会话资源所有权。
    /// </summary>
    public interface IProjectEditorView
    {
        /// <summary>是否存在尚未应用到编辑集合的属性或画布输入。</summary>
        bool HasPendingEdits { get; }

        /// <summary>编辑集合或工程属性是否相对于最近装载的数据发生变化。</summary>
        bool HasEditorChanges { get; }

        /// <summary>从正式不可变快照初始化编辑区域；视图自行建立对象编辑副本。</summary>
        /// <param name="project">当前正式工程快照。</param>
        void LoadProject(FireflyProject project);

        /// <summary>将当前编辑数据复制到活动工程草稿，不直接替换正式工程。</summary>
        /// <param name="draft">由 Presenter 管理的活动草稿。</param>
        void CaptureDraft(ProjectEditDraft draft);
    }

    /// <summary>工程草稿应用的正常业务结果；预检异常保留原诊断。</summary>
    public enum ProjectEditorApplyResult
    {
        /// <summary>已成功应用或确认无变化。</summary>
        Applied = 0,
        /// <summary>当前不存在有效活动草稿。</summary>
        NoActiveDraft = 1,
        /// <summary>对象属性或画布仍存在未应用输入。</summary>
        PendingEdits = 2,
        /// <summary>工程草稿校验失败，保留编辑内容供修正。</summary>
        ValidationRejected = 3
    }

    /// <summary>
    /// 离线工程编辑 MVP 协调器。借用宿主的工程会话，仅拥有自己建立的草稿。
    /// 不依赖 WinForms 控件类型，宿主在同一编辑线程调用。
    /// </summary>
    public sealed class ProjectEditorPresenter : IDisposable
    {
        /// <summary>宿主拥有的会话，不由 Presenter 释放。</summary>
        private readonly ProjectSession _session;

        /// <summary>编辑数据与显示的视图入口。</summary>
        private readonly IProjectEditorView _view;

        /// <summary>本 Presenter 建立的活动草稿。</summary>
        private ProjectEditDraft _draft;

        /// <summary>是否已经解除 Presenter 与草稿的关系。</summary>
        private bool _disposed;

        /// <summary>建立协调器，不隐式开启编辑、不触发视图加载。</summary>
        /// <param name="session">宿主提供的有效工程会话。</param>
        /// <param name="view">工程编辑视图。</param>
        public ProjectEditorPresenter(ProjectSession session, IProjectEditorView view)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        /// <summary>本协调器是否仍拥有未结束的编辑草稿。</summary>
        public bool IsEditing
        {
            get { ThrowIfDisposed(); return _draft != null && !_draft.IsClosed; }
        }

        /// <summary>是否存在尚未应用的视图输入或工程模块变化。</summary>
        public bool HasUnappliedWork
        {
            get
            {
                ThrowIfDisposed();
                return IsEditing && (_view.HasPendingEdits || _view.HasEditorChanges || _draft.HasChanges);
            }
        }

        /// <summary>打开一次独占编辑并初始化视图；加载失败释放本次草稿。</summary>
        public void BeginEdit()
        {
            ThrowIfDisposed();
            if (IsEditing)
                throw new InvalidOperationException("当前工程编辑尚未结束。");

            // 1、先由统一会话取得独占草稿，不能抢占其他编辑器持有的草稿。
            var draft = _session.BeginDraft();
            try
            {
                // 2、只交付不可变正式快照，视图通过对象副本初始化画布与属性。
                _view.LoadProject(_session.Current);
                _draft = draft;
            }
            catch
            {
                // 3、初始化失败仅放弃本次草稿，不释放宿主会话，不覆盖正式工程。
                if (!draft.IsClosed) _session.DiscardDraft(draft);
                throw;
            }
        }

        /// <summary>应用当前编辑数据，成功后结束草稿，不执行磁盘保存。</summary>
        /// <param name="validation">校验报告；无活动草稿或待处理输入时为空。</param>
        /// <returns>应用结果；数据编码、资源预检等异常保持原样。</returns>
        public ProjectEditorApplyResult Apply(out ProjectValidationResult validation)
        {
            ThrowIfDisposed();
            validation = null;
            if (!IsEditing) return ProjectEditorApplyResult.NoActiveDraft;

            // 1、先拦截尚未应用的属性、画布输入，不能跳过用户正在编辑的数据。
            if (_view.HasPendingEdits) return ProjectEditorApplyResult.PendingEdits;

            // 2、无修改时保持原有模块引用，避免装载或关闭造成虚假未保存状态。
            // 视图必须准确维护 HasEditorChanges；失败后保留草稿供继续修正。
            if (_view.HasEditorChanges || _draft.HasChanges) _view.CaptureDraft(_draft);

            // 3、统一由会话进行完整文档及原始资源检查，只有成功才结束本次编辑。
            if (!_session.TryApplyDraft(_draft, out validation))
                return ProjectEditorApplyResult.ValidationRejected;
            _draft = null;
            return ProjectEditorApplyResult.Applied;
        }

        /// <summary>更新活动草稿的基础信息；工程身份仍由模型固定。</summary>
        /// <param name="name">必填工程显示名称。</param>
        /// <param name="description">工程说明。</param>
        public void UpdateProjectInfo(string name, string description)
        {
            ThrowIfDisposed();
            if (!IsEditing) return;
            // 校验失败不覆盖此前有效草稿；只有保存事务能发布正式信息。
            _draft.SetProjectInfo(name, description);
        }

        /// <summary>更新普通文档工件描述，不修改参考资料或发布正式快照。</summary>
        /// <param name="description">已经验证的描述输入。</param>
        public void UpdateWorkpieceDescription(WorkpieceInfo description)
        {
            ThrowIfDisposed();
            if (!IsEditing) return;
            if (description == null) throw new ArgumentNullException(nameof(description));
            // 由活动草稿保留自己的资源身份，不接受界面替换参考资料。
            _draft.SetWorkpieceDescription(description.Name, description.Material, description.Color,
                description.LengthMm, description.WidthMm, description.HeightMm);
        }

        /// <summary>更新本窗口拥有的活动草稿显示偏好，不发布正式文档。</summary>
        /// <param name="showGrid">网格是否显示。</param>
        /// <param name="showAxes">坐标轴是否显示。</param>
        public void UpdateWorkspaceDisplayOptions(bool showGrid, bool showAxes)
        {
            ThrowIfDisposed();
            // 仅活动编辑可以修改；已结束的窗口通知不得影响后续草稿。
            if (!IsEditing) return;
            _draft.SetWorkspaceDisplayOptions(showGrid, showAxes);
        }

        /// <summary>校验视图并保存活动草稿；失败不结束编辑，也不发布正式快照。</summary>
        /// <param name="newPath">空值为原路径保存，非空为新建目标文件。</param>
        /// <param name="validation">候选校验报告。</param>
        /// <returns>草稿保存结果。</returns>
        public ProjectEditorApplyResult Save(string newPath, out ProjectValidationResult validation)
        {
            ThrowIfDisposed();
            validation = null;
            if (!IsEditing) return ProjectEditorApplyResult.NoActiveDraft;
            // 未提交的属性或画布输入不得被静默遗漏。
            if (_view.HasPendingEdits) return ProjectEditorApplyResult.PendingEdits;
            if (_view.HasEditorChanges || _draft.HasChanges) _view.CaptureDraft(_draft);
            // 统一会话先提交磁盘，成功后才发布并结束草稿。
            if (!_session.TrySaveDraft(_draft, newPath, out validation))
                return ProjectEditorApplyResult.ValidationRejected;
            _draft = null;
            return ProjectEditorApplyResult.Applied;
        }

        /// <summary>成功保存后建立下一份独占草稿，不重载现有编辑区域。</summary>
        public void BeginContinuation()
        {
            ThrowIfDisposed();
            if (IsEditing) throw new InvalidOperationException("当前工程编辑尚未结束。");
            // 保存事务已提交同一个正式快照，视图只需重设自己的修改基线。
            _draft = _session.BeginDraft();
        }

        /// <summary>宿主已经取得明确放弃授权后结束本 Presenter 的编辑草稿。</summary>
        /// <returns>存在并成功放弃本次活动草稿时为 true。</returns>
        public bool Discard()
        {
            ThrowIfDisposed();
            if (!IsEditing) return false;
            // 不操作其他编辑窗口的草稿，不改变正式数据及磁盘。
            if (!_session.DiscardDraft(_draft)) return false;
            _draft = null;
            return true;
        }

        /// <summary>最终资源解除；宿主应先完成交互式关闭确认。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            // 宿主可能已经切换并释放原会话，关闭的旧草稿不能访问新会话。
            if (_draft != null && !_draft.IsClosed) _session.DiscardDraft(_draft);
            _draft = null;
            _disposed = true;
        }

        /// <summary>拒绝已释放的协调器继续执行编辑操作。</summary>
        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ProjectEditorPresenter));
        }
    }
}
