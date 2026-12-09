using System;
using System.Diagnostics;
using System.Windows.Forms;
using WinFormsApplication = global::System.Windows.Forms.Application;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立离线模型浏览入口，不启动主程序或访问其他业务模块。</summary>
    internal static class Program
    {
        /// <summary>正常启动普通浏览窗口，或执行空视口原生启动与关闭检查。</summary>
        /// <param name="args">无参数正常启动；--startup-smoke 仅检查空视口。</param>
        /// <returns>0 为成功，1 为启动检查失败，2 为未知参数。</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            bool smoke = args.Length == 1 && args[0] == "--startup-smoke";
            if (args.Length != 0 && !smoke) return 2;
            // 显式使用 WinForms Application，避免与 FireflyLite.Application 命名空间混淆。
            if (smoke) return RunStartupSmoke();
            WinFormsApplication.EnableVisualStyles();
            WinFormsApplication.SetCompatibleTextRenderingDefault(false);
            using (var viewer = new OfflineVtkViewerForm())
                WinFormsApplication.Run(viewer);
            return 0;
        }

        /// <summary>通过实际浏览窗口和已有刷新计时器，检查空视口启动、首帧及关闭。</summary>
        /// <remarks>UI 计时器不能中断卡死的原生调用；外部测试进程仍需独立超时保护。</remarks>
        private static int RunStartupSmoke()
        {
            bool shown = false, rendered = false, closed = false;
            string failure = null;
            try
            {
                // 自动检查的 UI 初始化也纳入异常报告范围。
                WinFormsApplication.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                WinFormsApplication.EnableVisualStyles();
                WinFormsApplication.SetCompatibleTextRenderingDefault(false);
                var form = new OfflineVtkViewerForm();
                using (form)
                using (var timer = new Timer { Interval = 50 })
                {
                    var elapsed = new Stopwatch();
                    // 1、使用真实 Shown 事件及消息循环，不直接调用原生 API 代替正常初始化。
                    form.Shown += (sender, args) =>
                    {
                        shown = form.IsHandleCreated && form.Visible;
                        elapsed.Start();
                        timer.Start();
                    };
                    form.FormClosed += (sender, args) => { closed = true; timer.Stop(); };
                    timer.Tick += (sender, args) =>
                    {
                        // 2、等待已有主动刷新成功；初始化或渲染失败时保留原反馈。
                        if (!form.ViewportReady || form.FailedRenders != 0)
                            failure = form.ViewportStatus;
                        else if (form.SuccessfulRenders > 0)
                            rendered = true;
                        else if (elapsed.Elapsed >= TimeSpan.FromSeconds(10))
                            failure = "Empty viewport render timed out.";
                        else
                            return;

                        timer.Stop();
                        form.Close();
                    };
                    WinFormsApplication.Run(form);
                }

                // 3、验证实际关闭、控件永久释放及普通资源清理结果；不把关闭本身当作通过。
                if (failure != null || !shown || !rendered || !closed || !form.IsDisposed ||
                    !form.ViewportReleased || form.ViewportCleanupError != null)
                {
                    Console.Error.WriteLine("VTK startup smoke failed: shown={0}, rendered={1}, closed={2}, disposed={3}, viewportReleased={4}, failure={5}, cleanup={6}",
                        shown, rendered, closed, form.IsDisposed, form.ViewportReleased, failure, form.ViewportCleanupError);
                    return 1;
                }

                Console.WriteLine("Offline VTK empty viewport startup smoke passed.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}
