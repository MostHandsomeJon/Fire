using System;

namespace FireflyLite.Communication.Logging
{
    /// <summary>
    /// 控制台通信日志记录器
    /// <para>
    /// 将通信日志输出到控制台，便于调试和诊断。
    /// </para>
    /// </summary>
    public class ConsoleCommunicationLogger : ICommunicationLogger
    {
        /// <summary>
        /// 是否启用日志
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 是否记录原始帧（十六进制）
        /// </summary>
        public bool LogRawFrames { get; set; } = false;

        /// <summary>仅用于受控诊断。默认隐藏调用方标识和自由文本，避免凭据进入日志。</summary>
        public bool LogSensitiveDetails { get; set; } = false;

        private string Detail(string value) => LogSensitiveDetails ? value : "[redacted]";

        /// <summary>
        /// 记录请求发送
        /// </summary>
        public void LogRequestSent(string requestId, byte slaveAddress, byte functionCode, byte[] requestFrame, DateTime sendTimeUtc)
        {
            // 1. 检查是否启用日志
            if (!Enabled)
            {
                return;
            }

            // 2. 根据配置决定是否记录原始帧（十六进制格式）
            var frameHex = LogRawFrames ? BitConverter.ToString(requestFrame) : "[skipped]";

            // 3. 输出请求发送日志
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] REQ_SENT: ID={Detail(requestId)}, Addr={slaveAddress}, FC=0x{functionCode:X2}, Frame={frameHex}");
        }

        /// <summary>
        /// 记录响应接收
        /// </summary>
        public void LogResponseReceived(string requestId, byte[] responseFrame, DateTime receiveTimeUtc, long durationMs)
        {
            // 1. 检查是否启用日志
            if (!Enabled)
            {
                return;
            }

            // 2. 根据配置决定是否记录原始帧（十六进制格式）
            var frameHex = LogRawFrames ? BitConverter.ToString(responseFrame) : "[skipped]";

            // 3. 输出响应接收日志
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] RESP_RECV: ID={Detail(requestId)}, Frame={frameHex}, Duration={durationMs}ms");
        }

        /// <summary>
        /// 记录请求完成
        /// </summary>
        public void LogRequestCompleted(string requestId, string completionReason, string error = null)
        {
            // 1. 检查是否启用日志
            if (!Enabled)
            {
                return;
            }

            // 2. 构建错误后缀（如果有错误）
            var errorSuffix = string.IsNullOrEmpty(error) ? "" : $", Error={Detail(error)}";

            // 3. 输出请求完成日志
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] REQ_COMP: ID={Detail(requestId)}, Reason={Detail(completionReason)}{errorSuffix}");
        }

        /// <summary>
        /// 记录通信错误
        /// </summary>
        public void LogCommunicationError(string requestId, string errorType, string errorMessage, Exception exception = null)
        {
            // 1. 检查是否启用日志
            if (!Enabled)
            {
                return;
            }

            // 2. 构建异常后缀（如果有异常）
            var exceptionSuffix = exception == null ? "" : $", Exception={Detail(exception.Message)}";

            // 3. 输出通信错误日志
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] COMM_ERR: ID={Detail(requestId)}, Type={Detail(errorType)}, Message={Detail(errorMessage)}{exceptionSuffix}");
        }

        /// <summary>
        /// 记录缓冲区操作
        /// </summary>
        public void LogBufferOperation(string operation, int bufferSize, string reason)
        {
            // 1. 检查是否启用日志
            if (!Enabled)
            {
                return;
            }

            // 2. 输出缓冲区操作日志
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] BUF_OP: Op={Detail(operation)}, Size={bufferSize}, Reason={Detail(reason)}");
        }
    }
}
