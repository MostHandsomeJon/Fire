using System;
using WinFormsApplication = System.Windows.Forms.Application;

namespace FireflyLite.OfflineDataViewer.Standalone
{
    /// <summary>独立普通数据查看器入口，不启动其他应用。</summary>
    internal static class Program
    {
        /// <summary>启动普通只读窗口或执行独立界面自检。</summary>
        /// <param name="args">空参数为正常启动；--self-test 为自检。</param>
        /// <returns>0 为成功，1 为自检失败，2 为未知参数。</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            // 显式别名消除 FireflyLite.Application 命名空间冲突；所有控件位于 STA 线程。
            WinFormsApplication.EnableVisualStyles();
            WinFormsApplication.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 0)
            {
                using (var form = new OfflineDataViewerForm()) WinFormsApplication.Run(form);
                return 0;
            }

            // 自检不需要打开用户文件，也不调用其他模块。
            if (args.Length == 1 && args[0] == "--self-test")
            {
                try
                {
                    ViewerSelfCheck.Run();
                    Console.WriteLine("Standalone ordinary viewer self-check passed.");
                    return 0;
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            }
            return 2;
        }
    }
}
