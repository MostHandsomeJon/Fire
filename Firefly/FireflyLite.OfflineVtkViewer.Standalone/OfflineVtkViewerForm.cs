using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立离线浏览窗口，只承载浏览控件，不持有任何 VTK 数据或设备对象。</summary>
    internal sealed class OfflineVtkViewerForm : Form
    {
        private readonly OfflineVtkViewerControl _viewer;

        /// <summary>建立独立窗口及其唯一浏览控件，使用既有深色主题。</summary>
        public OfflineVtkViewerForm()
        {
            Text = "离线 VTK 模型浏览";
            ClientSize = new Size(960, 680);
            MinimumSize = new Size(540, 360);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;
            _viewer = new OfflineVtkViewerControl { Dock = DockStyle.Fill };
            Controls.Add(_viewer);
        }

        // 只读诊断信息供独立启动检查使用，不返回原生对象。
        internal bool ViewportReady => _viewer.RendererReady;
        internal long SuccessfulRenders => _viewer.SuccessfulRenders;
        internal long FailedRenders => _viewer.FailedRenders;
        internal string ViewportStatus => _viewer.StatusText;
        internal bool ViewportReleased => _viewer.IsDisposed;
        internal AggregateException ViewportCleanupError => _viewer.CleanupError;

        /// <summary>在窗口显示后请求一次初始化；控件自行拒绝重复创建 Renderer。</summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 原生子窗口随控件显示创建，不能在构造函数中假定其句柄有效。
            if (!IsDisposed && !_viewer.IsDisposed) _viewer.InitializeRenderer();
        }
    }
}
