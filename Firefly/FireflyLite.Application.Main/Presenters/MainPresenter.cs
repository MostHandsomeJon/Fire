using System;
using System.Globalization;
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
            View.SaveProjectRequested += OnSaveProject;
            View.EditProjectRequested += OnEditProject;
            View.SettingsRequested += OnSettings;
            View.BindDisposed(OnViewDisposed);
        }

        /// <summary>请求新建普通离线工程。</summary>
        private void OnNewProject(object sender, EventArgs e) => ExecuteProjectSwitch(true);

        /// <summary>请求打开已有普通离线工程。</summary>
        private void OnOpenProject(object sender, EventArgs e) => ExecuteProjectSwitch(false);

        /// <summary>准备独立候选并在确认后转移会话所有权；失败或取消清理候选。</summary>
        /// <param name="create">true 为新建，false 为打开。</param>
        private void ExecuteProjectSwitch(bool create)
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

                string path = create ? View.ChooseNewProjectPath() : View.ChooseOpenProjectPath();
                if (path == null || _viewDisposed) return;

                // 2、新建默认仅允许创建新文件；不把对话框选择解释为覆盖授权。
                // 打开必须经过现有归档验证，旧 XML 不执行自动迁移。
                if (create && File.Exists(path))
                {
                    Report("目标文件已存在，请选择新的工程路径。");
                    return;
                }
                next = create ? ProjectSession.CreateNew(Path.GetFileNameWithoutExtension(path))
                    : ProjectSession.OpenSaved(path);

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

                // 4、新建的实际磁盘提交在关闭确认之后执行；失败仍保留旧会话。
                if (create) next.SaveAs(path);
                _windows.CloseSettings();
                if (_viewDisposed) return;

                // 5、先转移所有权，再释放原会话。已关闭的编辑窗不再持有旧资源。
                var previous = _session;
                _session = next;
                next = null;
                previous?.Dispose();
                RefreshSummary();
                Report((create ? "已新建工程 " : "已打开工程 ") + _session.Current.Info.Name);
                if (create) ShowCurrentEditor();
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
            if (_viewDisposed || _switchingProject || _session == null) return;
            try { ShowCurrentEditor(); }
            catch (Exception ex) { Report(ex.Message); }
        }

        /// <summary>传递真实会话而非标题；回调固定窗口对应的会话身份。</summary>
        private void ShowCurrentEditor()
        {
            var session = _session;
            _windows.ShowProjectEditor(session, () => OnEditorClosed(session));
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
