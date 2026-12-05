using System;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Mvp
{
    /// <summary>
    /// WinForms 控件的 UI 线程派发。
    /// 设备回调、语言切换可能不在界面线程，改控件前先走这里。
    /// </summary>
    public static class UiThread
    {
        /// <summary>
        /// 在控件所在线程执行动作。已经在界面线程时直接执行，否则异步派发。
        /// 控件已释放，或动作为空时直接返回。
        /// </summary>
        /// <param name="control">用来判断线程和派发的控件。</param>
        /// <param name="action">要在界面线程上执行的动作。</param>
        public static void Run(Control control, Action action)
        {
            // 1、没有控件无法判断线程。
            if (control == null)
            {
                throw new ArgumentNullException(nameof(control));
            }

            // 2、没有动作，或控件已经释放，都不需要派发。
            if (action == null || control.IsDisposed)
            {
                return;
            }

            // 3、句柄已创建且当前不在控件线程时，异步派发到界面线程。
            if (control.IsHandleCreated && control.InvokeRequired)
            {
                try
                {
                    control.BeginInvoke(action);
                }
                catch (InvalidOperationException)
                {
                    // 控件在派发前已释放，忽略这次刷新。
                }

                return;
            }

            // 4、已经在界面线程，或句柄尚未创建时，直接执行。
            action();
        }
    }
}
