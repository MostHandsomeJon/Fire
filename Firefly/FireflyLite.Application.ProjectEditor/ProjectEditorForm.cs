using System;
using System.Linq;
using System.Drawing;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.ControlStyle;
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
    public sealed partial class ProjectEditorForm : FireflyForm, IProjectEditorView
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
        /// <summary>装载后界面实际显示的说明原文，用于避免换行规范化误判。</summary>
        private string _loadedDescriptionText;
        /// <summary>工件描述装载基线，仅用于离线文档信息。</summary>
        private WorkpieceInfo _loadedWorkpiece;
        /// <summary>依次为名称、材质、颜色、长、宽、高的描述输入。</summary>
        private TextBox[] _workpieceInputs;
        /// <summary>保存对话框及磁盘事务防重入状态。</summary>
        private bool _saving;

        /// <summary>列宽调整期间防止布局消息重入。</summary>
        private bool _adjustingEditorColumns;

        /// <summary>用户选择的侧栏逻辑宽度，仅保存于本窗口；空值使用自动布局。</summary>
        private int? _preferredLeftWidth;
        private int? _preferredRightWidth;

        /// <summary>当前拖动分隔区及起始屏幕坐标、列宽（设备像素）。</summary>
        private Control _activeGrip;
        private int _gripStartX;
        private int _gripStartWidth;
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

        /// <summary>普通工程信息的运行时公共滚动宿主，随原页签释放。</summary>
        private FlatScrollHost _projectInfoScroll;
        private FlatScrollHost _workpieceInfoScroll;

        /// <summary>描述行自适应保护，避免调整滚动视口时触发嵌套测量。</summary>
        private bool _measuringDescription;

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
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;
            // 仅运行时调整列宽；设计器仍可直接编辑原三栏布局。
            editorLayout.SizeChanged += OnEditorLayoutSizeChanged;
            // 拖动事件只在运行时绑定；Designer 保留可直接选择的静态分隔区。
            BindEditorGrip(_leftGrip);
            BindEditorGrip(_rightGrip);
            // 运行时状态文字保留完整提示；设计器继续显示静态示例。
            foreach (var label in new[] { notice, sessionStatus, actionStatus })
            {
                label.TextChanged += OnStatusTextChanged;
                OnStatusTextChanged(label, EventArgs.Empty);
            }
            UpdateEditorColumns();
            // 设计器始终保留完整普通工程布局；旧独立入口在运行时隐藏会话专属控件。
            if (_session == null)
            {
                _informationSection.Visible = false;
                rootLayout.RowStyles[2].Height = 0;
                _applyProjectButton.Visible = false;
                _saveAsButton.Visible = false;
            }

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
                    ConfigureInformationLayout();
                }
                // 工程窗口按参考图排列连续属性；独立公共属性控件默认保持页签模式。
                propertiesPanel.UseStackedOfflineLayout();
                InitializeEditorControls();
            }
            catch
            {
                // 窗口初始化失败时放弃本次独占草稿，不释放宿主会话。
                Dispose();
                throw;
            }
        }

        /// <summary>编辑区实际可用尺寸变化时重新分配三栏宽度。</summary>
        private void OnEditorLayoutSizeChanged(object sender, EventArgs e)
        {
            UpdateEditorColumns();
        }

        /// <summary>实际跨屏 DPI 改变后重新计算列宽，保留已有编辑内容。</summary>
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            // 旧设备像素起点在跨屏后失效，先结束拖动再按逻辑偏好重算。
            FinishGripDrag();
            base.OnDpiChanged(e);
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode)
            {
                UpdateEditorColumns();
                UpdateInformationHeight();
                UpdateDescriptionHeight();
            }
        }

        /// <summary>接入公共滚动宿主及折叠事件，保持 Designer 原有输入与页签实例。</summary>
        private void ConfigureInformationLayout()
        {
            // 1、只有真实会话窗口才接入滚动宿主；不在设计器中改写静态控件树。
            _projectInfoScroll = FlatScrollHost.Adopt(projectInfoPage, _projectInfoPanel);
            _workpieceInfoScroll = FlatScrollHost.Adopt(workpieceInfoPage, workpieceInfoPanel);
            _projectDescriptionInput.SizeChanged += OnDescriptionLayoutChanged;
            _informationSection.CollapsedChanged += OnInformationCollapsedChanged;
            RefreshInformationFeedback();

            // 2、默认收起非核心信息，标题保留名称。展开后原输入、选择及草稿不变。
            _informationSection.Collapsed = true;
            UpdateInformationHeight();
        }

        /// <summary>公共分区折叠变化只调整外层行高，不提交或取消任何内容。</summary>
        /// <param name="sender">工程基础信息分区。</param>
        /// <param name="e">折叠状态变化。</param>
        private void OnInformationCollapsedChanged(object sender, EventArgs e)
        {
            UpdateInformationHeight();
            if (!_informationSection.Collapsed)
            {
                _projectInfoScroll?.UpdateScroll();
                _workpieceInfoScroll?.UpdateScroll();
                UpdateDescriptionHeight();
            }
        }

        /// <summary>将公共分区的折叠状态同步至 TableLayoutPanel 固定行，优先保留中央工作区。</summary>
        private void UpdateInformationHeight()
        {
            if (_session == null || _released || IsDisposed || Disposing || _informationSection == null) return;
            // 按当前逻辑尺寸调整标题和行高，折叠状态不依赖 Dock 布局中的临时高度。
            _informationSection.HeaderHeight = EditorPixels(32);
            int height = _informationSection.Collapsed
                ? _informationSection.HeaderHeight + _informationSection.Padding.Vertical
                : EditorPixels(192);
            rootLayout.RowStyles[2].Height = height + _informationSection.Margin.Vertical;
            rootLayout.PerformLayout();
        }

        /// <summary>描述输入宽度变化后同步公共滚动内容的实际高度。</summary>
        /// <param name="sender">原公共输入框。</param>
        /// <param name="e">尺寸变化通知。</param>
        private void OnDescriptionLayoutChanged(object sender, EventArgs e)
        {
            UpdateDescriptionHeight();
        }

        /// <summary>多行描述按实际文字布局扩展行高，由公共滚动条承载，不截断文档内容。</summary>
        private void UpdateDescriptionHeight()
        {
            if (_measuringDescription || _released || IsDisposed || Disposing ||
                _projectInfoScroll == null || _projectDescriptionInput.Width <= 12) return;
            _measuringDescription = true;
            try
            {
                // 1、以原生输入宽度及字体估算换行；保留最少两行，并限制单次布局高度。
                // 超长文字仍保留原生键盘和光标导航，原文不作裁剪。
                var measured = TextRenderer.MeasureText(_projectDescriptionInput.Text + " ",
                    _projectDescriptionInput.Font, new Size(_projectDescriptionInput.Width - 8, 100000),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
                int height = Math.Max(EditorPixels(56), Math.Min(EditorPixels(1200), measured.Height + EditorPixels(12)));
                if (Math.Abs(_projectInfoPanel.RowStyles[2].Height - height) < 1) return;
                // 2、滚动宿主按固定行高之和测量，不创建第二个描述输入框。
                _projectInfoPanel.RowStyles[2].Height = height;
                _projectInfoScroll.UpdateScroll();
            }
            finally { _measuringDescription = false; }
        }

        /// <summary>校验失败时展开对应公共页签并显示原始输入。</summary>
        /// <param name="pageIndex">工程信息为 0，工件信息为 1。</param>
        private void ShowInformationPage(int pageIndex)
        {
            _informationSection.Collapsed = false;
            _infoTabs.SelectedIndex = pageIndex;
            UpdateInformationHeight();
        }

        /// <summary>将 96 DPI 逻辑宽度转换为当前编辑区设备像素。</summary>
        private int EditorPixels(int logical)
        {
            return Math.Max(1, (int)Math.Round(logical * editorLayout.DeviceDpi / 96d));
        }

        /// <summary>注册单条分隔区的纯布局交互，并提供操作提示。</summary>
        /// <param name="grip">Designer 中已有的分隔区。</param>
        private void BindEditorGrip(Control grip)
        {
            grip.MouseDown += OnGripMouseDown;
            grip.MouseMove += OnGripMouseMove;
            grip.MouseUp += OnGripMouseUp;
            grip.MouseCaptureChanged += OnGripCaptureChanged;
            grip.DoubleClick += OnGripDoubleClick;
            informationTips.SetToolTip(grip, "左右拖动调整宽度，双击恢复自动布局");
        }

        /// <summary>解除单条分隔区的布局事件，兼容部分初始化后的释放。</summary>
        /// <param name="grip">待解绑的分隔区。</param>
        private void UnbindEditorGrip(Control grip)
        {
            if (grip == null) return;
            grip.MouseDown -= OnGripMouseDown;
            grip.MouseMove -= OnGripMouseMove;
            grip.MouseUp -= OnGripMouseUp;
            grip.MouseCaptureChanged -= OnGripCaptureChanged;
            grip.DoubleClick -= OnGripDoubleClick;
        }

        /// <summary>记录拖动起点；使用屏幕坐标避免分隔区自身移动导致增量抖动。</summary>
        /// <param name="sender">被拖动的分隔区。</param>
        /// <param name="e">鼠标按下事件。</param>
        private void OnGripMouseDown(object sender, MouseEventArgs e)
        {
            if (_released || e.Button != MouseButtons.Left || e.Clicks != 1 ||
                !(sender is Control grip) || (grip != _leftGrip && grip != _rightGrip)) return;
            FinishGripDrag();
            // 1、记录真实已分配列宽，而不是可能因窄窗压缩而未兑现的逻辑偏好。
            _activeGrip = grip;
            _gripStartX = grip.PointToScreen(e.Location).X;
            _gripStartWidth = editorLayout.GetColumnWidths()[grip == _leftGrip ? 0 : 4];
            // 2、捕获鼠标以支持指针离开窄分隔区域后的连续拖动。
            grip.Capture = true;
            grip.BackColor = FireflyTheme.TabAccent;
        }

        /// <summary>根据屏幕位移更新被拖动侧的宽度偏好，另一侧偏好保持不变。</summary>
        /// <param name="sender">捕获鼠标的分隔区。</param>
        /// <param name="e">鼠标移动事件。</param>
        private void OnGripMouseMove(object sender, MouseEventArgs e)
        {
            if (_released || _activeGrip == null || !ReferenceEquals(sender, _activeGrip) ||
                !_activeGrip.Capture || (e.Button & MouseButtons.Left) == 0) return;

            // 1、以起点为基准计算位移，左栏向右变宽，右栏向左变宽。
            int delta = _activeGrip.PointToScreen(e.Location).X - _gripStartX;
            bool left = _activeGrip == _leftGrip;
            if (delta == 0) return;
            int requested = _gripStartWidth + (left ? delta : -delta);
            int width = EditorAvailableWidth();
            int center = EditorCenterReserve(width);
            int other = editorLayout.GetColumnWidths()[left ? 4 : 0];
            int minimum = EditorPixels(left ? 240 : 320);
            int maximum = Math.Min(EditorPixels(left ? 480 : 560), width - center - other);
            // 2、过窄时不接受会覆盖画布的拖动；原偏好仍可在窗口放大后恢复。
            if (maximum < minimum) return;
            requested = Math.Max(minimum, Math.Min(maximum, requested));
            int logical = (int)Math.Round(requested * 96d / Math.Max(1, editorLayout.DeviceDpi));
            if (left) _preferredLeftWidth = logical;
            else _preferredRightWidth = logical;
            UpdateEditorColumns();
        }

        /// <summary>释放鼠标后结束拖动，不执行任何文档命令。</summary>
        /// <param name="sender">分隔区。</param>
        /// <param name="e">鼠标释放事件。</param>
        private void OnGripMouseUp(object sender, MouseEventArgs e)
        {
            if (ReferenceEquals(sender, _activeGrip) && e.Button == MouseButtons.Left)
                FinishGripDrag();
        }

        /// <summary>窗口切换等导致捕获丢失时，清除拖动状态及高亮。</summary>
        /// <param name="sender">分隔区。</param>
        /// <param name="e">捕获变化事件。</param>
        private void OnGripCaptureChanged(object sender, EventArgs e)
        {
            if (ReferenceEquals(sender, _activeGrip) && !_activeGrip.Capture) FinishGripDrag();
        }

        /// <summary>双击仅恢复当前侧的自动宽度，保留另一侧用户选择。</summary>
        /// <param name="sender">双击的分隔区。</param>
        /// <param name="e">双击事件。</param>
        private void OnGripDoubleClick(object sender, EventArgs e)
        {
            if (_released) return;
            FinishGripDrag();
            if (sender == _leftGrip) _preferredLeftWidth = null;
            else if (sender == _rightGrip) _preferredRightWidth = null;
            else return;
            UpdateEditorColumns();
        }

        /// <summary>先清除活动身份，再解除捕获，避免捕获变化回调重入。</summary>
        private void FinishGripDrag()
        {
            var grip = _activeGrip;
            _activeGrip = null;
            if (grip == null || grip.IsDisposed) return;
            grip.BackColor = FireflyTheme.Divider;
            if (grip.Capture) grip.Capture = false;
        }

        /// <summary>扣除两条 DPI 缩放分隔列，得到三个内容列的总预算。</summary>
        /// <returns>非负设备像素宽度。</returns>
        private int EditorAvailableWidth()
        {
            return Math.Max(0, editorLayout.ClientSize.Width - editorLayout.Padding.Horizontal - 2 * EditorPixels(8));
        }

        /// <summary>正常尺寸优先保留 420 逻辑像素；极窄时按剩余空间比例回退。</summary>
        /// <param name="width">三个内容列的总预算。</param>
        /// <returns>画布列的最小预算（未扣除边框）。</returns>
        private int EditorCenterReserve(int width)
        {
            int preferred = EditorPixels(420);
            return Math.Min(preferred, Math.Max(width / 3, width - EditorPixels(240) - EditorPixels(320)));
        }

        /// <summary>在侧栏合理范围内优先给二维画布分配剩余空间。</summary>
        private void UpdateEditorColumns()
        {
            if (_adjustingEditorColumns || _released || Disposing || IsDisposed ||
                editorLayout == null || editorLayout.ColumnStyles.Count != 5) return;
            int width = EditorAvailableWidth();
            if (width <= 0) return;

            // 1、默认沿用紧凑宽度；拖动后的逻辑偏好在缩放和 DPI 变化时保持。
            int minLeft = EditorPixels(240), minRight = EditorPixels(320);
            int left = _preferredLeftWidth.HasValue
                ? EditorPixels(Math.Max(240, Math.Min(480, _preferredLeftWidth.Value)))
                : Math.Max(minLeft, Math.Min(EditorPixels(300), (int)Math.Round(width * 0.21d)));
            int right = _preferredRightWidth.HasValue
                ? EditorPixels(Math.Max(320, Math.Min(560, _preferredRightWidth.Value)))
                : Math.Max(minRight, Math.Min(EditorPixels(390), (int)Math.Round(width * 0.28d)));

            // 2、优先压缩超过侧栏参考最小值的部分；仅在临时空间不足时按比例回退，
            //    不改写用户偏好，恢复宽裕窗口后自动还原。
            int budget = Math.Max(0, width - EditorCenterReserve(width));
            if (left + right > budget)
            {
                if (budget >= minLeft + minRight)
                {
                    int extra = budget - minLeft - minRight;
                    int totalExtra = left + right - minLeft - minRight;
                    left = minLeft + (int)((long)extra * (left - minLeft) / totalExtra);
                    right = budget - left;
                }
                else
                {
                    left = (int)((long)budget * minLeft / (minLeft + minRight));
                    right = budget - left;
                }
            }

            var leftStyle = editorLayout.ColumnStyles[0];
            var rightStyle = editorLayout.ColumnStyles[4];
            int gripWidth = EditorPixels(8);
            if (leftStyle.SizeType == SizeType.Absolute && rightStyle.SizeType == SizeType.Absolute &&
                Math.Abs(leftStyle.Width - left) < 0.5f && Math.Abs(rightStyle.Width - right) < 0.5f &&
                Math.Abs(editorLayout.ColumnStyles[1].Width - gripWidth) < 0.5f &&
                Math.Abs(editorLayout.ColumnStyles[3].Width - gripWidth) < 0.5f)
                return;

            // 3、批量更新列宽，防止两次布局导致闪烁或临时覆盖；不重新创建任何编辑器。
            _adjustingEditorColumns = true;
            editorLayout.SuspendLayout();
            try
            {
                leftStyle.SizeType = SizeType.Absolute;
                leftStyle.Width = left;
                rightStyle.SizeType = SizeType.Absolute;
                rightStyle.Width = right;
                editorLayout.ColumnStyles[1].Width = gripWidth;
                editorLayout.ColumnStyles[3].Width = gripWidth;
            }
            finally
            {
                try { editorLayout.ResumeLayout(true); }
                finally { _adjustingEditorColumns = false; }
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
            _objects.ClipboardChanged += OnClipboardChanged;
            drawingCanvas.EditDraftChanged += OnCanvasDraftChanged;
            if (_session != null) drawingCanvas.DisplaySettingsChanged += OnDisplaySettingsChanged;
            _objects.EditRejected += OnEditRejected;
            _objects.Properties.EditRejected += OnEditRejected;
            _objects.Properties.ImageAssetRequested += OnImageAssetRequested;
            _objects.Properties.ImageAssetDraftChanged += OnImageAssetDraftChanged;
            // 在绑定器完成订阅后连接界面通知；取消事件先由绑定器恢复输入，再刷新底栏。
            propertiesPanel.BasicInfoChanged += OnPropertyDraftPresentationChanged;
            propertiesPanel.BasicCancelRequested += OnPropertyDraftPresentationChanged;
            propertiesPanel.SpecificCancelRequested += OnPropertyDraftPresentationChanged;
            propertiesPanel.PositionPanel.CancelRequested += OnPropertyDraftPresentationChanged;
            visionButton.Click += OnOpenVision;
            discardButton.Click += OnDiscardDraft;
            editorCloseButton.Click += OnCloseRequested;
            // 全宽历史工具沿用同一协调器；未接入的编辑事务保持禁用，不以视觉按钮冒充功能。
            _cmdcopy.Click += OnClipboardCommand;
            _cmdpaste.Click += OnClipboardCommand;
            _cmdundo.Click += OnCommandHistory;
            _cmdredo.Click += OnCommandHistory;
            _cmdmove.Click += OnReferenceTransformCommand;
            _cmdrotate.Click += OnReferenceTransformCommand;
            _cmdscale.Click += OnReferenceTransformCommand;
            _cmdmirror.Click += OnReferenceTransformCommand;
            _cmdskew.Click += OnReferenceTransformCommand;
            propertiesPanel.ReferenceTransformRequested += OpenReferenceTransform;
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
            // 按钮由设计器创建，运行时仅连接事件，不重新创建或覆盖设计器外观。
            _applyProjectButton.Click += OnApplyProject;
            _saveAsButton.Click += OnSaveAsProject;
            // 当前正式工程尚无视觉配置存储契约，避免用户误认为独立示例已经随工程保存。
            visionButton.Enabled = false;
            notice.Text = "保存后可继续编辑；视觉流程配置尚未接入。";
        }

        /// <summary>建立工程级基础信息区；沿用共享主题，不改变原三栏编辑布局。</summary>
        private void ConfigureProjectInfoPanel()
        {
            // 1、设计器负责创建全部输入和页签；这里只装入正式普通工程数据。
            _projectNameInput.Text = _loadedInfo.Name;
            _projectIdInput.Text = _loadedInfo.Id.ToString("D");
            _projectPathInput.Text = _session.FilePath ?? "尚未保存";
            _projectDescriptionInput.Text = _loadedInfo.Description ?? string.Empty;
            _loadedDescriptionText = _projectDescriptionInput.Text;
            _workpieceInputs = new TextBox[] { workpieceNameInput, workpieceMaterialInput,
                workpieceColorInput, workpieceLengthInput, workpieceWidthInput, workpieceHeightInput };
            var values = new[] { _loadedWorkpiece.Name, _loadedWorkpiece.Material, _loadedWorkpiece.Color,
                FormatDescriptionDimension(_loadedWorkpiece.LengthMm), FormatDescriptionDimension(_loadedWorkpiece.WidthMm),
                FormatDescriptionDimension(_loadedWorkpiece.HeightMm) };
            // 2、先装载所有字段，再监听；加载和页签选择均不修改工程草稿。
            for (int i = 0; i < _workpieceInputs.Length; i++)
                _workpieceInputs[i].Text = values[i] ?? string.Empty;
            var reference = _loadedWorkpiece.ReferenceModel;
            workpieceReferenceInput.Text = reference == null ? "未登记参考资料" : reference.FileName + "（已登记引用）";
            _projectNameInput.TextChanged += OnProjectInfoChanged;
            _projectDescriptionInput.TextChanged += OnProjectInfoChanged;
            foreach (var input in _workpieceInputs) input.TextChanged += OnWorkpieceChanged;
            RefreshInformationFeedback();
        }

        /// <summary>刷新只读完整内容提示与各字段校验状态；不修改输入值或工程草稿。</summary>
        private void RefreshInformationFeedback()
        {
            if (_workpieceInputs == null || informationTips == null) return;
            // 1、只读字段保留原生选择复制能力；长文本通过提示查看，不截断保存内容。
            informationTips.SetToolTip(_projectIdInput, _projectIdInput.Text);
            informationTips.SetToolTip(_projectPathInput, _projectPathInput.Text);
            informationTips.SetToolTip(workpieceReferenceInput, workpieceReferenceInput.Text);
            // 折叠时仍显示当前草稿名称；正式名称及文件以原保存事务为准。
            _informationSection.Title = "工程基础信息 · " +
                (string.IsNullOrWhiteSpace(_projectNameInput.Text) ? "未填写名称" : _projectNameInput.Text.Trim());

            // 2、每个字段独立反馈；保持原始文字，未知尺寸仍为空。
            SetInformationFeedback(_projectNameInput, projectNameLabel, "工程名称",
                string.IsNullOrWhiteSpace(_projectNameInput.Text) ? "工程名称不能为空。" : null, "必填");
            var labels = new[] { workpieceLengthLabel, workpieceWidthLabel, workpieceHeightLabel };
            var captions = new[] { "长度 (mm)", "宽度 (mm)", "高度 (mm)" };
            for (int i = 0; i < labels.Length; i++)
            {
                var input = _workpieceInputs[i + 3];
                bool valid = TryReadDescriptionDimension(input.Text, out var ignored);
                SetInformationFeedback(input, labels[i], captions[i],
                    valid ? null : "请输入有限正数，或留空表示未知。", "可为空，单位 mm");
            }
        }

        /// <summary>统一字段标签、可访问描述及提示；星号与文字同时表达错误，不仅依靠颜色。</summary>
        private void SetInformationFeedback(TextBox input, Label label, string caption, string error, string hint)
        {
            bool invalid = !string.IsNullOrEmpty(error);
            label.Text = invalid ? caption + " *" : caption;
            label.ForeColor = invalid ? FireflyTheme.InputInvalidText : FireflyTheme.MutedText;
            input.AccessibleDescription = invalid ? error : hint;
            informationTips.SetToolTip(input, input.AccessibleDescription);
        }

        /// <summary>保存校验失败时定位首个非法尺寸，保留全部输入供用户修改。</summary>
        private void FocusFirstInvalidDimension()
        {
            if (_workpieceInputs == null) return;
            ShowInformationPage(1);
            for (int i = 3; i < _workpieceInputs.Length; i++)
            {
                if (TryReadDescriptionDimension(_workpieceInputs[i].Text, out var ignored)) continue;
                _workpieceInputs[i].Focus();
                return;
            }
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
            RefreshInformationFeedback();
            if (!TryReadWorkpiece(out var description))
            {
                UpdateErrorStatus("工件描述尺寸须为空或有限正数（mm）。");
                return;
            }
            _presenter.UpdateWorkpieceDescription(description);
            UpdateStatus(null);
        }

        /// <summary>未修改说明时保留归档原文，避免控件换行规范化改变内容。</summary>
        private string GetProjectDescription() =>
            string.Equals(_projectDescriptionInput.Text, _loadedDescriptionText, StringComparison.Ordinal)
                ? _loadedInfo.Description : _projectDescriptionInput.Text;

        /// <summary>有效输入更新活动草稿；空名称保留界面内容并阻止保存。</summary>
        private void OnProjectInfoChanged(object sender, EventArgs e)
        {
            if (!CanReadEditorState || _applied || _presenter == null) return;
            RefreshInformationFeedback();
            UpdateDescriptionHeight();
            if (string.IsNullOrWhiteSpace(_projectNameInput.Text))
            {
                UpdateErrorStatus("工程名称不能为空。");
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
                    UpdateErrorStatus("工程名称不能为空。");
                    if (_infoTabs != null) ShowInformationPage(0);
                    _projectNameInput.Focus();
                    return false;
                }
                if (_workpieceInputs != null && !TryReadWorkpiece(out var description))
                {
                    UpdateErrorStatus("工件描述尺寸须为空或有限正数（mm）。");
                    RefreshInformationFeedback();
                    FocusFirstInvalidDimension();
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
                    UpdateErrorStatus(result == ProjectEditorApplyResult.PendingEdits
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
                UpdateErrorStatus("工程保存失败：" + ex.Message);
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
            RefreshInformationFeedback();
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
            catch
            {
                // 外部 FormClosing 订阅者、状态读取或确认逻辑发生异常时，
                // 本次关闭不得被解释为已获得放弃授权；异常仍交给原调用方处理。
                e.Cancel = true;
                throw;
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
            // 顶部剪贴板入口只在运行时接入；部分初始化失败也可安全解绑。
            if (_cmdcopy != null) _cmdcopy.Click -= OnClipboardCommand;
            if (_cmdpaste != null) _cmdpaste.Click -= OnClipboardCommand;
            if (propertiesPanel != null) propertiesPanel.ReferenceTransformRequested -= OpenReferenceTransform;
            foreach (var button in new[] { _cmdmove, _cmdrotate, _cmdscale, _cmdmirror, _cmdskew })
                if (button != null) button.Click -= OnReferenceTransformCommand;
            FinishGripDrag();
            UnbindEditorGrip(_leftGrip);
            UnbindEditorGrip(_rightGrip);
            if (editorLayout != null) editorLayout.SizeChanged -= OnEditorLayoutSizeChanged;
            if (_informationSection != null) _informationSection.CollapsedChanged -= OnInformationCollapsedChanged;
            if (_projectDescriptionInput != null) _projectDescriptionInput.SizeChanged -= OnDescriptionLayoutChanged;
            foreach (var label in new[] { notice, sessionStatus, actionStatus })
                if (label != null) label.TextChanged -= OnStatusTextChanged;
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
                _objects.ClipboardChanged -= OnClipboardChanged;
                drawingCanvas.EditDraftChanged -= OnCanvasDraftChanged;
                _objects.EditRejected -= OnEditRejected;
                _objects.Properties.EditRejected -= OnEditRejected;
                _objects.Properties.ImageAssetRequested -= OnImageAssetRequested;
                _objects.Properties.ImageAssetDraftChanged -= OnImageAssetDraftChanged;
                propertiesPanel.BasicInfoChanged -= OnPropertyDraftPresentationChanged;
                propertiesPanel.BasicCancelRequested -= OnPropertyDraftPresentationChanged;
                propertiesPanel.SpecificCancelRequested -= OnPropertyDraftPresentationChanged;
                propertiesPanel.PositionPanel.CancelRequested -= OnPropertyDraftPresentationChanged;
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
            // 正式集合、两条历史栈、当前暂存资源和剪贴板图片版本都必须保留。
            _imageAssets.PruneUnreferenced(_collection.GetReferencedImageAssets()
                .Concat(new[]{_stagedImageAsset,_objects.Properties.CurrentImageAsset,_objects.ClipboardImageAsset}));
            UpdateStatus(null);
        }
        private void OnCanvasDraftChanged(object sender,EventArgs e) => UpdateStatus(null);

        /// <summary>已有属性输入和取消通知只触发显示刷新，不提交对象或改变草稿。</summary>
        private void OnPropertyDraftPresentationChanged(object sender, EventArgs e)
        {
            if (!CanReadEditorState || _objects == null || _applied) return;
            // 绑定器先处理取消；读取真实待应用状态，而非单独维护一个可能过期的布尔值。
            // 仍存在的属性拒绝原因不被普通显示刷新覆盖。
            string error = _objects.Properties.LastError;
            if (!string.IsNullOrEmpty(error)) UpdateErrorStatus(error);
            else UpdateStatus(null);
        }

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

        /// <summary>将状态原文同步至独立提示组件及辅助访问描述，不影响业务状态。</summary>
        private void OnStatusTextChanged(object sender, EventArgs e)
        {
            if (_released || IsDisposed || Disposing || statusTips == null || !(sender is Label label)) return;
            if (!ReferenceEquals(label, notice) && !ReferenceEquals(label, sessionStatus) &&
                !ReferenceEquals(label, actionStatus)) return;
            statusTips.SetToolTip(label, label.Text);
            label.AccessibleDescription = label.Text;
        }

        /// <summary>明确的校验或保存错误使用公共错误色；不解析提示字符串推断严重度。</summary>
        private void UpdateErrorStatus(string message)
        {
            RefreshStatus(message, true);
        }

        /// <summary>刷新普通操作反馈和会话摘要；保留原事件入口。</summary>
        private void UpdateStatus(string message)
        {
            RefreshStatus(message, false);
        }

        /// <summary>剪贴板快照变化不修改正式集合，但需更新按钮及释放旧快照独占图片。</summary>
        private void OnClipboardChanged(object sender, EventArgs e)
        {
            if (!CanReadEditorState) return;
            OnViewRefreshed(sender, e);
        }

        /// <summary>顶部按钮与对象快捷键共用的入口，遵守窗口及草稿生命周期。</summary>
        private void OnClipboardCommand(object sender, EventArgs e)
        {
            // 1、保存或关闭期间不接受新编辑；不绕过协调器的版本保护。
            if (!CanReadEditorState || _applied || _saving || _checkingClose || _objects == null) return;
            if (ReferenceEquals(sender, _cmdcopy))
            {
                if (_objects.TryCopySelection()) UpdateStatus("已复制对象。");
            }
            else if (ReferenceEquals(sender, _cmdpaste))
            {
                if (_objects.TryPasteClipboard()) UpdateStatus("已粘贴独立对象。");
            }
        }

        /// <summary>仅在普通非文字输入区域接管对象复制粘贴快捷键。</summary>
        /// <param name="msg">原始窗口消息。</param>
        /// <param name="keyData">完整按键和修饰键。</param>
        /// <returns>对象命令已处理为 true；其他情况保留原生控件行为。</returns>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // 1、精确匹配组合键；文字框、下拉输入和数字输入继续处理系统剪贴板。
            bool copy = keyData == (Keys.Control | Keys.C);
            bool paste = keyData == (Keys.Control | Keys.V);
            if ((!copy && !paste) || !CanReadEditorState || _objects == null || IsTextClipboardFocus())
                return base.ProcessCmdKey(ref msg, keyData);

            // 2、无选择或草稿阻塞时也消费对象快捷键，禁止误触其他编辑路径。
            OnClipboardCommand(copy ? _cmdcopy : _cmdpaste, EventArgs.Empty);
            return true;
        }

        /// <summary>沿焦点控件的实际父链识别原生文本编辑区域。</summary>
        private bool IsTextClipboardFocus()
        {
            // 只沿包含焦点的分支查找，兼容嵌套公共控件内的原生编辑器。
            Control current = this;
            while (current != null)
            {
                if (current is TextBoxBase || current is ComboBox || current is UpDownBase || current is DataGridView)
                    return true;
                current = current.Controls.Cast<Control>().FirstOrDefault(child => child.ContainsFocus);
            }
            return false;
        }

        /// <summary>全宽工具栏历史请求沿用对象协调器及当前草稿保护。</summary>
        private void OnCommandHistory(object sender, EventArgs e)
        {
            if (!CanReadEditorState || _applied || _objects == null || HasPendingEdits) return;
            if (ReferenceEquals(sender, _cmdundo)) _objects.TryUndo();
            else if (ReferenceEquals(sender, _cmdredo)) _objects.TryRedo();
            UpdateStatus(null);
        }

        /// <summary>顶部五个图标与右侧共用同一个参考预览入口。</summary>
        private void OnReferenceTransformCommand(object sender, EventArgs e)
        {
            if (ReferenceEquals(sender, _cmdmove)) OpenReferenceTransform(TransformKind.Move);
            else if (ReferenceEquals(sender, _cmdrotate)) OpenReferenceTransform(TransformKind.Rotate);
            else if (ReferenceEquals(sender, _cmdscale)) OpenReferenceTransform(TransformKind.Scale);
            else if (ReferenceEquals(sender, _cmdmirror)) OpenReferenceTransform(TransformKind.Mirror);
            else if (ReferenceEquals(sender, _cmdskew)) OpenReferenceTransform(TransformKind.Skew);
        }

        /// <summary>读取当前选中对象的一份独立位置快照，打开公共参数控件参考预览。</summary>
        private void OpenReferenceTransform(TransformKind kind)
        {
            if (!CanReadEditorState || _applied || _objects == null || !_objects.SelectedId.HasValue) return;
            // 1、已有草稿应继续保留，不能被预览入口隐式应用或清空。
            if (HasPendingEdits)
            {
                UpdateStatus("请先处理当前未应用属性或画布输入，再打开参考预览。");
                return;
            }
            if(!_objects.CanUseGeometricTransform(kind))
            {
                UpdateStatus("当前对象不支持此几何变换。");
                return;
            }
            var selected = _collection.GetSnapshot().FirstOrDefault(item => item.Id == _objects.SelectedId.Value);
            if (selected == null || !_collection.TryGetVersion(selected.Id,out var version)) return;
            // 2、冻结本次选择与集合版本。弹窗只通过协调器提交，不直接修改集合。
            var baseline=ObjectPlacementAdapter.Read(selected);
            long revision=_collection.Revision;
            bool forceUniform=selected is ImageObject image&&image.Display.LockAspectRatio;
            using (var dialog = new ReferenceTransformDialog(baseline,kind,revision,version,_objects,forceUniform,
                _sessionImages == null ? (IImageAssetResolver)_imageAssets : _sessionImages))
                dialog.ShowDialog(this);
        }

        /// <summary>独立二维对象候选预览，复用正式画布渲染器及公共参数页。</summary>
        private sealed class ReferenceTransformDialog : FireflyForm
        {
            private readonly GeometricTransformControl _parameters;
            private readonly PlacementSnapshot _baseline;
            private readonly Panel _preview;
            private readonly Label _status;
            private readonly long _revision;
            private readonly ObjectVersionStamp _version;
            private readonly ObjectListCoordinator _coordinator;
            private readonly CanvasScene _original;
            private readonly CanvasSceneRenderer _renderer;

            /// <summary>创建带版本保护的双目标编辑窗口；保留无资源宿主的兼容构造。</summary>
            public ReferenceTransformDialog(PlacementSnapshot baseline, TransformKind kind,long revision,
                ObjectVersionStamp version,ObjectListCoordinator coordinator,bool forceUniform)
                : this(baseline,kind,revision,version,coordinator,forceUniform,null)
            {
            }

            /// <summary>捕获原稿并复用工程资源解析器；不接管资源生命周期。</summary>
            public ReferenceTransformDialog(PlacementSnapshot baseline, TransformKind kind,long revision,
                ObjectVersionStamp version,ObjectListCoordinator coordinator,bool forceUniform,IImageAssetResolver resolver)
            {
                _baseline = baseline;
                _revision=revision;_version=version;_coordinator=coordinator;
                _original=coordinator.CaptureGeometricSource(revision,version);
                _renderer=CanvasSceneRenderer.CreateScreenPreview(resolver);
                Text = "几何变换 · 二维对象编辑";
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                ShowLanguageButton = false;
                ShowMinimizeButton = false;
                ShowMaximizeButton = false;
                ClientSize = new Size(760, 490);
                MinimumSize = new Size(640, 440);
                // 1、公共参数面板保留五种原有输入页，不重新开发参数控件。
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2,
                    Padding = new Padding(8), BackColor = FireflyTheme.ContentBack };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
                _parameters = new GeometricTransformControl { Dock = DockStyle.Fill };
                _parameters.UseEditPreview(baseline,(parameters,target)=>TryBuildRequest(parameters,target,out _,out _),forceUniform);
                _parameters.SelectKind(kind);
                _preview = new Panel { Dock = DockStyle.Fill, BackColor = FireflyTheme.ReferenceCanvasBack,
                    Margin = new Padding(6) };
                _status = new Label { Dock = DockStyle.Fill, ForeColor = FireflyTheme.MutedText,
                    TextAlign = ContentAlignment.MiddleLeft, Font = FireflyTheme.UiFont };
                layout.Controls.Add(_parameters, 0, 0);
                layout.Controls.Add(_preview, 1, 0);
                layout.Controls.Add(_status, 0, 1);
                layout.SetColumnSpan(_status, 2);
                contentHost.Controls.Add(layout);
                // 2、预览变化和视口尺寸变化仅触发绘制，不触碰工程原稿。
                _parameters.PreviewStateChanged += OnPreviewChanged;
                _parameters.ApplyRequested += OnTransformApply;
                _preview.Paint += OnPreviewPaint;
                _preview.Resize += OnPreviewChanged;
            }

            /// <summary>从冻结基线构建一次请求，并由正式协调器只读验证对象能力。</summary>
            private bool TryBuildRequest(TransformParametersSnapshot parameters,TransformApplyTarget target,
                out GeometricTransformRequest request,out string error)
            {
                request=null;
                error=null;
                try
                {
                    request=new GeometricTransformRequest(_revision,_version,_baseline,parameters,target);
                    return _coordinator.CanPreviewGeometricTransform(request,out error);
                }
                catch(ArgumentException ex){error=ex.Message;}
                catch(InvalidOperationException ex){error=ex.Message;}
                catch(NotSupportedException ex){error=ex.Message;}
                return false;
            }

            /// <summary>明确应用原对象或变换副本；成功关闭窗口，失败保留输入与错误提示。</summary>
            private void OnTransformApply(object sender,TransformApplyEventArgs e)
            {
                if(!TryBuildRequest(e.Parameters,e.Target,out var request,out var error))
                {
                    _status.Text=error;
                    return;
                }
                if(_coordinator.TryApplyGeometricTransform(request))
                {
                    DialogResult=DialogResult.OK;
                    Close();
                }
                else _status.Text=_coordinator.LastError;
            }

            /// <summary>刷新独立参考图像。</summary>
            private void OnPreviewChanged(object sender, EventArgs e)
            {
                _preview.Invalidate();
            }

            /// <summary>同一比例、同一坐标中心分栏显示原稿和正式候选；无效输入只显示原稿。</summary>
            private void OnPreviewPaint(object sender, PaintEventArgs e)
            {
                var size=new Size((_preview.ClientSize.Width-12)/2,_preview.ClientSize.Height-32);
                if(size.Width<16||size.Height<16)return;
                CanvasScene candidate=null;
                string error=null;
                try
                {
                    // 1、每次从同一正式版本重算候选，关闭实时预览时只绘制原稿。
                    if(TryBuildRequest(_parameters.CaptureParameters(),TransformApplyTarget.Original,out var request,out error)
                        &&_parameters.LivePreview)
                        _coordinator.TryGetGeometricPreview(request,out candidate,out error);
                }
                catch(ArgumentException ex){error=ex.Message;}
                catch(InvalidOperationException ex){error=ex.Message;}
                catch(NotSupportedException ex){error=ex.Message;}
                // 2、先以参考边界确定共同视图，再使用实际渲染记录校正未知或旋转后的边界。
                //    只使用屏幕显示范围，不读取或生成任何设备数据。
                var all=_original.Items.Concat(candidate==null?Enumerable.Empty<CanvasReference>():candidate.Items);
                var view=new CanvasViewport();
                view.Fit(all.Min(x=>x.Placement.MinX),all.Min(x=>x.Placement.MinY),
                    all.Max(x=>x.Placement.MinX+x.Placement.Width.GetValueOrDefault()),
                    all.Max(x=>x.Placement.MinY+x.Placement.Height.GetValueOrDefault()),size);
                using(var left=new Bitmap(size.Width,size.Height))
                using(var right=new Bitmap(size.Width,size.Height))
                {
                    var a=RenderPreviewPane(left,_original,view);
                    RectangleF b=candidate==null?a:RenderPreviewPane(right,candidate,view);
                    var bounds=RectangleF.Union(a,b);
                    view.ToWorld(new PointF(bounds.Left,bounds.Bottom),size,out double minX,out double minY);
                    view.ToWorld(new PointF(bounds.Right,bounds.Top),size,out double maxX,out double maxY);
                    view.Fit(minX,minY,maxX,maxY,size);
                    RenderPreviewPane(left,_original,view);
                    if(candidate!=null)RenderPreviewPane(right,candidate,view);
                    // 3、分栏绘制避免叠加遮挡；没有有效候选时不绘制上次的图像。
                    e.Graphics.DrawImageUnscaled(left,4,26);
                    if(candidate!=null)e.Graphics.DrawImageUnscaled(right,size.Width+8,26);
                    using(var brush=new SolidBrush(FireflyTheme.MutedText))
                    {
                        e.Graphics.DrawString("原对象",Font,brush,4,4);
                        e.Graphics.DrawString(candidate!=null?"变换候选":"无候选",Font,brush,size.Width+8,4);
                    }
                }
                _status.Text=error!=null?"当前不可应用："+error:
                    (_parameters.LivePreview?"原稿 / 候选同一视图比例；资源缺失沿用画布占位。":"实时预览已关闭。")+
                    " 确认应用前不修改对象。";
            }

            /// <summary>用主画布类型渲染器绘制单独画面并读取实际屏幕边界，不发布命中帧。</summary>
            private RectangleF RenderPreviewPane(Bitmap bitmap,CanvasScene scene,CanvasViewport view)
            {
                var frame=new CanvasRenderFrame(scene,view,bitmap.Size,null);
                using(var graphics=Graphics.FromImage(bitmap))
                {
                    graphics.Clear(_preview.BackColor);
                    graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    _renderer.Draw(graphics,frame,Font);
                }
                return frame.TryGetDisplayBounds(_version.ObjectId,out var bounds)?bounds:
                    frame.GetReferenceFrame(scene.Items[0]);
            }

            /// <summary>解除独立预览事件，公共控件由基类释放。</summary>
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    if (_parameters != null)
                    {
                        _parameters.PreviewStateChanged -= OnPreviewChanged;
                        _parameters.ApplyRequested -= OnTransformApply;
                    }
                    if (_preview != null)
                    {
                        _preview.Paint -= OnPreviewPaint;
                        _preview.Resize -= OnPreviewChanged;
                    }
                }
                base.Dispose(disposing);
            }
        }

        /// <summary>独立展示选中状态、编辑状态与操作反馈，不更改会话或草稿。</summary>
        private void RefreshStatus(string message, bool error)
        {
            if (_released || IsDisposed || Disposing) return;

            // 历史按钮与原有草稿状态同步，不在存在待应用内容时绕过保护。
            bool historyAllowed = CanReadEditorState && !_applied && _objects != null && !HasPendingEdits;
            _cmdundo.Enabled = historyAllowed && _objects.CanUndo;
            _cmdredo.Enabled = historyAllowed && _objects.CanRedo;
            // 剪贴板查询与历史共用草稿保护；粘贴不依赖当前是否有选择。
            _cmdcopy.Enabled = historyAllowed && _objects.CanCopySelection;
            _cmdpaste.Enabled = historyAllowed && _objects.CanPasteClipboard;
            // 顶部及右侧使用同一对象能力判定；入口禁用不能替代事务版本检查。
            Func<TransformKind,bool> available=kind=>historyAllowed&&_objects.CanUseGeometricTransform(kind);
            _cmdmove.Enabled=available(TransformKind.Move);
            _cmdrotate.Enabled=available(TransformKind.Rotate);
            _cmdscale.Enabled=available(TransformKind.Scale);
            _cmdmirror.Enabled=available(TransformKind.Mirror);
            _cmdskew.Enabled=available(TransformKind.Skew);
            propertiesPanel.SetReferenceTransformAvailable(available);
            // 1、选择由协调器确认；不从输入中的暂存名称推断正式选择。
            string selection = _objects != null && _objects.SelectedId.HasValue ? "已选中对象" : "未选择对象";
            string pending = HasPendingEdits ? "  |  存在未应用编辑" : string.Empty;
            sessionStatus.Text = "对象：" + _collection.Count +
                "  |  " + selection +
                "  |  " + (_session == null
                    ? (HasUnsavedWork ? "存在未保存内容" : "临时空工程")
                    : (_applied ? "工程已保存" : _session.FilePath == null ? "尚未首次保存" : HasUnsavedWork ? "存在未保存编辑" : "工程草稿无修改")) + pending;

            // 2、持续无效的工程字段优先于普通说明；即使其他区域刷新也不能显示为正常。
            string validation = null;
            if (_workpieceInputs != null)
            {
                if (string.IsNullOrWhiteSpace(_projectNameInput.Text)) validation = "工程名称不能为空。";
                else if (!TryReadWorkpiece(out var ignored)) validation = "工件描述尺寸须为空或有限正数（mm）。";
            }

            if (!error && string.IsNullOrEmpty(message) && validation != null)
            {
                message = validation;
                error = true;
            }
            bool waiting = !error && string.IsNullOrEmpty(message) && HasPendingEdits;
            // 3、明确错误、未应用状态、普通说明分层显示；保留调用方原文。
            actionStatus.ForeColor = error ? FireflyTheme.InputInvalidText :
                waiting ? FireflyTheme.ReferenceHintText : FireflyTheme.MutedText;
            actionStatus.Text = !string.IsNullOrEmpty(message) ? message :
                waiting ? "存在尚未应用的属性或画布编辑。" :
                (_session == null ? "离线参考编辑；工程保存尚未接入。" : "工程保存成功后更新正式数据。");
        }

        #endregion
    }
}
