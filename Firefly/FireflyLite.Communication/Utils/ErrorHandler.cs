using System;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Utils
{
    /// <summary>
    /// 错误处理辅助类
    /// <para>
    /// 提供统一的错误处理机制，确保错误不会导致程序崩溃。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 所有异常都被捕获，不会传播到调用者
    /// - 错误通过事件或回调通知调用者
    /// - 提供详细的错误信息（类型、消息、堆栈跟踪）
    /// - 支持同步和异步操作
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 传输层错误处理
    /// - 通道错误处理
    /// - 序列化错误处理
    /// - 任何需要安全执行的操作
    /// </para>
    /// </summary>
    public static class ErrorHandler
    {
        /// <summary>
        /// 安全执行操作（同步）
        /// <para>
        /// 捕获所有异常，不会让异常传播到调用者。
        /// </para>
        /// <para>
        /// 用法：
        /// <code>
        /// ErrorHandler.SafeExecute(() => transport.Connect(), 
        ///     ex => LogError(ex));
        /// </code>
        /// </para>
        /// </summary>
        /// <param name="action">要执行的操作</param>
        /// <param name="onError">错误回调（可选）</param>
        /// <param name="context">上下文信息（可选，用于日志）</param>
        public static void SafeExecute(Action action, Action<Exception> onError = null, string context = null)
        {
            try
            {
                // 1. 执行操作
                action?.Invoke();
            }
            catch (Exception ex)
            {
                // 2. 包装异常，添加上下文信息
                var wrappedException = WrapException(ex, context);

                // 3. 调用错误回调
                onError?.Invoke(wrappedException);
            }
        }

        /// <summary>
        /// 安全执行操作并返回结果（同步）
        /// <para>
        /// 捕获所有异常，返回默认值。
        /// </para>
        /// </summary>
        /// <typeparam name="T">返回类型</typeparam>
        /// <param name="func">要执行的函数</param>
        /// <param name="defaultValue">异常时返回的默认值</param>
        /// <param name="onError">错误回调（可选）</param>
        /// <param name="context">上下文信息（可选）</param>
        /// <returns>操作结果或默认值</returns>
        public static T SafeExecute<T>(Func<T> func, T defaultValue = default(T), Action<Exception> onError = null, string context = null)
        {
            try
            {
                // 1. 如果函数不为空，执行并返回结果
                if (func != null)
                {
                    return func.Invoke();
                }

                // 2. 函数为空，返回默认值
                return defaultValue;
            }
            catch (Exception ex)
            {
                // 3. 包装异常，添加上下文信息
                var wrappedException = WrapException(ex, context);

                // 4. 调用错误回调
                onError?.Invoke(wrappedException);

                // 5. 返回默认值
                return defaultValue;
            }
        }

        /// <summary>
        /// 安全执行操作（异步）
        /// <para>
        /// 捕获所有异常，不会让异常传播到调用者。
        /// </para>
        /// </summary>
        /// <param name="action">要执行的异步操作</param>
        /// <param name="onError">错误回调（可选）</param>
        /// <param name="context">上下文信息（可选）</param>
        /// <returns>执行任务</returns>
        public static async Task SafeExecuteAsync(Func<Task> action, Action<Exception> onError = null, string context = null)
        {
            try
            {
                // 1. 如果异步操作不为空，执行并等待
                if (action != null)
                {
                    await action().ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                // 2. 包装异常，添加上下文信息
                var wrappedException = WrapException(ex, context);

                // 3. 调用错误回调
                onError?.Invoke(wrappedException);
            }
        }

        /// <summary>
        /// 安全执行操作并返回结果（异步）
        /// <para>
        /// 捕获所有异常，返回默认值。
        /// </para>
        /// </summary>
        /// <typeparam name="T">返回类型</typeparam>
        /// <param name="func">要执行的异步函数</param>
        /// <param name="defaultValue">异常时返回的默认值</param>
        /// <param name="onError">错误回调（可选）</param>
        /// <param name="context">上下文信息（可选）</param>
        /// <returns>操作结果或默认值</returns>
        public static async Task<T> SafeExecuteAsync<T>(Func<Task<T>> func, T defaultValue = default(T), Action<Exception> onError = null, string context = null)
        {
            try
            {
                // 1. 如果异步函数不为空，执行并等待结果
                if (func != null)
                {
                    return await func().ConfigureAwait(false);
                }

                // 2. 函数为空，返回默认值
                return defaultValue;
            }
            catch (Exception ex)
            {
                // 3. 包装异常，添加上下文信息
                var wrappedException = WrapException(ex, context);

                // 4. 调用错误回调
                onError?.Invoke(wrappedException);

                // 5. 返回默认值
                return defaultValue;
            }
        }

        /// <summary>
        /// 包装异常，添加上下文信息
        /// <para>
        /// 将原始异常包装在CommunicationException中，添加上下文信息。
        /// </para>
        /// </summary>
        /// <param name="exception">原始异常</param>
        /// <param name="context">上下文信息</param>
        /// <returns>包装后的异常</returns>
        private static Exception WrapException(Exception exception, string context)
        {
            // 1. 如果上下文信息为空，直接返回原始异常
            if (string.IsNullOrEmpty(context))
            {
                return exception;
            }

            // 2. 构造包含上下文信息的错误消息
            var message = $"[{context}] {exception.Message}";

            // 3. 创建包装异常，保留原始异常作为内部异常
            return new CommunicationException(message, exception);
        }
    }
}
