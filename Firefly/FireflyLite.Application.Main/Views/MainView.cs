using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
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
        /// 96 DPI 下右侧控制栏目标逻辑宽度，与设计器 1920 - 1480 - 4 = 436 的基线一致。
        /// 运行时只按实际分割容器和当前 DPI 换算，不沿用页面的固定像素宽度。
        /// </summary>
        private const int SidePanelLogicalWidth = 436;

        /// <summary>防止分割距离改变引起的嵌套布局再次修改同一分割容器。</summary>
        private bool _adjustingSideSplit;

        /// <summary>相机预览图像区的最低逻辑高度（96 DPI），不包含标题、工具行和底部状态。</summary>
        private const int CameraPreviewLogicalMinimum = 120;

        /// <summary>保护右栏内容高度调整，避免滚动条与布局事件互相重入。</summary>
        private bool _adjustingSideContent;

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

            // 仅运行时调整分割容器；设计器保留原布局参数，避免设计宿主加载时改写静态尺寸。
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode)
            {
                Load += OnSideSplitLayoutChanged;
                // 监听实际 Dock 分割容器而不是外层页面，避免读取尚未完成布局的旧宽度。
                _split.SizeChanged += OnSideSplitLayoutChanged;
                _split.DpiChangedAfterParent += OnSideSplitLayoutChanged;
                _sideScrollHost.SizeChanged += OnSideSplitLayoutChanged;
                _sideLayout.Layout += OnSideContentLayoutChanged;
                ApplySideSplit();
                UpdateSideContentHeight();
            }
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

        /// <summary>加载、实际分割容器尺寸或父级 DPI 变化后同步右栏布局。</summary>
        /// <param name="sender">触发更新的页面或分割容器。</param>
        /// <param name="e">布局或 DPI 变化通知。</param>
        private void OnSideSplitLayoutChanged(object sender, EventArgs e)
        {
            // 1、分割容器变化时先同步右栏宽度，再按实际视口更新内容高度。
            // 2、滚动宿主自身变化也使用同一入口，不读取工程数据或发送业务操作。
            ApplySideSplit();
            UpdateSideContentHeight();
        }

        /// <summary>右栏内容布局变化后重新测量高度，覆盖摘要、字体和内部布局变化。</summary>
        /// <param name="sender">原有右栏表格。</param>
        /// <param name="e">WinForms 布局通知。</param>
        private void OnSideContentLayoutChanged(object sender, LayoutEventArgs e)
        {
            // 仅测量布局；保持既有分区和业务控件实例不变。
            UpdateSideContentHeight();
        }

        /// <summary>根据当前视口及已有分区首选高度保留完整右栏，空间不足时允许纵向滚动。</summary>
        private void UpdateSideContentHeight()
        {
            if (_adjustingSideContent || IsDisposed || Disposing ||
                _sideScrollHost == null || _sideScrollHost.IsDisposed ||
                _sideLayout == null || _sideLayout.IsDisposed ||
                _sideLayout.RowStyles.Count != 7) return;

            int width = _sideScrollHost.ClientSize.Width;
            int viewportHeight = _sideScrollHost.ClientSize.Height;
            if (width <= 0 || viewportHeight <= 0) return;

            _adjustingSideContent = true;
            try
            {
                // 1、状态行与分隔线已经由 WinForms 缩放，直接使用现有绝对行高。
                int required = _sideLayout.Padding.Vertical;
                foreach (int row in new[] { 0, 1, 3, 5 })
                    required += (int)Math.Ceiling(_sideLayout.RowStyles[row].Height);

                // 2、工程与设备分区采用既有 SectionPanel 首选尺寸，不硬编码摘要内容的行数。
                foreach (Control section in new Control[] { _projectPanel, _devicePanel })
                {
                    int sectionWidth = Math.Max(1, width - _sideLayout.Padding.Horizontal - section.Margin.Horizontal);
                    required += section.GetPreferredSize(new Size(sectionWidth, 0)).Height + section.Margin.Vertical;
                }

                // 3、预览图像区保留最低高度，并计入实际标题、工具行、状态行及内外边距。
                // 图像本身的原始分辨率不参与布局预算，避免高分辨率图片撑大整个页面。
                int dpi = _sideScrollHost.DeviceDpi > 0 ? _sideScrollHost.DeviceDpi : 96;
                int preview = (int)Math.Ceiling(CameraPreviewLogicalMinimum * dpi / 96d);
                int header = Math.Max(sectionPanel1.HeaderHeight, (int)Math.Ceiling(36 * dpi / 96d));
                required += header + sectionPanel1.Padding.Vertical +
                    sectionPanel1.ContentPanel.Padding.Vertical + cameraTools.Height + _status.Height +
                    preview + sectionPanel1.Margin.Vertical;

                // 4、宽裕时沿用原有剩余空间预览；不足时扩展内容而不是压扁末行。
                // 宿主只约束纵向滚动范围，不人为指定横向最小尺寸。
                var scrollMinimum = new Size(0, required);
                if (_sideScrollHost.AutoScrollMinSize != scrollMinimum)
                    _sideScrollHost.AutoScrollMinSize = scrollMinimum;
                int height = Math.Max(viewportHeight, required);
                if (_sideLayout.Height != height) _sideLayout.Height = height;
            }
            finally { _adjustingSideContent = false; }
        }

        /// <summary>根据客户区、当前 DPI 及 WinForms 已缩放的两侧最小尺寸计算分割距离。</summary>
        /// <param name="width">分割容器客户区设备像素宽度。</param>
        /// <param name="splitterWidth">当前分隔条设备像素宽度。</param>
        /// <param name="leftMinimum">左侧实际最小设备像素宽度。</param>
        /// <param name="rightMinimum">右侧实际最小设备像素宽度。</param>
        /// <param name="dpi">当前分割容器 DPI。</param>
        /// <returns>有效分割距离；尺寸不足时返回 -1，等待下一次布局。</returns>
        private static int CalculateSideSplitDistance(int width, int splitterWidth,
            int leftMinimum, int rightMinimum, int dpi)
        {
            // 1、最小尺寸已经由 WinForms 管理，不重复进行 DPI 换算。
            int maximum = width - splitterWidth - rightMinimum;
            if (width <= 0 || maximum < leftMinimum) return -1;

            // 2、只对设计基准逻辑宽度换算一次，再在合法范围内优先满足目标右栏宽度。
            int rightTarget = (int)Math.Round(SidePanelLogicalWidth * (dpi > 0 ? dpi : 96) / 96d);
            return Math.Max(leftMinimum, Math.Min(maximum, width - splitterWidth - rightTarget));
        }

        /// <summary>按实际容器尺寸应用合法分割距离，保留现有控件层级及工程状态。</summary>
        private void ApplySideSplit()
        {
            if (_adjustingSideSplit || IsDisposed || Disposing || _split == null ||
                _split.IsDisposed || _split.Disposing || _split.Panel1Collapsed || _split.Panel2Collapsed)
                return;

            // 1、暂时布局不足以容纳两个面板时不写入非法 SplitterDistance。
            int distance = CalculateSideSplitDistance(_split.ClientSize.Width, _split.SplitterWidth,
                _split.Panel1MinSize, _split.Panel2MinSize, _split.DeviceDpi);
            if (distance < 0 || _split.SplitterDistance == distance) return;

            // 2、仅在距离确实变化时更新，并防止事件重入；不强制重绘或触发消息循环。
            _adjustingSideSplit = true;
            try { _split.SplitterDistance = distance; }
            finally { _adjustingSideSplit = false; }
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
