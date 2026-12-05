using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.Presenters;
using FireflyLite.Application.Settings.DeviceSettings.Views;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Business.Devices;

namespace FireflyLite.Application.Settings
{
    /// <summary>
    /// 系统设置窗口。无边框，标题栏和关闭按钮用 <see cref="FireflyForm"/> 那一套。
    /// 页签放在内容区。现在只有「设备配置」页接入了内容，其余四页仍是空的标签页。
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
        /// 创建一个空的系统设置窗口。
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
        /// <param name="deviceAssembly">设备装配服务。为 null 时「设备配置」页保持空白。</param>
        public SettingsForm(object writer, System.Xml.Linq.XElement parameters,
            System.Action<System.Xml.Linq.XElement> save, IDeviceAssemblyService deviceAssembly)
        {
            InitializeComponent();

            // 设置窗口不切换语言；构造里就开层级描边，Show 时不再改 Padding 闪一下。
            ShowLanguageButton = false;
            UseLayeredFrame = true;

            _deviceAssembly = deviceAssembly;
            if (_deviceAssembly == null)
            {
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
