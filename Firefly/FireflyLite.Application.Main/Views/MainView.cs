using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.Language;

namespace FireflyLite.Application.Main.Views
{
    /// <summary>
    /// 主界面视图。左侧 3D/2D 预览，右侧设备与操作区，实现 <see cref="IMainView"/> 供 Presenter 驱动。
    /// </summary>
    public partial class MainView : FireflyPage, IMainView
    {
        /// <summary>
        /// 右侧控制栏目标宽度。设计器里 SplitterDistance 是绝对像素，
        /// 嵌进 Shell 后需按此宽度重算，避免右侧被挤窄。
        /// </summary>
        private const int SidePanelWidth = 420;

        /// <summary>程序同步列表时忽略控件选择通知。</summary>
        private bool _updatingProjectChoices;

        /// <summary>Presenter 最后确认的正式工程路径，不能由下拉框临时选择推断。</summary>
        private string _formalProjectPath;

        /// <summary>当前摘要是否属于已加载或已保存的正式工程。</summary>
        private bool _hasFormalProject;

        /// <summary>Presenter 确认的普通工程事务状态；不从控件选中项推断。</summary>
        private bool _projectOperationBusy;

        /// <summary>是否有尚未首次保存的新建候选；与正式工程摘要独立。</summary>
        private bool _hasNewProjectCandidate;

        /// <summary>下拉项使用路径识别，显示文字不承担文件身份。</summary>
        private sealed class ProjectChoice
        {
            public string Path { get; }
            private readonly string _label;
            public ProjectChoice(string path, string label) { Path = path; _label = label; }
            public override string ToString() => _label;
        }


        /// <summary>
        /// 创建主界面：初始化控件、挂语言 Name，并在尺寸变化时保持右侧栏宽度。
        /// </summary>
        public MainView()
        {
            InitializeComponent();

            // 加载与缩放后重算分割条，保证右侧约 SidePanelWidth。
            Load += delegate { ApplySideSplit(); };
            SizeChanged += delegate { ApplySideSplit(); };
            // 按钮只转成「意图事件」，不在视图里做任何业务判断。
            newProjectButton.Click += (s, e) => NewProjectRequested?.Invoke(this, e);
            // 主界面不再提供保存入口；工程编辑窗口统一管理文件保存。
            iconButton1.Click += (s, e) => OpenProjectRequested?.Invoke(this, e);
            darkComboBox1.SelectionChangeCommitted += OnProjectChoiceCommitted;
            // 只同步显示反馈，选择身份及意图事件仍由原有路径处理。
            darkComboBox1.SelectedIndexChanged += OnProjectPresentationChanged;
            foreach (var label in ProjectSummaryLabels()) label.TextChanged += OnProjectPresentationChanged;
            foreach (var button in ProjectActionButtons()) button.TextChanged += OnProjectPresentationChanged;
            _editProjectButton.Click += (s, e) => EditProjectRequested?.Invoke(this, e);
            _settingsButton.Click += (s, e) => SettingsRequested?.Invoke(this, e);
            foreach (var tab in CameraTabs)
                tab.Click += OnCameraTabClicked;
            _expand.Click += OnExpandCameraImage;
            Disposed += OnCameraPreviewDisposed;
            // 初次创建页面也走相同空列表展示，不等待 Presenter 启动才更新占位文字。
            SetProjectChoices(new KeyValuePair<string, string>[0], null);
            SetProject(null, "—", "—", "—", 0);
            SetProjectStatus("暂未加载工程", false, false);
        }

        /// <summary>
        /// 工程文件对话框的类型过滤。
        /// </summary>
        private const string ProjectFileFilter = "萤火工程 (*.firefly)|*.firefly";

        /// <summary>
        /// 弹出保存框选新工程路径。取消返回 null。
        /// </summary>
        public string ChooseNewProjectPath()
        {
            using (var dialog = new SaveFileDialog())
            {
                return ChooseProjectPath(dialog);
            }
        }

        /// <summary>
        /// 弹出打开框选已有工程。取消返回 null。
        /// </summary>
        public string ChooseOpenProjectPath()
        {
            using (var dialog = new OpenFileDialog())
            {
                return ChooseProjectPath(dialog);
            }
        }

        /// <summary>
        /// 两种对话框共用：统一过滤器和默认扩展名，以本页面为宿主。
        /// </summary>
        private string ChooseProjectPath(FileDialog dialog)
        {
            dialog.Filter = ProjectFileFilter;
            dialog.DefaultExt = "firefly";
            return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
        }

        /// <summary>选中的真实路径；不从显示名称拼接文件名。</summary>
        public string SelectedProjectPath => (darkComboBox1.SelectedItem as ProjectChoice)?.Path;

        /// <summary>用户主动提交下拉选择才产生切换意图。</summary>
        private void OnProjectChoiceCommitted(object sender, EventArgs e)
        {
            if (!_projectOperationBusy && !_updatingProjectChoices && SelectedProjectPath != null)
                SelectProjectRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>同步已登记工程列表，并按正式路径恢复选中项。</summary>
        public void SetProjectChoices(IReadOnlyList<KeyValuePair<string, string>> projects, string currentPath)
        {
            // 先保存 Presenter 确认的路径；用户随后改变下拉选择不会修改正式摘要。
            _formalProjectPath = currentPath;
            _updatingProjectChoices = true;
            try
            {
                // 同名时显示完整路径，不能让文件名相同的不同工程混淆。
                var names = projects.GroupBy(x => x.Value, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
                darkComboBox1.Items.Clear();
                // 真实空列表使用占位提示，不插入伪工程，也不改变路径身份或选择事件。
                darkComboBox1.PlaceholderText = projects.Count == 0 ? "暂无工程，请浏览或新建" : "请选择工程";
                foreach (var entry in projects)
                {
                    string label = names[entry.Value] > 1 ? entry.Value + " — " + entry.Key : entry.Value;
                    var choice = new ProjectChoice(entry.Key, label);
                    darkComboBox1.Items.Add(choice);
                    if (string.Equals(entry.Key, currentPath, StringComparison.OrdinalIgnoreCase))
                        darkComboBox1.SelectedItem = choice;
                }
            }
            finally { _updatingProjectChoices = false; }
            projectPathValue.Text = _hasFormalProject ? DisplayProjectText(_formalProjectPath) : "—";
            RefreshProjectPresentation();
        }

        /// <summary>刷新工程摘要，不清空已登记列表；无工程时禁用编辑。</summary>
        public void SetProject(string name, string material, string color, string size, int count)
        {
            // 1、只展示正式快照，空工程时清除所有描述，不把旧值或编辑草稿留在界面。
            _hasFormalProject = name != null;
            projectNameValue.Text = DisplayProjectText(name);
            projectPathValue.Text = _hasFormalProject ? DisplayProjectText(_formalProjectPath) : "—";
            currentProjectValue.Text = _hasFormalProject ? DisplayProjectText(material) : "—";
            modelSourceValue.Text = _hasFormalProject ? DisplayProjectText(color) : "—";
            workpieceSizeValue.Text = _hasFormalProject ? DisplayProjectText(size) : "—";
            objectCountValue.Text = (_hasFormalProject ? count : 0) + " 个";

            // 2、统一计算工程入口可用性；摘要刷新不得绕过当前事务的禁用状态。
            RefreshProjectActionAvailability();
            RefreshProjectPresentation();
        }

        /// <summary>更新工程状态行和普通工程入口，不修改正式摘要、选择或设备状态。</summary>
        /// <param name="message">完整状态说明，由 Presenter 生成。</param>
        /// <param name="isBusy">是否正在处理普通工程事务。</param>
        /// <param name="hasNewCandidate">是否存在首次保存前的新建候选。</param>
        public void SetProjectStatus(string message, bool isBusy, bool hasNewCandidate)
        {
            if (IsDisposed || Disposing) return;

            // 1、只保存展示所需的事务标志；正式工程名称和路径仍由原摘要接口维护。
            _projectOperationBusy = isBusy;
            _hasNewProjectCandidate = hasNewCandidate;
            projectStatusValue.Text = DisplayProjectText(message);

            // 2、同步入口及完整提示；状态变化不触发任何工程选择或保存意图。
            RefreshProjectActionAvailability();
            RefreshProjectPresentation();
        }

        /// <summary>集中更新普通工程入口，保持独立系统设置及其他区域不变。</summary>
        private void RefreshProjectActionAvailability()
        {
            // 1、新建、浏览和下拉在事务结束后恢复，由原有关闭确认处理活动候选。
            newProjectButton.Enabled = !_projectOperationBusy;
            iconButton1.Enabled = !_projectOperationBusy;
            darkComboBox1.Enabled = !_projectOperationBusy;

            // 2、编辑必须有正式工程，且没有新建候选占用唯一工程编辑窗口。
            _editProjectButton.Enabled = !_projectOperationBusy && _hasFormalProject && !_hasNewProjectCandidate;
        }

        /// <summary>统一只读摘要的缺失值显示，保留非空原文用于提示及辅助访问。</summary>
        private static string DisplayProjectText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "—" : value;
        }

        /// <summary>返回当前页面拥有的普通工程摘要标签，不包含其他区域。</summary>
        private Label[] ProjectSummaryLabels()
        {
            return new[] { projectNameValue, projectPathValue, currentProjectValue, modelSourceValue, workpieceSizeValue, objectCountValue };
        }

        /// <summary>取得已有普通工程按钮；不包括任何其他操作区域。</summary>
        private Control[] ProjectActionButtons()
        {
            return new Control[] { newProjectButton, iconButton1, _editProjectButton };
        }

        /// <summary>普通工程显示文本或选择变化后同步完整提示，不发送业务意图。</summary>
        private void OnProjectPresentationChanged(object sender, EventArgs e)
        {
            if (!_updatingProjectChoices) RefreshProjectPresentation();
        }

        /// <summary>同步摘要原文及当前选择路径；空选择不得保留上一次文件路径。</summary>
        private void RefreshProjectPresentation()
        {
            if (_projectTips == null || IsDisposed || Disposing) return;
            // 1、完整原文独立于省略显示，保持材料、颜色、尺寸等已有字段语义。
            foreach (var label in ProjectSummaryLabels())
            {
                _projectTips.SetToolTip(label, label.Text);
                label.AccessibleDescription = label.Text;
            }

            // 状态行保留完整反馈文本，长错误原因可以通过提示及辅助访问读取。
            _projectTips.SetToolTip(projectStatusValue, projectStatusValue.Text);
            projectStatusValue.AccessibleDescription = projectStatusValue.Text;

            // 2、下拉提示跟随选择意图，独立正式路径标签只由 Presenter 同步，不从名称构造路径。
            string path = SelectedProjectPath ?? string.Empty;
            darkComboBox1.AccessibleDescription = path.Length == 0 ? "尚未选择工程" : path;
            // 空列表提示具体操作；未选择但已有条目仍可直接从列表选取。
            _projectTips.SetToolTip(darkComboBox1, path.Length == 0 && darkComboBox1.Items.Count == 0
                ? darkComboBox1.PlaceholderText : darkComboBox1.AccessibleDescription);
            // 紧凑显示不改 Text，提示保留完整操作名称；浏览按钮补充文件语义。
            foreach (var button in ProjectActionButtons())
                _projectTips.SetToolTip(button, ReferenceEquals(button, iconButton1) ? button.AccessibleName : button.Text);
        }

        /// <summary>解除普通工程显示事件，防止组件释放过程中重新访问提示。</summary>
        private void DetachProjectPresentation()
        {
            if (darkComboBox1 != null) darkComboBox1.SelectedIndexChanged -= OnProjectPresentationChanged;
            foreach (var label in ProjectSummaryLabels())
                if (label != null) label.TextChanged -= OnProjectPresentationChanged;
            foreach (var button in ProjectActionButtons())
                if (button != null) button.TextChanged -= OnProjectPresentationChanged;
        }

        /// <summary>
        /// 按当前宽度把分割条调到「右侧约 SidePanelWidth」，并夹在 Panel1/Panel2 的 MinSize 之间。
        /// </summary>
        private void ApplySideSplit()
        {
            if (_split == null || _split.Width <= 0)
               {
                 return;
               }

            // 左侧宽度 = 总宽 - 右侧目标宽 - 分隔条宽。
            int distance = _split.Width - SidePanelWidth - _split.SplitterWidth;
            int min = _split.Panel1MinSize;
            int max = _split.Width - _split.Panel2MinSize - _split.SplitterWidth;
            if (distance < min)
                {
                    distance = min;
                }
            if (distance > max)
               {
                 distance = max;
               }
            if (distance > 0 && _split.SplitterDistance != distance)
               {
                 _split.SplitterDistance = distance;
               }
        }

        /// <summary>
        /// 右上连接状态。写入状态栏主状态文字；动态内容，对应控件不要设语言 Name。
        /// </summary>
        public string ConnectionStatus
        {
            set 
            { 
                _statusLine.PrimaryStatus = value ?? string.Empty; 
                }
        }

        /// <summary>
        /// 当前工件说明。工程区材料标签尚未接回，先占位。
        /// </summary>
        public string WorkpieceInfo { set { } }

        /// <summary>
        /// 底栏日志。接口占位，界面尚未接控件。
        /// </summary>
        public string LogText { set { runLog.Text = "日志：" + value; } }

        /// <summary>
        /// 用户要新建工程。
        /// </summary>
        public event EventHandler NewProjectRequested;

        /// <summary>
        /// 用户要打开已有工程。
        /// </summary>
        public event EventHandler OpenProjectRequested;

        /// <summary>用户选择已登记工程。</summary>
        public event EventHandler SelectProjectRequested;

        /// <summary>
        /// 用户要保存当前工程。
        /// </summary>
        public event EventHandler SaveProjectRequested { add { } remove { } }

        /// <summary>
        /// 用户要编辑当前工程。
        /// </summary>
        public event EventHandler EditProjectRequested;

        /// <summary>
        /// 用户要打开系统设置。
        /// </summary>
        public event EventHandler SettingsRequested;

        // 以下事件对应的按钮还没接线，先保留契约；接线时在构造函数里补 Click 即可。
        public event EventHandler ObjectSettingsRequested;
        public event EventHandler ConnectRequested;
        public event EventHandler TeachRequested;
        public event EventHandler StartMarkRequested;
        public event EventHandler StopMarkRequested;
        public event EventHandler CancelSelectionRequested;
    }
}
