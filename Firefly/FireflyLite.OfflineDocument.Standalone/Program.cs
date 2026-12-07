using System;
// 显式使用 WinForms 类型别名，避免与 FireflyLite.Application 命名空间冲突。
using WinFormsApplication = global::System.Windows.Forms.Application;
using FireflyLite.Application.UI.Controls;

namespace FireflyLite.OfflineDocument.Standalone
{
    /// <summary>
    /// 普通文字与静态图片文档的独立启动宿主。
    /// 不加载主应用、工业工程、运行配置、硬件或网络服务。
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 在 STA UI 线程启动独立文档窗口，并在窗口退出后释放其资源。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // 1、在创建任何窗口之前初始化 WinForms 基础视觉样式和文字绘制模式。
            //    窗口颜色、字体和业务控件仍由原有 FireflyTheme 统一提供。
            WinFormsApplication.EnableVisualStyles();
            WinFormsApplication.SetCompatibleTextRenderingDefault(false);

            // 2、直接使用已经通过回归的独立普通文档窗口。
            //    启动为空白会话，不自动打开文件、不启动其他应用。
            //    窗口本身负责未保存确认以及草稿、文件、预览资源管理。
            using(var form=new OfflineDocumentEditorForm())
            {
                // 3、运行正常的 UI 消息循环；关闭窗口后自然退出，
                //    using 确保宿主持有的窗体资源得到释放。
                WinFormsApplication.Run(form);
            }
        }
    }
}
