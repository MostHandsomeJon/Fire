using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml;
using System.Xml.Linq;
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

        /// <summary>本次编辑窗口的独立身份；同一会话关闭后重新打开必须使用新身份。</summary>
        private EditorBinding _editorBinding;

        /// <summary>窗口回调的不可变身份，不拥有或释放工程会话。</summary>
        private sealed class EditorBinding
        {
            /// <summary>该窗口借用的真实工程会话。</summary>
            public ProjectSession Session { get; }

            /// <summary>建立一次窗口身份，与后续重开窗口区分。</summary>
            /// <param name="session">宿主拥有的工程会话。</param>
            public EditorBinding(ProjectSession session)
            {
                Session = session;
            }
        }

        /// <summary>当前软件会话中成功加载或保存的工程索引；以完整路径区分同名工程。</summary>
        private readonly Dictionary<string, string> _projectChoices =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>用户级工程索引文件；空值仅用于隔离测试。</summary>
        private readonly string _projectIndexPath;
        /// <summary>索引读取失败后禁止覆盖原文件，保留本次内存列表。</summary>
        private bool _indexReadFailed;
        /// <summary>索引持久化警告，不影响已提交的工程文件。</summary>
        private string _indexWarning;
        /// <summary>限制索引文档读取大小；只保存名称及路径。</summary>
        private const long MaxIndexBytes = 4 * 1024 * 1024;

        /// <summary>工程切换事务防重入标记。</summary>
        private bool _switchingProject;

        /// <summary>最近一次普通工程反馈；独立系统设置及设备状态不得覆盖。</summary>
        private string _projectFeedback;

        /// <summary>视图事件是否已绑定。</summary>
        private bool _started;

        /// <summary>视图是否已释放；释放后不再更新界面。</summary>
        private bool _viewDisposed;

        /// <summary>注入被动视图及窗口服务。</summary>
        /// <param name="view">主界面视图。</param>
        /// <param name="windows">窗口服务。</param>
        public MainPresenter(IMainView view, IWindowService windows)
            : this(view, windows, GetDefaultProjectIndexPath())
        {
        }

        /// <summary>允许专项测试使用独立临时索引，不访问实际用户目录。</summary>
        internal MainPresenter(IMainView view, IWindowService windows, string projectIndexPath) : base(view)
        {
            _windows = windows ?? throw new ArgumentNullException(nameof(windows));
            _projectIndexPath = projectIndexPath;
        }

        /// <summary>索引与工程文件隔离，保存于当前用户的本地应用数据目录。</summary>
        private static string GetDefaultProjectIndexPath()
        {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrWhiteSpace(folder) ? null :
                Path.Combine(folder, "FireflyLite", "recent-projects.xml");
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
            // 仅恢复列表，不自动加载工程或创建编辑窗口。
            LoadProjectIndex();
            RefreshProjectChoices();
            RefreshProjectStatus();
            if (_indexWarning != null) Report("工程列表已初始化。", false);
        }

        /// <summary>请求新建普通离线工程。</summary>
        private void OnNewProject(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject) return;
            _switchingProject = true;
            try
            {
                // 1、复用原事务防重入标志同步普通工程入口；关闭确认仍由原窗口管理。
                _projectFeedback = null;
                RefreshProjectStatus();
                if (!_windows.CloseProjectEditor())
                {
                    Report("已取消新建工程，保留当前工程。");
                    return;
                }
                if (_viewDisposed) return;
                // 窗口服务必须在关闭成功返回前完成释放回调；否则不建立第二个候选。
                if (_editorBinding != null || _newSession != null)
                {
                    Report("原工程编辑窗口尚未完成释放，不能新建。");
                    return;
                }
                if (_session != null && (_session.IsDirty || _session.HasActiveDraft))
                {
                    Report("当前工程尚未保存，请先完成编辑。");
                    return;
                }
                // 2、临时会话没有磁盘路径，首次保存才由编辑窗口选择目标。
                var candidate = ProjectSession.CreateNew("新建工程");
                _newSession = candidate;
                try { ShowBoundEditor(candidate); }
                catch
                {
                    if (ReferenceEquals(_newSession, candidate))
                    {
                        _newSession = null;
                        candidate.Dispose();
                    }
                    throw;
                }
                // 3、候选仍存在时只展示待保存状态；同步保存回调已经提交的会话不得被覆盖。
                if (ReferenceEquals(_newSession, candidate)) _projectFeedback = null;
            }
            catch (Exception ex) { Report("新建工程失败：" + ex.Message); }
            finally
            {
                // 4、无论取消、创建失败还是窗口成功打开，恢复入口并刷新实际会话状态。
                _switchingProject = false;
                RefreshProjectStatus();
            }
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
                // 候选未提交时释放其资源，并恢复原正式工程的入口与状态。
                Report("已放弃未保存的新建工程。");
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
            // 先验证宿主及会话所有权，失效回调不得读取已经释放的旧会话属性。
            if (_viewDisposed || (!ReferenceEquals(_newSession, session) && !ReferenceEquals(_session, session))) return;
            if (session.FilePath == null || session.IsDirty) return;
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
                // 1、先同步普通工程事务入口；同步归档读取不承诺实时进度。
                _projectFeedback = null;
                RefreshProjectStatus();

                // 已应用但未保存的正式文档不能被隐式放弃。
                if (_session != null && _session.IsDirty)
                {
                    Report("当前工程存在未保存修改，请先保存。");
                    return;
                }

                string path = browse ? View.ChooseOpenProjectPath() : requestedPath;
                if (_viewDisposed) return;
                if (path == null)
                {
                    Report("已取消打开工程。");
                    return;
                }

                // 2、打开必须经过现有归档验证，失败时不关闭当前编辑窗口或改写索引。
                next = TryOpenProjectCandidate(path);
                if (next == null) return;

                // 3、候选验证通过后再请求关闭；取消不改原会话或磁盘。
                if (!_windows.CloseProjectEditor())
                {
                    Report("已取消工程切换，保留当前工程。");
                    return;
                }
                if (_viewDisposed) return;
                // 关闭结果与实际窗口身份必须一致，避免仍持有草稿的窗口被遗留。
                if (_editorBinding != null || _newSession != null)
                {
                    Report("原工程编辑窗口尚未完成释放，不能切换。");
                    return;
                }
                if (_session != null && (_session.HasActiveDraft || _session.IsDirty))
                {
                    RefreshSummary();
                    Report("当前工程尚有活动草稿或未保存修改，不能切换。");
                    return;
                }

                // 4、关闭确认可能刚保存了目标文件；重新读取最新归档，不能发布旧候选。
                next.Dispose();
                next = null;
                next = TryOpenProjectCandidate(path);
                if (next == null) return;
                // 系统设置是独立宿主窗口，工程切换不关闭或写入其配置。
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
                Report("工程操作失败：" + ex.Message);
            }
            finally
            {
                // 6、未转移的候选归本次事务独占；无论取消或异常都要释放。
                next?.Dispose();
                _switchingProject = false;
                // 无论取消、文件失效还是成功，列表选择都以实际正式会话为准。
                if (!browse && !_viewDisposed) RefreshProjectChoices();
                // 事务结束后再发布最终反馈，避免失败状态被普通摘要刷新覆盖。
                RefreshProjectStatus();
            }
        }

        /// <summary>读取独立候选并报告文件级失败原因，不删除索引或修改正式会话。</summary>
        /// <param name="path">用户请求打开的完整工程文件路径。</param>
        /// <returns>验证成功的候选；读取失败返回空值。</returns>
        private ProjectSession TryOpenProjectCandidate(string path)
        {
            try
            {
                // 1、只调用原有完整归档验证入口，不通过 File.Exists 猜测访问失败原因。
                return ProjectSession.OpenSaved(path);
            }
            catch (FileNotFoundException ex)
            {
                Report("工程文件不存在或已移动，请重新浏览定位：" + ex.Message);
            }
            catch (DirectoryNotFoundException ex)
            {
                Report("工程目录不存在或已移动，请重新浏览定位：" + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                Report("工程文件不可访问，请检查访问权限：" + ex.Message);
            }
            catch (InvalidDataException ex)
            {
                Report("工程归档损坏或格式不受支持，请检查工程文件：" + ex.Message);
            }
            catch (IOException ex)
            {
                Report("工程文件读取失败，请检查文件占用及存储位置：" + ex.Message);
            }
            catch (ArgumentException ex)
            {
                Report("工程文件路径或格式不正确：" + ex.Message);
            }
            // 2、失败条目保留，便于文件恢复后重试；由外层 finally 恢复正式选择。
            return null;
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
                Report("工程保存失败：" + ex.Message);
            }
        }

        /// <summary>在已有会话上打开或激活非模态编辑窗。</summary>
        private void OnEditProject(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject || _session == null || _newSession != null) return;
            try { ShowCurrentEditor(); }
            catch (Exception ex) { Report("工程编辑窗口打开失败：" + ex.Message); }
        }

        /// <summary>传递真实正式会话；已打开窗口继续使用原窗口身份。</summary>
        private void ShowCurrentEditor()
        {
            // 工程名称及路径可因另存而变化，不能作为窗口身份。
            ShowBoundEditor(_session);
        }

        /// <summary>打开或激活唯一工程编辑窗，为每一次独立打开建立回调身份。</summary>
        /// <param name="session">宿主当前拥有的正式会话或新建候选。</param>
        private void ShowBoundEditor(ProjectSession session)
        {
            // 1、同一活动窗口重复激活沿用原身份；不同会话必须先通过正常关闭流程。
            var binding = _editorBinding;
            bool isNew = binding == null;
            if (!isNew && !ReferenceEquals(binding.Session, session))
                throw new InvalidOperationException("原工程编辑窗口尚未完成释放。");
            if (isNew)
            {
                binding = new EditorBinding(session);
                _editorBinding = binding;
            }

            // 2、在调用窗口服务之前登记身份，允许构造或显示期间同步触发保存、释放回调。
            try
            {
                _windows.ShowProjectEditor(session,
                    () => OnBoundEditorClosed(binding),
                    () => OnBoundEditorSaved(binding));
            }
            catch
            {
                // 3、新建窗口失败只清理本次登记；重复激活失败不撤销仍存在的窗口身份。
                // 如果释放回调已经清理该身份，不重复处理候选或正式会话。
                if (isNew && ReferenceEquals(_editorBinding, binding))
                {
                    _editorBinding = null;

                    // 4、构造窗口期间可能同步释放主视图。当新窗口打开失败且没有
                    // 活动借用者时，不会再收到窗口关闭通知，必须补齐最终会话释放。
                    if (_viewDisposed) ReleaseUnborrowedSessions();
                }
                throw;
            }
        }

        /// <summary>仅处理当前活动窗口的归档保存通知，拒绝旧窗口及重复释放后的通知。</summary>
        /// <param name="binding">发出通知的窗口身份。</param>
        private void OnBoundEditorSaved(EditorBinding binding)
        {
            // 旧窗回调可能引用已释放会话，也可能引用重新打开的同一会话。
            // 必须先比较窗口身份，不可先访问会话属性或刷新视图。
            if (!ReferenceEquals(_editorBinding, binding)) return;
            OnEditorSaved(binding.Session);
        }

        /// <summary>结束当前窗口身份并按会话归属处理正式工程或首次保存前候选。</summary>
        /// <param name="binding">已完成资源释放的窗口身份。</param>
        private void OnBoundEditorClosed(EditorBinding binding)
        {
            // 1、只允许匹配当前窗口的第一次释放通知改变宿主状态。
            if (!ReferenceEquals(_editorBinding, binding)) return;
            _editorBinding = null;

            // 2、首次保存可能已经把候选接管为正式会话，因此按通知发生时的真实归属分派。
            var session = binding.Session;
            if (ReferenceEquals(_newSession, session)) OnNewEditorClosed(session);
            else if (ReferenceEquals(_session, session)) OnEditorClosed(session);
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
            if (!_switchingProject)
            {
                // 关闭普通编辑窗后重新读取正式快照；不把活动草稿租约视为未保存修改。
                RefreshSummary();
                RefreshProjectStatus();
            }
        }

        /// <summary>打开独立系统设置窗口，不传递当前工程、活动草稿或工程保存回调。</summary>
        private void OnSettings(object sender, EventArgs e)
        {
            if (_viewDisposed || _switchingProject) return;
            // 只表达窗口打开意图；设置内部数据来源及保存由原宿主独立管理。
            try { _windows.ShowSettings(); }
            catch (Exception ex) { Report("系统设置窗口打开失败：" + ex.Message, false); }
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
            // 1、首次保存、另存、重命名或成功浏览均更新已确认的路径索引；未保存草稿不登记。
            if (_session.FilePath != null && !_session.IsDirty)
            {
                bool changed = !_projectChoices.TryGetValue(_session.FilePath, out var oldName) ||
                    !string.Equals(oldName, project.Info.Name, StringComparison.Ordinal);
                if (changed) _projectChoices[_session.FilePath] = project.Info.Name;

                // 2、此前写入失败时，即使本次工程名称及路径未变，也重试保存内存索引。
                // 索引读取失败与写入失败不同，读取失败仍保护原文件，不允许自动覆盖。
                if (changed || (!_indexReadFailed && _indexWarning != null))
                    SaveProjectIndex();
            }

            // 3、文件索引失败不影响正式工程快照及本次内存选择列表。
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

        /// <summary>恢复用户级工程索引，严格区分缺失条目、不可访问文件及损坏索引。</summary>
        private void LoadProjectIndex()
        {
            if (_projectIndexPath == null) return;
            var recovered = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool removed = false;
            try
            {
                // 1、首次使用时没有索引属于正常情况。禁止 DTD 与外部资源读取。
                using (var stream = new FileStream(_projectIndexPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length > MaxIndexBytes) throw new InvalidDataException("工程索引超出限制。");
                    using (var reader = XmlReader.Create(stream, new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                        MaxCharactersInDocument = MaxIndexBytes
                    }))
                    {
                        var root = XDocument.Load(reader).Root;
                        if (root == null || root.Name != "projects" || (string)root.Attribute("version") != "1")
                            throw new InvalidDataException("工程索引格式不正确。");
                        foreach (var entry in root.Elements())
                        {
                            string path = (string)entry.Attribute("path");
                            string name = (string)entry.Attribute("name");
                            if (entry.Name != "project" || string.IsNullOrWhiteSpace(path) ||
                                string.IsNullOrWhiteSpace(name) || !Path.IsPathRooted(path) ||
                                !string.Equals(Path.GetExtension(path), ".firefly", StringComparison.OrdinalIgnoreCase) ||
                                !string.Equals(path, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException("工程索引条目无效。");
                            // 2、只清理确认不存在的固定本地磁盘条目；不可访问或移动介质保留。
                            if (IsDefinitelyMissingLocalFile(path)) { removed = true; continue; }
                            if (recovered.ContainsKey(path)) throw new InvalidDataException("工程索引包含重复路径。");
                            recovered.Add(path, name);
                        }
                    }
                }
                // 3、整个索引通过校验后才发布，避免部分恢复。
                foreach (var item in recovered) _projectChoices.Add(item.Key, item.Value);
                if (removed) SaveProjectIndex();
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is XmlException || ex is ArgumentException || ex is NotSupportedException ||
                ex is System.Security.SecurityException)
            {
                // 4、损坏或不可读的索引不自动覆盖；本次仍可正常浏览和保存工程。
                _indexReadFailed = true;
                _indexWarning = "工程索引未恢复，原文件已保留：" + ex.Message;
            }
        }

        /// <summary>仅固定本地磁盘上的明确不存在才允许自动移除索引项，不删除任何工程文件。</summary>
        private static bool IsDefinitelyMissingLocalFile(string path)
        {
            try
            {
                // UNC、移动盘及无法判断的介质不进行自动清理。
                if (path.StartsWith(@"\\", StringComparison.Ordinal) ||
                    new DriveInfo(Path.GetPathRoot(path)).DriveType != DriveType.Fixed) return false;
                File.GetAttributes(path);
                return false;
            }
            catch (FileNotFoundException) { return true; }
            catch (DirectoryNotFoundException) { return true; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is System.Security.SecurityException) { return false; }
        }

        /// <summary>以同目录临时文件提交索引，失败时保留旧索引及当前内存列表。</summary>
        private void SaveProjectIndex()
        {
            if (_projectIndexPath == null || _indexReadFailed) return;
            string temp = null;
            try
            {
                // 1、独立生成完整索引，不保存工程内容或临时草稿。
                Directory.CreateDirectory(Path.GetDirectoryName(_projectIndexPath));
                var document = new XDocument(new XElement("projects", new XAttribute("version", "1"),
                    _projectChoices.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(x => new XElement("project", new XAttribute("path", x.Key),
                            new XAttribute("name", x.Value)))));
                temp = _projectIndexPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    document.Save(stream);
                    if (stream.Length > MaxIndexBytes) throw new InvalidDataException("工程索引超出限制。");
                    stream.Flush(true);
                }
                // 2、仅完整写入成功后替换原索引，不修改任何工程文件。
                if (File.Exists(_projectIndexPath)) File.Replace(temp, _projectIndexPath, null);
                else File.Move(temp, _projectIndexPath);
                _indexWarning = null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is XmlException || ex is InvalidOperationException ||
                ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                _indexWarning = "工程索引未保存，本次列表仍可使用：" + ex.Message;
            }
            finally
            {
                // 3、只删除本次创建的临时索引文件，不掩盖原始失败原因。
                if (temp != null)
                {
                    try { File.Delete(temp); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        /// <summary>未填写的描述显示为横线，不虚构内容。</summary>
        private static string Display(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;

        /// <summary>格式化用户填写的毫米描述尺寸，不推断实际几何。</summary>
        private static string Dimension(double? value) => value.HasValue
            ? value.Value.ToString("G", CultureInfo.CurrentCulture) : "—";

        /// <summary>从正式会话和独立新建候选计算工程展示状态；不读取编辑草稿内容。</summary>
        private void RefreshProjectStatus()
        {
            if (_viewDisposed) return;

            // 1、是否已加载及正式文档是否存在修改，只取已确认会话；活动草稿不等于正式文档变更。
            string state = _session == null ? "暂未加载工程" :
                (_session.IsDirty ? "正式工程存在未保存修改" : "工程已加载");
            if (_newSession != null) state = "新建工程待保存 | " + state;

            // 2、事务期间优先显示忙状态，结束后保留最近的结果；不因列表或摘要刷新丢失错误。
            if (_switchingProject) state = "正在处理工程操作 | " + state;
            else if (!string.IsNullOrWhiteSpace(_projectFeedback)) state = _projectFeedback + " | " + state;

            // 3、仅向被动视图发布展示值；不新增会话、不修改归档、不触发设备操作。
            View.SetProjectStatus(state, _switchingProject, _newSession != null);
        }

        /// <summary>视图有效时报告操作结果；独立系统反馈只进入现有底栏日志。</summary>
        /// <param name="message">面向用户的完整操作反馈。</param>
        /// <param name="includeInProjectStatus">是否同时更新普通工程状态行。</param>
        private void Report(string message, bool includeInProjectStatus = true)
        {
            if (_viewDisposed) return;

            // 1、原有日志继续包含索引独立警告；索引失败不改变正式工程的成功状态。
            View.LogText = _indexWarning == null ? message : message + " | " + _indexWarning;

            // 2、普通工程状态只接收工程事务反馈，独立设置窗口不得覆盖它。
            if (includeInProjectStatus)
            {
                _projectFeedback = message;
                RefreshProjectStatus();
            }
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
            // 以窗口借用身份判断延迟释放，而不是仅凭活动草稿状态推断窗口所有权。
            ReleaseUnborrowedSessions();
        }

        /// <summary>仅在主视图已释放时，结束不存在活动窗口借用的宿主会话。</summary>
        private void ReleaseUnborrowedSessions()
        {
            if (!_viewDisposed) return;

            // 1、窗口身份比草稿状态更准确：没有草稿的活动窗口仍可能访问会话。
            // 反之，无窗口借用的遗留草稿由 ProjectSession.Dispose 结束，
            // 不等待一个永远不会到达的关闭通知。
            var borrowed = _editorBinding?.Session;
            if (_session != null && !ReferenceEquals(_session, borrowed))
                ReleaseSession();

            // 2、未首次保存的新建候选具有独立所有权；先清空字段再释放，
            // 避免失败回滚或迟到回调重复处置。仍被窗口借用时等待正常释放通知。
            if (_newSession != null && !ReferenceEquals(_newSession, borrowed))
            {
                var candidate = _newSession;
                _newSession = null;
                candidate.Dispose();
            }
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
