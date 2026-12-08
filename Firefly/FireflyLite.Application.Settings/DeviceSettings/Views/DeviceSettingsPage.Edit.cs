using System;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.Services;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Model.Devices;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    /// <summary>
    /// 原位编辑：工具条切换、收集/回灌、文件选择。
    /// </summary>
    public partial class DeviceSettingsPage
    {
        #region 字段与属性

        /// <summary>
        /// 是否处于原位编辑态。
        /// </summary>
        private bool _editing;

        /// <summary>
        /// 是否已挂上草稿变更监听（避免重复订阅）。
        /// </summary>
        private bool _draftWatchAttached;

        /// <summary>
        /// 当前选中的资源槽位 Id。无选中时为 null。
        /// </summary>
        public string ActiveResourceSlot
        {
            get
            {
                return _activeResource == null ? null : _activeResource.Id;
            }
        }

        /// <summary>
        /// 设备树当前选中的设备 Id。分组节点或未选中时为 null。
        /// </summary>
        public string SelectedDeviceId
        {
            get
            {
                DeviceListItem item = _tree.SelectedNode == null ? null : _tree.SelectedNode.Tag as DeviceListItem;
                return item == null ? null : item.Id;
            }
        }

        /// <summary>
        /// 配置来源完整路径。编辑会话用它打开 DeviceConfig.json。
        /// </summary>
        public string SourcePath
        {
            get
            {
                return _sourceHint;
            }
        }

        /// <summary>
        /// 资源头里当前的 Key 文本。
        /// </summary>
        public string HeaderKey
        {
            get
            {
                return _resourceMetadata == null ? null : _resourceMetadata.GetKey();
            }
        }

        /// <summary>
        /// 资源头里当前的路径文本。
        /// </summary>
        public string HeaderPath
        {
            get
            {
                return _resourceMetadata == null ? null : _resourceMetadata.GetPath();
            }
        }

        #endregion

        #region 事件

        /// <summary>
        /// 用户点了编辑。
        /// </summary>
        public event EventHandler EditRequested;

        /// <summary>
        /// 用户点了保存。
        /// </summary>
        public event EventHandler SaveRequested;

        /// <summary>
        /// 用户点了取消。
        /// </summary>
        public event EventHandler CancelRequested;

        /// <summary>
        /// 用户要从菜单添加相机。
        /// </summary>
        public event EventHandler AddCameraRequested;

        /// <summary>
        /// 用户要从菜单添加振镜。
        /// </summary>
        public event EventHandler AddGalvoRequested;

        /// <summary>
        /// 用户点了删除设备。
        /// </summary>
        public event EventHandler DeleteRequested;

        /// <summary>
        /// 用户要浏览当前资源槽位的文件。
        /// </summary>
        public event EventHandler<ItemEventArgs> ResourceFileBrowseRequested;

        /// <summary>
        /// 草稿内容发生变化（预留）。
        /// </summary>
        public event EventHandler DraftChanged;

        #endregion

        #region 编辑态与回灌

        /// <summary>
        /// 写入资源头路径文本。
        /// </summary>
        public void SetHeaderPath(string path)
        {
            // 1、元信息控件尚未创建时直接返回。
            if (_resourceMetadata != null)
            {
                _resourceMetadata.SetPathText(path);
            }
        }

        public void SetHeaderKey(string key)
        {
            // 1、元信息控件尚未创建时直接返回。
            if (_resourceMetadata != null)
            {
                _resourceMetadata.SetKeyText(key);
            }
        }

        /// <summary>
        /// 切换原位编辑态：工具条、树、资源控件可写性。
        /// </summary>
        public void SetEditMode(bool editing, bool canSave)
        {
            // 1、保存/取消始终占位显示，不能用时置灰，避免顶栏右侧留空。
            _editing = editing;
            _cancelButton.Visible = true;
            _saveButton.Visible = true;
            _cancelButton.Enabled = editing;
            ApplySaveEnabled(canSave);
            _addDeviceButton.Enabled = !editing;
            _editDeviceButton.Enabled = !editing && _tree.SelectedNode != null && _tree.SelectedNode.Tag is DeviceListItem;
            _deleteDeviceButton.Enabled = _editDeviceButton.Enabled;
            _refreshButton.Enabled = !editing;
            _tree.Enabled = !editing;

            // 2、详情控件进入可编辑或只读。
            SetAllResourceEditable(editing);

            // 3、编辑态才挂资源头浏览与草稿监听；退出时摘掉，避免重复订阅。
            if (_resourceMetadata != null)
            {
                _resourceMetadata.SetEditable(editing);
                _resourceMetadata.BrowsePathRequested -= OnHeaderBrowse;
                if (editing)
                {
                    _resourceMetadata.BrowsePathRequested += OnHeaderBrowse;
                }
            }

            HookDraftWatch(editing);
        }

        /// <summary>
        /// 按是否有未保存改动启用或置灰保存按钮。
        /// </summary>
        public void SetCanSave(bool canSave)
        {
            // 1、保存始终可见；仅编辑且 dirty 时可点。
            ApplySaveEnabled(canSave);
        }

        /// <summary>
        /// 统一设置保存按钮是否可点（始终 Visible）。
        /// </summary>
        private void ApplySaveEnabled(bool canSave)
        {
            _saveButton.Visible = true;
            _saveButton.Enabled = _editing && canSave;
        }

        /// <summary>
        /// 用草稿内容回灌详情，并保持当前可编辑态。
        /// </summary>
        public void ShowResourceContentFromDraft(ResourceContent content)
        {
            // 1、回灌期间暂抬绑定标志，避免页签点击被当成用户操作。
            bool wasBinding = _binding;
            _binding = true;
            try
            {
                // 2、先按只读路径显示，再按编辑态打开字段。
                ShowResourceContent(content);
                SetAllResourceEditable(_editing);
            }
            finally
            {
                _binding = wasBinding;
            }
        }

        /// <summary>
        /// 把所有资源详情控件设为可编辑或只读。
        /// </summary>
        private void SetAllResourceEditable(bool editable)
        {
            // 1、逐个控件切换；未创建的跳过。
            if (_CameraDevice != null) _CameraDevice.SetEditable(editable);
            if (_GalvoDevice != null) _GalvoDevice.SetEditable(editable);
            if (_GalvoCorrection != null) _GalvoCorrection.SetEditable(editable);
            if (_KwmCapture != null) _KwmCapture.SetEditable(editable);
            if (_RvbCapture != null) _RvbCapture.SetEditable(editable);
            if (_StereoIntrinsic != null) _StereoIntrinsic.SetEditable(editable);
            if (_MonoIntrinsic != null) _MonoIntrinsic.SetEditable(editable);
            if (_extrinsicControl != null) _extrinsicControl.SetEditable(editable);
        }

        /// <summary>
        /// 编辑态监听内容区与资源头的输入变化，通知 Presenter 重算 dirty。
        /// </summary>
        private void HookDraftWatch(bool on)
        {
            // 1、状态未变则跳过。
            if (on == _draftWatchAttached)
            {
                return;
            }

            _draftWatchAttached = on;
            if (_contentSection != null)
            {
                WalkDraftWatch(_contentSection.ContentPanel, on);
            }

            if (_resourceMetadata != null)
            {
                WalkDraftWatch(_resourceMetadata, on);
            }
        }

        /// <summary>
        /// 递归挂/摘 TextChanged、勾选与下拉变更。
        /// </summary>
        private void WalkDraftWatch(Control root, bool on)
        {
            // 1、空根或只读摘要直接返回。摘要文本是程序生成的展示内容，
            // 不属于用户输入，不能触发草稿更新或保存状态计算。
            if (root == null || ReferenceEquals(root, _offlineSummary))
            {
                return;
            }

            // 2、按控件类型订阅会触发草稿变化的事件。
            if (root is TextBox textBox)
            {
                if (on)
                {
                    textBox.TextChanged += OnDraftInputChanged;
                }
                else
                {
                    textBox.TextChanged -= OnDraftInputChanged;
                }
            }
            else if (root is CheckBox checkBox)
            {
                if (on)
                {
                    checkBox.CheckedChanged += OnDraftInputChanged;
                }
                else
                {
                    checkBox.CheckedChanged -= OnDraftInputChanged;
                }
            }
            else if (root is ComboBox comboBox)
            {
                if (on)
                {
                    comboBox.SelectedIndexChanged += OnDraftInputChanged;
                }
                else
                {
                    comboBox.SelectedIndexChanged -= OnDraftInputChanged;
                }
            }
            else if (root is DataGridView grid)
            {
                if (on)
                {
                    grid.CellValueChanged += OnDraftGridChanged;
                }
                else
                {
                    grid.CellValueChanged -= OnDraftGridChanged;
                }
            }

            // 3、子控件同样处理（含 RoundedTextBox / DarkComboBox 内部原生控件）。
            foreach (Control child in root.Controls)
            {
                WalkDraftWatch(child, on);
            }
        }

        private void OnDraftInputChanged(object sender, EventArgs e)
        {
            // 1、绑定回灌或非编辑态不通知。
            if (_binding || !_editing)
            {
                return;
            }

            DraftChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnDraftGridChanged(object sender, DataGridViewCellEventArgs e)
        {
            OnDraftInputChanged(sender, EventArgs.Empty);
        }

        #endregion

        #region 收集与校验

        /// <summary>
        /// 从当前可见详情控件收集活动资源模型。
        /// </summary>
        public bool TryCollectActiveResource(out string slot, out object model)
        {
            // 1、没有活动槽位就失败。
            slot = ActiveResourceSlot;
            model = null;
            if (string.IsNullOrEmpty(slot))
            {
                return false;
            }

            // 2、按槽位找当前可见控件并取数据。
            try
            {
                switch (slot)
                {
                    case "Device":
                        if (_CameraDevice != null && _CameraDevice.Visible)
                        {
                            model = _CameraDevice.GetData();
                            return true;
                        }

                        if (_GalvoDevice != null && _GalvoDevice.Visible)
                        {
                            model = _GalvoDevice.GetData();
                            return true;
                        }

                        break;
                    case "Capture":
                        if (_KwmCapture != null && _KwmCapture.Visible)
                        {
                            model = _KwmCapture.GetData();
                            return true;
                        }

                        if (_RvbCapture != null && _RvbCapture.Visible)
                        {
                            model = _RvbCapture.GetData();
                            return true;
                        }

                        break;
                    case "Intrinsic":
                        if (_StereoIntrinsic != null && _StereoIntrinsic.Visible)
                        {
                            model = _StereoIntrinsic.GetData();
                            return true;
                        }

                        if (_MonoIntrinsic != null && _MonoIntrinsic.Visible)
                        {
                            model = _MonoIntrinsic.GetData();
                            return true;
                        }

                        break;
                    case "Extrinsic":
                        if (_extrinsicControl != null && _extrinsicControl.Visible)
                        {
                            model = _extrinsicControl.GetData();
                            return true;
                        }

                        break;
                    case "Correction":
                        if (_GalvoCorrection != null && _GalvoCorrection.Visible)
                        {
                            model = _GalvoCorrection.GetPath();
                            return true;
                        }

                        break;
                }
            }
            catch (InvalidDataException)
            {
                // 3、字段校验失败原样抛出，交给 Presenter 提示。
                throw;
            }

            return false;
        }

        /// <summary>
        /// 显示保存校验错误：切到对应页签并弹框。
        /// </summary>
        public void ShowValidationError(string resourceTab, string field, string message)
        {
            // 1、有页签 Id 时先点过去，方便用户改。
            if (!string.IsNullOrEmpty(resourceTab))
            {
                foreach (Button button in ResourceButtons())
                {
                    if (ResourceIdOf(button) == resourceTab && button.Visible)
                    {
                        button.PerformClick();
                        break;
                    }
                }
            }

            // 2、字段名拼进提示文案。
            string text = string.IsNullOrEmpty(field) ? message : field + "：" + message;
            MessageBox.Show(this, text, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>
        /// 供 Presenter 把模型转成 JObject。
        /// </summary>
        internal static JObject ToJson(object model)
        {
            // 1、空模型直接返回 null。
            return model == null ? null : JObject.FromObject(model);
        }

        #endregion

        #region 添加删除与文件浏览

        /// <summary>
        /// 弹出添加设备对话框。成功返回 true。
        /// </summary>
        public bool ShowAddDeviceDialog(bool camera)
        {
            // 1、新建编辑会话并打开导入窗口。
            try
            {
                var session = new DeviceEditSession(_sourceHint, camera, -1, null);
                using (DeviceEditDialog editor = new DeviceEditDialog(session, true))
                {
                    return editor.ShowDialog(FindForm()) == DialogResult.OK;
                }
            }
            catch (Exception ex)
            {
                // 2、打开失败只提示，不当成添加成功。
                MessageBox.Show(this, ex.Message, "添加设备");
                return false;
            }
        }

        /// <summary>
        /// 确认是否从装配中移除设备。
        /// </summary>
        public bool ConfirmDelete(string deviceKey)
        {
            // 1、默认焦点在“否”，避免误删。
            return MessageBox.Show(
                this,
                "从装配中移除 " + deviceKey + "？资源文件将保留。",
                "删除设备",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        /// <summary>
        /// 弹出选文件对话框，返回本机绝对路径；取消返回 null。
        /// 注意：返回值仍是绝对路径，真正写入装配的相对路径由 Session.Import 换算
        /// （Config 内直接引用，Config 外复制到 Config\Imported）。
        /// </summary>
        public string BrowseResourceFile(string slot)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                // 1、校正用 .cor，其余资源用 .json。
                if (string.Equals(slot, "Correction", StringComparison.OrdinalIgnoreCase))
                {
                    dialog.Filter = "COR 文件|*.cor|所有文件|*.*";
                }
                else
                {
                    dialog.Filter = "JSON 文件|*.json|所有文件|*.*";
                }

                // 2、抬头路径多为相对 Config（如 Imported/xxx.json），拼到 Config 根后再作初始目录。
                string current = HeaderPath;
                if (!string.IsNullOrWhiteSpace(current))
                {
                    try
                    {
                        string full = current;
                        if (!Path.IsPathRooted(current) && !string.IsNullOrWhiteSpace(_sourceHint))
                        {
                            string configRoot = Path.GetDirectoryName(_sourceHint);
                            if (!string.IsNullOrEmpty(configRoot))
                            {
                                full = Path.GetFullPath(Path.Combine(configRoot, current.Replace('/', Path.DirectorySeparatorChar)));
                            }
                        }

                        if (File.Exists(full))
                        {
                            dialog.InitialDirectory = Path.GetDirectoryName(full);
                            dialog.FileName = Path.GetFileName(full);
                        }
                        else if (Directory.Exists(Path.GetDirectoryName(full)))
                        {
                            dialog.InitialDirectory = Path.GetDirectoryName(full);
                        }
                    }
                    catch (ArgumentException)
                    {
                    }
                }

                // 3、确定才返回绝对路径，交给 Presenter → Import。
                return dialog.ShowDialog(FindForm()) == DialogResult.OK ? dialog.FileName : null;
            }
        }

        /// <summary>
        /// 资源头「浏览」：把当前活动 slot 交给 Presenter 做导入。
        /// </summary>
        private void OnHeaderBrowse(object sender, EventArgs e)
        {
            // 1、有活动槽位才抛浏览请求。
            if (!string.IsNullOrEmpty(ActiveResourceSlot))
            {
                ResourceFileBrowseRequested?.Invoke(this, new ItemEventArgs(ActiveResourceSlot));
            }
        }

        #endregion
    }
}
