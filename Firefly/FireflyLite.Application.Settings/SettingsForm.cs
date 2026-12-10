using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.Presenters;
using FireflyLite.Application.Settings.DeviceSettings.Views;
using FireflyLite.Application.Settings.ROI.Views;
using FireflyLite.Application.Settings.Operators.Views;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Business.Devices;

namespace FireflyLite.Application.Settings
{
    /// <summary>
    /// 系统设置窗口。无边框，标题栏和关闭按钮用 <see cref="FireflyForm"/> 那一套。
    /// 页签放在内容区。普通设置页显示明确状态及只读文本预览，设备页保留原有装配服务接入。
    /// </summary>
    public partial class SettingsForm : FireflyForm
    {
        /// <summary>
        /// 设备装配服务。为 null 时不创建「设备配置」页。
        /// </summary>
        private readonly IDeviceAssemblyService _deviceAssembly;

        /// <summary>
        /// 「设备配置」页是否已创建，避免重复挂载。
        /// </summary>
        private bool _devicePageReady;

        /// <summary>
        /// 设备页加载前的占位提示。
        /// </summary>
        private Label _deviceLoading;

        /// <summary>
        /// 创建不带装配服务的系统设置窗口。
        /// </summary>
        public SettingsForm() : this(null) { }

        /// <summary>
        /// 创建系统设置窗口。
        /// </summary>
        /// <param name="writer">相机设置写入器。相机页接入前暂未使用，所以类型先用 object。</param>
        public SettingsForm(object writer) : this(writer, null, null) { }

        /// <summary>
        /// 创建系统设置窗口。
        /// </summary>
        /// <param name="writer">相机设置写入器。相机页接入前暂未使用，所以类型先用 object。</param>
        /// <param name="parameters">相机参数。相机页接入前暂未使用。</param>
        /// <param name="save">保存参数的回调。相机页接入前暂未使用。</param>
        public SettingsForm(object writer, System.Xml.Linq.XElement parameters,
            System.Action<System.Xml.Linq.XElement> save) : this(writer, parameters, save, null)
        {
        }

        /// <summary>
        /// 创建系统设置窗口，并接入「设备配置」页。
        /// </summary>
        /// <param name="writer">相机设置写入器。相机页接入前暂未使用，所以类型先用 object。</param>
        /// <param name="parameters">相机参数。相机页接入前暂未使用。</param>
        /// <param name="save">保存参数的回调。相机页接入前暂未使用。</param>
        /// <param name="deviceAssembly">设备装配服务。为 null 时「设备配置」页显示未提供服务的提示。</param>
        public SettingsForm(object writer, System.Xml.Linq.XElement parameters,
            System.Action<System.Xml.Linq.XElement> save, IDeviceAssemblyService deviceAssembly)
        {
            InitializeComponent();

            // 设置窗口不切换语言；构造里就开层级描边，Show 时不再改 Padding 闪一下。
            ShowLanguageButton = false;
            UseLayeredFrame = true;

            _deviceAssembly = deviceAssembly;
            // 普通显示页不依赖装配服务；先挂载，避免空白页。
            AttachOrdinaryPages();
            if (_deviceAssembly == null)
            {
                _tabDevice.Controls.Add(CreateNotice("设备配置服务未提供", "当前窗口没有装配服务，未加载设备配置。"));
                return;
            }

            // 先放「加载中」，让首帧立刻有字；真正的设备页首帧后再挂。
            _deviceLoading = new Label
            {
                Dock = DockStyle.Fill,
                Text = "正在加载设备配置…",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(180, 190, 210),
                BackColor = Color.Transparent
            };
            _tabDevice.Controls.Add(_deviceLoading);
            _pages.SelectedIndexChanged += OnPagesSelectedIndexChanged;
            Shown += OnSettingsShown;
        }

        #region 普通设置页面

        /// <summary>挂载正式设置窗口中的普通信息页及独立的只读文件查看区域。</summary>
        private void AttachOrdinaryPages()
        {
            _tabCamera.Controls.Add(CreateNotice("相机页面尚未接入", "当前没有相机预览服务。此页不执行采集。"));
            _tabCalibration.Controls.Add(CreateNotice("相机标定页面尚未接入", "未提供标定服务或结果；不显示模拟标定数据。"));

            // 单相机、单 ROI：独立页面负责布局，保留真实未接入状态。
            _tabRoi.Controls.Add(new RoiSettingsPage());

            // 两个页签复用相同的普通资料与显示分栏，各自拥有独立控件。
            var kinds = new PageTabControl { Name = "visionTextPages", Dock = DockStyle.Fill };
            var page3d = new TabPage("3D");
            var page2d = new TabPage("2D");
            // 独立的普通模型浏览不接收算子输入输出；无 SDK 时保留原来的明确提示。
            Control view3d = SettingsModelViewport.Create("ordinaryVtk3d");
            if (view3d == null)
            {
                view3d = CreateNotice("三维显示尚未接入", "当前仅能浏览 JSON 资料；暂无实际视觉结果。");
                view3d.Name = "view3dUnavailable";
            }
            var document3d = new SettingsTextPreview { Name = "preview3d" };
            var document2d = new SettingsTextPreview { Name = "preview2d" };
            page3d.Controls.Add(new OperatorOverviewPage("3D",
                CreateVisionBrowseLayout("ordinary3d", document3d, view3d), document3d));
            page2d.Controls.Add(new OperatorOverviewPage("2D",
                CreateVisionBrowseLayout("ordinary2d", document2d,
                    new StaticImageComparisonControl { Name = "pictureComparison2d" }), document2d));
            kinds.TabPages.Add(page3d);
            kinds.TabPages.Add(page2d);
            _tabOperator.Controls.Add(kinds);
        }

        /// <summary>创建两个页签通用的普通资料浏览与显示分栏，不传递业务数据。</summary>
        /// <param name="name">分栏唯一名称。</param>
        /// <param name="document">独立的只读资料控件。</param>
        /// <param name="display">普通显示控件或明确的未接入提示。</param>
        /// <returns>拥有两侧控件的可调整分隔容器。</returns>
        private static SplitContainer CreateVisionBrowseLayout(string name, Control document, Control display)
        {
            // 先给足够初始尺寸再设置最小宽度；两页的尺寸及分隔位置互不影响。
            var split = new SplitContainer
            {
                Name = name, Dock = DockStyle.Fill, Orientation = Orientation.Vertical,
                BackColor = FireflyTheme.ContentBack, Size = new Size(800, 500),
                FixedPanel = FixedPanel.Panel1, SplitterWidth = 6,
                Panel1MinSize = 200, Panel2MinSize = 260, SplitterDistance = 300
            };
            split.Panel1.Controls.Add(document);
            split.Panel2.Controls.Add(display);
            return split;
        }

        /// <summary>创建现有公共空状态控件，显示未接入的真实状态。</summary>
        /// <param name="heading">主提示。</param>
        /// <param name="detail">辅助说明。</param>
        /// <returns>由父页签负责释放的普通状态控件。</returns>
        private static EmptyStateControl CreateNotice(string heading, string detail)
        {
            var notice = new EmptyStateControl { Dock = DockStyle.Fill };
            notice.SetMessage(heading, detail);
            return notice;
        }

        #endregion

        /// <summary>
        /// 壳子画出后再挂设备页，避免点按钮后整窗卡住空白。
        /// </summary>
        private void OnSettingsShown(object sender, EventArgs e)
        {
            Shown -= OnSettingsShown;
            BeginInvoke(new Action(EnsureDevicePage));
        }

        /// <summary>
        /// 切到「设备配置」时若尚未创建，立刻补上。
        /// </summary>
        private void OnPagesSelectedIndexChanged(object sender, EventArgs e)
        {
            if (_pages.SelectedTab == _tabDevice)
            {
                EnsureDevicePage();
            }
        }

        /// <summary>
        /// 懒加载设备配置页：创建视图、Presenter，并执行首次 Reload。
        /// </summary>
        private void EnsureDevicePage()
        {
            if (_devicePageReady || _deviceAssembly == null)
            {
                return;
            }

            _devicePageReady = true;
            DeviceSettingsPage page = new DeviceSettingsPage();
            page.Dock = DockStyle.Fill;
            new DeviceSettingsPresenter(page, _deviceAssembly).Start();
            _tabDevice.Controls.Add(page);
            page.BringToFront();
            if (_deviceLoading != null)
            {
                _tabDevice.Controls.Remove(_deviceLoading);
                _deviceLoading.Dispose();
                _deviceLoading = null;
            }
        }
    }
}
