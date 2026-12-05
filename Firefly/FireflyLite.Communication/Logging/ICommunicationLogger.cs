using System;

namespace FireflyLite.Communication.Logging
{
    /// <summary>
    /// 通信日志记录器接口
    /// <para>
    /// 用于记录通信过程中的详细信息，便于现场问题诊断。
    /// </para>
    /// </summary>
    public interface ICommunicationLogger
    {
        /// <summary>
        /// 记录请求发送
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="slaveAddress">从站地址</param>
        /// <param name="functionCode">功能码</param>
        /// <param name="requestFrame">请求帧</param>
        /// <param name="sendTimeUtc">发送时间</param>
        void LogRequestSent(string requestId, byte slaveAddress, byte functionCode, byte[] requestFrame, DateTime sendTimeUtc);

        /// <summary>
        /// 记录响应接收
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="responseFrame">响应帧</param>
        /// <param name="receiveTimeUtc">接收时间</param>
        /// <param name="durationMs">耗时（毫秒）</param>
        void LogResponseReceived(string requestId, byte[] responseFrame, DateTime receiveTimeUtc, long durationMs);

        /// <summary>
        /// 记录请求完成
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="completionReason">完成原因</param>
        /// <param name="error">错误信息</param>
        void LogRequestCompleted(string requestId, string completionReason, string error = null);

        /// <summary>
        /// 记录通信错误
        /// </summary>
        /// <param name="requestId">请求ID</param>
        /// <param name="errorType">错误类型</param>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="exception">异常</param>
        void LogCommunicationError(string requestId, string errorType, string errorMessage, Exception exception = null);

        /// <summary>
        /// 记录缓冲区操作
        /// </summary>
        /// <param name="operation">操作类型</param>
        /// <param name="bufferSize">缓冲区大小</param>
        /// <param name="reason">原因</param>
        void LogBufferOperation(string operation, int bufferSize, string reason);
    }
}
