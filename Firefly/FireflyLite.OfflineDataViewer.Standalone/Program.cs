using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using WinFormsApplication = global::System.Windows.Forms.Application;

namespace FireflyLite.OfflineDataViewer.Standalone
{
    /// <summary>独立普通数据查看器入口，不启动其他应用。</summary>
    internal static class Program
    {
        /// <summary>启动普通只读窗口、控件自检或真实窗口启动冒烟。</summary>
        /// <param name="args">空参数为正常启动；--self-test 为自检；--startup-smoke 为启动冒烟。</param>
        /// <returns>0 为成功，1 为自动检查失败，2 为未知参数。</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            // 1、在初始化窗口之前识别参数，未知参数不允许意外启动 GUI。
            bool selfTest = args.Length == 1 && args[0] == "--self-test";
            bool smoke = args.Length == 1 && args[0] == "--startup-smoke";
            if (args.Length != 0 && !selfTest && !smoke) return 2;

            // 2、自动检查模式直接传播 UI 异常，避免系统对话框阻塞 CI。
            if (selfTest || smoke)
                WinFormsApplication.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            WinFormsApplication.EnableVisualStyles();
            WinFormsApplication.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 0)
            {
                using (var form = new OfflineDataViewerForm()) WinFormsApplication.Run(form);
                return 0;
            }

            // 自检不需要打开用户文件，也不调用其他模块。
            if (selfTest)
            {
                try
                {
                    ViewerSelfCheck.Run();
                    Console.WriteLine("Standalone ordinary viewer self-check passed.");
                    return 0;
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            }
            return RunStartupSmoke();
        }

        /// <summary>验证正常只读窗口的首次显示、消息循环、关闭和资源释放。</summary>
        /// <returns>全部检查成功返回 0；否则记录异常或失败状态并返回 1。</returns>
        private static int RunStartupSmoke()
        {
            bool shown = false;
            bool presentation = false;
            bool closed = false;
            try
            {
                // 1、使用普通启动的同一个窗体，不创建替代窗口或读取外部文件。
                var form = new OfflineDataViewerForm();
                using (form)
                {
                    form.Shown += (sender, args) =>
                    {
                        // 2、验证真实窗口句柄与初始显示状态，然后在下一次消息回调关闭。
                        shown = form.IsHandleCreated && form.Visible;
                        presentation = form.BackColor == FireflyTheme.WindowBack &&
                            form.ForeColor == FireflyTheme.Text &&
                            form.Font.Equals(FireflyTheme.UiFont) &&
                            form.Body.ReadOnly && form.Resources.Items.Count == 0 &&
                            form.Body.Text.Length == 0 && form.Details.Items.Count == 0;
                        form.BeginInvoke(new Action(form.Close));
                    };
                    form.FormClosed += (sender, args) => closed = true;
                    WinFormsApplication.Run(form);
                }

                // 3、只有显示、主题与空状态、关闭事件和释放全部确认才算通过。
                if (!shown || !presentation || !closed || !form.IsDisposed)
                {
                    Console.Error.WriteLine("Startup smoke failed: shown={0}, presentation={1}, closed={2}, disposed={3}",
                        shown, presentation, closed, form.IsDisposed);
                    return 1;
                }
                Console.WriteLine("Standalone ordinary viewer startup smoke passed.");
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
