using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Forms;

namespace FireflyLite.UiGallery
{
    /// <summary>独立离线展示入口，不启动主程序或业务服务。</summary>
    internal static class Program
    {
        /// <summary>建立 STA 消息循环，运行真实公共控件展示窗口。</summary>
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new UiGalleryForm())
                Application.Run(form);
        }
    }
}
