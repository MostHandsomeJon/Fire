using System;
using System.Linq;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Project;
using System.IO;
using System.Globalization;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 非模态离线工程编辑窗，承载对象列表、二维参考视图及统一属性栏。
    /// 支持旧独立离线入口及宿主会话入口；不直接写入工程文件或连接设备。
    /// </summary>
    public sealed partial class ProjectEditorForm : Form, IProjectEditorView
    {
        #region 字段与属性

        /// <summary>本窗口独占的临时对象集合。</summary>
        private ObjectCollection _collection = new ObjectCollection();

        /// <summary>宿主拥有的工程会话；旧独立入口为空。</summary>
        private readonly ProjectSession _session;
        /// <summary>本窗口拥有的 MVP 协调器。</summary>
        private ProjectEditorPresenter _presenter;
        /// <summary>正式及临时图片的非拥有型读取适配器。</summary>
        private ProjectImageAssetAdapter _sessionImages;
        /// <summary>加载完成时的集合修订，加载本身不计入修改。</summary>
        private long _loadedRevision;
        /// <summary>工程装载时的网格显示基线。</summary>
        private bool _loadedShowGrid;
        /// <summary>工程装载时的坐标轴显示基线。</summary>
        private bool _loadedShowAxes;
        /// <summary>装载时的正式基础信息；ID 不进入可编辑输入。</summary>
        private ProjectInfo _loadedInfo;
        /// <summary>工程级信息面板，与对象属性面板相互独立。</summary>
        private TableLayoutPanel _projectInfoPanel;
        /// <summary>工程显示名称输入。</summary>
        private TextBox _projectNameInput;
        /// <summary>只读工程稳定标识。</summary>
        private TextBox _projectIdInput;
        /// <summary>工程说明输入。</summary>
        private TextBox _projectDescriptionInput;
        /// <summary>当前已保存归档路径。</summary>
        private TextBox _projectPathInput;
        /// <summary>装载后界面实际显示的说明原文，用于避免换行规范化误判。</summary>
        private string _loadedDescriptionText;
        /// <summary>工件描述装载基线，仅用于离线文档信息。</summary>
        private WorkpieceInfo _loadedWorkpiece;
        /// <summary>工程级信息页签，保持原三栏编辑区。</summary>
        private TabControl _infoTabs;
        /// <summary>依次为名称、材质、颜色、长、宽、高的描述输入。</summary>
        private TextBox[] _workpieceInputs;
        /// <summary>会话模式的应用并关闭按钮。</summary>
        private Button _applyProjectButton;
        /// <summary>将当前工程另存至新文件的入口。</summary>
        private Button _saveAsButton;
        /// <summary>保存对话框及磁盘事务防重入状态。</summary>
        private bool _saving;
        /// <summary>测试或旧入口提供的二选一关闭确认策略。</summary>
        private readonly bool _customConfirm;
        /// <summary>是否已经成功应用本次工程编辑。</summary>
        private bool _applied;

        /// <summary>归档已成功发布后的通知；不表示下一份编辑草稿必然建立成功。</summary>
        public event EventHandler ProjectSaved;

        /// <summary>窗口独占原始图片资源；后续导入流程复用此仓库。</summary>
        private readonly ImageAssetStore _imageAssets = new ImageAssetStore();

        // 只追踪尚未应用的新导入资源；已提交的版本保留供后续撤销重做。
        private ImageAssetReference _stagedImageAsset;

        /// <summary>统一对象列表及属性协调器。</summary>
        private ObjectListCoordinator _objects;

        /// <summary>二维参考画布选择联动。</summary>
        private CanvasSelectionCoordinator _canvasBridge;

        /// <summary>用户确认策略，默认显示当前窗体所属确认对话框。</summary>
        private readonly Func<string, bool> _confirm;

        /// <summary>当前窗口生命周期内的离线视觉示例草稿。</summary>
        private readonly VisionWorkflow _visionDraft = new VisionWorkflow { Name = "离线视觉草稿" };

        /// <summary>原有离线示例算子注册器。</summary>
        private OperatorRegistry _visionRegistry;

        /// <summary>同一窗口只允许一份视觉示例编辑子窗。</summary>
        private VisionEditorForm _visionForm;

        /// <summary>已打开视觉示例时保守视为可能存在未保存配置。</summary>
        private bool _visionOpened;

        /// <summary>已解除运行时事件连接。</summary>
        private bool _released;

        /// <summary>当前关闭请求正在通知订阅者或等待确认，阻止重复进入关闭流程。</summary>
        private bool _checkingClose;

        /// <summary>当前窗口是否仍允许读取其编辑状态；释放开始即停止访问子控件和协调器。</summary>
        private bool CanReadEditorState => !_released && !Disposing && !IsDisposed;

        /// <summary>存在正式原稿修改、未应用输入或可能修改过的视觉示例；释放后返回 false。</summary>
        [Browsable(false)]
        public bool HasUnsavedWork
        {
            get
            {
                // 1、先检查生命周期，再访问窗口拥有的组件，避免读取已释放的 Presenter。
                if (!CanReadEditorState) return false;

                // 2、保留旧独立窗口与会话窗口各自的有效编辑状态判断。
                return _session == null
                    ? _collection.Revision != 0 || HasPendingEdits || _visionOpened
                    : !_applied && _presenter != null && (_session.IsDirty || _presenter.HasUnappliedWork);
            }
        }

        /// <summary>属性和画布尚未应用的输入；释放后不再访问子控件。</summary>
        [Browsable(false)]
        public bool HasPendingEdits => CanReadEditorState &&
            ((_objects != null && _objects.Properties.HasPendingEdits) ||
             (drawingCanvas != null && drawingCanvas.HasPendingCanvasEdit));

        /// <summary>对象集合或工程显示配置发生修改；显示选项恢复原值时不额外产生修改状态。</summary>
        [Browsable(false)]
        public bool HasEditorChanges => CanReadEditorState &&
            (_collection.Revision != _loadedRevision || (_session != null && drawingCanvas != null &&
                (drawingCanvas.ShowGrid != _loadedShowGrid || drawingCanvas.ShowAxes != _loadedShowAxes)) ||
                HasProjectInfoChanges || HasWorkpieceChanges);

        /// <summary>比较规范化名称及说明输入；空名称属于未完成修改，不忽略。</summary>
        private bool HasProjectInfoChanges => _loadedInfo != null && _projectNameInput != null &&
            (!string.Equals(_projectNameInput.Text.Trim(), _loadedInfo.Name, StringComparison.Ordinal) ||
             !string.Equals(_projectDescriptionInput.Text, _loadedDescriptionText, StringComparison.Ordinal));

        /// <summary>无效输入视为修改；有效输入按描述值比较，恢复原值清除修改。</summary>
        private bool HasWorkpieceChanges
        {
            get
            {
                if (_workpieceInputs == null) return false;
                return !TryReadWorkpiece(out var description) || !_loadedWorkpiece.HasSameDescription(description);
            }
        }

        #endregion

        #region 构造函数

        /// <summary>创建默认工程编辑窗，供设计器和现有窗口服务调用。</summary>
        public ProjectEditorForm() : this(null)
        {
        }

        /// <summary>创建离线工程编辑窗并允许宿主提供确认策略。</summary>
        /// <param name="confirm">确认回调，空值使用默认对话框。</param>
        public ProjectEditorForm(Func<string, bool> confirm) : this(null, confirm)
        {
        }

        /// <summary>创建由真实工程会话支撑的非模态编辑窗口；宿主负责显示及会话生命周期。</summary>
        /// <param name="session">真实工程会话；空值仅用于兼容旧独立入口。</param>
        /// <param name="confirm">明确放弃等操作的确认回调；空值使用现有对话框。</param>
        public ProjectEditorForm(ProjectSession session, Func<string, bool> confirm)
        {
            _session = session;
            _customConfirm = confirm != null;
            // 1、设计器仅建立静态布局。
            InitializeComponent();
            Font = FireflyTheme.UiFont;
            _confirm = confirm ?? new Func<string, bool>(ConfirmWithDialog);
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            try
            {
                // 2、先装载正式数据再建立协调器，避免把加载当成用户编辑。
                if (_session != null)
                {
                    _sessionImages = new ProjectImageAssetAdapter(_session, _imageAssets);
                    _presenter = new ProjectEditorPresenter(_session, this);
                    _presenter.BeginEdit();
                    ConfigureSessionToolbar();
                    ConfigureProjectInfoPanel();
                }
                InitializeEditorControls();
            }
            catch
            {
                // 窗口初始化失败时放弃本次独占草稿，不释放宿主会话。
                Dispose();
                throw;
            }
        }

        /// <summary>建立原有三个编辑区域的协调关系及事件连接。</summary>
        private void InitializeEditorControls()
        {
            // 属性、画布及列表复用原控件；正式图片由会话读取，不复制到临时仓库。
            drawingCanvas.UseImageAssets(_sessionImages == null ? (IImageAssetResolver)_imageAssets : _sessionImages);
            _objects = new ObjectListCoordinator(_collection, objectList, propertiesPanel);
            try { _canvasBridge = new CanvasSelectionCoordinator(drawingCanvas, _objects); }
            catch { _objects.Dispose(); throw; }

            // 3、宿主负责确认和状态反馈，不重复实现列表及属性修改逻辑。
            _objects.RemoveRequested += OnRemoveRequested;
            _objects.SelectionChanged += OnSelectionChanged;
            _objects.ViewRefreshed += OnViewRefreshed;
            drawingCanvas.EditDraftChanged += OnCanvasDraftChanged;
            if (_session != null) drawingCanvas.DisplaySettingsChanged += OnDisplaySettingsChanged;
            _objects.EditRejected += OnEditRejected;
            _objects.Properties.EditRejected += OnEditRejected;
            _objects.Properties.ImageAssetRequested += OnImageAssetRequested;
            _objects.Properties.ImageAssetDraftChanged += OnImageAssetDraftChanged;
            visionButton.Click += OnOpenVision;
            discardButton.Click += OnDiscardDraft;
            closeButton.Click += OnCloseRequested;
            UpdateStatus(null);
        }

        /// <summary>由 Presenter 装载正式对象副本；只允许在协调器建立之前调用。</summary>
        /// <param name="project">当前正式工程快照。</param>
        void IProjectEditorView.LoadProject(FireflyProject project)
        {
            if (_objects != null) throw new InvalidOperationException("当前窗口已装载工程。");
            _collection = new ObjectCollection(project.Objects.GetSnapshot());
            _loadedRevision = _collection.Revision;
            // 只恢复工程显示偏好；静默装载不生成用户编辑通知或对象历史。
            _loadedShowGrid = project.Workspace.ShowGrid;
            _loadedShowAxes = project.Workspace.ShowAxes;
            drawingCanvas.SetDisplaySettings(_loadedShowGrid, _loadedShowAxes, false);
            _loadedInfo = project.Info;
            _loadedWorkpiece = project.Workpiece;
            Text = "工程编辑 - " + project.Info.Name;
        }

        /// <summary>采集变更对象、图片引用及工作区显示配置；不覆盖其他工程模块。</summary>
        /// <param name="draft">由 Presenter 持有的活动草稿。</param>
        void IProjectEditorView.CaptureDraft(ProjectEditDraft draft)
        {
            // 1、先校验全部描述输入，再采集其他模块；未知尺寸不使用 0 补齐。
            if (_workpieceInputs != null && !TryReadWorkpiece(out var workpiece))
                throw new ArgumentException("工件描述尺寸须为空或有限正数（mm）。");
            // ID 始终由正式快照决定。
            if (_projectNameInput != null)
                draft.SetProjectInfo(_projectNameInput.Text, GetProjectDescription());
            if (_workpieceInputs != null && TryReadWorkpiece(out var description))
                draft.SetWorkpieceDescription(description.Name, description.Material, description.Color,
                    description.LengthMm, description.WidthMm, description.HeightMm);
            // 2、只有对象集合发生实际操作才重建对象及资源清单。
            // 单独修改显示偏好时保留正式对象与资源的原始模块引用。
            if (_collection.Revision != _loadedRevision)
            {
                var objects = new ProjectObjectDocument(_collection.GetSnapshot());
                var manifest = _sessionImages.CaptureManifest(_session.Current.Resources, objects);
                draft.Objects = objects;
                draft.Resources = manifest;
            }
            // 3、保存前再次核对当前画布显示值，确保与活动草稿一致。
            draft.SetWorkspaceDisplayOptions(drawingCanvas.ShowGrid, drawingCanvas.ShowAxes);
        }

        /// <summary>会话模式增加明确应用入口，沿用现有工具栏样式及三栏布局。</summary>
        private void ConfigureSessionToolbar()
        {
            _applyProjectButton = new Button
            {
                Name = "applyProjectButton",
                Text = "保存工程",
                AutoSize = true,
                FlatStyle = closeButton.FlatStyle,
                BackColor = closeButton.BackColor,
                ForeColor = closeButton.ForeColor,
                UseVisualStyleBackColor = false
            };
            _applyProjectButton.Click += OnApplyProject;
            toolbar.Controls.Add(_applyProjectButton);
            toolbar.Controls.SetChildIndex(_applyProjectButton, toolbar.Controls.GetChildIndex(closeButton));

            _saveAsButton = new Button
            {
                Name = "saveAsProjectButton",
                Text = "另存为",
                AutoSize = true,
                FlatStyle = closeButton.FlatStyle,
                BackColor = closeButton.BackColor,
                ForeColor = closeButton.ForeColor,
                UseVisualStyleBackColor = false
            };
            _saveAsButton.Click += OnSaveAsProject;
            toolbar.Controls.Add(_saveAsButton);
            toolbar.Controls.SetChildIndex(_saveAsButton, toolbar.Controls.GetChildIndex(closeButton));
            // 当前正式工程尚无视觉配置存储契约，避免用户误认为独立示例已经随工程保存。
            visionButton.Enabled = false;
            notice.Text = "工程会话｜保存后可继续编辑；视觉配置尚未接入。";
        }

        /// <summary>建立工程级基础信息区；沿用共享主题，不改变原三栏编辑布局。</summary>
        private void ConfigureProjectInfoPanel()
        {
            // 1、仅正式会话窗口建立此区域。先创建并装载输入，再订阅变更事件。
            _projectInfoPanel = new TableLayoutPanel
            {
                Name = "projectInfoPanel", Dock = DockStyle.Fill,
                BackColor = FireflyTheme.ContentBack, Padding = new Padding(8, 4, 8, 4),
                ColumnCount = 4, RowCount = 3, Margin = new Padding(0)
            };
            _projectInfoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            _projectInfoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            _projectInfoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            _projectInfoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            _projectInfoPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            _projectInfoPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            _projectInfoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _projectNameInput = CreateInfoInput("projectNameInput", _loadedInfo.Name, false);
            _projectIdInput = CreateInfoInput("projectIdInput", _loadedInfo.Id.ToString("D"), true);
            _projectPathInput = CreateInfoInput("projectPathInput", _session.FilePath ?? "尚未保存", true);
            // 先启用多行，再装入原始说明；避免单行控件提前规范化换行。
            _projectDescriptionInput = CreateInfoInput("projectDescriptionInput", string.Empty, false);
            _projectDescriptionInput.Multiline = true;
            _projectDescriptionInput.Text = _loadedInfo.Description ?? string.Empty;
            _projectDescriptionInput.ScrollBars = ScrollBars.Vertical;
            _projectDescriptionInput.Dock = DockStyle.Fill;
            // 多行控件可能规范化换行；未改动时仍向模型交付原始说明。
            _loadedDescriptionText = _projectDescriptionInput.Text;
            _projectInfoPanel.Controls.Add(CreateInfoLabel("工程名称"), 0, 0);
            _projectInfoPanel.Controls.Add(_projectNameInput, 1, 0);
            _projectInfoPanel.Controls.Add(CreateInfoLabel("工程 ID"), 2, 0);
            _projectInfoPanel.Controls.Add(_projectIdInput, 3, 0);
            _projectInfoPanel.Controls.Add(CreateInfoLabel("文件路径"), 0, 1);
            _projectInfoPanel.Controls.Add(_projectPathInput, 1, 1);
            _projectInfoPanel.SetColumnSpan(_projectPathInput, 3);
            _projectInfoPanel.Controls.Add(CreateInfoLabel("工程描述"), 0, 2);
            _projectInfoPanel.Controls.Add(_projectDescriptionInput, 1, 2);
            _projectInfoPanel.SetColumnSpan(_projectDescriptionInput, 3);

            // 2、基础信息及工件描述共用一块区域，避免重复占用画布高度。
            _infoTabs = new TabControl { Name = "projectInformationTabs", Dock = DockStyle.Fill };
            var projectPage = new TabPage("工程信息") { BackColor = FireflyTheme.ContentBack };
            projectPage.Controls.Add(_projectInfoPanel);
            _infoTabs.TabPages.Add(projectPage);
            _infoTabs.TabPages.Add(CreateWorkpiecePage());
            // 在原提示行与三栏编辑区之间插入信息区，不移动对象控件内部结构。
            rootLayout.SuspendLayout();
            try
            {
                rootLayout.RowCount = 5;
                // 为页签标题、两行字段和多行说明保留空间，避免说明仅剩单行高度。
                rootLayout.RowStyles.Insert(2, new RowStyle(SizeType.Absolute, 192F));
                rootLayout.SetRow(statusLayout, 4);
                rootLayout.SetRow(editorLayout, 3);
                rootLayout.Controls.Add(_infoTabs, 0, 2);
            }
            finally { rootLayout.ResumeLayout(true); }

            // 3、完成装载后才监听输入，避免产生虚假修改。
            _projectNameInput.TextChanged += OnProjectInfoChanged;
            _projectDescriptionInput.TextChanged += OnProjectInfoChanged;
        }

        /// <summary>创建普通工件描述页；已有参考文件仅显示，不读取文件内容。</summary>
        private TabPage CreateWorkpiecePage()
        {
            var page = new TabPage("工件信息") { BackColor = FireflyTheme.ContentBack };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4),
                ColumnCount = 6, RowCount = 3, BackColor = FireflyTheme.ContentBack
            };
            for (int i = 0; i < 3; i++)
            {
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            }
            // 1、尺寸是可选的人工描述，不根据参考文件或设备推算。
            var labels = new[] { "工件名称", "工件材质", "工件颜色", "长度 (mm)", "宽度 (mm)", "高度 (mm)" };
            var names = new[] { "workpieceName", "workpieceMaterial", "workpieceColor", "workpieceLength", "workpieceWidth", "workpieceHeight" };
            var values = new[] { _loadedWorkpiece.Name, _loadedWorkpiece.Material, _loadedWorkpiece.Color,
                FormatDescriptionDimension(_loadedWorkpiece.LengthMm), FormatDescriptionDimension(_loadedWorkpiece.WidthMm),
                FormatDescriptionDimension(_loadedWorkpiece.HeightMm) };
            _workpieceInputs = new TextBox[6];
            for (int i = 0; i < labels.Length; i++)
            {
                var input = CreateInfoInput(names[i], values[i], false);
                _workpieceInputs[i] = input;
                layout.Controls.Add(CreateInfoLabel(labels[i]), (i % 3) * 2, i / 3);
                layout.Controls.Add(input, (i % 3) * 2 + 1, i / 3);
                input.TextChanged += OnWorkpieceChanged;
            }
            // 2、展示已登记的参考资料名称；不把显示名称当作路径或实际加载状态。
            var reference = _loadedWorkpiece.ReferenceModel;
            var referenceInput = CreateInfoInput("workpieceReferenceInfo",
                reference == null ? "未登记参考资料" : reference.FileName + "（已登记引用）", true);
            layout.Controls.Add(CreateInfoLabel("参考资料"), 0, 2);
            layout.Controls.Add(referenceInput, 1, 2);
            layout.SetColumnSpan(referenceInput, 5);
            page.Controls.Add(layout);
            return page;
        }

        /// <summary>使用当前界面区域设置无损显示可空描述值。</summary>
        private static string FormatDescriptionDimension(double? value) =>
            value.HasValue ? value.Value.ToString("R", CultureInfo.CurrentCulture) : string.Empty;

        /// <summary>空值代表未知；非空只接受有限正数。</summary>
        private static bool TryReadDescriptionDimension(string text, out double? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text)) return true;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed) ||
                double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed <= 0) return false;
            value = parsed;
            return true;
        }

        /// <summary>一次校验全部描述尺寸，失败时不替换任何有效草稿字段。</summary>
        private bool TryReadWorkpiece(out WorkpieceInfo description)
        {
            description = null;
            if (!TryReadDescriptionDimension(_workpieceInputs[3].Text, out var length) ||
                !TryReadDescriptionDimension(_workpieceInputs[4].Text, out var width) ||
                !TryReadDescriptionDimension(_workpieceInputs[5].Text, out var height)) return false;
            description = new WorkpieceInfo(_workpieceInputs[0].Text, _workpieceInputs[1].Text,
                _workpieceInputs[2].Text, length, width, height, _loadedWorkpiece.ReferenceModel);
            return true;
        }

        /// <summary>有效描述同步至活动草稿；无效输入保留供用户修正。</summary>
        private void OnWorkpieceChanged(object sender, EventArgs e)
        {
            if (!CanReadEditorState || _applied || _presenter == null) return;
            if (!TryReadWorkpiece(out var description))
            {
                UpdateStatus("工件描述尺寸须为空或有限正数（mm）。");
                return;
            }
            _presenter.UpdateWorkpieceDescription(description);
            UpdateStatus(null);
        }

        /// <summary>创建使用统一主题的工程字段标签。</summary>
        private static Label CreateInfoLabel(string text) => new Label
        {
            Text = text, Dock = DockStyle.Fill, ForeColor = FireflyTheme.MutedText,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        };

        /// <summary>创建工程信息输入；只读字段允许选择复制，不允许修改。</summary>
        private static TextBox CreateInfoInput(string name, string text, bool readOnly) => new TextBox
        {
            Name = name, Text = text ?? string.Empty, ReadOnly = readOnly,
            Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle,
            BackColor = readOnly ? FireflyTheme.ContentBack : FireflyTheme.PrimaryButton,
            ForeColor = FireflyTheme.Text, TabStop = !readOnly
        };

        /// <summary>未修改说明时保留归档原文，避免控件换行规范化改变内容。</summary>
        private string GetProjectDescription() =>
            string.Equals(_projectDescriptionInput.Text, _loadedDescriptionText, StringComparison.Ordinal)
                ? _loadedInfo.Description : _projectDescriptionInput.Text;

        /// <summary>有效输入更新活动草稿；空名称保留界面内容并阻止保存。</summary>
        private void OnProjectInfoChanged(object sender, EventArgs e)
        {
            if (!CanReadEditorState || _applied || _presenter == null) return;
            if (string.IsNullOrWhiteSpace(_projectNameInput.Text))
            {
                UpdateStatus("工程名称不能为空。");
                return;
            }
            // 规范化及身份约束统一由草稿模型实现，不直接修改正式快照。
            _presenter.UpdateProjectInfo(_projectNameInput.Text, GetProjectDescription());
            UpdateStatus(null);
        }

        /// <summary>保存工程并继续编辑；首次保存时选择路径。</summary>
        private void OnApplyProject(object sender, EventArgs e)
        {
            SaveFromWindow(false, true);
        }

        /// <summary>另存工程并继续编辑；不覆盖已存在的目标文件。</summary>
        private void OnSaveAsProject(object sender, EventArgs e)
        {
            SaveFromWindow(true, true);
        }

        /// <summary>统一处理路径选择与草稿保存，失败保留编辑窗口。</summary>
        /// <param name="saveAs">是否明确另存为新文件。</param>
        /// <param name="keepEditing">保存成功后是否继续编辑。</param>
        private bool SaveFromWindow(bool saveAs, bool keepEditing)
        {
            if (_released || _applied || _saving || _presenter == null) return false;
            _saving = true;
            try
            {
                if (HasPendingEdits)
                {
                    UpdateStatus("请先应用或放弃未提交的属性及画布输入。");
                    return false;
                }

                if (_projectNameInput != null && string.IsNullOrWhiteSpace(_projectNameInput.Text))
                {
                    UpdateStatus("工程名称不能为空。");
                    if (_infoTabs != null) _infoTabs.SelectedIndex = 0;
                    _projectNameInput.Focus();
                    return false;
                }
                if (_workpieceInputs != null && !TryReadWorkpiece(out var description))
                {
                    UpdateStatus("工件描述尺寸须为空或有限正数（mm）。");
                    _infoTabs.SelectedIndex = 1;
                    return false;
                }
                // 首次保存或另存才需要选择文件，取消选择不改变草稿。
                string path = null;
                if (saveAs || _session.FilePath == null)
                {
                    using (var dialog = new SaveFileDialog
                    {
                        Filter = "萤火工程 (*.firefly)|*.firefly",
                        DefaultExt = "firefly",
                        AddExtension = true,
                        FileName = GetSuggestedFileName(),
                        OverwritePrompt = true
                    })
                    {
                        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                        path = dialog.FileName;
                    }
                }
                return keepEditing ? TrySaveProjectAndContinue(path) : TrySaveProject(path);
            }
            finally { _saving = false; }
        }

        /// <summary>从当前名称生成文件名建议；显示名称与磁盘路径保持独立。</summary>
        private string GetSuggestedFileName()
        {
            var name = _projectNameInput.Text.Trim();
            var invalid = Path.GetInvalidFileNameChars();
            // 仅调整对话框建议值，绝不回写工程显示名称或决定最终路径。
            name = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).TrimEnd('.', ' ');
            return string.IsNullOrWhiteSpace(name) ? "工程" : name;
        }

        /// <summary>关闭流程专用保存；成功后结束当前编辑。</summary>
        private bool TrySaveProject(string path) => SaveProjectCore(path, false);

        /// <summary>普通保存和另存入口；成功后继续使用当前编辑窗口。</summary>
        private bool TrySaveProjectAndContinue(string path) => SaveProjectCore(path, true);

        /// <summary>统一执行归档保存，区分持久化成功和后续编辑恢复。</summary>
        /// <param name="path">新文件路径，空值表示原路径保存。</param>
        /// <param name="keepEditing">保存后是否开始下一份草稿。</param>
        private bool SaveProjectCore(string path, bool keepEditing)
        {
            try
            {
                // 1、由 Presenter 收集草稿并提交归档，失败不发布正式数据。
                var result = _presenter.Save(path, out var validation);
                if (result != ProjectEditorApplyResult.Applied)
                {
                    UpdateStatus(result == ProjectEditorApplyResult.PendingEdits
                        ? "请先应用或放弃未提交的属性及画布输入。"
                        : validation == null ? "当前工程编辑已失效。"
                        : string.Join("；", validation.Issues.Where(x => x.Severity == ProjectValidationSeverity.Error)
                            .Select(x => x.Message)));
                    return false;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException)
            {
                UpdateStatus("工程保存失败：" + ex.Message);
                return false;
            }

            // 2、磁盘已经提交。先冻结修改通知，再更新本窗口的装载基线。
            _applied = true;
            string message = "工程已保存。";
            try
            {
                RefreshSavedBaseline();
                if (keepEditing)
                {
                    // 不调用 LoadProject，不重建对象集合、选择协调器或画布。
                    _presenter.BeginContinuation();
                    _applied = false;
                    message = "工程已保存，可继续编辑。";
                }
            }
            catch (Exception ex)
            {
                // 后续编辑恢复失败不能被报告为文件保存失败；保留已保存结果并允许关闭。
                message = "工程已保存，但无法继续编辑：" + ex.Message;
            }

            // 3、只有未建立新草稿的窗口才冻结，关闭保存不再启动一次编辑。
            editorLayout.Enabled = !_applied;
            if (_infoTabs != null) _infoTabs.Enabled = !_applied;
            _applyProjectButton.Enabled = !_applied;
            _saveAsButton.Enabled = !_applied;
            discardButton.Enabled = !_applied;
            UpdateStatus(message);

            // 4、通知宿主正式数据已发布；通知异常不撤销已经成功的磁盘事务。
            try { ProjectSaved?.Invoke(this, EventArgs.Empty); }
            catch (Exception ex) { UpdateStatus(message + " 主界面刷新失败：" + ex.Message); }
            return true;
        }

        /// <summary>更新正式保存基线，保留当前对象集合与撤销重做历史。</summary>
        private void RefreshSavedBaseline()
        {
            var current = _session.Current;
            _loadedRevision = _collection.Revision;
            _loadedInfo = current.Info;
            _loadedWorkpiece = current.Workpiece;
            _loadedShowGrid = current.Workspace.ShowGrid;
            _loadedShowAxes = current.Workspace.ShowAxes;
            _projectNameInput.Text = current.Info.Name;
            _projectDescriptionInput.Text = current.Info.Description;
            _loadedDescriptionText = _projectDescriptionInput.Text;
            _projectPathInput.Text = _session.FilePath ?? "尚未保存";
            Text = "工程编辑 - " + current.Info.Name;
        }

        #endregion

        #region 窗口生命周期

        /// <summary>正常关闭时保护临时原稿；系统关机及直接释放不承诺保存。</summary>
        /// <param name="e">窗体关闭事件。</param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 1、外部事件或确认对话框可能引发重复关闭请求。
            // 内层请求不得再次通知订阅者，也不得代替外层请求取得放弃授权。
            if (_checkingClose || _saving)
            {
                e.Cancel = true;
                return;
            }

            _checkingClose = true;
            try
            {
                // 2、尊重外部已经取消的关闭；无修改时不额外询问。
                base.OnFormClosing(e);
                if (e.Cancel || _released || !HasUnsavedWork ||
                    e.CloseReason == CloseReason.WindowsShutDown ||
                    e.CloseReason == CloseReason.TaskManagerClosing) return;

                // 3、会话模式只放弃窗口草稿，不能暗示已应用的正式数据会丢失。
                var message = _session == null
                    ? "当前窗口存在未保存的离线工程内容或未应用属性、画布草稿。关闭后，本窗口的对象及视觉示例草稿将丢失。确定关闭吗？"
                    : "当前窗口存在未应用的工程编辑内容。关闭将放弃本次草稿，保留原正式工程。确定关闭吗？";

                // 确认前保守地标记取消；确认回调异常也不得被解释为授权。
                e.Cancel = true;
                if (_session != null && !_customConfirm)
                {
                    // 保存失败或取消路径选择时，关闭仍保持取消状态。
                    var choice = MessageBox.Show(this, "工程尚未保存。是否保存后关闭？", "工程编辑",
                        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button3);
                    if (choice == DialogResult.Yes) e.Cancel = !SaveFromWindow(false, false);
                    else if (choice == DialogResult.No) e.Cancel = false;
                    return;
                }
                if (_confirm(message))
                {
                    e.Cancel = false;
                }
                else
                {
                    UpdateStatus("已取消关闭，保留当前编辑内容。");
                }
            }
            finally
            {
                // 4、取消或异常都解除本次请求标记；真正释放仍由窗体生命周期负责。
                _checkingClose = false;
            }
        }

        /// <summary>解除本窗拥有的协调器和事件，允许重复释放。</summary>
        private void ReleaseEditor()
        {
            if (_released) return;
            _released = true;
            ProjectSaved = null;
            // 先解除工程级输入通知，再结束草稿；允许部分初始化失败时安全释放。
            if (_projectNameInput != null) _projectNameInput.TextChanged -= OnProjectInfoChanged;
            if (_projectDescriptionInput != null) _projectDescriptionInput.TextChanged -= OnProjectInfoChanged;
            if (_workpieceInputs != null)
                foreach (var input in _workpieceInputs)
                    if (input != null) input.TextChanged -= OnWorkpieceChanged;
            // 先解除显示通知，再释放 Presenter，避免关闭期间访问结束的草稿。
            if (drawingCanvas != null) drawingCanvas.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (_applyProjectButton != null) _applyProjectButton.Click -= OnApplyProject;
            if (_saveAsButton != null) _saveAsButton.Click -= OnSaveAsProject;
            // 最终释放只结束本窗口的草稿，不释放宿主拥有的整个工程会话。
            _presenter?.Dispose();
            if (_objects != null)
            {
                _objects.RemoveRequested -= OnRemoveRequested;
                _objects.SelectionChanged -= OnSelectionChanged;
                _objects.ViewRefreshed -= OnViewRefreshed;
                drawingCanvas.EditDraftChanged -= OnCanvasDraftChanged;
                _objects.EditRejected -= OnEditRejected;
                _objects.Properties.EditRejected -= OnEditRejected;
                _objects.Properties.ImageAssetRequested -= OnImageAssetRequested;
                _objects.Properties.ImageAssetDraftChanged -= OnImageAssetDraftChanged;
            }
            _canvasBridge?.Dispose();
            _objects?.Dispose();
            _stagedImageAsset = null;
            _imageAssets.Dispose();
            if (_visionForm != null && !_visionForm.IsDisposed) _visionForm.Dispose();
            _visionForm = null;
        }

        #endregion

        #region 私有方法

        /// <summary>仅选择本地离线图片；登记并验证后暂存，应用才改变正式对象。</summary>
        private void OnImageAssetRequested(object sender,ImageAssetRequestEventArgs request)
        {
            if(_released||IsDisposed||_objects==null)return;
            using(var dialog=new OpenFileDialog())
            {
                dialog.Title="选择图片资源";
                dialog.Filter="支持的离线图片|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif;*.tga;*.svg;*.dxf;*.plt|全部文件|*.*";
                dialog.CheckFileExists=true;
                dialog.Multiselect=false;
                dialog.RestoreDirectory=true;
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                var status=new ImageAssetImporter(_imageAssets).ImportFile(dialog.FileName,out var asset);
                if(status!=ImagePreviewStatus.Ready)
                {
                    UpdateStatus(ImagePreviewService.Describe(status));
                    return;
                }
                StageImportedImage(request,asset);
            }
        }

        private bool StageImportedImage(ImageAssetRequestEventArgs request,ImageAssetReference asset)
        {
            if(!_objects.Properties.TryStageImageAsset(request,asset))
            {
                _imageAssets.Remove(asset);
                UpdateStatus(_objects.Properties.LastError);
                return false;
            }
            _stagedImageAsset=asset;
            UpdateStatus("图片已暂存，请应用图片属性后更新正式画布。");
            return true;
        }

        private void OnImageAssetDraftChanged(object sender,EventArgs e)
        {
            if(_released||_objects==null||_stagedImageAsset==null)return;
            // 正式集合或任一可达历史已引用：不再按未提交资源清理。
            if(_collection.GetReferencedImageAssets().Any(asset=>SameAsset(asset,_stagedImageAsset)))
            {
                _stagedImageAsset=null;
                return;
            }
            if(SameAsset(_objects.Properties.CurrentImageAsset,_stagedImageAsset))return;
            _imageAssets.Remove(_stagedImageAsset);
            _stagedImageAsset=null;
        }

        private static bool SameAsset(ImageAssetReference a,ImageAssetReference b)=>
            a!=null&&b!=null&&a.ResourceId==b.ResourceId&&a.ContentVersion==b.ContentVersion;

        /// <summary>删除正式选中对象前由宿主确认当前版本。</summary>
        private void OnRemoveRequested(object sender, ObjectListRemoveEventArgs e)
        {
            if (!_confirm("确定删除当前选中的对象吗？删除后可通过撤销恢复对象。"))
            {
                UpdateStatus("已取消删除。");
                return;
            }
            if (!_objects.TryRemove(e.Version, true)) UpdateStatus(_objects.LastError);
        }

        /// <summary>显式放弃当前属性草稿，不删除已提交的正式对象。</summary>
        private void OnDiscardDraft(object sender, EventArgs e)
        {
            if (!_objects.Properties.HasPendingEdits&&!drawingCanvas.HasPendingCanvasEdit)
            {
                UpdateStatus("当前没有未应用属性或画布草稿。");
                return;
            }
            if (!_confirm("确定放弃当前未应用的属性输入和画布草稿吗？已提交的对象原稿将保留。")) return;
            drawingCanvas.DiscardCanvasEdit();
            if (_objects.TrySelect(_objects.SelectedId, true)) UpdateStatus("已恢复当前对象的正式属性。");
            else UpdateStatus(_objects.LastError);
        }

        /// <summary>正常关闭入口，经过窗体关闭确认。</summary>
        private void OnCloseRequested(object sender, EventArgs e) => Close();

        /// <summary>保持原有非模态离线视觉示例入口，不连接设备或真实数据。</summary>
        private void OnOpenVision(object sender, EventArgs e)
        {
            if (_visionForm != null && !_visionForm.IsDisposed)
            {
                if (_visionForm.WindowState == FormWindowState.Minimized)
                    _visionForm.WindowState = FormWindowState.Normal;
                _visionForm.Activate();
                return;
            }

            if (_visionRegistry == null) _visionRegistry = OfflineVisionCatalog.Create();
            _visionForm = new VisionEditorForm(_visionDraft, _visionRegistry);
            _visionForm.Show(this);
            _visionOpened = true;
            UpdateStatus("离线视觉示例配置仅保留在当前窗口会话。");
        }

        /// <summary>默认确认策略，不自行提交或保存数据。</summary>
        private bool ConfirmWithDialog(string message) =>
            MessageBox.Show(this, message, "工程编辑", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        /// <summary>正式选择变化时同步底栏。</summary>
        private void OnSelectionChanged(object sender, ObjectListSelectionEventArgs e) => UpdateStatus(null);

        /// <summary>正式快照变化时更新对象数量及未保存状态。</summary>
        private void OnViewRefreshed(object sender,EventArgs e)
        {
            if(_released||_objects==null)return;
            // 正式集合、两条历史栈和当前暂存资源都必须保留。
            _imageAssets.PruneUnreferenced(_collection.GetReferencedImageAssets()
                .Concat(new[]{_stagedImageAsset,_objects.Properties.CurrentImageAsset}));
            UpdateStatus(null);
        }
        private void OnCanvasDraftChanged(object sender,EventArgs e) => UpdateStatus(null);

        /// <summary>将参考显示变化同步至活动工程草稿并刷新底栏，不修改对象集合。</summary>
        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (!CanReadEditorState || _applied || _presenter == null) return;
            // 即时更新草稿；保存失败后恢复原值仍能准确清除显示修改状态。
            _presenter.UpdateWorkspaceDisplayOptions(drawingCanvas.ShowGrid, drawingCanvas.ShowAxes);
            UpdateStatus(null);
        }

        /// <summary>统一拒绝原因；用户可继续在原属性页修正输入。</summary>
        private void OnEditRejected(object sender, EventArgs e)
        {
            UpdateStatus(ReferenceEquals(sender, _objects.Properties) ?
                _objects.Properties.LastError : _objects.LastError);
        }

        /// <summary>底栏只显示会话状态，不暗示已经保存工程。</summary>
        private void UpdateStatus(string message)
        {
            if (_released || IsDisposed) return;
            sessionStatus.Text = "对象：" + _collection.Count +
                "  |  正式修订：" + _collection.Revision +
                "  |  撤销：" + _collection.UndoCount + " / 重做：" + _collection.RedoCount +
                "  |  " + (_session == null
                    ? (HasUnsavedWork ? "存在未保存内容" : "临时空工程")
                    : (_applied ? "工程已保存" : _session.FilePath == null ? "尚未首次保存" : HasUnsavedWork ? "存在未保存编辑" : "工程草稿无修改"));
            actionStatus.Text = string.IsNullOrEmpty(message)
                ? (_session == null ? "离线参考编辑；工程保存尚未接入。" : "工程保存成功后更新正式数据。")
                : message;
        }

        #endregion
    }
}
