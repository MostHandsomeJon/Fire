using System;
using System.Windows.Forms;

namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    /// <summary>
    /// 设备配置页顶栏：添加、编辑、删除、刷新、保存、取消。
    /// 只转发意图事件，不直接碰 Session。
    /// </summary>
    public partial class DeviceSettingsPage
    {
        #region 顶栏命令

        /// <summary>
        /// 挂上顶栏按钮点击，并默认藏起保存/取消。
        /// </summary>
        private void InitializeDeviceCommands()
        {
            // 1、添加按钮弹出相机/振镜菜单；菜单跟着按钮一起释放。
            var addMenu = new ContextMenuStrip();
            _addDeviceButton.Disposed += (sender, e) => addMenu.Dispose();
            addMenu.Items.Add("相机", null, (sender, e) => AddCameraRequested?.Invoke(this, EventArgs.Empty));
            addMenu.Items.Add("振镜", null, (sender, e) => AddGalvoRequested?.Invoke(this, EventArgs.Empty));
            _addDeviceButton.Click += (sender, e) => addMenu.Show(_addDeviceButton, 0, _addDeviceButton.Height);

            // 2、编辑、删除、保存、取消只向外抛意图事件。
            _editDeviceButton.Click += (sender, e) => EditRequested?.Invoke(this, EventArgs.Empty);
            _deleteDeviceButton.Click += (sender, e) => DeleteRequested?.Invoke(this, EventArgs.Empty);
            _saveButton.Click += (sender, e) => SaveRequested?.Invoke(this, EventArgs.Empty);
            _cancelButton.Click += (sender, e) => CancelRequested?.Invoke(this, EventArgs.Empty);

            // 3、保存/取消始终显示，只读态置灰占位，避免顶栏留空。
            _saveButton.Visible = true;
            _cancelButton.Visible = true;
            _saveButton.Enabled = false;
            _cancelButton.Enabled = false;
        }

        #endregion
    }
}
