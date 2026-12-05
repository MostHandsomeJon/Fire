using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Policies
{
    /// <summary>
    /// 请求重试选项
    /// <para>
    /// 显式重试配置。AllowReplay必须由调用方确认，不能从协议功能码推断动作安全。
    /// </para>
    /// </summary>
    public sealed class RequestRetryOptions
    {
        /// <summary>
        /// 是否允许重放
        /// <para>调用方必须确认操作可以安全重放</para>
        /// </summary>
        public bool AllowReplay { get; set; }

        /// <summary>
        /// 总超时时间
        /// <para>所有重试尝试的总时间限制</para>
        /// </summary>
        public TimeSpan TotalTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// 单次尝试超时时间
        /// <para>每次重试尝试的超时时间</para>
        /// </summary>
        public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(3);

        /// <summary>
        /// 创建选项快照
        /// <para>验证参数并返回不可变的快照</para>
        /// </summary>
        /// <returns>选项快照</returns>
        internal RequestRetryOptions Snapshot()
        {
            // 1. 验证总超时时间
            Validate(TotalTimeout, nameof(TotalTimeout));

            // 2. 验证单次尝试超时时间
            Validate(AttemptTimeout, nameof(AttemptTimeout));

            // 3. 返回不可变的快照
            return new RequestRetryOptions
            { AllowReplay = AllowReplay, TotalTimeout = TotalTimeout, AttemptTimeout = AttemptTimeout };
        }

        /// <summary>
        /// 验证时间范围
        /// </summary>
        /// <param name="value">时间值</param>
        /// <param name="name">参数名称</param>
        internal static void Validate(TimeSpan value, string name)
        {
            // 验证时间范围必须在 1 毫秒到 Int32.MaxValue 毫秒之间
            if (value.TotalMilliseconds < 1 || value.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(name, "期限必须在1毫秒到Int32.MaxValue毫秒之间");
            }
        }
    }

    /// <summary>
    /// 请求重试执行器
    /// <para>
    /// 有总期限的显式重试执行器；不拥有发送器，不自动重连，也不自动重放动作命令。
    /// 自定义发送器必须遵守请求期限和取消令牌；不能强制抢占不合作的同步驱动。
    /// </para>
    /// </summary>
    public sealed class RequestRetryExecutor
    {
        /// <summary>
        /// 发送函数
        /// <para>用于发送请求并获取响应</para>
        /// </summary>
        private readonly Func<CommunicationRequest, CancellationToken, Task<CommunicationResponse>> _send;

        /// <summary>
        /// 重试策略
        /// </summary>
        private readonly IRetryPolicy _policy;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="send">发送函数</param>
        /// <param name="policy">重试策略</param>
        public RequestRetryExecutor(Func<CommunicationRequest, CancellationToken, Task<CommunicationResponse>> send,
            IRetryPolicy policy)
        {
            // 1. 验证发送函数非空
            _send = send ?? throw new ArgumentNullException(nameof(send));

            // 2. 验证重试策略非空
            _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        }

        /// <summary>
        /// 执行重试请求
        /// </summary>
        /// <param name="requestFactory">每次尝试生成新RequestId和协议关联号；attempt从0开始</param>
        /// <param name="options">重试选项</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>通信响应</returns>
        public async Task<CommunicationResponse> ExecuteAsync(Func<int, CommunicationRequest> requestFactory,
            RequestRetryOptions options = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            // 1. 参数验证
            if (requestFactory == null)
            {
                throw new ArgumentNullException(nameof(requestFactory));
            }

            // 2. 创建选项快照
            var settings = (options ?? new RequestRetryOptions()).Snapshot();

            // 3. 获取最大重试次数
            var maxRetries = _policy.MaxRetryCount;
            if (maxRetries < 0 || maxRetries > 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(_policy), "单次执行最多允许1000次重试");
            }

            // 4. 启动计时器
            var watch = Stopwatch.StartNew();

            // 5. 创建 RequestId 集合，确保每次尝试使用不同的 ID
            var identities = new HashSet<string>(StringComparer.Ordinal);

            // 6. 创建链接的取消令牌源（调用方取消 + 总超时）
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                // 6.1 设置总超时
                deadline.CancelAfter(settings.TotalTimeout);

                try
                {
                    // 7. 重试循环
                    for (int attempt = 0; ; attempt++)
                    {
                        // 7.1 检查剩余时间预算
                        CheckBudget(watch, settings.TotalTimeout, deadline.Token);

                        // 7.2 通过工厂生成请求（每次尝试生成新的 RequestId）
                        var source = requestFactory(attempt);
                        if (source == null)
                        {
                            throw new ArgumentException("请求工厂返回了null", nameof(requestFactory));
                        }

                        // 7.3 验证 RequestId 唯一性
                        if (string.IsNullOrWhiteSpace(source.RequestId) || !identities.Add(source.RequestId))
                        {
                            throw new ArgumentException("每次尝试必须使用不同的非空RequestId", nameof(requestFactory));
                        }

                        // 7.4 验证请求完整性
                        if (source.Payload == null || source.Payload.Length == 0 || source.ResponseMatcher == null)
                        {
                            throw new ArgumentException("请求必须包含载荷和响应匹配器", nameof(requestFactory));
                        }

                        // 7.5 验证请求超时时间
                        RequestRetryOptions.Validate(source.Timeout, nameof(source.Timeout));

                        // 7.6 再次检查剩余时间预算
                        CheckBudget(watch, settings.TotalTimeout, deadline.Token);

                        // 7.7 计算剩余时间
                        var remaining = settings.TotalTimeout - watch.Elapsed;

                        // 7.8 计算本次尝试的超时时间（取请求超时和配置超时的较小值）
                        var timeout = source.Timeout < settings.AttemptTimeout ? source.Timeout : settings.AttemptTimeout;

                        // 7.9 确保不超过剩余时间
                        if (timeout > remaining)
                        {
                            timeout = remaining;
                        }

                        // 7.10 不改写调用方对象；每次尝试的排队/发送/等待均受剩余总预算限制
                        var request = new CommunicationRequest
                        {
                            RequestId = source.RequestId, TargetAddress = source.TargetAddress,
                            Payload = (byte[])source.Payload.Clone(), Priority = source.Priority, Timeout = timeout,
                            ResponseMatcher = source.ResponseMatcher, ResponseErrorMatcher = source.ResponseErrorMatcher
                        };

                        // 7.11 发送请求
                        var result = await _send(request, deadline.Token).ConfigureAwait(false);

                        // 7.12 检查剩余时间预算
                        CheckBudget(watch, settings.TotalTimeout, deadline.Token);

                        // 7.13 验证响应非空
                        if (result == null)
                        {
                            throw new InvalidOperationException("发送器返回了null响应");
                        }

                        // 7.14 判断是否应该返回结果
                        if (result.IsSuccess || !settings.AllowReplay || attempt >= maxRetries || !CanRetry(result))
                        {
                            return result;
                        }

                        // 7.15 准备重试
                        var error = result.Error ?? new TimeoutException("请求尝试超时");

                        // 7.16 检查策略是否允许重试
                        if (!_policy.ShouldRetry(error, attempt))
                        {
                            return result;
                        }

                        // 7.17 获取重试延迟
                        var delay = _policy.GetDelay(attempt);
                        if (delay < TimeSpan.Zero || delay.TotalMilliseconds > int.MaxValue)
                        {
                            throw new InvalidOperationException("重试策略返回了无效延迟");
                        }

                        // 7.18 检查剩余时间预算
                        CheckBudget(watch, settings.TotalTimeout, deadline.Token);

                        // 7.19 计算剩余时间
                        remaining = settings.TotalTimeout - watch.Elapsed;

                        // 7.20 等待重试延迟（不超过剩余时间）
                        await Task.Delay(delay < remaining ? delay : remaining, deadline.Token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested &&
                    (deadline.IsCancellationRequested || watch.Elapsed >= settings.TotalTimeout))
                {
                    // 8. 总超时到期，抛出超时异常
                    throw new TimeoutException("通信重试总期限已到；已提交命令的执行结果仍需调用方确认");
                }
            }
        }

        /// <summary>
        /// 检查时间预算
        /// </summary>
        /// <param name="watch">计时器</param>
        /// <param name="total">总时间</param>
        /// <param name="token">取消令牌</param>
        private static void CheckBudget(Stopwatch watch, TimeSpan total, CancellationToken token)
        {
            // 1. 检查取消令牌
            token.ThrowIfCancellationRequested();

            // 2. 检查剩余时间是否小于 1 毫秒
            if (total - watch.Elapsed < TimeSpan.FromMilliseconds(1))
            {
                throw new TimeoutException("通信重试总期限已到");
            }
        }

        /// <summary>
        /// 判断是否可以重试
        /// </summary>
        /// <param name="result">响应结果</param>
        /// <returns>是否可以重试</returns>
        private static bool CanRetry(CommunicationResponse result)
        {
            // 1. 即使自定义策略返回 true，也不能重放以下错误：
            //    - 取消
            //    - 参数错误
            //    - 无效操作
            //    - 对象已释放
            if (result.Error is OperationCanceledException || result.Error is ArgumentException ||
                result.Error is InvalidOperationException || result.Error is ObjectDisposedException)
                return false;

            // 2. 判断是否为瞬态错误（可重试的错误类型）
            var transient = result.Error == null ? result.CompletionReason == RequestCompletionReason.Timeout :
                result.Error is System.IO.IOException || result.Error is System.Net.Sockets.SocketException ||
                result.Error is TimeoutException;

            // 3. 只有瞬态错误且完成原因为以下之一时才允许重试：
            //    - 超时
            //    - 发送错误
            //    - 接收错误
            //    - 连接丢失
            return transient && (result.CompletionReason == RequestCompletionReason.Timeout ||
                 result.CompletionReason == RequestCompletionReason.SendError ||
                  result.CompletionReason == RequestCompletionReason.ReceiveError ||
                  result.CompletionReason == RequestCompletionReason.ConnectionLost);
        }
    }
}
