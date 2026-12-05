using System;

namespace FireflyLite.Communication.Policies
{
    /// <summary>
    /// 指数退避重试策略
    /// <para>
    /// 每次重试的延迟时间按指数增长，避免在系统过载时继续重试。
    /// </para>
    /// <para>
    /// 特点：
    /// - 初始延迟较小，快速重试
    /// - 随着重试次数增加，延迟时间指数增长
    /// - 避免在系统过载时雪崩
    /// - 适合网络不稳定或临时故障的场景
    /// </para>
    /// <para>
    /// 延迟计算公式：
    /// delay = min(initialDelay * backoffFactor^retryCount, maxDelay)
    /// </para>
    /// <para>
    /// 示例（初始1秒，因子2，最大30秒）：
    /// - 第0次重试：1秒
    /// - 第1次重试：2秒
    /// - 第2次重试：4秒
    /// - 第3次重试：8秒
    /// - 第4次重试：16秒
    /// - 第5次重试：30秒（达到最大值）
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 网络通信（TCP、HTTP）
    /// - 数据库连接
    /// - 云服务API调用
    /// </para>
    /// <para>
    /// 可重试的异常类型：
    /// - TimeoutException：操作超时
    /// - IOException：IO错误
    /// - SocketException：网络错误
    /// </para>
    /// </summary>
    public class ExponentialBackoffRetryPolicy : IRetryPolicy
    {
        /// <summary>
        /// 最大重试次数
        /// <para>超过此次数后将不再重试</para>
        /// </summary>
        private readonly int _maxRetryCount;

        /// <summary>
        /// 初始延迟时间
        /// <para>第一次重试的延迟时间</para>
        /// </summary>
        private readonly TimeSpan _initialDelay;

        /// <summary>
        /// 最大延迟时间
        /// <para>指数增长后的延迟不会超过此值</para>
        /// </summary>
        private readonly TimeSpan _maxDelay;

        /// <summary>
        /// 退避因子
        /// <para>每次重试延迟时间的增长倍数</para>
        /// </summary>
        /// <summary>
        /// 退避因子
        /// <para>每次重试延迟时间的增长倍数</para>
        /// </summary>
        private readonly double _backoffFactor;

        /// <summary>
        /// 抖动比例
        /// <para>用于添加随机性，避免多个客户端同时重试</para>
        /// </summary>
        private readonly double _jitterRatio;

        /// <summary>
        /// 随机数生成器
        /// <para>用于生成抖动延迟</para>
        /// </summary>
        private static readonly Random Jitter = new Random();

        /// <summary>
        /// 默认构造函数
        /// <para>
        /// 使用默认参数：
        /// - 最大重试次数：3次
        /// - 初始延迟：1秒
        /// - 最大延迟：30秒
        /// - 退避因子：2.0
        /// </para>
        /// </summary>
        public ExponentialBackoffRetryPolicy()
            : this(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), 2.0)
        {
        }

        /// <summary>
        /// 自定义构造函数
        /// <para>
        /// 允许自定义重试策略参数。
        /// </para>
        /// </summary>
        /// <param name="maxRetryCount">最大重试次数</param>
        /// <param name="initialDelay">初始延迟时间</param>
        /// <param name="maxDelay">最大延迟时间</param>
        /// <param name="backoffFactor">退避因子（建议值：1.5-3.0）</param>
        /// <exception cref="ArgumentOutOfRangeException">参数超出合理范围</exception>
        public ExponentialBackoffRetryPolicy(int maxRetryCount, TimeSpan initialDelay, TimeSpan maxDelay, double backoffFactor)
            : this(maxRetryCount, initialDelay, maxDelay, backoffFactor, 0)
        {
        }

        /// <summary>
        /// 自定义构造函数（带抖动）
        /// <para>
        /// jitterRatio为0保持原有确定性；1为[0,上限退避值]的全抖动，不采用Polly的特定算法。
        /// </para>
        /// </summary>
        /// <param name="maxRetryCount">最大重试次数</param>
        /// <param name="initialDelay">初始延迟时间</param>
        /// <param name="maxDelay">最大延迟时间</param>
        /// <param name="backoffFactor">退避因子</param>
        /// <param name="jitterRatio">抖动比例（0-1）</param>
        public ExponentialBackoffRetryPolicy(int maxRetryCount, TimeSpan initialDelay, TimeSpan maxDelay,
            double backoffFactor, double jitterRatio)
        {
            // 1. 验证最大重试次数
            if (maxRetryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetryCount), "最大重试次数不能为负数");
            }

            // 2. 验证初始延迟
            if (initialDelay < TimeSpan.Zero || initialDelay.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(initialDelay), "初始延迟不能为负数");
            }

            // 3. 验证最大延迟
            if (maxDelay < TimeSpan.Zero || maxDelay.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDelay), "最大延迟不能为负数");
            }

            // 4. 验证退避因子
            if (backoffFactor < 1.0 || double.IsNaN(backoffFactor) || double.IsInfinity(backoffFactor))
            {
                throw new ArgumentOutOfRangeException(nameof(backoffFactor), "退避因子不能小于1.0");
            }

            // 5. 验证抖动比例
            if (jitterRatio < 0 || jitterRatio > 1 || double.IsNaN(jitterRatio))
                throw new ArgumentOutOfRangeException(nameof(jitterRatio));

            // 6. 保存参数
            _maxRetryCount = maxRetryCount;
            _initialDelay = initialDelay;
            _maxDelay = maxDelay;
            _backoffFactor = backoffFactor;
            _jitterRatio = jitterRatio;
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

            // 4. 根据业务需求添加更多可重试的异常类型
            //    例如：WebException、HttpRequestException等

            return false;
        }

        /// <summary>
        /// 获取重试延迟时间
        /// <para>
        /// 按指数退避计算延迟时间。
        /// </para>
        /// </summary>
        /// <param name="retryCount">当前重试次数</param>
        /// <returns>延迟时间</returns>
        public TimeSpan GetDelay(int retryCount)
        {
            // 1. 验证重试次数
            if (retryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(retryCount));
            }

            // 2. 先限幅再构造 TimeSpan，避免指数溢出
            //    0 * Infinity 也必须保持 0 而不是 NaN
            if (_initialDelay == TimeSpan.Zero || _maxDelay == TimeSpan.Zero)
            {
                return TimeSpan.Zero;
            }

            // 3. 计算指数退避延迟
            var milliseconds = Math.Min(_maxDelay.TotalMilliseconds,
                _initialDelay.TotalMilliseconds * Math.Pow(_backoffFactor, retryCount));

            // 4. 如果启用了抖动，添加随机性
            if (_jitterRatio > 0)
            {
                double sample;
                // 4.1 加锁保护随机数生成器
                lock (Jitter) sample = Jitter.NextDouble();

                // 4.2 应用抖动：milliseconds * (1 - jitterRatio + jitterRatio * sample)
                milliseconds *= 1 - _jitterRatio + _jitterRatio * sample;
            }

            // 5. 转换为 TimeSpan 并确保不超过最大延迟
            return TimeSpan.FromTicks(Math.Min(_maxDelay.Ticks, (long)(milliseconds * TimeSpan.TicksPerMillisecond)));
        }

        /// <summary>
        /// 重置重试计数器
        /// <para>
        /// 指数退避策略是无状态的，不需要维护计数器。
        /// </para>
        /// </summary>
        public void Reset()
        {
            // 指数退避策略是无状态的，不需要维护计数器
            // 此方法为空实现，保留接口兼容性
        }
    }
}
