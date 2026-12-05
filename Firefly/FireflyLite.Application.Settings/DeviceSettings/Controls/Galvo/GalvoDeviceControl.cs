using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 振镜设备文件预览与原位编辑控件。展示标识、网络、以太网配置以及激光/协议下拉项。
    /// </summary>
    public partial class GalvoDeviceControl : UserControl
    {
        #region 字段

        /// <summary>
        /// 最近一次绑定的设备文件。收集 NamedOption 时保留原 Options 字典。
        /// </summary>
        private GalvoDeviceFile _source;

        #endregion

        #region 构造

        /// <summary>
        /// 创建设计器布局，并监听以太网配置区宽度变化。
        /// </summary>
        public GalvoDeviceControl()
        {
            // 1、先摆设计器里的控件。
            InitializeComponent();

            // 2、宿主宽度变化时重算路径框宽度，避免和浏览按钮挤在一起。
            _ethernetHost.Resize += (sender, e) => FitEthernetWidth();

            // 3、网口配置可从任意位置选：不在程序目录下则复制到 PARAM。
            _browseEthernet.Click += (sender, e) => BrowseEthernetConfig();
        }

        #endregion

        #region 生命周期/加载

        /// <summary>
        /// 句柄创建后换掉系统滚动条。设计器里不换，避免保存时把内容表格的父级改掉。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            // 1、先走基类加载。
            base.OnLoad(e);

            // 2、运行时才换成扁平滚动宿主；设计器模式保持原样。
            if (!DesignMode)
            {
                AutoScroll = false;
                FlatScrollHost.Adopt(this, _layout);
            }
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 把振镜设备文件填到界面。空数据时显示占位符。
        /// </summary>
        /// <param name="data">振镜设备文件。可为 null。</param>
        public void SetData(GalvoDeviceFile data)
        {
            // 1、记住来源，收集时还要用 Options。
            _source = data;

            // 2、基本标识与启用状态。
            _key.Text = TextOrDash(data?.Key);
            _deviceName.Text = TextOrDash(data?.Name);
            _enabled.CheckState = data == null
                ? CheckState.Indeterminate
                : (data.Enabled ? CheckState.Checked : CheckState.Unchecked);

            // 3、网络与以太网配置路径。
            _ipAddress.Text = TextOrDash(data?.IpAddress);
            _port.Text = data == null ? "—" : data.Port.ToString(CultureInfo.InvariantCulture);
            _serialNumber.Text = data == null ? "—" : data.SN.ToString(CultureInfo.InvariantCulture);
            _ethernetConfig.Text = TextOrDash(data?.EtherNetConfigFilePath);

            // 4、激光类型与振镜协议下拉，并按宿主宽度收齐路径框。
            FillNamedOption(_laserType, data?.LaserType);
            FillNamedOption(_galvoProtocol, data?.GalvoProtocol);
            FitEthernetWidth();
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。
        /// </summary>
        /// <param name="editable">true 可编辑，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、文本框与复选框。
            EditFieldHelper.SetBoxEditable(_key, editable);
            EditFieldHelper.SetBoxEditable(_deviceName, editable);
            EditFieldHelper.SetCheckEditable(_enabled, editable);
            EditFieldHelper.SetBoxEditable(_ipAddress, editable);
            EditFieldHelper.SetBoxEditable(_port, editable);
            EditFieldHelper.SetBoxEditable(_serialNumber, editable);
            EditFieldHelper.SetBoxEditable(_ethernetConfig, editable);

            // 2、下拉框与浏览按钮。
            EditFieldHelper.SetComboEditable(_laserType, editable);
            EditFieldHelper.SetComboEditable(_galvoProtocol, editable);
            if (_browseEthernet != null)
            {
                _browseEthernet.Enabled = editable;
            }
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集振镜设备文件字段。
        /// </summary>
        /// <returns>当前界面上的振镜设备文件。</returns>
        public GalvoDeviceFile GetData()
        {
            // 1、按各控件当前状态组装对象；NamedOption 保留来源 Options。
            return new GalvoDeviceFile
            {
                Key = EditFieldHelper.TextOrEmpty(_key.Text),
                Name = EditFieldHelper.TextOrNull(_deviceName.Text),
                Enabled = EditFieldHelper.ParseBool(_enabled.CheckState),
                IpAddress = EditFieldHelper.TextOrNull(_ipAddress.Text),
                Port = EditFieldHelper.ParseInt(_port.Text, "端口"),
                SN = EditFieldHelper.ParseInt(_serialNumber.Text, "序列号"),
                EtherNetConfigFilePath = EditFieldHelper.TextOrNull(_ethernetConfig.Text),
                LaserType = CollectNamedOption(_laserType, _source?.LaserType),
                GalvoProtocol = CollectNamedOption(_galvoProtocol, _source?.GalvoProtocol)
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 按宿主可用宽度调整以太网配置路径框，避免与浏览按钮重叠。
        /// </summary>
        private void FitEthernetWidth()
        {
            // 1、扣掉按钮宽度与边距，至少留 160。
            int available = _ethernetHost.ClientSize.Width - _browseEthernet.Width - _ethernetConfig.Margin.Horizontal - 4;
            _ethernetConfig.Width = Math.Max(160, available);
        }

        /// <summary>
        /// 浏览网口配置文件。
        /// 与 Config 资源不同：网口 ini 相对「程序目录」解析（装配服务 TryResolveUnderApplication），
        /// 不进 Config\Imported。选中后写回 _ethernetConfig，保存设备文件时一并落盘。
        /// </summary>
        private void BrowseEthernetConfig()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                // 1、只选本机已有文件。
                dialog.Title = "选择振镜网口配置文件";
                dialog.Filter = "INI 文件|*.ini|所有文件|*.*";
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }

                // 2、换成程序目录下可引用的相对路径后写回界面。
                try
                {
                    _ethernetConfig.Text = ImportUnderApplication(dialog.FileName);
                    FitEthernetWidth();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(FindForm(), ex.Message, "网口配置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        /// <summary>
        /// 把任意盘符下的网口 ini 变成「相对程序目录」的路径。
        /// 路径约定：
        /// - 已在 BaseDirectory 下 → 直接相对路径，如 PARAM/EtherNetcfg.ini；
        /// - 在程序目录外 → 复制到 BaseDirectory\PARAM\，再返回 PARAM/文件名；
        /// - 同名冲突时加 8 位 Guid 后缀（与 Config\Imported 规则一致）。
        /// </summary>
        /// <param name="pickedFullPath">对话框给出的绝对路径。</param>
        /// <returns>写入设备 JSON 的 EtherNetConfigFilePath。</returns>
        private static string ImportUnderApplication(string pickedFullPath)
        {
            // 1、程序根带尾部分隔符，用于判断是否已在应用树内。
            string appRoot = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(pickedFullPath);

            // 2、已在程序目录内：去掉根前缀，统一正斜杠。
            if (full.StartsWith(appRoot, StringComparison.OrdinalIgnoreCase))
            {
                return full.Substring(appRoot.Length).Replace('\\', '/');
            }

            // 3、外部文件：落到 PARAM，保证相对路径启动后仍能找到。
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PARAM");
            Directory.CreateDirectory(folder);
            string name = Path.GetFileName(full);
            string dest = Path.Combine(folder, name);
            if (File.Exists(dest) && !string.Equals(Path.GetFullPath(dest), full, StringComparison.OrdinalIgnoreCase))
            {
                name = Path.GetFileNameWithoutExtension(name) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + Path.GetExtension(name);
                dest = Path.Combine(folder, name);
            }

            if (!string.Equals(Path.GetFullPath(dest), full, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(full, dest, true);
            }

            return ("PARAM/" + name).Replace('\\', '/');
        }

        /// <summary>
        /// 用 NamedOption 填充下拉框，并选中 Current 对应项。
        /// </summary>
        /// <param name="box">下拉框。</param>
        /// <param name="option">选项与当前值。</param>
        private static void FillNamedOption(DarkComboBox box, NamedOption option)
        {
            // 1、先清空。
            box.Items.Clear();

            // 2、有 Options 字典时逐项加入，并尽量选中 Current。
            if (option?.Options != null && option.Options.Count > 0)
            {
                string selected = null;
                foreach (KeyValuePair<string, string> pair in option.Options)
                {
                    string item = FormatOption(pair.Key, pair.Value);
                    box.Items.Add(item);
                    if (string.Equals(pair.Key, option.Current, StringComparison.OrdinalIgnoreCase))
                    {
                        selected = item;
                    }
                }

                if (selected != null)
                {
                    box.SelectedItem = selected;
                }
                else if (!string.IsNullOrWhiteSpace(option.Current))
                {
                    box.SelectedIndex = box.Items.Add(FormatOption(option.Current, null));
                }
                else if (box.Items.Count > 0)
                {
                    box.SelectedIndex = 0;
                }

                return;
            }

            // 3、没有 Options 时只用 Current，再没有就放破折号。
            if (!string.IsNullOrWhiteSpace(option?.Current))
            {
                box.SelectedIndex = box.Items.Add(option.Current);
                return;
            }

            box.SelectedIndex = box.Items.Add("—");
        }

        /// <summary>
        /// 从下拉框收集 NamedOption，保留来源的 Options 字典。
        /// </summary>
        /// <param name="box">下拉框。</param>
        /// <param name="source">绑定前来源选项。</param>
        /// <returns>收集结果；完全空则 null。</returns>
        private static NamedOption CollectNamedOption(DarkComboBox box, NamedOption source)
        {
            // 1、解析当前选中键，解析不到则退回源 Current。
            Dictionary<string, string> options = source?.Options;
            string current = ResolveCurrent(box, options) ?? source?.Current;

            // 2、键和字典都空就不当有选项。
            if (string.IsNullOrWhiteSpace(current) && (options == null || options.Count == 0))
            {
                return null;
            }

            return new NamedOption
            {
                Current = current,
                Options = options
            };
        }

        /// <summary>
        /// 从下拉显示文本反解出选项键。
        /// </summary>
        /// <param name="box">下拉框。</param>
        /// <param name="options">可选字典。</param>
        /// <returns>选项键；空则 null。</returns>
        private static string ResolveCurrent(DarkComboBox box, Dictionary<string, string> options)
        {
            // 1、取选中项文本，破折号与空白视为空。
            string text = box.SelectedItem as string ?? box.SelectedText;
            text = EditFieldHelper.TextOrNull(text);
            if (text == null)
            {
                return null;
            }

            // 2、能和 Options 里键、显示名或格式化文案对上就返回键。
            if (options != null)
            {
                foreach (KeyValuePair<string, string> pair in options)
                {
                    if (string.Equals(FormatOption(pair.Key, pair.Value), text, StringComparison.Ordinal)
                        || string.Equals(pair.Key, text, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(pair.Value, text, StringComparison.Ordinal))
                    {
                        return pair.Key;
                    }
                }
            }

            // 3、形如“显示（Key）”时抽出括号里的键。
            int open = text.LastIndexOf('（');
            int close = text.LastIndexOf('）');
            if (open >= 0 && close > open)
            {
                return text.Substring(open + 1, close - open - 1);
            }

            return text;
        }

        /// <summary>
        /// 把选项键与显示名格式化成下拉项文本。
        /// </summary>
        /// <param name="key">选项键。</param>
        /// <param name="display">显示名。</param>
        /// <returns>下拉项文本。</returns>
        private static string FormatOption(string key, string display)
        {
            // 1、空键用破折号。
            if (string.IsNullOrWhiteSpace(key))
            {
                return "—";
            }

            // 2、显示名与键不同时写成“显示（键）”。
            if (!string.IsNullOrWhiteSpace(display) && !string.Equals(display, key, StringComparison.Ordinal))
            {
                return display + "（" + key + "）";
            }

            return key;
        }

        /// <summary>
        /// 空或空白字符串显示为破折号。
        /// </summary>
        /// <param name="value">原始字符串。</param>
        /// <returns>有内容则原样，否则 "—"。</returns>
        private static string TextOrDash(string value)
        {
            // 1、能转成非空字符串就用原文，否则用占位。
            return Convert.ToString(value, CultureInfo.InvariantCulture) is string text && text.Length > 0
                ? text
                : "—";
        }

        #endregion
    }
}
