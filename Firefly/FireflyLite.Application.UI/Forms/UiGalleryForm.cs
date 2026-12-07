using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Forms
{
    /// <summary>
    /// 公共控件离线展示窗体。只持有本窗口的示例数据及显示状态；
    /// 不启动业务 Presenter，不创建正式工程，不连接外部设备。
    /// </summary>
    public partial class UiGalleryForm : FireflyForm
    {
        private FlatScrollHost _scrollHost;

        /// <summary>加载 Designer 中声明的真实公共控件，再绑定纯展示交互。</summary>
        public UiGalleryForm()
        {
            InitializeComponent();
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;
            InitializeSamples();
            WireSamples();
            UpdateStatus();
        }

        /// <summary>当前分类数量，供展示入口及离线回归核对。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CategoryCount => _tabs.TabPages.Count;

        /// <summary>填充与正式数据隔离的简单示例；每个窗口独占实例。</summary>
        private void InitializeSamples()
        {
            // 1、普通选择与列表仅使用固定示例字符串。
            _choice.Items.AddRange(new object[] { "矩形", "圆形", "文字" });
            _choice.SelectedIndex = 0;
            _list.Columns.Add("名称", 160);
            _list.Columns.Add("类别", 100);
            _grid.Columns.Add("name", "名称");
            _grid.Columns.Add("value", "示例值");
            _grid.Rows.Add("宽度", "60.000");
            _grid.Rows.Add("高度", "30.000");
            RefreshList();

            // 2、复用真实滚动容器。设计时原面板仍在原宿主内可见、可编辑。
            _scrollHost = FlatScrollHost.AdoptFixed(_scrollArea, _scrollContent);
        }

        /// <summary>绑定局部交互；所有事件只修改展示控件和状态栏。</summary>
        private void WireSamples()
        {
            _primary.Click += (sender, args) => Report("主按钮被点击");
            _secondary.Click += (sender, args) => Report("次按钮被点击");
            _icon.Click += (sender, args) => { _icon.Selected = !_icon.Selected; Report("图标选择状态：" + _icon.Selected); };
            _enableToggle.Click += (sender, args) =>
            {
                // 仅切换示例按钮是否启用，不禁用恢复入口。
                bool enabled = !_primary.Enabled;
                _primary.Enabled = _secondary.Enabled = _icon.Enabled = enabled;
                _enableToggle.Text = enabled ? "禁用示例" : "启用示例";
                Report("示例按钮启用：" + enabled);
            };
            _compactToggle.Click += (sender, args) =>
            {
                _toolSample.CompactIcons = !_toolSample.CompactIcons;
                Report("紧凑模式：" + _toolSample.CompactIcons);
            };
            _numeric.ValueChanged += (sender, args) => Report("示例数值：" + _numeric.Value);
            _choice.SelectedIndexChanged += (sender, args) => Report("示例选择：" + _choice.SelectedItem);
            _search.QueryChanged += (sender, args) => RefreshList();
            _list.SelectedIndexChanged += (sender, args) =>
            {
                if (_list.SelectedItems.Count > 0) Report("列表选择：" + _list.SelectedItems[0].Text);
            };
            _vertical.ValueChanged += (sender, args) => Report("垂直滚动：" + _vertical.Value);
            _horizontal.ValueChanged += (sender, args) => Report("水平滚动：" + _horizontal.Value);
            _section.CollapsedChanged += (sender, args) => Report("分组折叠：" + _section.Collapsed);
            _stateToggle.Click += (sender, args) =>
            {
                bool missing = _empty.Heading == "暂无数据";
                _empty.SetMessage(missing ? "未找到匹配项" : "暂无数据",
                    missing ? "请调整查询条件。" : "此处只展示公共空状态。");
            };
            _tabs.SelectedIndexChanged += (sender, args) => UpdateStatus();
            _toolAdd.Click += (sender, args) => Report("示例添加按钮");
            _toolCopy.Click += (sender, args) => Report("示例复制按钮");
            _toolUndo.Click += (sender, args) => Report("示例撤销按钮");
        }

        /// <summary>在固定示例中筛选名称和类别，不写入任何正式集合。</summary>
        private void RefreshList()
        {
            string query = _search.Query.Trim();
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                foreach (var pair in new[] { new[] { "矩形 01", "矩形" }, new[] { "圆形 01", "圆形" }, new[] { "文字 01", "文字" } })
                {
                    if (pair[0].IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                        pair[1].IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    _list.Items.Add(new ListViewItem(pair));
                }
            }
            finally { _list.EndUpdate(); }
        }

        /// <summary>窗口实际尺寸或 DPI 变化后更新状态；不模拟缩放比例。</summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateStatus();
        }

        /// <summary>跨屏 DPI 改变时刷新真实状态，即使客户区尺寸不变也更新。</summary>
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            // 读取控件自身的 DeviceDpi，不将配置的 PerMonitorV2 当作实际缩放结果。
            UpdateStatus();
        }

        /// <summary>显示当前真实窗口参数和分类。</summary>
        private void UpdateStatus()
        {
            if (_status == null || _tabs == null) return;
            _status.Text = "离线展示 | " + (_tabs.SelectedTab == null ? "" : _tabs.SelectedTab.Text) +
                " | 客户区 " + ClientSize.Width + " × " + ClientSize.Height + " | DPI " + DeviceDpi;
        }

        /// <summary>在实际窗口状态栏显示本次局部交互反馈。</summary>
        private void Report(string message)
        {
            UpdateStatus();
            _status.Text += " | " + message;
        }
    }
}
