using System.Windows.Forms;

namespace FireflyLite.Application.Settings.ROI.Views
{
    /// <summary>
    /// 单相机、单 ROI 的正式设置页。仅负责显示及布局，不连接设备或工件处理。
    /// </summary>
    internal sealed partial class RoiSettingsPage : UserControl
    {
        #region 构造方法

        /// <summary>初始化独立页面，并明确标识尚未接入的三维显示及操作状态。</summary>
        public RoiSettingsPage()
        {
            // 1、在 Designer 中集中维护静态控件，避免布局与业务混杂。
            InitializeComponent();

            // 2、只显示真实可用状态；不构造模拟点云、参数或成功结果。
            viewportNotice.SetMessage("三维视口尚未接入", "暂无点云；此页仅展示界面布局。");
        }

        #endregion
    }
}
