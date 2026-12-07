using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using FireflyLite.Application.Main.Services;
using FireflyLite.Application.Main.Views;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Model.Project;

namespace FireflyLite.Application.Main.Presenters
{
    /// <summary>协调普通离线工程会话及非模态编辑窗口；不负责设备执行。</summary>
    public class MainPresenter : Presenter<IMainView>
    {
        /// <summary>由 Shell 提供的窗口服务。</summary>
        private readonly IWindowService _windows;

        /// <summary>当前独占工程会话，由本 Presenter 管理释放。</summary>
        private ProjectSession _session;

        /// <summary>尚未首次保存的新建候选，不影响当前已加载工程。</summary>
        private ProjectSession _newSession;

        /// <summary>当前软件会话中成功加载或保存的工程索引；以完整路径区分同名工程。</summary>
        private readonly Dictionary<string, string> _projectChoices =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>工程切换事务防重入标记。</summary>
        private bool _switchingProject;

        /// <summary>视图事件是否已绑定。</summary>
        private bool _started;

        /// <summary>视图是否已释放；释放后不再更新界面。</summary>
        private bool _viewDisposed;

        /// <summary>注入被动视图及窗口服务。</summary>
        /// <param name="view">主界面视图。</param>
        /// <param name="windows">窗口服务。</param>
        public MainPresenter(IMainView view, IWindowService windows) : base(view)
        {
            _windows = windows ?? throw new ArgumentNullException(nameof(windows));
        }

        /// <summary>只绑定一次视图事件及其生命周期通知。</summary>
        public override void Start()
        {
            if (_started || _viewDisposed) return;
            _started = true;
            View.NewProjectRequested += OnNewProject;
            View.OpenProjectRequested += OnOpenProject;
            View.SelectProjectRequested += OnSelectProject;
            View.SaveProjectRequested += OnSaveProject;
            View.EditProjectRequested += OnEditProject;
            View.SettingsRequested += OnSettings;
            View.BindDisposed(OnViewDisposed);
        }

        /// <summary>请求新建普通离线工程。</summary>
        private void OnNewProject(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject) return;
            _switchingProject = true;
            try
            {
                // 1、结束旧编辑窗；取消时不得建立或替换候选。
                if (!_windows.CloseProjectEditor() || _viewDisposed) return;
                if (_session != null && (_session.IsDirty || _session.HasActiveDraft))
                {
                    Report("当前工程尚未保存，请先完成编辑。");
                    return;
                }
                // 2、临时会话没有磁盘路径，首次保存才由编辑窗口选择目标。
                var candidate = ProjectSession.CreateNew("新建工程");
                _newSession = candidate;
                try { _windows.ShowProjectEditor(candidate, () => OnNewEditorClosed(candidate), () => OnEditorSaved(candidate)); }
                catch
                {
                    if (ReferenceEquals(_newSession, candidate))
                    {
                        _newSession = null;
                        candidate.Dispose();
                    }
                    throw;
                }
            }
            catch (Exception ex) { Report(ex.Message); }
            finally { _switchingProject = false; }
        }

        /// <summary>新建窗口关闭时，只有已经保存的候选才成为当前工程。</summary>
        /// <param name="candidate">该窗口绑定的新建会话。</param>
        private void OnNewEditorClosed(ProjectSession candidate)
        {
            // 首次保存后已成为正式会话，关闭走普通窗口生命周期。
            if (ReferenceEquals(_session, candidate))
            {
                OnEditorClosed(candidate);
                return;
            }
            if (!ReferenceEquals(_newSession, candidate)) return;
            _newSession = null;
            // 放弃新建不产生文件，也不改变主界面原工程。
            if (_viewDisposed || candidate.FilePath == null || candidate.IsDirty)
            {
                candidate.Dispose();
                return;
            }
            var previous = _session;
            _session = candidate;
            previous?.Dispose();
            RefreshSummary();
            Report("已保存新工程 " + candidate.Current.Info.Name);
        }

        /// <summary>正式归档保存成功后立即更新宿主，首次保存接管临时会话。</summary>
        private void OnEditorSaved(ProjectSession session)
        {
            if (_viewDisposed || session.FilePath == null || session.IsDirty) return;
            if (ReferenceEquals(_newSession, session))
            {
                // 新建候选只有保存成功才取代原工程；新活动草稿继续由原窗口拥有。
                var previous = _session;
                _newSession = null;
                _session = session;
                previous?.Dispose();
            }
            if (!ReferenceEquals(_session, session)) return;
            RefreshSummary();
            Report("已保存工程 " + session.Current.Info.Name);
        }

        /// <summary>请求打开已有普通离线工程。</summary>
        private void OnOpenProject(object sender, EventArgs e) => ExecuteProjectSwitch(null, true);

        /// <summary>从已登记列表直接切换，不重复弹出文件选择对话框。</summary>
        private void OnSelectProject(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject) return;
            // 读取意图路径一次；视图恢复选中项不能改变本次请求身份。
            string path = View.SelectedProjectPath;
            if (path == null || !_projectChoices.ContainsKey(path) ||
                string.Equals(path, _session?.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                RefreshProjectChoices();
                return;
            }
            ExecuteProjectSwitch(path, false);
        }

        /// <summary>准备独立候选并在确认后转移会话所有权；失败或取消清理候选。</summary>
        /// <param name="requestedPath">下拉项完整路径；浏览模式时忽略。</param>
        /// <param name="browse">是否由用户浏览文件。</param>
        private void ExecuteProjectSwitch(string requestedPath, bool browse)
        {
            if (_viewDisposed || _switchingProject) return;
            _switchingProject = true;
            ProjectSession next = null;
            try
            {
                // 1、已应用但未保存的正式文档不能被隐式放弃。
                if (_session != null && _session.IsDirty)
                {
                    Report("当前工程存在未保存修改，请先保存。");
                    return;
                }

                string path = browse ? View.ChooseOpenProjectPath() : requestedPath;
                if (path == null || _viewDisposed) return;

                // 打开必须经过现有归档验证，旧 XML 不自动迁移。
                next = ProjectSession.OpenSaved(path);

                // 3、候选验证通过后再请求关闭；取消不改原会话或磁盘。
                if (!_windows.CloseProjectEditor())
                {
                    Report("已取消工程切换，保留当前工程。");
                    return;
                }
                if (_viewDisposed) return;
                if (_session != null && (_session.HasActiveDraft || _session.IsDirty))
                {
                    RefreshSummary();
                    Report("当前工程尚有活动草稿或未保存修改，不能切换。");
                    return;
                }

                // 4、关闭确认可能刚保存了目标文件；重新读取最新归档，不能发布旧候选。
                next.Dispose();
                next = null;
                next = ProjectSession.OpenSaved(path);
                _windows.CloseSettings();
                if (_viewDisposed) return;

                // 5、先转移所有权，再释放原会话。已关闭的编辑窗不再持有旧资源。
                var previous = _session;
                _session = next;
                next = null;
                previous?.Dispose();
                RefreshSummary();
                Report("已打开工程 " + _session.Current.Info.Name);
            }
            catch (Exception ex)
            {
                Report(ex.Message);
            }
            finally
            {
                // 6、未转移的候选归本次事务独占；无论取消或异常都要释放。
                next?.Dispose();
                _switchingProject = false;
                // 无论取消、文件失效还是成功，列表选择都以实际正式会话为准。
                if (!browse && !_viewDisposed) RefreshProjectChoices();
            }
        }

        /// <summary>保存正式会话；不隐式应用尚未结束的编辑草稿。</summary>
        private void OnSaveProject(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject || _session == null) return;
            try
            {
                _session.Save();
                RefreshSummary();
                Report("已保存工程 " + _session.Current.Info.Name);
            }
            catch (Exception ex)
            {
                Report(ex.Message);
            }
        }

        /// <summary>在已有会话上打开或激活非模态编辑窗。</summary>
        private void OnEditProject(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject || _session == null || _newSession != null) return;
            try { ShowCurrentEditor(); }
            catch (Exception ex) { Report(ex.Message); }
        }

        /// <summary>传递真实会话而非标题；回调固定窗口对应的会话身份。</summary>
        private void ShowCurrentEditor()
        {
            var session = _session;
            _windows.ShowProjectEditor(session, () => OnEditorClosed(session), () => OnEditorSaved(session));
        }

        /// <summary>窗口完成释放后更新正式摘要，或结束延迟释放的会话。</summary>
        /// <param name="session">已关闭窗口所属的会话。</param>
        private void OnEditorClosed(ProjectSession session)
        {
            if (!ReferenceEquals(session, _session)) return;
            if (_viewDisposed)
            {
                // 主视图先释放时，等待编辑器释放自己的草稿后再结束会话。
                ReleaseSession();
                return;
            }
            if (!_switchingProject) RefreshSummary();
        }

        /// <summary>保留原系统设置入口；新归档尚无旧 XML 参数的迁移契约。</summary>
        private void OnSettings(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject) return;
            // 不将旧 XML 参数写入新归档，也不改变系统设置内部逻辑。
            _windows.ShowSettings(null, null);
        }

        /// <summary>从同一个正式快照读取名称、工件描述及对象数量。</summary>
        private void RefreshSummary()
        {
            if (_viewDisposed || _session == null) return;
            var project = _session.Current;
            var workpiece = project.Workpiece;
            string size = Dimension(workpiece.LengthMm) + " × " + Dimension(workpiece.WidthMm) +
                " × " + Dimension(workpiece.HeightMm) + " mm";
            if (!workpiece.LengthMm.HasValue && !workpiece.WidthMm.HasValue && !workpiece.HeightMm.HasValue)
                size = "—";
            View.SetProject(project.Info.Name, Display(workpiece.Material), Display(workpiece.Color),
                size, project.Objects.Count);
            // 首次保存、另存、重命名或成功浏览均更新路径索引；失败不登记。
            if (_session.FilePath != null) _projectChoices[_session.FilePath] = project.Info.Name;
            RefreshProjectChoices();
        }

        /// <summary>提供独立有序列表；只选中正式路径，不触发新的切换事务。</summary>
        private void RefreshProjectChoices()
        {
            if (_viewDisposed) return;
            var choices = _projectChoices.OrderBy(x => x.Value, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).ToArray();
            View.SetProjectChoices(choices, _session?.FilePath);
        }

        /// <summary>未填写的描述显示为横线，不虚构内容。</summary>
        private static string Display(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;

        /// <summary>格式化用户填写的毫米描述尺寸，不推断实际几何。</summary>
        private static string Dimension(double? value) => value.HasValue
            ? value.Value.ToString("G", CultureInfo.CurrentCulture) : "—";

        /// <summary>视图仍有效时才报告普通工程操作结果。</summary>
        private void Report(string message)
        {
            if (!_viewDisposed) View.LogText = message;
        }

        /// <summary>解除视图事件；存在编辑草稿时由窗口释放通知接续清理。</summary>
        private void OnViewDisposed(object sender, EventArgs e)
        {
            if (_viewDisposed) return;
            _viewDisposed = true;
            View.NewProjectRequested -= OnNewProject;
            View.OpenProjectRequested -= OnOpenProject;
            View.SelectProjectRequested -= OnSelectProject;
            View.SaveProjectRequested -= OnSaveProject;
            View.EditProjectRequested -= OnEditProject;
            View.SettingsRequested -= OnSettings;
            if (_session == null || !_session.HasActiveDraft) ReleaseSession();
        }

        /// <summary>释放当前独占会话并先解除字段引用，避免重复释放。</summary>
        private void ReleaseSession()
        {
            var session = _session;
            _session = null;
            session?.Dispose();
        }
    }
}
