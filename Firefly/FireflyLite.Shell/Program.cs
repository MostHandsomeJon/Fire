using System;
using System.Windows.Forms;
using DryIoc;
using WinFormsApp = System.Windows.Forms.Application;
using FireflyLite.Application.UI;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.Language;
using FireflyLite.Hardware.Galvo.Base;
using FireflyLite.Hardware.Services;
using FireflyLite.Shell.Presenters;
using FireflyLite.Shell.Views;

namespace FireflyLite.Shell
{
    /// <summary>
    /// 程序入口。创建容器、主窗口和 Presenter，然后进入 WinForms 消息循环。
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 启动应用。WinForms 要求入口标 <see cref="STAThreadAttribute"/>。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // 1、启用视觉样式，并接管 UI 线程上未处理的异常。
            WinFormsApp.EnableVisualStyles();
            WinFormsApp.SetCompatibleTextRenderingDefault(false);
            WinFormsApp.ThreadException += OnThreadException;

            using (var container = new Container())
            {
                // 2、注册设备、语言、页面和 Presenter。
                CompositionRoot.Register(container);

                // 3、先解析单例，保证主窗口显示前设备管理器和振镜已创建。
                var deviceManager = container.Resolve<IDeviceManagerService>();
                //var galvoDevice = container.Resolve<IGalvoDevice>();

                // 4、打标过程中不允许关窗，避免振镜还在出光时退出。
                var shell = new ShellForm();
             
                shell.AllowClose = delegate
                {
                    //var snapshot = galvoDevice.Snapshot;
                    //if (snapshot != null && snapshot.IsMarking)
                    //{
                    //    shell.ShowWarning(UiServices.Language.Get(TextKey.CannotCloseWhileMarking));
                    //    return false;
                    //}

                    return true;
                };
                var test = new TestForm();
                container.RegisterInstance<IShellView>(shell);

                // 5、Presenter 刷标题和运行状态，再进入消息循环。容器随 using 在退出时释放。
                var presenter = container.Resolve<ShellPresenter>();
                presenter.Start();
                WinFormsApp.Run(shell);
                //WinFormsApp.Run(test );
            }
        }

        /// <summary>
        /// UI 线程异常。先写日志，再用语言包弹错误框；语言服务还没起来时退回系统消息框。
        /// </summary>
        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            var message = e.Exception == null ? "未知错误" : e.Exception.Message;
            if (UiServices.Log != null)
            {
                UiServices.Log.Error("UI", e.Exception ?? new InvalidOperationException(message));
            }

            if (UiServices.Language != null)
            {
                FireflyMessageForm.ShowError(Form.ActiveForm, message);
            }
            else
            {
                MessageBox.Show(message, "IntelliCarve Firefly", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
