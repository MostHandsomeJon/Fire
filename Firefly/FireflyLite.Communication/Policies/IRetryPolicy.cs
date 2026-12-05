using System;

namespace FireflyLite.Communication.Policies
{
    /// <summary>
    /// 重试策略接口
    /// <para>
    /// 定义重试规则，用于在操作失败时自动重试。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 工业环境网络不稳定，需要智能重试机制
    /// - 可配置的重试次数和延迟策略
    /// - 区分可重试和不可重试的错误
    /// - 避免无限重试导致资源耗尽
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 网络通信（TCP、串口）
    /// - 数据库操作
    /// - 外部API调用
    /// - 文件IO操作
    /// </para>
    /// <para>
    /// 常见重试策略：
    /// - 固定延迟：每次重试间隔相同
    /// - 指数退避：延迟时间按指数增长
    /// - 线性退避：延迟时间线性增长
    /// - 随机退避：延迟时间随机变化（避免惊群效应）
    /// </para>
    /// </summary>
    public interface IRetryPolicy
    {
        /// <summary>
        /// 最大重试次数
        /// <para>
        /// 超过此次数后不再重试，直接返回失败。
        /// </para>
        /// <para>
        /// 建议：
        /// - 网络操作：3-5次
        /// - 数据库操作：2-3次
        /// - 文件IO：1-2次
        /// </para>
        /// </summary>
        int MaxRetryCount { get; }

        /// <summary>
        /// 判断是否应该重试
        /// <para>
        /// 根据异常类型和当前重试次数判断是否应该重试。
        /// </para>
        /// <para>
        /// 判断逻辑：
        /// - 检查重试次数是否超过最大值
        /// - 检查异常类型是否可重试
        /// - 可重试的异常：TimeoutException、IOException、SocketException等
        /// - 不可重试的异常：ArgumentException、InvalidOperationException等
        /// </para>
        /// </summary>
        /// <param name="exception">发生的异常</param>
        /// <param name="retryCount">当前重试次数（从0开始）</param>
        /// <returns>是否应该重试</returns>
        bool ShouldRetry(Exception exception, int retryCount);

        /// <summary>
        /// 获取重试延迟时间
        /// <para>
        /// 返回第N次重试前应该等待的时间。
        /// </para>
        /// <para>
        /// 策略：
        /// - 固定延迟：每次都返回相同时间
        /// - 指数退避：返回 time * factor^retryCount
        /// - 线性退避：返回 time + increment * retryCount
        /// </para>
        /// </summary>
        /// <param name="retryCount">当前重试次数（从0开始）</param>
        /// <returns>延迟时间</returns>
        TimeSpan GetDelay(int retryCount);

        /// <summary>
        /// 重置重试计数器
        /// <para>
        /// 在新的操作开始前调用，重置重试计数器。
        /// </para>
        /// <para>
        /// 注意：
        /// - 有状态的重试策略需要实现此方法
        /// - 无状态的重试策略（如固定延迟）可以空实现
        /// </para>
        /// </summary>
        void Reset();
    }
}
