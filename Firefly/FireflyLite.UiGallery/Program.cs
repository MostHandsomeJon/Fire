using System;
// 使用显式 WinForms 类型别名，避免 FireflyLite.Application 命名空间遮蔽。
using WinFormsApplication = System.Windows.Forms.Application;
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
            WinFormsApplication.EnableVisualStyles();
            WinFormsApplication.SetCompatibleTextRenderingDefault(false);
            using (var form = new UiGalleryForm())
                WinFormsApplication.Run(form);
        }
    }
}
