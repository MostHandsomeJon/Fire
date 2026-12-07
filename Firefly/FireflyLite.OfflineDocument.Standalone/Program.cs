using System;
using System.Windows.Forms;
// 显式使用 WinForms 类型别名，避免与 FireflyLite.Application 命名空间冲突。
using WinFormsApplication = global::System.Windows.Forms.Application;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineDocument.Standalone
{
    /// <summary>
    /// 普通文字与静态图片文档的独立启动宿主。
    /// 不加载主应用、工业工程、运行配置、硬件或网络服务。
    /// </summary>
    internal static class Program
    {
        /// <summary>CI 专用启动验收参数；正常启动不带参数。</summary>
        private const string StartupSmokeArgument = "--startup-smoke";

        /// <summary>
        /// 在 STA UI 线程启动独立窗口，或执行有明确退出条件的启动冒烟检查。
        /// </summary>
        /// <param name="args">无参数为普通启动；仅支持明确的启动冒烟参数。</param>
        /// <returns>正常退出或冒烟成功为 0；不支持的参数为 2；冒烟失败为 1。</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            // 1、在创建任何窗口之前识别启动模式。
            //    未识别的参数不应意外打开窗口并导致自动化进程一直等待。
            bool smoke = args.Length == 1 &&
                StringComparer.Ordinal.Equals(args[0], StartupSmokeArgument);
            if (args.Length != 0 && !smoke)
                return 2;

            // 2、初始化 WinForms 基础视觉样式；窗口字体和颜色仍由公共主题提供。
            //    仅冒烟模式将未处理的 UI 异常直接传播，避免系统错误对话框阻塞 CI。
            if (smoke)
                WinFormsApplication.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            WinFormsApplication.EnableVisualStyles();
            WinFormsApplication.SetCompatibleTextRenderingDefault(false);

            // 3、独立宿主复用同一个普通文档窗体，不创建额外的主题或测试窗口。
            if (smoke)
                return RunStartupSmoke();

            // 4、正常启动为空白会话，不自动打开文件；关闭后由 using 释放资源。
            using (var form = new OfflineDocumentEditorForm())
            {
                WinFormsApplication.Run(form);
            }
            return 0;
        }

        /// <summary>
        /// 验证实际独立 EXE 的窗口创建、公共主题、消息循环及退出释放。
        /// 不读写用户文档，不模拟真实键鼠或视觉验收。
        /// </summary>
        /// <returns>完成启动、主题检查、关闭及资源释放时返回 0，否则返回 1。</returns>
        private static int RunStartupSmoke()
        {
            bool shown = false;
            bool themeMatches = false;
            bool closed = false;
            try
            {
                // 1、构造与正常启动相同的真实窗体，而不是替代测试控件。
                var form = new OfflineDocumentEditorForm();
                using (form)
                {
                    // 2、等首次 Shown 事件，核对实际窗口句柄、可见状态及公共主题。
                    //    通过 BeginInvoke 在后续 UI 消息中关闭，验证消息循环确实可处理回调。
                    form.Shown += (sender, e) =>
                    {
                        shown = form.IsHandleCreated && form.Visible;
                        themeMatches = form.BackColor == FireflyTheme.WindowBack &&
                            form.ForeColor == FireflyTheme.Text &&
                            form.Font.Equals(FireflyTheme.UiFont);
                        form.BeginInvoke(new Action(form.Close));
                    };
                    form.FormClosed += (sender, e) => closed = true;
                    WinFormsApplication.Run(form);
                }

                // 3、必须实际显示、主题一致、触发关闭并释放窗体，才返回成功。
                //    CI 另设独立进程超时，用于识别未触发事件或消息循环阻塞。
                return shown && themeMatches && closed && form.IsDisposed ? 0 : 1;
            }
            catch (Exception)
            {
                // 4、冒烟异常转为非零退出码；绝不把未完成的检查当作成功。
                //    普通启动模式保持原有异常处理方式，不受此分支影响。
                return 1;
            }
        }
    }
}
