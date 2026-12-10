using System.Windows.Forms;
#if OFFLINE_VTK_PREVIEW
using FireflyLite.Application.Vtk;
#endif

namespace FireflyLite.Application.Settings
{
    /// <summary>
    /// 可选的公共普通模型浏览视口。只负责创建显示控件，
    /// 不传递模型、区域参数、视觉结果或设备服务。
    /// </summary>
    internal static class SettingsModelViewport
    {
        /// <summary>
        /// 为当前页面创建独立浏览视口；未启用 SDK 时返回空。
        /// </summary>
        /// <param name="name">宿主控件名称。</param>
        /// <returns>普通离线浏览控件或 null。</returns>
        internal static Control Create(string name)
        {
#if OFFLINE_VTK_PREVIEW
            // 每次创建独立实例，不共享原生渲染窗口或已打开的模型。
            // 保留公共控件自带的只读本地模型浏览工具和初始化反馈。
            return new VtkViewportControl
            {
                Name = name,
                Dock = DockStyle.Fill,
                ShowViewerChrome = true,
                ShowModelInfo = true,
                ShowViewPad = true,
                AccessibleName = "独立离线模型浏览"
            };
#else
            // 无 SDK 的构建仍可使用原有页面布局和资料浏览功能。
            return null;
#endif
        }
    }
}
