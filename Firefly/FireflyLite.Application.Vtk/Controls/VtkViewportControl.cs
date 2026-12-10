using System;
using System.Diagnostics;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Kitware.VTK;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 独立的通用离线 STL / PLY 浏览控件。所有原生对象仅在 UI 线程访问；
    /// 不引用工程、业务、设备或加工模块。
    /// </summary>
    [ToolboxItem(true)]
    public partial class VtkViewportControl : System.Windows.Forms.UserControl
    {
        #region 字段与资源所有权

        /// <summary>
        /// 宿主提供的窗口外观；字体仍由宿主拥有。
        /// </summary>
        private readonly VtkViewAppearance _appearance;
        /// <summary>
        /// 原生窗口控件，由 WinForms 基类最终释放。
        /// </summary>
        private RenderWindowControl _view;

        /// <summary>用于在宿主窗口销毁原生句柄前释放视口的关闭事件来源。</summary>
        private Form _hostForm;

        /// <summary>独立浏览工具栏，宿主也可以配置为只显示渲染区。</summary>
        private readonly FlowLayoutPanel _commands;
        /// <summary>
        /// 同一 UI 线程中的主动刷新和低频诊断调度。
        /// </summary>
        private readonly Timer _refreshTimer, _diagnosticsTimer;
        /// <summary>
        /// 操作反馈、低频渲染统计与当前模型摘要；三者分别更新，避免错误覆盖模型身份。
        /// </summary>
        private readonly Label _status, _diagnostics, _modelInfo;
        /// <summary>
        /// 普通浏览工具栏命令，统一由 UpdateCommands 根据视口和模型状态更新。
        /// </summary>
        private readonly Button _open, _fit, _surface, _wire, _points, _projection, _clear, _axes;
        /// <summary>
        /// 屏幕点大小输入框，不代表模型几何尺寸。
        /// </summary>
        private readonly NumericUpDown _pointSize;
        /// <summary>
        /// 当前窗口独立的显示偏好，跨模型加载保留，不跨窗口共享。
        /// </summary>
        private readonly VtkViewPreferences _preferences = new VtkViewPreferences();
        /// <summary>
        /// 失败回滚输入值期间抑制 ValueChanged 递归处理。
        /// </summary>
        private bool _restoringPointSize;
        /// <summary>
        /// 视口拥有的方向标识控制器，早于原生交互器释放。
        /// </summary>
        private VtkOrientationMarker _orientation;
        /// <summary>
        /// 借用 Renderer 的普通浏览相机控制器，不拥有原生相机。
        /// </summary>
        private VtkCameraController _camera;
        /// <summary>
        /// 显示 Renderer；仅自行创建时拥有释放权。
        /// </summary>
        private vtkRenderer _renderer;
        /// <summary>
        /// 记录 Renderer 是否由当前控件创建，防止释放宿主默认 Renderer。
        /// </summary>
        private bool _ownsRenderer;
        /// <summary>
        /// 当前视口拥有的显示场景，仅负责模型管线。
        /// </summary>
        private VtkSceneRenderer _scene;
        /// <summary>
        /// 永久释放标记；设置后不再接受刷新或浏览命令。
        /// </summary>
        private bool _released;
        /// <summary>
        /// 主动刷新状态机与固定容量耗时统计；仅 UI 线程访问。
        /// </summary>
        private readonly RenderRefreshTracker _refresh = new RenderRefreshTracker();
        /// <summary>
        /// 初始化成功且未因资源清理异常失效的可用状态。
        /// </summary>
        private bool _rendererReady;
        /// <summary>
        /// 原生初始化是否已实际开始；失败后保留诊断，禁止复用部分初始化的资源。
        /// </summary>
        private bool _initializationAttempted;

        #endregion

        #region 只读诊断属性

        /// <summary>
        /// 是否已初始化且未释放。
        /// </summary>
        [Browsable(false)]
        public bool RendererReady => !_released && _rendererReady;
        /// <summary>
        /// 主动渲染成功次数。
        /// </summary>
        internal long SuccessfulRenders => _refresh.Succeeded;
        /// <summary>
        /// 主动渲染失败次数。
        /// </summary>
        internal long FailedRenders => _refresh.Failed;
        /// <summary>
        /// 普通操作反馈。
        /// </summary>
        [Browsable(false)]
        public string StatusText => _status.Text;

        /// <summary>
        /// 当前模型摘要，供嵌入宿主显示。
        /// </summary>
        [Browsable(false)]
        public string ModelSummary => _modelInfo.Text;

        /// <summary>
        /// 最近一次成功加载的模型摘要，清空场景后重置。
        /// </summary>
        [Browsable(false)]
        public ModelDisplayInfo CurrentModelInfo { get; private set; }
        /// <summary>
        /// 永久关闭时捕获的普通清理异常。
        /// </summary>
        internal AggregateException CleanupError { get; private set; }

        #endregion

        #region 构造与界面初始化

        /// <summary>显示视口左上角的模型摘要。</summary>
        [Category("外观")]
        [DefaultValue(true)]
        public bool ShowModelInfo
        {
            get => _showModelInfo;
            set
            {
                _showModelInfo = value;
                modelInfoOverlay.Visible = value;
            }
        }

        /// <summary>记录模型摘要的显隐设置。</summary>
        private bool _showModelInfo = true;

        /// <summary>显示视口右上角的相机视角按钮。</summary>
        [Category("外观")]
        [DefaultValue(true)]
        public bool ShowViewPad
        {
            get => _showViewPad;
            set
            {
                _showViewPad = value;
                viewPad.Visible = value;
            }
        }

        /// <summary>记录视角按钮的显隐设置。</summary>
        private bool _showViewPad = true;

        /// <summary>是否显示控件自带的工具栏和状态区。</summary>
        [Category("外观")]
        [DefaultValue(true)]
        public bool ShowViewerChrome
        {
            get => _showViewerChrome;
            set
            {
                // 1、同步自带工具栏和状态区的可见性。
                _showViewerChrome = value;
                _commands.Visible = value;
                _status.Visible = value;
                _modelInfo.Visible = value;
                _diagnostics.Visible = value;

                // 2、隐藏诊断时也停止它的定时刷新。
                if (RendererReady && value)
                    _diagnosticsTimer.Start();
                else
                    _diagnosticsTimer.Stop();
            }
        }

        /// <summary>保留工具栏设置，避免受父控件可见性影响。</summary>
        private bool _showViewerChrome = true;

        /// <summary>为 WinForms 工具箱和设计器提供默认构造入口。</summary>
        public VtkViewportControl() : this(new VtkViewAppearance(
            SystemFonts.MessageBoxFont, Color.FromArgb(42, 44, 70),
            Color.FromArgb(232, 237, 248), Color.FromArgb(163, 178, 201),
            Color.FromArgb(34, 35, 55), Color.FromArgb(54, 58, 90),
            Color.FromArgb(220, 227, 241), Color.FromArgb(102, 105, 129),
            Color.FromArgb(70, 74, 100), Color.FromArgb(42, 46, 73)))
        {
        }

        /// <summary>
        /// 建立主题一致的浏览控件；由独立窗口在首次 Shown 时显式初始化场景。
        /// </summary>
        /// <param name="appearance">独立宿主提供的只读外观。</param>
        /// <param name="embedded">由宿主提供工具栏和状态区时为 true。</param>
        public VtkViewportControl(VtkViewAppearance appearance, bool embedded = false)
        {
            InitializeComponent();
            // 1、外观与渲染分离，保持宿主共享字体的所有权。
            _appearance = appearance ?? throw new ArgumentNullException(nameof(appearance));
            Font = _appearance.Font;
            ForeColor = _appearance.Text;
            BackColor = _appearance.WindowBack;

            _status = new Label { Dock = DockStyle.Bottom, Height = 34, Text = "等待视口初始化",
                TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            // 模型身份与操作反馈独立：无效文件、取消选择和普通操作错误不覆盖已有模型摘要。
            _modelInfo = new Label { Dock = DockStyle.Bottom, Height = 30, Text = "当前模型：无",
                ForeColor = _appearance.MutedText, AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft };
            _diagnostics = new Label { Dock = DockStyle.Bottom, Height = 30,
                Text = "主动渲染统计：暂无样本", AutoEllipsis = true,
                ForeColor = _appearance.MutedText, TextAlign = ContentAlignment.MiddleLeft };
            // 窄窗口自动换行，避免必须横向滚动才能找到普通浏览操作。
            _commands = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(5),
                WrapContents = true };
            _open = MakeButton("打开模型", OpenFile);
            _fit = MakeButton("适应视图", FitView);
            _surface = MakeButton("实体", ShowSurface);
            _wire = MakeButton("线框", ShowWireframe);
            _points = MakeButton("点显示", (s, e) => SetDisplayMode(DisplayMode.Points));
            _projection = MakeButton("正交视图", ToggleProjection);
            _clear = MakeButton("清空", ClearModel);
            _axes = MakeButton("显示方向标识", ToggleOrientation);
            _pointSize = new NumericUpDown
            {
                Minimum = VtkViewPreferences.MinPointSize, Maximum = VtkViewPreferences.MaxPointSize,
                Value = _preferences.PointSize, Width = 58, BackColor = _appearance.InputFill,
                ForeColor = ForeColor, AccessibleName = "屏幕点大小"
            };
            _pointSize.ValueChanged += PointSizeChanged;
            _commands.Controls.AddRange(new Control[] { _open, _fit, _surface, _wire, _points, _projection, _axes, _clear,
                new Label { Text = "点大小", AutoSize = true, Margin = new Padding(6, 8, 0, 0) }, _pointSize });
            Controls.Add(_diagnostics);
            Controls.Add(_modelInfo);
            Controls.Add(_status);
            Controls.Add(_commands);

            // 只合并本窗口主动提出的刷新请求，VTK 原生鼠标交互仍由其自身处理。
            _refreshTimer = new Timer { Interval = 16 };
            _refreshTimer.Tick += FlushRender;
            // 诊断显示单独低频刷新，避免在每次主动 Render 后排序和构造字符串。
            _diagnosticsTimer = new Timer { Interval = 250 };
            _diagnosticsTimer.Tick += RefreshDiagnostics;
            BindViewportOverlays();
            ShowViewerChrome = !embedded;
            UpdateCommands();
        }

        /// <summary>生成风格统一的普通浏览命令按钮。</summary>
        /// <param name="text">按钮可见文字及初始辅助访问名称。</param>
        /// <param name="handler">普通浏览命令的 Click 事件处理方法。</param>
        /// <returns>已绑定事件并应用宿主配色的按钮。</returns>
        private Button MakeButton(string text, EventHandler handler)
        {
            var button = new Button { Text = text, AutoSize = true, Height = 32,
                FlatStyle = FlatStyle.Flat, BackColor = _appearance.SecondaryButtonBack,
                ForeColor = _appearance.ActionButtonText, UseVisualStyleBackColor = false,
                AccessibleName = text };
            button.FlatAppearance.BorderColor = _appearance.SecondaryButtonBorder;
            button.FlatAppearance.MouseOverBackColor = _appearance.SecondaryButtonHover;
            button.FlatAppearance.MouseDownBackColor = _appearance.SecondaryButtonPressed;
            button.Click += handler;
            return button;
        }

        #endregion

        #region 视口角落控件

        /// <summary>统一角落面板配色并绑定相机快捷操作。</summary>
        private void BindViewportOverlays()
        {
            // 1、使用宿主主题提供的颜色，公共组件无需引用主界面样式程序集。
            modelInfoOverlay.ForeColor = _appearance.MutedText;
            viewCaption.ForeColor = _appearance.MutedText;
            foreach (var button in new[] { leftView, topView, rightView, frontView, defaultView, backView })
            {
                button.NormalBackColor = _appearance.SecondaryButtonBack;
                button.TextColor = _appearance.ActionButtonText;
                button.NormalBorderColor = _appearance.SecondaryButtonBorder;
                button.NormalHoverBackColor = _appearance.SecondaryButtonHover;
                button.NormalPressedBackColor = _appearance.SecondaryButtonPressed;
            }

            // 2、快捷按钮仅改变相机方向。
            leftView.Click += (s, e) => OrientView(-1, 0, 0);
            topView.Click += (s, e) => OrientView(0, 0, 1);
            rightView.Click += (s, e) => OrientView(1, 0, 0);
            frontView.Click += (s, e) => OrientView(0, -1, 0);
            defaultView.Click += (s, e) => OrientView(1, -1, 1);
            backView.Click += (s, e) => OrientView(0, 1, 0);
        }

        /// <summary>根据当前模型和场景显示方式刷新左上角摘要。</summary>
        private void UpdateModelInfoOverlay()
        {
            // 1、无模型时沿用加载、清空或异常处理给出的摘要。
            var model = CurrentModelInfo;
            if (model == null || _scene == null)
            {
                modelInfoOverlay.Text = ModelSummary;
                return;
            }

            // 2、以实际渲染方式为准，并复用当前模型的统计数据。
            string mode = _scene.Mode == DisplayMode.Points ? "点云" :
                _scene.Mode == DisplayMode.Wireframe ? "线框" : "实体";
            modelInfoOverlay.Text = "当前模型：" + model.FileName + "\r\n显示：" + mode +
                "\r\n" + model.BoundsSummary + string.Format("\r\n{0}：{1:N0}    面：{2:N0}",
                    model.StlVertexRecordCount.HasValue ? "顶点" : "点数",
                    model.StlVertexRecordCount ?? model.PointCount, model.FaceCount);
        }

        #endregion

        #region 原生窗口初始化

        /// <summary>
        /// 宿主可用后复用已有 Renderer，避免叠加多个原生渲染器。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // 1、设计器只显示托管占位区，运行时才排队创建原生渲染窗口。
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _released)
                return;

            // 2、窗口关闭时先释放视口，再交由窗口释放子控件句柄。
            var host = FindForm();
            if (_hostForm != host)
            {
                if (_hostForm != null) _hostForm.FormClosed -= OnHostFormClosed;
                _hostForm = host;
                if (_hostForm != null) _hostForm.FormClosed += OnHostFormClosed;
            }
            BeginInvoke((MethodInvoker)InitializeRenderer);
        }

        /// <summary>在宿主销毁句柄前结束原生视口。</summary>
        /// <param name="sender">当前承载视口的窗体。</param>
        /// <param name="e">窗体关闭信息。</param>
        private void OnHostFormClosed(object sender, FormClosedEventArgs e)
        {
            Dispose();
        }

        /// <summary>初始化当前视口的原生渲染窗口；每个实例仅允许一次实际初始化尝试。</summary>
        public void InitializeRenderer()
        {
            if (_released || _initializationAttempted || !IsHandleCreated || DesignMode ||
                LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }
            // OnLoad 排队调用与宿主显式调用可能同时存在；实际初始化只执行一次。
            // 尚未创建句柄或处于设计模式时不消耗初始化机会。
            _initializationAttempted = true;
            try
            {
                if (_view == null)
                {
                    _view = new RenderWindowControl { Dock = DockStyle.Fill };
                    viewportHost.Controls.Add(_view);
                    // 保留由设计器放置的角落控件与错误占位。
                    _view.SendToBack();
                }
                var window = _view.RenderWindow;
                if (window == null)
                {
                    throw new InvalidOperationException("原生渲染窗口尚未创建。");
                }
                // RenderWindowControl 可能已经拥有默认 Renderer，只有缺失时才创建。
                _renderer = window.GetRenderers().GetFirstRenderer();
                if (_renderer == null)
                {
                    _renderer = vtkRenderer.New();
                    _ownsRenderer = true;
                    window.AddRenderer(_renderer);
                }
                _renderer.SetBackground(31.0 / 255, 43.0 / 255, 61.0 / 255);
                _scene = new VtkSceneRenderer(_renderer);
                _camera = new VtkCameraController(_renderer);
                _orientation = new VtkOrientationMarker();
                _rendererReady = true;
                viewportPlaceholder.Hide();
                if (_diagnostics.Visible)
                {
                    _diagnosticsTimer.Start();
                }
                _status.Text = "请选择本地离线 STL 或 PLY 模型。";
                RequestRender();
            }
            catch (Exception ex)
            {
                // 初始化未完成时禁止后续渲染，保留已经创建的资源供 Dispose 统一清理。
                _rendererReady = false;
                _refreshTimer.Stop();
                _diagnosticsTimer.Stop();
                _refresh.Stop();
                _status.Text = "初始化失败：" + ex.Message;
                // 即使宿主隐藏工具栏，视口内也必须显示真实失败原因。
                // 原生窗口隐藏而非提前销毁，避免部分初始化资源的重复释放。
                if (_view != null)
                {
                    _view.Hide();
                }
                viewportPlaceholder.Text = _status.Text;
                viewportPlaceholder.AccessibleDescription = _status.Text;
                viewportPlaceholder.Show();
                viewportPlaceholder.BringToFront();
            }
            UpdateCommands();
        }

        #endregion

        #region 模型浏览与显示操作

        /// <summary>
        /// 选择本地模型文件；取消不改变当前场景。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void OpenFile(object sender, EventArgs e)
        {
            ChooseModelFile("模型 (*.stl;*.ply)|*.stl;*.ply|STL (*.stl)|*.stl|PLY (*.ply)|*.ply");
        }

        /// <summary>
        /// 从主界面选择 STL 文件并加载到当前视口。
        /// </summary>
        public void ImportStl()
        {
            ChooseModelFile("STL 模型 (*.stl)|*.stl");
        }

        /// <summary>
        /// 使用指定过滤器选择本地文件。取消时保留当前场景。
        /// </summary>
        /// <param name="filter">Windows 文件对话框过滤器。</param>
        private void ChooseModelFile(string filter)
        {
            if (_released || !_rendererReady)
            {
                return;
            }
            using (var dialog = new OpenFileDialog { Filter = filter,
                CheckFileExists = true, Multiselect = false })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try 
                { 
                    LoadModel(dialog.FileName); 
                }
                catch (Exception ex)
                {
                    Trace.TraceError(ex.ToString());
                    if (_rendererReady)
                    {
                        _status.Text = "模型浏览失败：" + ex.Message;
                    }
                }
            }
        }

        /// <summary>
        /// 读取模型并更新界面摘要；原生资源替换由独立场景负责。
        /// </summary>
        /// <param name="path">通过文件对话框选定的本地 STL 或 PLY 文件路径。</param>
        public void LoadModel(string path)
        {
            if (!RendererReady)
                throw new InvalidOperationException(StatusText);
            try
            {
                // 先由场景完成候选资源验证与接管。普通读取失败不清除当前摘要。
                var info = _scene.LoadModel(path, _preferences.PointSize);
                CurrentModelInfo = info;
                SetModelInfo(string.Format("当前模型：{0} | {1:N0} 点 | {2:N0} 原始单元 | 加载 {3:F1} ms",
                    info.FileName, info.PointCount, info.CellCount, info.LoadMilliseconds));
                _status.Text = "模型已加载。";
                TryViewAction(() => _camera.Fit(), "适应视图");
                RequestRender();
            }
            finally
            {
                // 清理失败时场景状态不能继续复用，保留明确错误，不再启动新的刷新。
                if (_scene != null && _scene.CleanupError != null)
                {
                    DisableAfterCleanupFailure(_scene.CleanupError);
                }
                UpdateCommands();
            }
        }

        #endregion

        #region 相机与模型显示命令

        /// <summary>
        /// 适应整个模型。
        /// </summary>
        public void FitModel() => FitView(this, EventArgs.Empty);

        /// <summary>
        /// 按相对方向切换相机视角。
        /// </summary>
        /// <param name="x">观察方向的 X 分量。</param>
        /// <param name="y">观察方向的 Y 分量。</param>
        /// <param name="z">观察方向的 Z 分量。</param>
        public void OrientView(double x, double y, double z) =>
            TryViewAction(() => _camera.Orient(x, y, z), "切换视角");

        /// <summary>
        /// 缩放当前视图。
        /// </summary>
        /// <param name="factor">相机缩放倍率。</param>
        public void ZoomView(double factor) =>
            TryViewAction(() => _camera.Zoom(factor), "缩放视图");

        /// <summary>
        /// 只调整相机，不修改模型数据。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void FitView(object sender, EventArgs e)
        {
            TryViewAction(() => _camera.Fit(), "适应视图");
        }

        /// <summary>
        /// 只更新持久 Actor 的表示方式。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void ShowSurface(object sender, EventArgs e)
        {
            SetDisplayMode(DisplayMode.Surface);
        }

        /// <summary>
        /// 线框显示复用当前 Mapper 及 Reader。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void ShowWireframe(object sender, EventArgs e)
        {
            SetDisplayMode(DisplayMode.Wireframe);
        }

        /// <summary>
        /// 显示方式变更仅操作当前 Actor；已选择的方式不会重复触发刷新。
        /// </summary>
        /// <param name="mode">所请求的普通实体、线框或点显示模式。</param>
        public void SetDisplayMode(DisplayMode mode)
        {
            if (_released || !_rendererReady || _scene == null || !_scene.HasModel || _scene.Mode == mode)
            {
                return;
            }
            TryViewAction(() =>
            {
                _scene.SetDisplayMode(mode);
                UpdateCommands();
            }, "显示方式");
        }

        /// <summary>
        /// 调整普通屏幕点显示大小；无模型时只更新窗口偏好。
        /// </summary>
        /// <param name="sender">触发值变更的点大小输入框。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void PointSizeChanged(object sender, EventArgs e)
        {
            if (_released || !_rendererReady || _restoringPointSize)
            {
                return;
            }
            try
            {
                // 已有模型复用 Actor；未加载模型时的偏好在下次加载时使用。
                Action<int> apply = _scene != null && _scene.HasModel
                    ? (Action<int>)_scene.SetPointSize : null;
                if (_preferences.SetPointSize((int)_pointSize.Value, apply))
                {
                    _status.Text = "屏幕点大小已更新。";
                    if (apply != null)
                    {
                        RequestRender();
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                // 失败后恢复上一次成功的界面值，禁止恢复动作递归触发更新。
                _restoringPointSize = true;
                try 
                { 
                    _pointSize.Value = _preferences.PointSize; 
                }
                finally 
                {
                    _restoringPointSize = false; 
                }
                _status.Text = "点显示设置失败：" + ex.Message;
            }
        }

        /// <summary>
        /// 应用主界面指定的屏幕点大小。
        /// </summary>
        /// <param name="size">点大小，单位为像素。</param>
        public void SetScreenPointSize(int size)
        {
            _pointSize.Value = size;
        }

        /// <summary>
        /// 设置正交或透视投影，无模型时也可配置。
        /// </summary>
        /// <param name="parallel">为 true 时启用正交投影。</param>
        public void SetViewProjection(bool parallel)
        {
            if (!RendererReady || _camera.Parallel == parallel)
            {
                return;
            }
            _camera.ToggleProjection();
            UpdateCommands();
            RequestRender();
        }

        /// <summary>
        /// 在视口左下角显示随视角旋转的 XYZ 方向轴。
        /// </summary>
        public void ShowOrientationAxes()
        {
            if (RendererReady && _orientation != null && !_orientation.Visible)
            {
                ToggleOrientation(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 切换普通透视/正交视图，不更改模型。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void ToggleProjection(object sender, EventArgs e)
        {
            TryViewAction(() =>
            {
                _camera.ToggleProjection();
                UpdateCommands();
            }, "视图投影");
        }

        /// <summary>
        /// 切换独立的普通视图方向标识，无模型时也可使用。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void ToggleOrientation(object sender, EventArgs e)
        {
            if (_released || !_rendererReady || _orientation == null)
            {
                return;
            }
            try
            {
                _orientation.Toggle(_view.RenderWindow);
                _status.Text = _orientation.Visible ? "方向标识已显示。" : "方向标识已隐藏。";
                RequestRender();
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                _status.Text = "方向标识操作失败：" + ex.Message;
            }
            finally
            {
                if (_orientation.CleanupError != null) DisableAfterCleanupFailure(_orientation.CleanupError);
                {
                    UpdateCommands();
                }
            }
        }

        #endregion

        #region 操作反馈与模型清空

        /// <summary>
        /// 统一普通浏览命令的可用性检查及操作反馈，保留当前模型摘要。
        /// </summary>
        /// <param name="action">仅操作现有模型显示或浏览相机的回调。</param>
        /// <param name="caption">用于成功及失败反馈的操作名称。</param>
        private void TryViewAction(Action action, string caption)
        {
            if (_released || !_rendererReady || _scene == null || !_scene.HasModel)
            {
                return;
            }
            try
            {
                action();
                _status.Text = caption + "已更新。";
                RequestRender();
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                if (!_released)
                {
                    _status.Text = caption + "失败：" + ex.Message;
                }
            }
        }

        /// <summary>
        /// 完整模型信息同时提供给视觉及辅助访问，不使用操作错误替换身份。
        /// </summary>
        /// <param name="text">完整模型摘要或明确的空场景、未知状态说明。</param>
        private void SetModelInfo(string text)
        {
            if (_released)
            {
                return;
            }
            _modelInfo.Text = text;
            _modelInfo.AccessibleDescription = text;
        }

        /// <summary>
        /// 清除本窗口的模型，不重建渲染窗口。
        /// </summary>
        /// <param name="sender">触发普通浏览命令的按钮。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void ClearModel(object sender, EventArgs e)
        {
            if (_released || !_rendererReady)
            {
                return;
            }
            _scene.Clear();
            if (_scene.CleanupError != null) 
            { 
                DisableAfterCleanupFailure(_scene.CleanupError); 
                return; 
            }
            CurrentModelInfo = null;
            SetModelInfo("当前模型：无");
            UpdateCommands();
            _status.Text = "已清除模型。";
            RequestRender();
        }

        #endregion

        #region 主动刷新与诊断

        /// <summary>
        /// 多个主动刷新请求合并为下一次 UI Timer 回调。
        /// </summary>
        private void RequestRender()
        {
            // 只在首次待处理请求启动计时；渲染中收到的新请求留给下一次回调。
            if (_released || !_rendererReady)
            {
                return;
            }
            if (_refresh.Request() && !_refreshTimer.Enabled)
            {
                _refreshTimer.Start();
            }
        }

        /// <summary>
        /// 记录主动渲染调用耗时，不将其冒充完整交互帧率。
        /// </summary>
        /// <param name="sender">触发 Tick 事件的 UI 计时器。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void FlushRender(object sender, EventArgs e)
        {
            // 先停止本次计时，只有成功取得待处理请求才进入原生 Render。
            _refreshTimer.Stop();
            if (_released || !_rendererReady || !_refresh.TryBegin())
            {
                return;
            }
            var elapsed = Stopwatch.StartNew();
            try
            {
                // 原生窗口可能已失效；失败计数与成功耗时分开记录。
                var window = _view.RenderWindow;
                if (window == null)
                {
                    throw new InvalidOperationException("原生窗口不可用。");
                }
                window.Render();
                elapsed.Stop();
                _refresh.Complete(elapsed.Elapsed.TotalMilliseconds);
            }
            catch (Exception ex)
            {
                _refresh.Fail();
                if (!_released)
                {
                    _status.Text = "渲染失败：" + ex.Message;
                }
            }
            finally
            {
                // 如果原生回调期间又收到刷新请求，不丢弃下一帧，也不递归 Render。
                if (!_released && _rendererReady && _refresh.HasPending && !_refreshTimer.Enabled)
                {
                    _refreshTimer.Start();
                }
            }
        }

        /// <summary>
        /// 独立低频显示最近主动调用的统计，不影响模型或渲染请求。
        /// </summary>
        /// <param name="sender">触发 Tick 事件的 UI 计时器。</param>
        /// <param name="e">事件参数；当前处理不依赖其附加数据。</param>
        private void RefreshDiagnostics(object sender, EventArgs e)
        {
            if (_released || !_refresh.TryTakeDescription(out string description))
            {
                return;
            }
            _diagnostics.Text = description;
            _diagnostics.AccessibleDescription = description;
        }

        #endregion

        #region 命令状态与异常处理

        /// <summary>
        /// 仅有可用模型时允许对应浏览命令。
        /// </summary>
        private void UpdateCommands()
        {
            // 1、先计算视口级可用性，再根据模型类型和当前显示方式限制各命令。
            bool available = !_released && _rendererReady;
            _open.Enabled = available;
            _pointSize.Enabled = available;
            bool hasModel = available && _scene != null && _scene.HasModel;
            _fit.Enabled = _clear.Enabled = hasModel;
            _surface.Enabled = hasModel && !_scene.PointsOnly && _scene.Mode != DisplayMode.Surface;
            _wire.Enabled = hasModel && !_scene.PointsOnly && _scene.Mode != DisplayMode.Wireframe;
            _points.Enabled = hasModel && _scene.Mode != DisplayMode.Points;
            _projection.Enabled = hasModel;
            _axes.Enabled = available && _orientation != null;
            viewPad.Enabled = hasModel;
            UpdateModelInfoOverlay();
            // 2、按钮文字表示下一次点击的动作，而不是当前状态。
            _axes.Text = _orientation != null && _orientation.Visible ? "隐藏方向标识" : "显示方向标识";
            _projection.Text = _camera != null && _camera.Parallel ? "透视视图" : "正交视图";
            // 动态操作名称与当前按钮文字保持一致，避免辅助访问报告旧命令。
            _axes.AccessibleName = _axes.Text;
            _projection.AccessibleName = _projection.Text;
        }

        /// <summary>
        /// 普通资源清理异常后停止浏览命令，避免复用状态不明的场景。
        /// </summary>
        /// <param name="error">由场景或方向标识保留的普通清理异常。</param>
        private void DisableAfterCleanupFailure(AggregateException error)
        {
            Trace.TraceError(error.ToString());
            if (_released)
            {
                return;
            }
            // 停止调度并使显示状态失效；此路径不尝试继续使用原生资源。
            _rendererReady = false;
            _refreshTimer.Stop();
            _diagnosticsTimer.Stop();
            _refresh.Stop();
            CurrentModelInfo = null;
            SetModelInfo("当前模型：显示状态不可确认");
            _status.Text = "显示资源清理失败，请关闭离线窗口。";
            UpdateCommands();
        }

        #endregion

        #region 资源释放

        /// <summary>
        /// 仅在永久释放时停止刷新并解除原生资源引用。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管子控件、计时器及本控件拥有的原生资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_released)
            {
                // 1、先标记永久释放并撤销原生引用，重复调用不再清理同一对象。
                _released = true;
                _rendererReady = false;
                if (_hostForm != null) _hostForm.FormClosed -= OnHostFormClosed;
                _hostForm = null;
                var orientation = _orientation; _orientation = null;
                var scene = _scene; _scene = null;
                var renderer = _renderer; _renderer = null;
                bool owned = _ownsRenderer; _ownsRenderer = false;
                _camera = null;

                try
                {
                    // 2、各步骤独立执行。普通托管异常不应跳过计时器、场景或后续资源。
                    //    不主动释放 RenderWindow 或宿主默认 Renderer。
                    var error = ResourceCleanup.Run(
                        () => _refresh.Stop(),
                        () => _pointSize.ValueChanged -= PointSizeChanged,
                        () => _refreshTimer.Stop(),
                        () => _refreshTimer.Tick -= FlushRender,
                        () => _refreshTimer.Dispose(),
                        () => _diagnosticsTimer.Stop(),
                        () => _diagnosticsTimer.Tick -= RefreshDiagnostics,
                        () => _diagnosticsTimer.Dispose(),
                        () =>
                        {
                            // 方向 Widget 必须早于它借用的交互器释放。
                            if (orientation == null)
                            {
                                return;
                            }
                            orientation.Dispose();
                            if (orientation.CleanupError != null)
                            {
                                throw orientation.CleanupError;
                            }
                        },
                        () =>
                        {
                            if (scene == null)
                            {
                                return;
                            }
                            scene.Dispose();
                            if (scene.CleanupError != null)
                            {
                                throw scene.CleanupError;
                            }
                        },
                        () => 
                        { 
                            if (owned && renderer != null) _view.RenderWindow?.RemoveRenderer(renderer); 
                        },
                        () => 
                        { 
                            if (owned) renderer?.Dispose(); 
                        }
                        );
                    // 记录清理结果，供关闭后的独立启动检查读取；不再次访问已释放的原生对象。
                    CleanupError = error?.Flatten();
                    if (CleanupError != null)
                    {
                        Trace.TraceError(CleanupError.ToString());
                    }
                }
                finally
                {
                    // 3、无论普通清理步骤是否失败，都交给宿主释放子控件及窗口。
                    base.Dispose(disposing);
                }
                return;
            }
            base.Dispose(disposing);
        }

        #endregion
    }
}
