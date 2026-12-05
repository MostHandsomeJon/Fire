using System;

namespace FireflyLite.Application.UI.Logging
{
    /// <summary>
    /// 界面日志。写入 NLog，来源作为日志器名称，用来区分窗体、页面和对话框。
    /// 来源为空时记到 App。窗体生命周期一般用来源传窗体 Name。
    /// </summary>
    public interface IAppLog
    {
        /// <summary>
        /// 记录一条普通信息，例如窗口打开、关闭和语言切换。
        /// </summary>
        /// <param name="source">日志来源。为空时使用 App。</param>
        /// <param name="message">要写入的内容。</param>
        void Info(string source, string message);

        /// <summary>
        /// 记录一条警告。对话框弹出警告时使用。
        /// </summary>
        /// <param name="source">日志来源。为空时使用 App。</param>
        /// <param name="message">要写入的内容。</param>
        void Warn(string source, string message);

        /// <summary>
        /// 记录一条错误文字。没有异常对象时使用，例如对话框里的错误提示。
        /// </summary>
        /// <param name="source">日志来源。为空时使用 App。</param>
        /// <param name="message">要写入的内容。</param>
        void Error(string source, string message);

        /// <summary>
        /// 记录异常。异常为 null 时不写日志。
        /// 界面线程上未处理的异常用此方法，来源传 UI。
        /// </summary>
        /// <param name="source">日志来源。为空时使用 App。</param>
        /// <param name="exception">要写入的异常。</param>
        void Error(string source, Exception exception);
    }
}
