using System;
using System.Windows.Forms;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>独立固定图集演示及无窗口位图检查入口。</summary>
    internal static class Program
    {
        #region 入口方法

        /// <summary>无参数时打开演示窗口；--self-test 执行二十项托管检查；--window-test 执行五项窗口检查；--curvature-study 执行固定角亏教学对照。</summary>
        /// <param name="args">命令行参数。</param>
        /// <returns>正常退出或检查通过为 0；检查失败为 1；参数错误为 2。</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--self-test") return UvViewerChecks.Run();
            if (args.Length == 1 && args[0] == "--curvature-study") return FixedCurvatureStudy.Run();
            bool windowTest = args.Length == 1 && args[0] == "--window-test";
            if (args.Length != 0 && !windowTest) return 2;
            // 窗口级自动检查中的普通异常向测试入口传播，而不是打开未处理异常对话框。
            if (windowTest)
                System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            // 显式限定 WinForms Application，避免与 FireflyLite.Application 命名空间冲突。
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            if (windowTest) return UvWindowChecks.Run();
            // 启动只读恢复普通显示偏好；配置目录不可用仍可启动固定示例。
            string path = null, message;
            PreviewDisplayPreferences preferences;
            try
            {
                path = PreviewPreferencesStore.DefaultPath();
                preferences = PreviewPreferencesStore.Load(path, out message);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.Security.SecurityException)
            {
                preferences = PreviewDisplayPreferences.Defaults();
                message = "本地配置目录不可用，使用默认值";
            }
            using (var form = new OfflineUvViewerForm(preferences, path, message))
                System.Windows.Forms.Application.Run(form);
            return 0;
        }

        #endregion
    }
}
