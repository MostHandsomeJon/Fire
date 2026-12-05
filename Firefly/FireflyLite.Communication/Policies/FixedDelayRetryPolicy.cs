using System;

namespace FireflyLite.Communication.Policies
{
    /// <summary>
    /// 固定延迟重试策略
    /// <para>
    /// 每次重试使用相同的延迟时间，简单且可预测。
    /// </para>
    /// <para>
    /// 特点：
    /// - 实现简单，易于理解
    /// - 延迟时间固定，可预测
    /// - 适合重试次数较少的场景
    /// - 不适合高频重试场景（可能导致资源耗尽）
    /// </para>
    /// <para>
    /// 延迟计算：
    /// delay = fixedDelay（每次都相同）
    /// </para>
    /// <para>
    /// 示例（固定延迟1秒）：
    /// - 第0次重试：1秒
    /// - 第1次重试：1秒
    /// - 第2次重试：1秒
    /// - ...
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 快速失败的场景（少量重试）
    /// - 延迟时间需要精确控制的场景
    /// - 测试和调试
    /// </para>
    /// <para>
    /// 可重试的异常类型：
    /// - TimeoutException：操作超时
    /// - IOException：IO错误
    /// - SocketException：网络错误
    /// </para>
    /// </summary>
    public class FixedDelayRetryPolicy : IRetryPolicy
    {
        /// <summary>
        /// 最大重试次数
        /// <para>超过此次数后将不再重试</para>
        /// </summary>
        private readonly int _maxRetryCount;

        /// <summary>
        /// 固定延迟时间
        /// <para>每次重试都使用相同的延迟时间</para>
        /// </summary>
        private readonly TimeSpan _delay;

        /// <summary>
        /// 默认构造函数
        /// <para>
        /// 使用默认参数：
        /// - 最大重试次数：3次
        /// - 固定延迟：1秒
        /// </para>
        /// </summary>
        public FixedDelayRetryPolicy()
            : this(3, TimeSpan.FromSeconds(1))
        {
        }

        /// <summary>
        /// 自定义构造函数
        /// <para>
        /// 允许自定义重试策略参数。
        /// </para>
        /// </summary>
        /// <param name="maxRetryCount">最大重试次数</param>
        /// <param name="delay">固定延迟时间</param>
        /// <exception cref="ArgumentOutOfRangeException">参数超出合理范围</exception>
        public FixedDelayRetryPolicy(int maxRetryCount, TimeSpan delay)
        {
            // 1. 验证最大重试次数
            if (maxRetryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetryCount), "最大重试次数不能为负数");
            }

            // 2. 验证延迟时间
            if (delay < TimeSpan.Zero || delay.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(delay), "延迟时间不能为负数");
            }

            // 3. 保存参数
            _maxRetryCount = maxRetryCount;
            _delay = delay;
        }

        /// <summary>
        /// 最大重试次数
        /// </summary>
        public int MaxRetryCount => _maxRetryCount;

        /// <summary>
        /// 判断是否应该重试
        /// <para>
        /// 根据异常类型和重试次数判断。
        /// </para>
        /// </summary>
        /// <param name="exception">发生的异常</param>
        /// <param name="retryCount">当前重试次数</param>
        /// <returns>是否应该重试</returns>
        public bool ShouldRetry(Exception exception, int retryCount)
        {
            // 1. 验证重试次数
            if (retryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(retryCount));
            }

            // 2. 超过最大重试次数，不再重试
            if (retryCount >= _maxRetryCount)
            {
                return false;
            }

            // 3. 检查可重试的异常类型
            if (exception is TimeoutException)
            {
                return true;
            }

            if (exception is System.IO.IOException)
            {
                return true;
            }

            if (exception is System.Net.Sockets.SocketException)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 获取重试延迟时间
        /// <para>
        /// 返回固定的延迟时间。
        /// </para>
        /// </summary>
        /// <param name="retryCount">当前重试次数（此参数被忽略）</param>
        /// <returns>固定的延迟时间</returns>
        public TimeSpan GetDelay(int retryCount)
        {
            // 1. 验证重试次数
            if (retryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(retryCount));
            }

            // 2. 返回固定的延迟时间（忽略 retryCount 参数）
            return _delay;
        }

        /// <summary>
        /// 重置重试计数器
        /// <para>
        /// 固定延迟策略是无状态的，不需要维护计数器。
        /// </para>
        /// </summary>
        public void Reset()
        {
            // 固定延迟策略是无状态的，不需要维护计数器
            // 此方法为空实现，保留接口兼容性
        }
    }
}
