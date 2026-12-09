using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Forms
{
    /// <summary>
    /// 无边框窗体基类。标题栏和内容区可在设计器中调整。
    /// 设计要点：
    /// 1、改标题：选中窗体，改属性 Text（不要找单独的标题标签）。
    /// 2、改标题栏高度/颜色：选中 titleBar。
    /// 3、子类页面、工具条一律放进 contentHost。
    /// </summary>
    public partial class FireflyForm : Form, IView
    {
        #region 窗口消息

        // 以下常量对应 Win32 窗口消息和命中测试结果。
        // 无边框窗体没有系统标题栏，拖动、边缘缩放、最大化工作区都靠这些消息自己处理。

        /// <summary>
        /// WM_NCHITTEST。系统询问鼠标落在窗口的哪个非客户区部位。
        /// </summary>
        private const int WmNcHitTest = 0x84;

        /// <summary>
        /// WM_NCLBUTTONDOWN。在非客户区按下左键。配合 HtCaption 可拖动窗口。
        /// </summary>
        private const int WmNcLButtonDown = 0xA1;

        /// <summary>
        /// WM_GETMINMAXINFO。最大化前询问最大位置和尺寸，用来避开任务栏。
        /// </summary>
        private const int WmGetMinMaxInfo = 0x24;

        /// <summary>
        /// WM_ERASEBKGND。无边框窗若交给系统擦背景，会先刷白再自绘，出现「卡白」。
        /// </summary>
        private const int WmEraseBkgnd = 0x14;

        /// <summary>
        /// 命中客户区。表示未命中标题栏或边缘，交给默认处理。
        /// </summary>
        private const int HtClient = 1;

        /// <summary>
        /// 命中标题栏。系统会按标题栏行为处理拖动。
        /// </summary>
        private const int HtCaption = 2;

        /// <summary>
        /// 命中左边缘，可左右缩放。
        /// </summary>
        private const int HtLeft = 10;

        /// <summary>
        /// 命中右边缘，可左右缩放。
        /// </summary>
        private const int HtRight = 11;

        /// <summary>
        /// 命中上边缘，可上下缩放。
        /// </summary>
        private const int HtTop = 12;

        /// <summary>
        /// 命中左上角，可对角缩放。
        /// </summary>
        private const int HtTopLeft = 13;

        /// <summary>
        /// 命中右上角，可对角缩放。
        /// </summary>
        private const int HtTopRight = 14;

        /// <summary>
        /// 命中下边缘，可上下缩放。
        /// </summary>
        private const int HtBottom = 15;

        /// <summary>
        /// 命中左下角，可对角缩放。
        /// </summary>
        private const int HtBottomLeft = 16;

        /// <summary>
        /// 命中右下角，可对角缩放。
        /// </summary>
        private const int HtBottomRight = 17;

        /// <summary>
        /// 边缘缩放感应宽度（像素）。鼠标进入此范围内视为拖边缘。
        /// </summary>
        private const int ResizeGrip = 6;

        #endregion

        #region 字段

        /// <summary>
        /// 忙碌遮罩面板。盖住内容区，防止操作期间误点。
        /// </summary>
        private Panel _busyMask;

        /// <summary>
        /// 忙碌遮罩上的提示文字。
        /// </summary>
        private Label _busyLabel;

        /// <summary>当前句柄实际订阅的语言服务；解绑时不重新读取全局实例。</summary>
        private ILanguageService _subscribedLanguage;

        /// <summary>
        /// 是否显示语言切换按钮。对应属性 ShowLanguageButton。
        /// </summary>
        private bool _showLanguageButton = true;

        /// <summary>
        /// 是否允许拖边缘缩放。对应属性 AllowResize。
        /// </summary>
        private bool _allowResize = true;

        /// <summary>
        /// 是否记录打开/关闭日志。对应属性 LogLifecycle。
        /// </summary>
        private bool _logLifecycle = true;

        /// <summary>
        /// 标题栏事件是否已绑定。防止重复订阅。
        /// </summary>
        private bool _chromeWired;

        /// <summary>
        /// 正在排列标题栏按钮，避免改尺寸时重入。
        /// </summary>
        private bool _arrangingTitleButtons;

        /// <summary>紧凑子窗可选择由标题栏实际客户区决定按钮高度。</summary>
        private bool _fitTitleButtonsToHeader;

        /// <summary>
        /// 是否已套上「相对父窗」的层级外框（避免重复 Padding / 订阅）。
        /// </summary>
        private bool _layeredFrameApplied;

        /// <summary>
        /// 强制使用层级外框。为 false 时仍会在 Modal 对话框上自动启用。
        /// </summary>
        private bool _useLayeredFrame;

        /// <summary>
        /// 层级外框厚度（像素）。Dock 子控件内缩，外圈留给描边；不叠遮罩层，避免挡点击。
        /// </summary>
        private const int LayerFrameThickness = 5;

        #endregion

        #region 构造

        /// <summary>
        /// 创建基类窗体。设计器生成布局后，再接标题栏交互。
        /// </summary>
        public FireflyForm()
        {
            // 1、开启双缓冲，减少标题栏自绘闪烁。
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            // 2、加载设计器布局（titleBar、contentHost、标题栏按钮）。
            InitializeComponent();

            // 3、绑定绘制和运行时交互。
            WireChrome();

            // 4、设计器阶段不访问语言服务，避免设计器加载失败。
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                UpdateLanguageButton();
            }
        }

        /// <summary>
        /// 绑定标题栏绘制、拖动和按钮事件。只调用一次。
        /// </summary>
        private void WireChrome()
        {
            // 1、已绑定或布局尚未就绪时直接返回。
            if (_chromeWired || titleBar == null)
            {
                return;
            }

            // 2、设计器里也要画标题文字，方便预览。按钮尺寸一变就重新靠右排紧。
            _chromeWired = true;
            titleBar.Paint += OnTitleBarPaint;
            // Shell 等会往标题栏再加 Label；分界线要始终压在最前，否则又被盖住。
            if (titleSeparator != null)
            {
                titleBar.ControlAdded += OnTitleBarControlAdded;
                titleSeparator.BringToFront();
            }

            languageButton.SizeChanged += OnTitleButtonSizeChanged;
            minButton.SizeChanged += OnTitleButtonSizeChanged;
            maxButton.SizeChanged += OnTitleButtonSizeChanged;
            closeButton.SizeChanged += OnTitleButtonSizeChanged;
            titleButtonHost.SizeChanged += OnTitleHostSizeChanged;
            LayoutTitleButtons();

            // 3、设计器里不绑拖动和系统按钮，减少宿主干扰。
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            // 4、运行时：拖动、双击放大、最小化/最大化/关闭、切语言。
            titleBar.MouseDown += OnTitleBarMouseDown;
            languageButton.Click += OnLanguageClick;
            minButton.Click += delegate { WindowState = FormWindowState.Minimized; };
            maxButton.Click += OnMaxClick;
            closeButton.Click += delegate { Close(); };
        }

        #endregion

        #region 设计器可调属性

        /// <summary>
        /// 子类代码访问内容区。设计器请直接选文档大纲里的 contentHost。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        protected Panel ContentHost
        {
            get
            {
                return contentHost;
            }
        }

        /// <summary>
        /// 子类代码访问标题栏。设计器请直接选文档大纲里的 titleBar。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        protected Panel TitleBar
        {
            get
            {
                return titleBar;
            }
        }

        /// <summary>
        /// 标题栏高度。设计器里也可直接选 titleBar 改 Height。
        /// </summary>
        [Category("Firefly")]
        [Description("标题栏高度（像素）。")]
        [DefaultValue(72)]
        public int TitleBarHeight
        {
            get
            {
                return titleBar == null ? 72 : titleBar.Height;
            }
            set
            {
                // 高度合法时同步按钮布局，并重绘标题文字。
                if (titleBar != null && value > 0)
                {
                    titleBar.Height = value;
                    LayoutTitleButtons();
                    titleBar.Invalidate();
                }
            }
        }

        /// <summary>启用后标题按钮高度跟随实际停靠宿主，保留设计器设置的按钮宽度及样式。</summary>
        [Category("Firefly")]
        [Description("紧凑标题栏按钮适应客户区高度，避免被底部分隔线裁切。")]
        [DefaultValue(false)]
        public bool FitTitleButtonsToHeader
        {
            get { return _fitTitleButtonsToHeader; }
            set
            {
                if (_fitTitleButtonsToHeader == value) return;
                _fitTitleButtonsToHeader = value;
                LayoutTitleButtons();
            }
        }

        /// <summary>
        /// 是否显示语言按钮。无下一语言包时运行时仍会隐藏。
        /// </summary>
        [Category("Firefly")]
        [Description("是否显示标题栏语言切换按钮。")]
        [DefaultValue(true)]
        public bool ShowLanguageButton
        {
            get
            {
                return _showLanguageButton;
            }
            set
            {
                _showLanguageButton = value;
                UpdateLanguageButton();
            }
        }

        /// <summary>
        /// 是否显示最小化按钮。
        /// </summary>
        [Category("Firefly")]
        [Description("是否显示最小化按钮。")]
        [DefaultValue(true)]
        public bool ShowMinimizeButton
        {
            get
            {
                return minButton == null || minButton.Visible;
            }
            set
            {
                if (minButton != null)
                {
                    minButton.Visible = value;
                    LayoutTitleButtons();
                }
            }
        }

        /// <summary>
        /// 是否显示最大化按钮。
        /// </summary>
        [Category("Firefly")]
        [Description("是否显示最大化按钮。")]
        [DefaultValue(true)]
        public bool ShowMaximizeButton
        {
            get
            {
                return maxButton == null || maxButton.Visible;
            }
            set
            {
                if (maxButton != null)
                {
                    maxButton.Visible = value;
                    LayoutTitleButtons();
                }
            }
        }

        /// <summary>
        /// 是否允许拖边缘缩放。最大化时即使为 true 也不缩放。
        /// </summary>
        [Category("Firefly")]
        [Description("是否允许拖动窗口边缘缩放。")]
        [DefaultValue(true)]
        public bool AllowResize
        {
            get
            {
                return _allowResize;
            }
            set
            {
                _allowResize = value;
            }
        }

        /// <summary>
        /// 是否记录打开/关闭日志。
        /// </summary>
        [Category("Firefly")]
        [Description("是否记录窗口打开和关闭日志。")]
        [DefaultValue(true)]
        public bool LogLifecycle
        {
            get
            {
                return _logLifecycle;
            }
            set
            {
                _logLifecycle = value;
            }
        }

        /// <summary>
        /// 用户点关闭时的拦截。返回 false 则取消关闭。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<bool> AllowClose { get; set; }

        /// <summary>
        /// 窗体标题。设计器改这一项即可，标题栏会重绘。
        /// </summary>
        public override string Text
        {
            get
            {
                return base.Text;
            }
            set
            {
                base.Text = value;
                if (titleBar != null)
                {
                    titleBar.Invalidate();
                }
            }
        }

        #endregion

        #region 视图能力

        /// <summary>
        /// 把操作切回 UI 线程执行。后台线程更新界面时调用。
        /// </summary>
        /// <param name="action">要在 UI 线程跑的委托。</param>
        public void RunOnUi(Action action)
        {
            UiThread.Run(this, action);
        }

        /// <summary>
        /// 订阅窗体释放。Presenter 用它在关闭后清理自身。
        /// </summary>
        /// <param name="handler">释放时回调。</param>
        public void BindDisposed(EventHandler handler)
        {
            if (handler != null)
            {
                Disposed += handler;
            }
        }

        /// <summary>
        /// 显示忙碌遮罩，挡住内容区操作。
        /// </summary>
        /// <param name="message">遮罩上的提示文字。</param>
        public void ShowBusy(string message)
        {
            EnsureBusyMask();
            _busyLabel.Text = message ?? string.Empty;
            _busyMask.Bounds = contentHost.ClientRectangle;
            _busyMask.Visible = true;
            _busyMask.BringToFront();
        }

        /// <summary>
        /// 隐藏忙碌遮罩。
        /// </summary>
        public void HideBusy()
        {
            if (_busyMask != null)
            {
                _busyMask.Visible = false;
            }
        }

        /// <summary>
        /// 弹出信息提示框。
        /// </summary>
        public void ShowInfo(string message)
        {
            FireflyMessageForm.ShowInfo(this, message);
        }

        /// <summary>
        /// 弹出警告提示框。
        /// </summary>
        public void ShowWarning(string message)
        {
            FireflyMessageForm.ShowWarning(this, message);
        }

        /// <summary>
        /// 弹出错误提示框。
        /// </summary>
        public void ShowError(string message)
        {
            FireflyMessageForm.ShowError(this, message);
        }

        /// <summary>
        /// 弹出确认框。用户点确定返回 true。
        /// </summary>
        public bool Confirm(string message)
        {
            return FireflyMessageForm.Confirm(this, message);
        }

        #endregion

        #region 窗体生命周期

        /// <summary>
        /// 创建窗口参数。加上阴影样式，无边框窗体仍有投影。
        /// </summary>
        protected override CreateParams CreateParams
        {
            get
            {
                const int CsDropShadow = 0x00020000;
                var parameters = base.CreateParams;
                parameters.ClassStyle |= CsDropShadow;
                return parameters;
            }
        }

        /// <summary>
        /// 设计器若把控件误加到窗体上，自动挪进 contentHost，避免盖住标题栏。
        /// </summary>
        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            if (e == null || e.Control == null || contentHost == null || titleBar == null)
            {
                return;
            }

            // 基类自身的标题栏和内容区保持在窗体上。
            if (e.Control == contentHost || e.Control == titleBar)
            {
                return;
            }

            // 只纠正派生窗体（如 ShellForm）误加到窗体根的控件。
            if (DesignMode && GetType() != typeof(FireflyForm) && e.Control.Parent == this)
            {
                contentHost.Controls.Add(e.Control);
            }
        }

        /// <summary>
        /// 句柄创建后订阅语言变化，并立刻刷一遍界面文字。
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // 设计器里不接语言服务。
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode)
            {
                return;
            }

            // 先解除可能残留的旧订阅，再记录本次实际订阅对象。
            DetachLanguageSubscription();
            _subscribedLanguage = UiServices.Language;
            if (_subscribedLanguage != null)
            {
                _subscribedLanguage.LanguageChanged += OnLanguageChanged;
            }

            ApplyLanguage();
        }

        /// <summary>
        /// 句柄销毁前取消语言订阅，避免泄漏。
        /// </summary>
        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { DetachLanguageSubscription(); }
            finally { base.OnHandleDestroyed(e); }
        }

        /// <summary>
        /// 派生窗体 InitializeComponent 结束后再排一次，避免设计器里留下的坐标把按钮撑出空白。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            LayoutTitleButtons();
            // 设计器阶段不套层级框，避免改 Padding 干扰布局预览。
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                ApplyLayeredFrameIfNeeded();
            }
        }

        /// <summary>
        /// 首次显示时校正标题栏按钮宽度，并写打开日志。
        /// 模态子窗再播一次淡入+微上移，强化相对父窗的层级感。
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutTitleButtons();
            WriteLifecycle("opened");
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                ApplyLayeredFrameIfNeeded();
                // 居中由调用方在 Show 前算好（WindowService），这里不再挪窗口，避免弹出后跳一下/闪白。
            }
        }

        /// <summary>
        /// 为 true 时绘制层级外框与进入动画。
        /// 为 false 时仍会对 Modal（ShowDialog）或带 Owner 的子窗（如 Show(owner) 的系统设置）自动启用。
        /// </summary>
        [Category("外观")]
        [Description("相对父窗显示高亮边框与进入动画。Modal / 有 Owner 的子窗默认自动开启。")]
        [DefaultValue(false)]
        public bool UseLayeredFrame
        {
            get
            {
                return _useLayeredFrame;
            }
            set
            {
                _useLayeredFrame = value;
                // 构造阶段就套 Padding，避免 Show 之后再改边距造成整窗重排闪空白。
                if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
                {
                    ApplyLayeredFrameIfNeeded();
                    if (IsHandleCreated)
                    {
                        Invalidate(true);
                    }
                }
            }
        }

        /// <summary>
        /// 是否应显示层级框：显式开关、模态对话框、或挂在父窗上的子窗（Show(owner)）。
        /// </summary>
        private bool ShouldUseLayeredFrame()
        {
            return _useLayeredFrame || Modal || Owner != null;
        }

        /// <summary>
        /// 需要时套上内缩 Padding；描边画在 Form 自身的 Padding 带上，不盖子控件。
        /// </summary>
        private void ApplyLayeredFrameIfNeeded()
        {
            // 1、主壳无 Owner、非 Modal、未强制 → 不套框。
            if (!ShouldUseLayeredFrame())
            {
                return;
            }

            // 2、已套过则跳过。
            if (_layeredFrameApplied)
            {
                return;
            }

            _layeredFrameApplied = true;

            // 3、四周留出描边带，Dock 的 titleBar / contentHost 自动内缩，中间可正常点击。
            Padding = new Padding(LayerFrameThickness);
            SetStyle(ControlStyles.ResizeRedraw, true);
            Paint += OnLayeredFramePaint;
            Invalidate();
        }

        /// <summary>
        /// 在 Padding 空带上画双层描边（Dock 子控件不会盖住这块区域）。
        /// </summary>
        private void OnLayeredFramePaint(object sender, PaintEventArgs e)
        {
            if (!_layeredFrameApplied)
            {
                return;
            }

            Rectangle bounds = ClientRectangle;
            if (bounds.Width < 8 || bounds.Height < 8)
            {
                return;
            }

            // 先把 Padding 空带刷成窗体底色，再描边，避免空隙透出系统白边。
            using (var fill = new SolidBrush(BackColor))
            {
                int t = LayerFrameThickness;
                e.Graphics.FillRectangle(fill, 0, 0, bounds.Width, t);
                e.Graphics.FillRectangle(fill, 0, bounds.Height - t, bounds.Width, t);
                e.Graphics.FillRectangle(fill, 0, 0, t, bounds.Height);
                e.Graphics.FillRectangle(fill, bounds.Width - t, 0, t, bounds.Height);
            }

            // 外圈：深蓝灰，不要浅到发白。
            using (var outer = new Pen(Color.FromArgb(255, 88, 96, 128), 2f))
            {
                e.Graphics.DrawRectangle(outer, 1, 1, bounds.Width - 3, bounds.Height - 3);
            }

            // 内圈选中蓝。
            using (var inner = new Pen(FireflyTheme.SelectionBack, 2f))
            {
                e.Graphics.DrawRectangle(inner, 3, 3, bounds.Width - 7, bounds.Height - 7);
            }
        }

        /// <summary>
        /// 用户关闭前询问 AllowClose。返回 false 则取消关闭。
        /// </summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!e.Cancel && e.CloseReason == CloseReason.UserClosing && AllowClose != null && !AllowClose())
            {
                e.Cancel = true;
            }

            base.OnFormClosing(e);
        }

        /// <summary>
        /// 关闭后写关闭日志。
        /// </summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            WriteLifecycle("closed");
            base.OnFormClosed(e);
        }

        /// <summary>
        /// 尺寸变化时更新最大化按钮符号，并重绘标题。
        /// </summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (maxButton != null)
            {
                maxButton.Text = WindowState == FormWindowState.Maximized ? "❐" : "□";
            }

            if (titleBar != null)
            {
                titleBar.Invalidate();
            }
        }

        /// <summary>
        /// 拦截最大化工作区和命中测试，实现无边框拖动与边缘缩放。
        /// </summary>
        protected override void WndProc(ref Message m)
        {
            // 1、最大化时限制在显示器工作区内，不盖住任务栏。
            if (m.Msg == WmGetMinMaxInfo)
            {
                ApplyWorkingArea(m.HWnd, m.LParam);
                return;
            }

            // 2、自己擦背景，避免无边框窗弹出时系统先刷白底。
            if (m.Msg == WmEraseBkgnd)
            {
                m.Result = (IntPtr)1;
                return;
            }

            // 3、根据鼠标位置告诉系统：标题栏 / 边缘 / 客户区。
            if (m.Msg == WmNcHitTest)
            {
                base.WndProc(ref m);
                var hit = ResolveHitTest(m.LParam);
                if (hit != HtClient)
                {
                    m.Result = (IntPtr)hit;
                }

                return;
            }

            base.WndProc(ref m);
        }

        /// <summary>
        /// 用主题底色清背景，配合 WM_ERASEBKGND 拦截，减少弹出白闪。
        /// </summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        #endregion

        #region 标题栏绘制与交互

        /// <summary>
        /// 在标题栏上绘制窗体 Text。底部分界线由 titleSeparator 承担，避免被按钮盖住。
        /// </summary>
        private void OnTitleBarPaint(object sender, PaintEventArgs e)
        {
            var text = Text ?? string.Empty;
            if (text.Length == 0 || titleButtonHost == null)
            {
                return;
            }

            // 与火星人一致：左侧留约 20px，字号取 titleBar.Font，垂直居中。
            var titleFont = titleBar.Font ?? Font;
            var bounds = new Rectangle(
                20,
                0,
                Math.Max(0, titleBar.ClientSize.Width - titleButtonHost.Width - 28),
                titleBar.ClientSize.Height);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                titleFont,
                bounds,
                FireflyTheme.TitleText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        /// <summary>
        /// 标题栏新增子控件后，把底部分界线提到最前。
        /// </summary>
        private void OnTitleBarControlAdded(object sender, ControlEventArgs e)
        {
            if (titleSeparator != null && e.Control != titleSeparator)
            {
                titleSeparator.BringToFront();
            }
        }

        /// <summary>
        /// 标题栏按下：双击切换最大化，单击拖动窗口。点在按钮上时忽略。
        /// </summary>
        private void OnTitleBarMouseDown(object sender, MouseEventArgs e)
        {
            HandleTitleBarMouseDown(e);
        }

        /// <summary>
        /// 处理标题栏拖动/双击。派生窗体（如时间 Label）可把坐标转到标题栏后调用。
        /// </summary>
        /// <param name="e">相对标题栏客户区的鼠标参数。</param>
        protected void HandleTitleBarMouseDown(MouseEventArgs e)
        {
            if (e == null || e.Button != MouseButtons.Left)
            {
                return;
            }

            // 点在按钮上时不拖动、不双击放大。
            if (IsOverTitleButton(e.Location))
            {
                return;
            }

            // Label 没有可靠的 DoubleClick，用 Clicks 判断双击。
            if (e.Clicks >= 2)
            {
                OnMaxClick(this, e);
                return;
            }

            // 释放鼠标捕获，交给系统按标题栏拖动处理。
            ReleaseCapture();
            SendMessage(Handle, WmNcLButtonDown, (IntPtr)HtCaption, IntPtr.Zero);
        }

        /// <summary>
        /// 判断标题栏客户区坐标是否落在右侧按钮上。
        /// </summary>
        private bool IsOverTitleButton(Point titleClientPoint)
        {
            if (titleButtonHost == null || !titleButtonHost.Visible)
            {
                return false;
            }

            var screen = titleBar.PointToScreen(titleClientPoint);
            return ContainsScreenPoint(languageButton, screen)
                || ContainsScreenPoint(minButton, screen)
                || ContainsScreenPoint(maxButton, screen)
                || ContainsScreenPoint(closeButton, screen);
        }

        #endregion

        #region 语言

        /// <summary>
        /// 语言包切换后切回 UI 线程刷新文字。
        /// </summary>
        private void OnLanguageChanged(object sender, EventArgs e)
        {
            var subscribed = _subscribedLanguage;
            if (subscribed == null || !ReferenceEquals(sender, subscribed)) return;
            // 迟到的语言通知仅在同一订阅仍有效、窗口句柄仍可用时刷新普通文案。
            RunOnUi(() =>
            {
                if (ReferenceEquals(subscribed, _subscribedLanguage) &&
                    IsHandleCreated && !IsDisposed && !Disposing)
                    ApplyLanguage();
            });
        }

        /// <summary>解除句柄创建时实际登记的语言服务，允许重复调用。</summary>
        private void DetachLanguageSubscription()
        {
            // 先撤销本地记录，避免解除事件时的迟到回调再次进入窗口。
            var previous = _subscribedLanguage;
            _subscribedLanguage = null;
            if (previous != null) previous.LanguageChanged -= OnLanguageChanged;
        }

        /// <summary>
        /// 按当前语言刷新标题栏和内容区控件文字，并更新语言按钮。
        /// 控件 Name 与语言包键一致时，Text 会被替换（含标题栏上的状态 Label）。
        /// </summary>
        private void ApplyLanguage()
        {
            var language = UiServices.Language;
            if (language != null)
            {
                // 标题栏上的固定文案（如设备状态）也要刷。
                if (titleBar != null)
                {
                    language.Apply(titleBar);
                }

                if (contentHost != null)
                {
                    language.Apply(contentHost);
                }
            }

            UpdateLanguageButton();
            if (titleBar != null)
            {
                titleBar.Invalidate();
            }
        }

        /// <summary>
        /// 按当前语言更新按钮文字；仍可切到下一种时才显示按钮。点击后切换，文字跟着变成新选中的语言。
        /// </summary>
        private void UpdateLanguageButton()
        {
            if (languageButton == null)
            {
                return;
            }

            var language = UiServices.Language;
            var next = language == null ? null : language.NextLanguage();
            languageButton.Visible = _showLanguageButton && next != null;
            if (language != null && next != null)
            {
                // 显示当前选中的语言（@name），不是下一种。
                languageButton.Text = language.GetDisplayName(language.CurrentLanguage);
                // 文字比设计宽度宽时才加宽，不把设计器设好的尺寸改小。
                var textWidth = TextRenderer.MeasureText(languageButton.Text, languageButton.Font).Width + 16;
                if (languageButton.Width < textWidth)
                {
                    languageButton.Width = textWidth;
                }
            }

            LayoutTitleButtons();
        }

        /// <summary>
        /// 点击语言按钮，切到下一语言包。
        /// </summary>
        private void OnLanguageClick(object sender, EventArgs e)
        {
            var language = UiServices.Language;
            if (language == null)
            {
                return;
            }

            var next = language.NextLanguage();
            if (next == null)
            {
                return;
            }

            language.SetLanguage(next);
            var log = UiServices.Log;
            if (log != null)
            {
                log.Info(Name, "语言切换为 " + next);
            }
        }

        /// <summary>
        /// 按钮宽高变化后重新靠右排紧。布局过程中改宿主尺寸会再次触发，直接忽略。
        /// </summary>
        private void OnTitleButtonSizeChanged(object sender, EventArgs e)
        {
            if (_arrangingTitleButtons)
            {
                return;
            }

            LayoutTitleButtons();
        }

        /// <summary>实际停靠客户区变化后同步紧凑标题按钮，普通固定尺寸窗口保持原契约。</summary>
        /// <param name="sender">公共标题按钮宿主。</param>
        /// <param name="e">尺寸变化通知。</param>
        private void OnTitleHostSizeChanged(object sender, EventArgs e)
        {
            if (_fitTitleButtonsToHeader) LayoutTitleButtons();
        }

        /// <summary>
        /// 按各按钮宽度从左向右排列；紧凑标题模式按实际客户区适配高度。
        /// </summary>
        private void LayoutTitleButtons()
        {
            if (titleButtonHost == null || _arrangingTitleButtons || IsDisposed || Disposing)
            {
                return;
            }

            _arrangingTitleButtons = true;
            try
            {
                ArrangeTitleButtons();
            }
            finally
            {
                _arrangingTitleButtons = false;
            }
        }

        /// <summary>
        /// 按当前按钮宽高从左排到右，并把宿主宽度收成按钮宽度之和。
        /// </summary>
        private void ArrangeTitleButtons()
        {
            var width = 0;
            var height = 0;
            foreach (Control child in titleButtonHost.Controls)
            {
                if (!child.Visible)
                {
                    continue;
                }

                width += child.Width;
                if (child.Height > height)
                {
                    height = child.Height;
                }
            }

            if (height <= 0)
            {
                height = titleBar != null && titleBar.Height > 0 ? titleBar.Height : 72;
            }

            // 1、普通窗口保留既有固定按钮尺寸；紧凑窗口不强写 Dock.Right 的高度。
            //    底部分隔线及 DPI 布局都会改变实际宿主高度，必须读取布局后的客户区。
            if (_fitTitleButtonsToHeader)
            {
                titleButtonHost.Width = Math.Max(width, 1);
                titleBar.PerformLayout();
                height = titleButtonHost.ClientSize.Height;
                if (height <= 0) return;
            }
            else
                titleButtonHost.Size = new Size(Math.Max(width, 1), height);

            // 2、加入顺序就是从左到右：语言、最小化、最大化、关闭。关闭贴在最右边。
            var x = 0;
            for (var i = 0; i < titleButtonHost.Controls.Count; i++)
            {
                var child = titleButtonHost.Controls[i];
                if (!child.Visible)
                {
                    continue;
                }

                // 3、仅紧凑模式同步按钮高度，SizeChanged 重入由外层统一保护。
                if (_fitTitleButtonsToHeader && child.Height != height)
                    child.Height = height;
                var y = Math.Max(0, (height - child.Height) / 2);
                child.Location = new Point(x, y);
                x += child.Width;
            }

            titleButtonHost.BringToFront();
            if (titleBar != null)
            {
                titleBar.Invalidate();
            }

            OnTitleButtonsLaidOut();
        }

        /// <summary>
        /// 标题栏按钮排完后通知子类。子类用来把时间、运行状态让开按钮区。
        /// </summary>
        protected virtual void OnTitleButtonsLaidOut()
        {
        }

        #endregion

        #region 忙碌遮罩与辅助

        /// <summary>
        /// 在正常和最大化之间切换。
        /// </summary>
        private void OnMaxClick(object sender, EventArgs e)
        {
            WindowState = WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
        }

        /// <summary>
        /// 懒创建忙碌遮罩，挂到 contentHost 上。
        /// </summary>
        private void EnsureBusyMask()
        {
            if (_busyMask != null)
            {
                return;
            }

            _busyMask = new Panel();
            _busyMask.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            _busyMask.BackColor = FireflyTheme.BusyBack;
            _busyLabel = new Label();
            _busyLabel.Dock = DockStyle.Fill;
            _busyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _busyLabel.Font = FireflyTheme.UiFont;
            _busyMask.Controls.Add(_busyLabel);
            contentHost.Controls.Add(_busyMask);
        }

        /// <summary>
        /// 写窗口生命周期日志。LogLifecycle 为 false 时跳过。
        /// </summary>
        /// <param name="action">动作名，例如 opened / closed。</param>
        private void WriteLifecycle(string action)
        {
            if (!_logLifecycle)
            {
                return;
            }

            var log = UiServices.Log;
            if (log != null)
            {
                log.Info(string.IsNullOrEmpty(Name) ? GetType().Name : Name, action);
            }
        }

        #endregion

        #region 无边框拖动、缩放和最大化

        /// <summary>
        /// 根据屏幕坐标判断命中标题栏还是哪条边，返回对应 Ht* 常量。
        /// </summary>
        /// <param name="lParam">WM_NCHITTEST 的 lParam，打包了屏幕坐标。</param>
        private int ResolveHitTest(IntPtr lParam)
        {
            // 1、解出屏幕坐标，再转到客户区。
            var packed = lParam.ToInt32();
            var screen = new Point((short)(packed & 0xFFFF), (short)((packed >> 16) & 0xFFFF));
            var client = PointToClient(screen);

            // 2、落在标题栏且不在按钮上 → 当作标题栏，可拖动。
            if (titleBar != null && titleBar.Visible)
            {
                var onTitle = titleBar.RectangleToScreen(titleBar.ClientRectangle).Contains(screen);
                var onButton = ContainsScreenPoint(languageButton, screen)
                    || ContainsScreenPoint(minButton, screen)
                    || ContainsScreenPoint(maxButton, screen)
                    || ContainsScreenPoint(closeButton, screen);
                if (onTitle && !onButton)
                {
                    return HtCaption;
                }
            }

            // 3、允许缩放且未最大化时，判断落在哪条边/角。
            if (AllowResize && WindowState != FormWindowState.Maximized)
            {
                var left = client.X <= ResizeGrip;
                var right = client.X >= ClientSize.Width - ResizeGrip;
                var top = client.Y <= ResizeGrip;
                var bottom = client.Y >= ClientSize.Height - ResizeGrip;
                if (top && left)
                {
                    return HtTopLeft;
                }

                if (top && right)
                {
                    return HtTopRight;
                }

                if (bottom && left)
                {
                    return HtBottomLeft;
                }

                if (bottom && right)
                {
                    return HtBottomRight;
                }

                if (left)
                {
                    return HtLeft;
                }

                if (right)
                {
                    return HtRight;
                }

                if (top)
                {
                    return HtTop;
                }

                if (bottom)
                {
                    return HtBottom;
                }
            }

            return HtClient;
        }

        /// <summary>
        /// 判断屏幕点是否落在控件或其子控件内。
        /// </summary>
        private static bool ContainsScreenPoint(Control control, Point screen)
        {
            if (control == null || !control.Visible)
            {
                return false;
            }

            if (control.RectangleToScreen(control.ClientRectangle).Contains(screen))
            {
                return true;
            }

            foreach (Control child in control.Controls)
            {
                if (ContainsScreenPoint(child, screen))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 把最大化尺寸限制在当前显示器工作区，避免盖住任务栏。
        /// </summary>
        private static void ApplyWorkingArea(IntPtr hwnd, IntPtr lParam)
        {
            var info = (MinMaxInfo)Marshal.PtrToStructure(lParam, typeof(MinMaxInfo));
            var screen = Screen.FromHandle(hwnd);
            var work = screen.WorkingArea;
            var bounds = screen.Bounds;
            info.MaxPosition.X = work.Left - bounds.Left;
            info.MaxPosition.Y = work.Top - bounds.Top;
            info.MaxSize.X = work.Width;
            info.MaxSize.Y = work.Height;
            Marshal.StructureToPtr(info, lParam, true);
        }

        #endregion

        #region Win32

        /// <summary>
        /// 释放当前鼠标捕获，便于随后发送非客户区消息实现拖动。
        /// </summary>
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        /// <summary>
        /// 向窗口发送消息。拖动时发送 WM_NCLBUTTONDOWN + HtCaption。
        /// </summary>
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// MINMAXINFO 里的点。对应 Win32 POINT。
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct MinMaxPoint
        {
            /// <summary>X 坐标。</summary>
            public int X;

            /// <summary>Y 坐标。</summary>
            public int Y;
        }

        /// <summary>
        /// WM_GETMINMAXINFO 携带的结构。用于限制最大化位置和大小。
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct MinMaxInfo
        {
            /// <summary>保留字段。</summary>
            public MinMaxPoint Reserved;

            /// <summary>最大化时的尺寸。</summary>
            public MinMaxPoint MaxSize;

            /// <summary>最大化时的位置。</summary>
            public MinMaxPoint MaxPosition;

            /// <summary>最小跟踪尺寸（本窗体未改）。</summary>
            public MinMaxPoint MinTrackSize;

            /// <summary>最大跟踪尺寸（本窗体未改）。</summary>
            public MinMaxPoint MaxTrackSize;
        }

        #endregion
    }
}
