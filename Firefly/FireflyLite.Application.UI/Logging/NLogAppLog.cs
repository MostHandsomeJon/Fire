using System;
using FireflyLite.Logger;

namespace FireflyLite.Application.UI.Logging
{
    /// <summary>
    /// 把界面日志写到现有的 NLog。
    /// 本身不解析来源，空来源由 <see cref="Logs"/> 记到 App。
    /// </summary>
    public sealed class NLogAppLog : IAppLog
    {
        /// <summary>
        /// 记录一条普通信息。
        /// </summary>
        /// <param name="source">日志来源。为空时记到 App。</param>
        /// <param name="message">要写入的内容。</param>
        public void Info(string source, string message)
        {
            // 1、交给 Logger 项目里的 NLog 包装。
            Logs.LogInfo(source, message);
        }

        /// <summary>
        /// 记录一条警告。
        /// </summary>
        /// <param name="source">日志来源。为空时记到 App。</param>
        /// <param name="message">要写入的内容。</param>
        public void Warn(string source, string message)
        {
            // 1、交给 Logger 项目里的 NLog 包装。
            Logs.LogWarning(source, message);
        }

        /// <summary>
        /// 记录一条错误文字。没有异常对象时使用。
        /// </summary>
        /// <param name="source">日志来源。为空时记到 App。</param>
        /// <param name="message">要写入的内容。</param>
        public void Error(string source, string message)
        {
            // 1、交给 Logger 项目里的 NLog 包装。
            Logs.LogError(source, message);
        }

        /// <summary>
        /// 记录异常。异常为 null 时，底层不会写日志。
        /// </summary>
        /// <param name="source">日志来源。为空时记到 App。</param>
        /// <param name="exception">要写入的异常。</param>
        public void Error(string source, Exception exception)
        {
            // 1、交给 Logger 项目里的 NLog 包装。异常为 null 时由 Logs 直接跳过。
            Logs.LogError(source, exception);
        }
    }
}
