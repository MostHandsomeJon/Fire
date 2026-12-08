using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Devices;
// 资源详情控件仍在 DeviceSettings 命名空间（Controls 目录）。
using FireflyLite.Application.Settings.DeviceSettings;

namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    /// <summary>
    /// 设备设置页（只读阶段）。布局在设计器里编辑。
    /// 左边设备列表，右边资源详情，底部一条可展开的问题表。
    /// 视图只把用户操作转成事件，显示内容由 Presenter 通过 <see cref="IDeviceSettingsView"/> 给出。
    /// </summary>
    public partial class DeviceSettingsPage : FireflyPage, IDeviceSettingsView
    {
        #region 字段

        /// <summary>
        /// 正常状态的文字颜色。
        /// </summary>
        private static readonly Color OkColor = Color.FromArgb(126, 206, 150);

        /// <summary>
        /// 有问题时的文字颜色。
        /// </summary>
        private static readonly Color ErrorColor = Color.FromArgb(240, 120, 120);

        /// <summary>
        /// 设备列表选中行的底色。深色，避免系统默认的白底。
        /// </summary>
        private static readonly Color SelectedBack = Color.FromArgb(58, 74, 112);

        /// <summary>
        /// 程序正在往控件里填数据。此时控件的选中变化不是用户操作，不能转成事件。
        /// </summary>
        private bool _binding;

        /// <summary>
        /// 当前右侧正在看的设备 Key。用来判断资源 Key 是否和设备 Key 重复。
        /// </summary>
        private string _currentDeviceKey;

        /// <summary>
        /// 当前选中的资源行。页签高亮和元信息都跟它走。
        /// </summary>
        private ResourceRow _activeResource;

        /// <summary>资源页签切换中；防止同步事件回调重复进入导航流程。</summary>
        private bool _resourceSwitching;

        /// <summary>
        /// 来源完整路径。编辑会话用它打开 DeviceConfig.json。
        /// </summary>
        private string _sourceHint = string.Empty;

        /// <summary>
        /// 顶栏悬停提示，显示配置来源完整路径。
        /// </summary>
        private ToolTip _sourceTip;

        // 同项目 UserControl 不放进设计器，避免 x64 / ResX ProjectItem 设计时错误。

        /// <summary>
        /// 资源元信息（Key / 路径）。
        /// </summary>
        private ResourceHeaderControl _resourceMetadata;

        /// <summary>
        /// 相机设备文件详情。
        /// </summary>
        private CameraDeviceControl _CameraDevice;

        /// <summary>
        /// 振镜设备文件详情。
        /// </summary>
        private GalvoDeviceControl _GalvoDevice;

        /// <summary>
        /// 振镜校正文件详情。
        /// </summary>
        private GalvoCorrectionControl _GalvoCorrection;

        /// <summary>
        /// KWM 采集参数详情。
        /// </summary>
        private KwmCaptureControl _KwmCapture;

        /// <summary>
        /// RVBUST 采集参数详情。
        /// </summary>
        private RvbCaptureControl _RvbCapture;

        /// <summary>
        /// 双目内参详情。
        /// </summary>
        private StereoIntrinsicControl _StereoIntrinsic;

        /// <summary>
        /// 单目内参详情。
        /// </summary>
        private MonoIntrinsicControl _MonoIntrinsic;

        /// <summary>
        /// 全局装配总览。
        /// </summary>
        private DeviceAssemblyControl _DeviceAssembly;

        /// <summary>
        /// 外参详情。
        /// </summary>
        private CameraExtrinsicControl _extrinsicControl;

        /// <summary>按需创建的只读资源摘要；不参与编辑控件数据收集。</summary>
        private TextBox _offlineSummary;

        #endregion

        #region 构造

        /// <summary>
        /// 创建页面：加载设计器布局，再挂上运行时事件。
        /// </summary>
        public DeviceSettingsPage()
        {
            // 1、先加载设计器壳子，再挂顶栏命令。
            InitializeComponent();
            // SplitContainer 默认白底，设备配置页一挂上就会「卡白」一闪；立刻刷成主题色。
            ApplyDarkSplitters();
            InitializeDeviceCommands();
            Dock = DockStyle.Fill;

            // 2、设计器只加载页面壳子；同项目详情控件改运行时创建，避免 ProjectItem / 类型加载失败。
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            // 详情控件按需创建（打开设置时不要一口气 new 全部），只先挂元信息条。
            CreateResourceChrome();

            // 3、把控件事件转成视图事件。
            _refreshButton.Click += (s, e) => RefreshRequested?.Invoke(this, EventArgs.Empty);
            _tree.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            _tree.DrawNode += OnTreeDrawNode;
            _tree.AfterSelect += OnTreeAfterSelect;

            // 4、页签条里还有分隔线，只给按钮挂点击。
            foreach (Button button in ResourceButtons())
            {
                button.Click += OnResourceSelectionChanged;
            }

            // 5、问题表双击跳转，展开/收起底部区域。
            _issueGrid.CellDoubleClick += OnIssueDoubleClick;
            _collapseIssues.Click += (s, e) => SetIssuesExpanded(false);
            _expandIssues.Click += (s, e) => SetIssuesExpanded(true);

            // 6、默认收起问题区，右侧先显示读取中。
            SetIssuesExpanded(false);
            ShowNoDevice("正在读取…");
        }

        /// <summary>
        /// 把左右/上下分隔条及面板刷成内容区底色，避免系统默认白底闪一下。
        /// </summary>
        private void ApplyDarkSplitters()
        {
            Color back = FireflyTheme.ContentBack;
            PaintSplit(_issueSplit, back);
            PaintSplit(_mainSplit, back);
        }

        /// <summary>
        /// 单个 SplitContainer：面板底色 + 反射打开双缓冲。
        /// </summary>
        private static void PaintSplit(SplitContainer split, Color back)
        {
            if (split == null)
            {
                return;
            }

            split.BackColor = back;
            split.Panel1.BackColor = back;
            split.Panel2.BackColor = back;
            typeof(Control).InvokeMember(
                "DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty
                | System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic,
                null,
                split,
                new object[] { true });
        }

        /// <summary>
        /// 只挂资源元信息条。各类详情控件在 <see cref="EnsureContentView{T}"/> 里按需创建。
        /// </summary>
        private void CreateResourceChrome()
        {
            // 资源元信息挂在页签条底部。左右 9 = 内容区 Section 边框 1 + ContentPadding 8，与下方卡片外缘齐平。
            _resourceMetadata = new ResourceHeaderControl
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Margin = new Padding(0),
                Padding = new Padding(9, 0, 9, 0),
                Visible = false
            };
            _resourceBar.Controls.Add(_resourceMetadata);
            _resourceBar.Controls.SetChildIndex(_resourceMetadata, 0);
        }

        /// <summary>
        /// 首次用到某类详情时再创建并挂到内容区，避免打开设置卡顿。
        /// </summary>
        private T EnsureContentView<T>(ref T field) where T : Control, new()
        {
            if (field != null)
            {
                return field;
            }

            field = new T
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Visible = false
            };
            _contentSection.ContentPanel.Controls.Add(field);
            return field;
        }

        #endregion

        #region 事件

        /// <summary>
        /// 用户点了“刷新”。
        /// </summary>
        public event EventHandler RefreshRequested;

        /// <summary>
        /// 用户选中了另一台设备。
        /// </summary>
        public event EventHandler<ItemEventArgs> DeviceSelected;

        /// <summary>
        /// 用户选中了资源表的另一行。
        /// </summary>
        public event EventHandler<ItemEventArgs> ResourceSelected;

        /// <summary>资源切换前的可取消通知，旧页签及内容仍保持原状。</summary>
        public event EventHandler<ResourceChangingEventArgs> ResourceChanging;

        /// <summary>
        /// 用户双击了一条问题。
        /// </summary>
        public event EventHandler<IssueEventArgs> IssueActivated;

        #endregion

        #region 来源与设备列表

        /// <summary>
        /// 记录配置来源路径。完整路径悬停在顶栏，编辑会话用它打开文件。
        /// </summary>
        public void ShowSource(string text, string fullPath)
        {
            // 1、记下完整路径供编辑会话使用。
            _sourceHint = fullPath ?? string.Empty;
            if (_sourceTip == null)
            {
                _sourceTip = new ToolTip();
            }

            // 2、悬停顶栏显示完整路径；没有路径则显示短文案。
            string tip = string.IsNullOrEmpty(_sourceHint)
                ? (string.IsNullOrEmpty(text) ? "DeviceConfig.json" : text)
                : _sourceHint;
            _sourceTip.SetToolTip(_header, tip);
        }

        /// <summary>
        /// 显示设备列表：分“相机”“振镜”两组，有问题的设备标红并带问题数。
        /// </summary>
        public void ShowDevices(IList<DeviceListItem> items, string selectedId)
        {
            // 1、绑定期间忽略树选中事件。
            _binding = true;
            try
            {
                // 2、清空后先放全局装配节点，再按相机/振镜分组。
                // 长名称及多厂家配置文案可能超出树宽，允许查看完整只读节点文字。
                _tree.ShowNodeToolTips = true;
                _tree.BeginUpdate();
                _tree.Nodes.Clear();
                var assemblyNode = new TreeNode("全局装配")
                {
                    Tag = new DeviceListItem { Id = AssemblyViewData.NavigationId }
                };
                _tree.Nodes.Add(assemblyNode);
                TreeNode cameras = new TreeNode();
                TreeNode galvos = new TreeNode();
                TreeNode selected = selectedId == AssemblyViewData.NavigationId ? assemblyNode : null;
                int cameraCount = 0;
                int galvoCount = 0;

                // 3、逐台设备建节点；有问题标红并在标题后带问题数。
                foreach (DeviceListItem item in items)
                {
                    // 统一使用视图模型的离线文案，不在控件中推断设备连接状态。
                    string caption = DeviceSettingsViewModelBuilder.BuildDeviceCaption(item);

                    // 提示复用完整节点文案，避免截断后丢失配置身份或诊断。
                    TreeNode node = new TreeNode(caption) { Tag = item, ToolTipText = caption };
                    // 沿用现有错误色，仅强调配置诊断或明确的重复身份。
                    // 原始身份缺失或文件声明不同也属于配置展示诊断，不代表运行状态。
                    if (item.IssueCount > 0 || item.HasDuplicateKey || !item.HasDeviceFile
                        || item.HasMissingKey || item.HasFileKeyMismatch)
                    {
                        node.ForeColor = ErrorColor;
                    }

                    if (item.Kind == DeviceKind.Camera)
                    {
                        cameras.Nodes.Add(node);
                        cameraCount++;
                    }
                    else
                    {
                        galvos.Nodes.Add(node);
                        galvoCount++;
                    }

                    if (item.Id == selectedId)
                    {
                        selected = node;
                    }
                }

                // 4、有设备的分组才挂到树上，并恢复选中项。
                if (cameraCount > 0)
                {
                    cameras.Text = "相机（" + cameraCount + "）";
                    _tree.Nodes.Add(cameras);
                }

                if (galvoCount > 0)
                {
                    galvos.Text = "振镜（" + galvoCount + "）";
                    _tree.Nodes.Add(galvos);
                }

                _tree.ExpandAll();
                _tree.SelectedNode = selected;
                _tree.EndUpdate();
            }
            finally
            {
                _binding = false;
            }
        }

        #endregion

        #region 详情与资源内容

        /// <summary>
        /// 显示一台设备的详情，并选中指定资源行。
        /// </summary>
        public void ShowDevice(DeviceDetail detail, string resourceId)
        {
            // 1、绑定期间忽略页签点击。
            _binding = true;
            try
            {
                // 2、顶栏状态与编辑按钮跟上当前设备。
                SetDetailVisible(true);
                _currentDeviceKey = detail.Key;
                _statusLabel.Text = detail.Title + "  ·  " + detail.StatusText;
                _statusLabel.ForeColor = detail.IsOk ? OkColor : ErrorColor;
                _editDeviceButton.Enabled = true;
                _deleteDeviceButton.Enabled = true;

                // 3、按资源种类点亮对应页签。用控件引用匹配，不依赖设计器里的 Name。
                ClearResourceTabs();
                foreach (Button button in ResourceButtons())
                {
                    string id = ResourceIdOf(button);
                    foreach (ResourceRow row in detail.Resources)
                    {
                        if (row.Id == id)
                        {
                            button.Tag = row;
                            button.Text = row.TypeText;
                            button.Visible = true;
                            break;
                        }
                    }
                }

                // 4、分隔线跟着可见页签走，再选中指定或第一行资源。
                UpdateNavLines();

                SelectResource(detail.Resources.Find(row => row.Id == resourceId)
                    ?? detail.Resources.Find(row => true));
            }
            finally
            {
                _binding = false;
            }
        }

        /// <summary>
        /// 没有设备可显示。
        /// </summary>
        public void ShowNoDevice(string message)
        {
            // 1、清空当前设备与状态，禁用编辑/删除。
            _currentDeviceKey = null;
            _emptyLabel.Text = message;
            _statusLabel.Text = string.Empty;
            _editDeviceButton.Enabled = false;
            _deleteDeviceButton.Enabled = false;

            // 2、右侧换成空提示，并藏起资源页签。
            SetDetailVisible(false);
            ClearResourceTabs();
        }

        /// <summary>
        /// 显示资源内容。
        /// </summary>
        public void ShowResourceContent(ResourceContent content)
        {
            // 1、按数据类型选对应详情控件（按需创建）。
            Control target;
            var intrinsic = content?.Data as CameraIntrinsicConfig;
            // 编辑态先检查固定长度控件能否表达原始结构；不能表达时只展示元数据，
            // 不绑定可回读的控件，防止无意中截断或补齐原始列表。
            string restriction = _editing && intrinsic != null
                ? DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(intrinsic) : null;
            if (restriction != null)
            {
                target = null;
            }
            else if (content?.Data is CameraExtrinsicConfig extrinsicFile)
            {
                EnsureContentView(ref _extrinsicControl).SetData(extrinsicFile, content.Message);
                target = _extrinsicControl;
            }
            else if (content?.Extrinsic != null)
            {
                EnsureContentView(ref _extrinsicControl).SetData(content.Extrinsic, content.Message);
                target = _extrinsicControl;
            }
            else
            {
                switch (content?.Data)
                {
                    case CameraDeviceFile data0:
                        EnsureContentView(ref _CameraDevice).SetData(data0);
                        target = _CameraDevice;
                        break;
                    case GalvoDeviceFile data1:
                        EnsureContentView(ref _GalvoDevice).SetData(data1);
                        target = _GalvoDevice;
                        break;
                    case string data2:
                        EnsureContentView(ref _GalvoCorrection).SetData(data2);
                        target = _GalvoCorrection;
                        break;
                    case KwmCaptureConfig data3:
                        EnsureContentView(ref _KwmCapture).SetData(data3);
                        target = _KwmCapture;
                        break;
                    case RvbCaptureConfig data4:
                        EnsureContentView(ref _RvbCapture).SetData(data4);
                        target = _RvbCapture;
                        break;
                    case CameraIntrinsicConfig data5 when data5.CameraType == "Stereo":
                        EnsureContentView(ref _StereoIntrinsic).SetData(data5);
                        target = _StereoIntrinsic;
                        break;
                    // 未知布局在浏览及编辑态均不使用单目控件。
                    case CameraIntrinsicConfig data6 when data6.CameraType == "Mono":
                        EnsureContentView(ref _MonoIntrinsic).SetData(data6);
                        target = _MonoIntrinsic;
                        break;
                    case AssemblyViewData data7:
                        SetDetailVisible(true);
                        _resourceBar.Visible = false;
                        _resourceDivider.Visible = false;
                        _resourceMetadata.Visible = false;
                        _statusLabel.Text = "全局设备装配 · 只读";
                        _editDeviceButton.Enabled = false;
                        _deleteDeviceButton.Enabled = false;
                        EnsureContentView(ref _DeviceAssembly).SetData(data7);
                        target = _DeviceAssembly;
                        break;
                    default:
                        target = null;
                        break;
                }
            }

            // 2、浏览态展示原摘要；受限编辑态展示原因和完整清单，不生成替代数据。
            string summary = content?.OfflineSummary;
            if (restriction != null)
            {
                summary = restriction + Environment.NewLine
                    + DeviceSettingsViewModelBuilder.BuildIntrinsicOfflineSummary(intrinsic);
            }
            bool hasSummary = (!_editing || restriction != null) && !string.IsNullOrWhiteSpace(summary);
            if (hasSummary)
            {
                ShowOfflineSummary(summary, target == null);
            }

            // 3、只显示目标控件与当前摘要；切换资源时隐藏旧内容。
            foreach (Control control in _contentSection.ContentPanel.Controls)
            {
                control.Visible = (target != null && control == target)
                    || (hasSummary && control == _offlineSummary);
            }

            // 4、装配总览用固定标题；其余无专用控件或资源有问题时把说明写进内容区标题。
            if (content?.Data is AssemblyViewData)
            {
                _contentSection.Title = "全局设备装配";
                _contentSection.HeaderHeight = 36;
            }
            else
            {
                string title = string.Empty;
                if (target == null)
                {
                    title = restriction != null ? "内参结构不适合当前编辑器 · 仅查看"
                        : content?.Message ?? (hasSummary ? "离线资源摘要" : "没有可显示的资源。");
                }
                else if (content?.Data != null && !string.IsNullOrEmpty(content.Message)
                    && _activeResource != null && !_activeResource.IsOk)
                {
                    title = content.Message;
                }

                _contentSection.Title = title;
                _contentSection.HeaderHeight = string.IsNullOrEmpty(title) ? 0 : 36;
            }

            // 5、专用控件填充剩余空间；摘要在 Dock 布局中优先占用顶部。
            if (target != null)
            {
                target.BringToFront();
            }
            if (hasSummary)
            {
                _offlineSummary.SendToBack();
            }
        }

        /// <summary>显示离线元数据摘要，复用现有内容区主题并允许滚动查看所有条目。</summary>
        /// <param name="summary">当前资源的只读描述文本。</param>
        /// <param name="fill">无专用详情控件时占满内容区，否则位于顶部。</param>
        private void ShowOfflineSummary(string summary, bool fill)
        {
            // 1、首次使用时按需创建；不修改 Designer 或建立新窗口。
            if (_offlineSummary == null)
            {
                _offlineSummary = new TextBox
                {
                    Multiline = true,
                    ReadOnly = true,
                    TabStop = false,
                    WordWrap = true,
                    ScrollBars = ScrollBars.Vertical,
                    BorderStyle = BorderStyle.None,
                    BackColor = FireflyTheme.ContentBack,
                    ForeColor = FireflyTheme.Text,
                    Font = _contentSection.Font,
                    Margin = new Padding(0),
                    Visible = false
                };
                _contentSection.ContentPanel.Controls.Add(_offlineSummary);
            }

            // 2、已知类型保留专用控件；未知类型只显示描述，不推断为单目。
            _offlineSummary.Dock = fill ? DockStyle.Fill : DockStyle.Top;
            if (!fill) _offlineSummary.Height = 96;
            _offlineSummary.Text = summary;
            _offlineSummary.Select(0, 0);
            _offlineSummary.ScrollToCaret();
        }

        /// <summary>
        /// 右侧详情整体显示或换成空提示。顶栏按钮始终保留。
        /// </summary>
        private void SetDetailVisible(bool visible)
        {
            // 1、顶栏始终保留；内容区、资源条随可见性切换。
            _header.Visible = true;
            _contentSection.Visible = visible;
            _resourceBar.Visible = visible;
            _resourceDivider.Visible = visible;
            // 装配总览在 ShowContent 里会再关掉资源信息。
            _resourceMetadata.Visible = visible;

            // 2、空提示占满右侧；隐藏详情时提到最前。
            _emptyLabel.Visible = !visible;
            _emptyLabel.Dock = visible ? DockStyle.None : DockStyle.Fill;
            if (!visible)
            {
                _emptyLabel.BringToFront();
            }
        }

        #endregion

        #region 问题区

        /// <summary>
        /// 显示问题列表。
        /// </summary>
        public void ShowIssues(IList<IssueRow> issues)
        {
            // 1、按行填表，悬停带上文件路径。
            _issueGrid.Rows.Clear();
            foreach (IssueRow issue in issues)
            {
                int index = _issueGrid.Rows.Add(issue.DeviceText, issue.ResourceText, issue.Field, issue.Message);
                DataGridViewRow row = _issueGrid.Rows[index];
                row.Tag = issue;
                row.Cells[3].ToolTipText = string.IsNullOrEmpty(issue.FilePath) ? issue.Message : issue.Message + "\n" + issue.FilePath;
            }

            // 2、有问题显示表格，无问题显示空提示。
            _issueGrid.ClearSelection();
            _issueGrid.Visible = issues.Count > 0;
            _noIssueLabel.Visible = issues.Count == 0;

            // 3、标题带上问题数和第一台有名的设备。
            string firstDevice = null;
            foreach (IssueRow issue in issues)
            {
                if (!string.IsNullOrWhiteSpace(issue.DeviceText) && issue.DeviceText != "整份配置")
                {
                    firstDevice = issue.DeviceText;
                    break;
                }
            }

            string caption = issues.Count == 0
                ? "整机装配 · 无问题"
                : string.IsNullOrEmpty(firstDevice)
                    ? "整机装配 · " + issues.Count + " 项问题"
                    : "整机装配 · " + issues.Count + " 项问题 · " + firstDevice;
            _collapseIssues.Text = "收起 · " + caption;
            _expandIssues.Text = caption;
        }

        /// <summary>
        /// 装配文件读不出来：清空全部内容，显示原因。
        /// </summary>
        public void ShowLoadFailed(string message)
        {
            // 1、列表和问题都清空，右侧只留失败原因。
            ShowDevices(new List<DeviceListItem>(), null);
            ShowIssues(new List<IssueRow>());
            ShowNoDevice("无法读取设备装配配置：" + message);
        }

        /// <summary>
        /// 展开或收起底部问题区。收起后留下一条按钮，拖动高度只在展开时可用。
        /// </summary>
        private void SetIssuesExpanded(bool expanded)
        {
            // 1、收起时藏 Panel2，露出展开条。
            _issueSplit.Panel2Collapsed = !expanded;
            _expandIssues.Visible = !expanded;
        }

        /// <summary>
        /// 双击问题行：带上设备行和资源行。
        /// </summary>
        private void OnIssueDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // 1、表头行忽略。
            if (e.RowIndex < 0)
            {
                return;
            }

            // 2、有设备 Id 才向外抛激活事件。
            IssueRow issue = _issueGrid.Rows[e.RowIndex].Tag as IssueRow;
            if (issue != null && !string.IsNullOrEmpty(issue.DeviceId))
            {
                IssueActivated?.Invoke(this, new IssueEventArgs(issue.DeviceId, issue.ResourceId));
            }
        }

        #endregion

        #region 设备树交互

        /// <summary>
        /// 自绘设备节点：选中行用深色底和浅色字，分组节点保持普通文字。
        /// </summary>
        private void OnTreeDrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            // 1、只有挂了 DeviceListItem 的节点才画选中底。
            bool selected = (e.State & TreeNodeStates.Selected) != 0 && e.Node.Tag is DeviceListItem;
            Color back = selected ? SelectedBack : _tree.BackColor;
            Color fore = FireflyTheme.Text;
            if (!selected && e.Node.ForeColor != Color.Empty && e.Node.ForeColor != Color.Black)
            {
                fore = e.Node.ForeColor;
            }

            // 2、先铺底色，再画文字。
            using (SolidBrush brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            Rectangle text = e.Bounds;
            text.X += 4;
            TextRenderer.DrawText(e.Graphics, e.Node.Text, _tree.Font, text, fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        /// <summary>
        /// 设备列表选中变化。分组节点没有设备，忽略。
        /// </summary>
        private void OnTreeAfterSelect(object sender, TreeViewEventArgs e)
        {
            // 1、绑定中或分组节点没有设备，直接返回。
            DeviceListItem item = e.Node == null ? null : e.Node.Tag as DeviceListItem;
            if (_binding || item == null)
            {
                return;
            }

            // 2、把选中设备 Id 转成视图事件。
            DeviceSelected?.Invoke(this, new ItemEventArgs(item.Id));
        }

        #endregion

        #region 资源页签

        /// <summary>
        /// 资源页签选中变化。
        /// </summary>
        private void OnResourceSelectionChanged(object sender, EventArgs e)
        {
            // 1、绑定或同步切换中忽略；同一行不重复抛事件。
            if (_binding || _resourceSwitching) return;
            var row = ((Button)sender).Tag as ResourceRow;
            if (row == null || row == _activeResource) return;

            _resourceSwitching = true;
            try
            {
                // 2、切换前保留旧选中身份和内容，让订阅者完成检查或拒绝导航。
                ResourceRow previous = _activeResource;
                var changing = new ResourceChangingEventArgs(previous?.Id, row.Id);
                ResourceChanging?.Invoke(this, changing);
                if (changing.Cancel || !ReferenceEquals(previous, _activeResource)
                    || !ReferenceEquals(((Button)sender).Tag, row)) return;

                // 3、更新选中及资源头期间抑制绑定引发的草稿通知。
                bool wasBinding = _binding;
                _binding = true;
                try
                {
                    SelectResource(row);
                }
                finally
                {
                    _binding = wasBinding;
                }

                // 4、只在选中成功后通知目标内容展示；此处不执行设备操作。
                ResourceSelected?.Invoke(this, new ItemEventArgs(row.Id));
            }
            finally
            {
                _resourceSwitching = false;
            }
        }

        /// <summary>
        /// 藏起全部资源页签并清空选中。
        /// </summary>
        private void ClearResourceTabs()
        {
            // 1、先藏起全部页签。分隔线在 UpdateNavLines 里跟着后面的页签一起藏。
            foreach (Button button in ResourceButtons())
            {
                button.Visible = false;
                button.Tag = null;
            }

            // 2、刷新分隔线并清空当前资源。
            UpdateNavLines();
            SelectResource(null);
        }

        /// <summary>
        /// 页签条里的按钮。分隔线是 Panel，不能和按钮放在同一次遍历里。
        /// </summary>
        private IEnumerable<Button> ResourceButtons()
        {
            // 1、只吐出 Button，跳过分隔线 Panel。
            foreach (Control control in _resourceTabs.Controls)
            {
                Button button = control as Button;
                if (button != null)
                {
                    yield return button;
                }
            }
        }

        /// <summary>
        /// 页签按钮对应的资源 Id。和 AssemblyResourceType.ToString() 对齐。
        /// </summary>
        private string ResourceIdOf(Button button)
        {
            // 1、用控件引用匹配，不依赖设计器 Name；对不上再退回 Name。
            if (ReferenceEquals(button, _navDevice)) return "Device";
            if (ReferenceEquals(button, _navCapture)) return "Capture";
            if (ReferenceEquals(button, _navIntrinsic)) return "Intrinsic";
            if (ReferenceEquals(button, _navExtrinsic)) return "Extrinsic";
            if (ReferenceEquals(button, _navCorrection)) return "Correction";
            return button.Name;
        }

        /// <summary>
        /// 分隔线只出现在还显示着的页签前面。后面的页签藏了，线也藏掉。
        /// </summary>
        private void UpdateNavLines()
        {
            // 1、每条分隔线跟着它后面那个页签的可见性。
            _navLine1.Visible = _navCapture.Visible;
            _navLine2.Visible = _navIntrinsic.Visible;
            _navLine3.Visible = _navExtrinsic.Visible;
            _navLine4.Visible = _navCorrection.Visible;
        }

        /// <summary>
        /// 选中指定资源行：刷新元信息与页签高亮。
        /// </summary>
        private void SelectResource(ResourceRow row)
        {
            // 1、选中项用深色底，其余回到页签条的底色。
            _activeResource = row;
            _resourceMetadata.SetData(row, _currentDeviceKey);
            foreach (Button button in ResourceButtons())
            {
                button.BackColor = row != null && button.Tag == row ? SelectedBack : _resourceTabs.BackColor;
            }
        }

        #endregion
    }
}
