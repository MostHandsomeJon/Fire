using System;
using System.Windows.Forms;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立离线模型浏览示例入口，不启动主程序。</summary>
    internal static class Program
    {
        /// <summary>在单一 STA UI 线程运行普通三维浏览窗口。</summary>
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var viewer = new OfflineVtkViewerForm())
                Application.Run(viewer);
        }
    }
}
