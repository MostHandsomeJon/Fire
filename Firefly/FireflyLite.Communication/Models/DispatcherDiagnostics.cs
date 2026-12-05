using System;

namespace FireflyLite.Communication.Models
{
    /// <summary>请求尝试统计，不代表业务动作；累计值在所属组件生命周期内不清零。
    /// 延迟为入队/接纳到终结的单调时钟耗时。桶为互斥区间，不是累计桶。</summary>
    public sealed class RequestStatistics
    {
        private readonly DispatcherDiagnostics _source;
        internal RequestStatistics(DispatcherDiagnostics source) { _source = source; }
        public long AcceptedRequests => _source.AcceptedRequests;
        public long CompletedRequests => _source.CompletedRequests;
        public long InFlightRequests => _source.InFlightRequests;
        public long QueueFullRejections => _source.QueueFullRejections;
        public int CapacityUsed => _source.CapacityUsed;
        public int CapacityLimit => _source.CapacityLimit;
        public int HighWatermark => _source.HighWatermark;
        public double TotalDurationMilliseconds => _source.TotalDurationMilliseconds;
        public double MaxDurationMilliseconds => _source.MaxDurationMilliseconds;
        public double AverageDurationMilliseconds => _source.AverageDurationMilliseconds;
        public long GetCompletionCount(RequestCompletionReason reason) => _source.GetCompletionCount(reason);
        public int DurationBucketCount => DurationBuckets.UpperBounds.Length;
        public double GetDurationBucketUpperBoundMilliseconds(int index) => DurationBuckets.UpperBounds[index];
        public long GetDurationBucketCount(int index) => _source.GetDurationBucketCount(index);
    }

    internal static class DurationBuckets
    {
        internal static readonly double[] UpperBounds = { 1, 5, 10, 50, 100, 500, 1000, double.PositiveInfinity };
        internal static void Record(long[] buckets, double elapsed)
        {
            for (int i = 0; i < UpperBounds.Length; i++)
                if (elapsed <= UpperBounds[i]) { buckets[i]++; return; }
        }
    }

    /// <summary>
    /// 调度器诊断信息
    /// <para>
    /// 与异步日志/完成事件独立的不可变统计快照；计数单位为物理请求尝试，不是业务动作。
    /// </para>
    /// </summary>
    public sealed class DispatcherDiagnostics
    {
        /// <summary>
        /// 完成原因计数数组
        /// </summary>
        private readonly long[] _completions;
        private readonly long[] _durationBuckets;
        public RequestStatistics Requests => new RequestStatistics(this);
        internal long GetDurationBucketCount(int index) => _durationBuckets[index];

        /// <summary>
        /// 已接受的请求数量
        /// </summary>
        public long AcceptedRequests { get; }

        /// <summary>
        /// 已完成的请求数量
        /// </summary>
        public long CompletedRequests { get; }

        /// <summary>
        /// 当前处理中的请求数量
        /// </summary>
        public long InFlightRequests
        {
            // 计算飞行中的请求数 = 已接受 - 已完成
            get { return AcceptedRequests - CompletedRequests; }
        }

        /// <summary>
        /// 队列满拒绝计数
        /// </summary>
        public long QueueFullRejections { get; }

        /// <summary>
        /// 已使用容量
        /// <para>包括尚未出队的已取消节点，可能大于InFlightRequests</para>
        /// </summary>
        public int CapacityUsed { get; }

        /// <summary>
        /// 容量上限
        /// </summary>
        public int CapacityLimit { get; }

        /// <summary>
        /// 队列高水位
        /// </summary>
        public int HighWatermark { get; }

        /// <summary>
        /// 丢弃的完成通知数量
        /// </summary>
        public int DroppedCompletionNotifications { get; }

        /// <summary>
        /// 总持续时间（毫秒）
        /// </summary>
        public double TotalDurationMilliseconds { get; }

        /// <summary>
        /// 最大持续时间（毫秒）
        /// </summary>
        public double MaxDurationMilliseconds { get; }

        /// <summary>
        /// 平均持续时间（毫秒）
        /// </summary>
        public double AverageDurationMilliseconds
        {
            // 计算平均持续时间 = 总持续时间 / 完成请求数
            // 避免除以零
            get { return CompletedRequests == 0 ? 0 : TotalDurationMilliseconds / CompletedRequests; }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="accepted">已接受的请求数</param>
        /// <param name="completed">已完成的请求数</param>
        /// <param name="rejected">队列满拒绝计数</param>
        /// <param name="used">已使用容量</param>
        /// <param name="limit">容量上限</param>
        /// <param name="highWatermark">高水位</param>
        /// <param name="dropped">丢弃的完成通知数</param>
        /// <param name="totalMs">总持续时间（毫秒）</param>
        /// <param name="maxMs">最大持续时间（毫秒）</param>
        /// <param name="completions">完成原因计数数组</param>
        internal DispatcherDiagnostics(long accepted, long completed, long rejected, int used, int limit,
            int highWatermark, int dropped, double totalMs, double maxMs, long[] completions, long[] durationBuckets = null)
        {
            // 1. 设置基本统计信息
            AcceptedRequests = accepted;
            CompletedRequests = completed;
            QueueFullRejections = rejected;

            // 2. 设置容量相关信息
            CapacityUsed = used;
            CapacityLimit = limit;
            HighWatermark = highWatermark;

            // 3. 设置通知和持续时间信息
            DroppedCompletionNotifications = dropped;
            TotalDurationMilliseconds = totalMs;
            MaxDurationMilliseconds = maxMs;

            // 4. 克隆完成原因计数数组（确保不可变性）
            _completions = (long[])completions.Clone();
            _durationBuckets = durationBuckets == null ? new long[DurationBuckets.UpperBounds.Length] : (long[])durationBuckets.Clone();
        }

        /// <summary>
        /// 获取指定完成原因的计数
        /// </summary>
        /// <param name="reason">完成原因</param>
        /// <returns>该原因的完成计数</returns>
        public long GetCompletionCount(RequestCompletionReason reason)
        {
            // 1. 验证参数范围
            if ((int)reason < 0 || (int)reason >= _completions.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(reason));
            }

            // 2. 返回指定完成原因的计数
            return _completions[(int)reason];
        }
    }

    /// <summary>
    /// 请求队列满异常
    /// <para>
    /// 有界队列背压，不表示线路故障；调用方应限流而不是立即自动重试。
    /// </para>
    /// </summary>
    public sealed class RequestQueueFullException : InvalidOperationException
    {
        /// <summary>
        /// 队列容量
        /// </summary>
        public int Capacity { get; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="capacity">队列容量</param>
        public RequestQueueFullException(int capacity) : base("通信请求队列已满，请等待或降低提交频率")
        {
            // 保存队列容量信息
            Capacity = capacity;
        }
    }
}
