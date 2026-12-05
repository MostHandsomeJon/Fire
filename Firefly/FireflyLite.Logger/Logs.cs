using System;

namespace FireflyLite.Logger
{
    /// <summary>
    /// 日志工具类
    /// </summary>
    public static class Logs
    {
        private static readonly NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();

        /// <summary>
        /// 记录跟踪日志
        /// </summary>
        public static void LogTrace(string message) => logger.Trace(message);

        /// <summary>
        /// 记录调试日志
        /// </summary>
        public static void LogDebug(string message) => logger.Debug(message);

        /// <summary>
        /// 记录信息日志
        /// </summary>
        public static void LogInfo(string message) => logger.Info(message);

        /// <summary>
        /// 按来源记录信息日志。
        /// </summary>
        public static void LogInfo(string source, string message) => For(source).Info(message);

        /// <summary>
        /// 记录警告日志
        /// </summary>
        public static void LogWarning(string message) => logger.Warn(message);

        /// <summary>
        /// 按来源记录警告日志。
        /// </summary>
        public static void LogWarning(string source, string message) => For(source).Warn(message);

        /// <summary>
        /// 记录错误日志
        /// </summary>
        public static void LogError(string message) => logger.Error(message);

        /// <summary>
        /// 按来源记录错误日志。
        /// </summary>
        public static void LogError(string source, string message) => For(source).Error(message);

        /// <summary>
        /// 记录异常日志
        /// </summary>
        public static void LogError(Exception exception) => logger.Error(exception, exception.Message);

        /// <summary>
        /// 按来源记录异常日志。
        /// </summary>
        public static void LogError(string source, Exception exception)
        {
            if (exception == null)
                return;

            For(source).Error(exception, exception.Message);
        }

        private static NLog.Logger For(string source)
        {
            return NLog.LogManager.GetLogger(string.IsNullOrEmpty(source) ? "App" : source);
        }
    }
}
