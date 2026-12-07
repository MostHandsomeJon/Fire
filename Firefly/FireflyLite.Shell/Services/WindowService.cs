using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.Main.Services;
using FireflyLite.Application.ProjectEditor;
using FireflyLite.Application.Settings;
using FireflyLite.Business.Devices;
using FireflyLite.Shell.Views;

namespace FireflyLite.Shell.Services
{
    /// <summary>
    /// 子窗口服务。只管「开哪个窗口、是否复用、挂在谁下面」，不碰工程数据和业务判断。
    /// 窗口都以主窗口为 Owner，随主窗口一起关闭。
    /// </summary>
    internal sealed class WindowService : IWindowService, IDisposable
    {
        /// <summary>
        /// 子窗口的宿主，即主窗口。
        /// </summary>
        private readonly IWin32Window _owner;

        /// <summary>
        /// 设备装配服务。系统设置窗的「设备配置」页用它离线读取设备和资源。
        /// </summary>
        private readonly IDeviceAssemblyService _deviceAssembly;

        /// <summary>
        /// 工程编辑窗。已打开时再次请求只激活，不新建。
        /// </summary>
        private ProjectEditorForm _editor;

        /// <summary>
        /// 系统设置窗。已打开时再次请求只激活，不新建。
        /// </summary>
        private SettingsForm _settings;

        /// <summary>
        /// 宿主取自已注册的主窗口视图。
        /// </summary>
        public WindowService(IShellView shell, IDeviceAssemblyService deviceAssembly)
        {
            _owner = shell as IWin32Window;
            _deviceAssembly = deviceAssembly;
        }

        /// <summary>
        /// 打开或激活工程编辑窗，并用工程名刷新标题。
        /// </summary>
        public void ShowProjectEditor(string projectName)
        {
            string title = "编辑工程 · " + projectName;
            // 不把旧临时草稿直接换成其他工程名称。
            if (_editor != null && !_editor.IsDisposed && _editor.Text != title)
            {
                if (!CloseProjectEditor())
                {
                    _editor?.Activate();
                    return;
                }
            }

            if (_editor == null || _editor.IsDisposed)
            {
                _editor = new ProjectEditorForm { Text = title };
                _editor.Show(_owner);
            }
            else
            {
                if (_editor.WindowState == FormWindowState.Minimized)
                    _editor.WindowState = FormWindowState.Normal;
                _editor.Activate();
            }
        }

        /// <summary>
        /// 请求正常关闭编辑窗，并返回真实关闭结果。
        /// </summary>
        /// <returns>窗口已关闭或不存在为 true；取消关闭为 false。</returns>
        public bool CloseProjectEditor()
        {
            // 1、保存本次请求的窗口身份，避免关闭回调改变引用后误清理其他窗口。
            var editor = _editor;
            if (editor == null) return true;

            // 2、普通关闭必须经过 FormClosing；不能通过强制释放绕过取消。
            if (!editor.IsDisposed) editor.Close();
            if (!editor.IsDisposed) return false;

            // 3、只清理已经释放的原窗口；仍有其他活动窗口时保守地拒绝切换。
            if (ReferenceEquals(_editor, editor)) _editor = null;
            return _editor == null || _editor.IsDisposed;
        }

        /// <summary>
        /// 打开或激活系统设置窗。
        /// Show 前先相对主窗居中，避免显示后再挪位置造成白闪。
        /// </summary>
        public void ShowSettings(System.Xml.Linq.XElement parameters, System.Action<System.Xml.Linq.XElement> save)
        {
            if (_settings == null || _settings.IsDisposed)
            {
                _settings = new SettingsForm(null, parameters, save, _deviceAssembly);
                // 先建句柄再居中，否则 Width/Height 还是未布局的默认值，会偏左上。
                var unused = _settings.Handle;
                CenterOverOwner(_settings);
                _settings.Show(_owner);
            }
            else
            {
                CenterOverOwner(_settings);
                if (!_settings.Visible)
                {
                    _settings.Show(_owner);
                }

                _settings.Activate();
            }
        }

        /// <summary>
        /// 相对 Owner 居中。Show(owner) 时 CenterParent 不可靠，必须手动算。
        /// </summary>
        private void CenterOverOwner(Form form)
        {
            Form owner = _owner as Form;
            if (form == null || owner == null || owner.IsDisposed)
            {
                return;
            }

            form.StartPosition = FormStartPosition.Manual;
            int x = owner.Location.X + Math.Max(0, (owner.Width - form.Width) / 2);
            int y = owner.Location.Y + Math.Max(0, (owner.Height - form.Height) / 2);
            form.Location = new Point(x, y);
        }

        /// <summary>
        /// 容器释放时关掉还开着的子窗口。
        /// </summary>
        public void Dispose()
        {
            // 容器最终释放不能依赖交互确认；临时内容不会被持久化。
            if (_editor != null)
            {
                _editor.Dispose();
                _editor = null;
            }
            CloseSettings();
        }

        public void CloseSettings()
        {
            if (_settings != null)
            {
                _settings.Dispose();
                _settings = null;
            }
        }
    }
}
