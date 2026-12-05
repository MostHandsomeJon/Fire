using System;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 资源行标题区：显示 Key 与路径，只读时可复制路径，编辑态可浏览改路径。
    /// </summary>
    public partial class ResourceHeaderControl : UserControl
    {
        #region 字段

        /// <summary>
        /// 路径完整内容的气泡提示。
        /// </summary>
        private readonly ToolTip _pathTip = new ToolTip();

        /// <summary>
        /// 当前完整路径。空或破折号时为 null。
        /// </summary>
        private string _fullPath;

        /// <summary>
        /// 是否处于可编辑态。决定操作按钮是“浏览”还是“复制”。
        /// </summary>
        private bool _editable;

        #endregion

        #region 事件

        /// <summary>
        /// 用户点了路径浏览（仅编辑态）。
        /// </summary>
        public event EventHandler BrowsePathRequested;

        #endregion

        #region 构造

        /// <summary>
        /// 创建设计器布局，接上操作按钮，并在释放时清理气泡。
        /// </summary>
        public ResourceHeaderControl()
        {
            // 1、先摆设计器里的控件，关掉自身滚动。
            InitializeComponent();
            AutoScroll = false;

            // 2、操作按钮统一进 OnActionClick；控件释放时丢掉气泡。
            _copyPathButton.Click += (sender, e) => OnActionClick();
            Disposed += (sender, e) => _pathTip.Dispose();
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 用资源行数据填充 Key 与路径。
        /// </summary>
        /// <param name="data">资源行。</param>
        /// <param name="deviceKey">设备 Key（当前未使用，保留签名）。</param>
        public void SetData(ResourceRow data, string deviceKey)
        {
            // 1、取出 Key 与 Path。
            string key = Convert.ToString(data?.Key, CultureInfo.InvariantCulture);
            string path = Convert.ToString(data?.Path, CultureInfo.InvariantCulture);

            // 2、Key 空或破折号都显示破折号。
            _resourceKey.Text = string.IsNullOrWhiteSpace(key) || key == "—" ? "—" : key;

            // 3、记住完整路径，刷新文本、气泡与操作按钮。
            _fullPath = string.IsNullOrWhiteSpace(path) || path == "—" ? null : path;
            _resourcePath.Text = _fullPath ?? "—";
            _pathTip.SetToolTip(_resourcePath, _fullPath ?? string.Empty);
            UpdateActionButton();
        }

        /// <summary>
        /// 用资源行数据填充 Key 与路径（不传设备 Key）。
        /// </summary>
        /// <param name="data">资源行。</param>
        public void SetData(ResourceRow data)
        {
            // 1、转调带 deviceKey 的重载。
            SetData(data, null);
        }

        /// <summary>
        /// 只更新路径文本与气泡，不改 Key。
        /// </summary>
        /// <param name="path">新路径。</param>
        public void SetPathText(string path)
        {
            // 1、记住路径并刷新显示。
            _fullPath = string.IsNullOrWhiteSpace(path) ? null : path;
            _resourcePath.Text = _fullPath ?? "—";
            _pathTip.SetToolTip(_resourcePath, _fullPath ?? string.Empty);

            // 2、同步操作按钮可用状态。
            UpdateActionButton();
        }

        /// <summary>
        /// 只更新 Key 文本（导入资源后用文件内 Key 覆盖抬头）。
        /// </summary>
        /// <param name="key">新 Key。</param>
        public void SetKeyText(string key)
        {
            // 1、空则显示破折号。
            _resourceKey.Text = string.IsNullOrWhiteSpace(key) ? "—" : key.Trim();
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑，并刷新操作按钮文案。
        /// </summary>
        /// <param name="editable">true 可编辑，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、记住编辑态，并切换两个文本框。
            _editable = editable;
            EditFieldHelper.SetBoxEditable(_resourceKey, editable);
            EditFieldHelper.SetBoxEditable(_resourcePath, editable);

            // 2、按钮在“浏览 / 复制”之间切换。
            UpdateActionButton();
        }

        #endregion

        #region 收集

        /// <summary>
        /// 收集资源 Key。破折号与空白视为空串。
        /// </summary>
        /// <returns>Key 文本。</returns>
        public string GetKey()
        {
            // 1、走共用空串规则。
            return EditFieldHelper.TextOrEmpty(_resourceKey.Text);
        }

        /// <summary>
        /// 收集资源路径。破折号与空白视为 null。
        /// </summary>
        /// <returns>路径；空则 null。</returns>
        public string GetPath()
        {
            // 1、走共用空值规则。
            return EditFieldHelper.TextOrNull(_resourcePath.Text);
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 按编辑态刷新操作按钮文案与是否可点。
        /// </summary>
        private void UpdateActionButton()
        {
            // 1、编辑态：浏览，始终可点。
            if (_editable)
            {
                _copyPathButton.Text = "浏览";
                _copyPathButton.Enabled = true;
            }
            else
            {
                // 2、只读：复制，有完整路径才可点。
                _copyPathButton.Text = "复制";
                _copyPathButton.Enabled = _fullPath != null;
            }
        }

        /// <summary>
        /// 操作按钮点击：编辑态抛浏览事件，只读态复制路径到剪贴板。
        /// </summary>
        private void OnActionClick()
        {
            // 1、编辑态只通知外面去选文件。
            if (_editable)
            {
                BrowsePathRequested?.Invoke(this, EventArgs.Empty);
                return;
            }

            // 2、没有完整路径就不复制。
            if (string.IsNullOrEmpty(_fullPath))
            {
                return;
            }

            // 3、剪贴板失败时吞掉异常，避免打断界面。
            try
            {
                Clipboard.SetText(_fullPath);
            }
            catch (Exception)
            {
            }
        }

        #endregion
    }
}
