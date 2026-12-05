using System;

namespace FireflyLite.Communication.Models
{
    /// <summary>
    /// 错误严重程度枚举
    /// </summary>
    public enum ErrorSeverity
    {
        /// <summary>
        /// 信息
        /// </summary>
        Info,

        /// <summary>
        /// 警告
        /// </summary>
        Warning,

        /// <summary>
        /// 错误
        /// </summary>
        Error,

        /// <summary>
        /// 严重
        /// </summary>
        Critical,

        /// <summary>
        /// 致命
        /// </summary>
        Fatal
    }

    /// <summary>
    /// 通信异常
    /// <para>
    /// 通信层专用的异常类，包含详细的错误信息和上下文。
    /// </para>
    /// </summary>
    public class CommunicationException : Exception
    {
        /// <summary>
        /// 错误代码
        /// <para>用于错误分类和识别</para>
        /// </summary>
        public string ErrorCode { get; set; }

        /// <summary>
        /// 错误严重程度
        /// </summary>
        public ErrorSeverity Severity { get; set; }

        /// <summary>
        /// 是否可重试
        /// <para>标识该错误是否可以通过重试恢复</para>
        /// </summary>
        public bool IsRetryable { get; set; }

        /// <summary>
        /// 错误上下文
        /// <para>错误发生时的上下文信息</para>
        /// </summary>
        public object Context { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public CommunicationException()
        {
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="message">错误消息</param>
        public CommunicationException(string message) : base(message)
        {
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="innerException">内部异常</param>
        public CommunicationException(string message, Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="errorCode">错误代码</param>
        /// <param name="message">错误消息</param>
        /// <param name="severity">错误严重程度</param>
        /// <param name="isRetryable">是否可重试</param>
        public CommunicationException(string errorCode, string message, ErrorSeverity severity, bool isRetryable)
            : base(message)
        {
            ErrorCode = errorCode;
            Severity = severity;
            IsRetryable = isRetryable;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="errorCode">错误代码</param>
        /// <param name="message">错误消息</param>
        /// <param name="innerException">内部异常</param>
        /// <param name="severity">错误严重程度</param>
        /// <param name="isRetryable">是否可重试</param>
        public CommunicationException(string errorCode, string message, Exception innerException, ErrorSeverity severity, bool isRetryable)
            : base(message, innerException)
        {
            ErrorCode = errorCode;
            Severity = severity;
            IsRetryable = isRetryable;
        }
    }
}
