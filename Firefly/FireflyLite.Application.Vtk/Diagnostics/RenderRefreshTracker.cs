using System;
using System.Globalization;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 单 UI 线程的主动刷新状态与有限容量统计；不依赖原生图形库。
    /// </summary>
    internal sealed class RenderRefreshTracker
    {
        #region 统计缓冲与状态

        /// <summary>
        /// 最近 120 个成功主动 Render 耗时的环形缓冲，单位毫秒。
        /// </summary>
        private readonly double[] _samples = new double[120];
        /// <summary>
        /// 计算分位数时复用的排序工作区，不改变原始环形缓冲。
        /// </summary>
        private readonly double[] _sorted = new double[120];
        /// <summary>
        /// 诊断文本是否需要重新生成；初始状态允许首次输出。
        /// </summary>
        private bool _diagnosticsDirty = true;
        /// <summary>
        /// 有效样本数量及下一个环形写入索引。
        /// </summary>
        private int _count, _next;
        /// <summary>
        /// 待处理请求、当前调用进行中及永久停止三个调度状态。
        /// </summary>
        private bool _pending, _running, _stopped;
        #endregion

        #region 只读计数

        /// <summary>
        /// 有效主动刷新请求累计数。
        /// </summary>
        public long Requests { get; private set; }
        /// <summary>
        /// 合并的请求次数。
        /// </summary>
        public long Coalesced { get; private set; }
        /// <summary>
        /// 成功主动调用次数。
        /// </summary>
        public long Succeeded { get; private set; }
        /// <summary>
        /// 失败调用次数。
        /// </summary>
        public long Failed { get; private set; }
        /// <summary>
        /// 是否有待处理请求。
        /// </summary>
        public bool HasPending => !_stopped && _pending;
        /// <summary>
        /// 缓冲中的有效样本数。
        /// </summary>
        public int SampleCount => _count;

        #endregion

        #region 刷新调度

        /// <summary>
        /// 返回是否新建待处理请求；多个请求合并，但不丢掉渲染期间的下一帧。
        /// </summary>
        /// <returns>新建待处理请求返回 true；合并或已停止返回 false。</returns>
        public bool Request()
        {
            if (_stopped)
            {
                return false;
            }
            Requests++;
            _diagnosticsDirty = true;
            if (_pending) 
            { 
                Coalesced++;
                {
                    return false;
                }
            }
            _pending = true;
            return true;
        }

        /// <summary>
        /// 取出一帧；禁止重入，释放后拒绝。
        /// </summary>
        /// <returns>取得待处理请求并进入运行状态返回 true，否则返回 false。</returns>
        public bool TryBegin()
        {
            // 仅消费一份待处理请求；运行期间的新请求保留至下一轮。
            if (_stopped || _running || !_pending)
            {
                return false;
            }
            _pending = false;
            _running = true;
            return true;
        }

        /// <summary>
        /// 成功返回后记录耗时；无效样本不进入统计。
        /// </summary>
        /// <param name="milliseconds">成功主动 Render 的调用耗时，单位毫秒；必须有限且非负。</param>
        public void Complete(double milliseconds)
        {
            if (!_running || _stopped)
            {
                return;
            }
            if (double.IsNaN(milliseconds) || double.IsInfinity(milliseconds) || milliseconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(milliseconds));
            }
            _running = false;
            Succeeded++;
            _diagnosticsDirty = true;
            // 固定环形缓冲，持续运行不会因统计样本无限增长而占用内存。
            _samples[_next] = milliseconds;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length)
            {
                _count++;
            }
        }

        /// <summary>
        /// 失败结束当前调用，不计入成功耗时。
        /// </summary>
        public void Fail()
        {
            if (!_running || _stopped)
            {
                return;
            }
            _running = false;
            Failed++;
            _diagnosticsDirty = true;
        }

        /// <summary>
        /// 永久停止后取消待处理请求，并忽略迟到的完成通知。
        /// </summary>
        public void Stop()
        {
            // 取消等待及运行状态，停止后忽略所有迟到的通知。
            _stopped = true;
            _pending = _running = false;
        }

        #endregion

        #region 统计与诊断

        /// <summary>
        /// 最近成功调用的中位数及 nearest-rank P95；没有样本时返回 false。
        /// </summary>
        /// <param name="median">成功耗时中位数，单位毫秒；无样本为零。</param>
        /// <param name="p95">nearest-rank 第 95 百分位耗时，单位毫秒；无样本为零。</param>
        /// <returns>存在成功样本返回 true，否则返回 false。</returns>
        public bool TryGetStatistics(out double median, out double p95)
        {
            median = p95 = 0;
            if (_count == 0)
            {
                return false;
            }
            // 统计使用预分配的工作区，避免每次计算都创建临时数组；不改变样本环形缓冲。
            Array.Copy(_samples, _sorted, _count);
            Array.Sort(_sorted, 0, _count);
            // 偶数样本取两个中间值的均值；P95 使用 nearest-rank 定义。
            int mid = _count / 2;
            median = _count % 2 == 0 ? _sorted[mid - 1] / 2 + _sorted[mid] / 2 : _sorted[mid];
            p95 = _sorted[(int)Math.Ceiling(_count * .95) - 1];
            return true;
        }

        /// <summary>
        /// 仅在统计改变后生成显示快照，供低频 UI 诊断刷新使用。
        /// </summary>
        /// <param name="description">本次新的诊断文本；无需更新时为空。</param>
        /// <returns>统计发生改变且未停止时返回 true，否则返回 false。</returns>
        public bool TryTakeDescription(out string description)
        {
            description = null;
            if (_stopped || !_diagnosticsDirty)
            {
                return false;
            }
            description = Describe();
            _diagnosticsDirty = false;
            return true;
        }

        /// <summary>
        /// 输出明确限定为主动调用的统计摘要，避免将其当作完整帧率。
        /// </summary>
        /// <returns>包含累计请求、合并、成功、失败及可用耗时统计的文本。</returns>
        public string Describe()
        {
            string timing = TryGetStatistics(out double median, out double p95)
                ? string.Format(CultureInfo.InvariantCulture, " | 最近 {0} 次主动调用 P50 {1:F2} ms / P95 {2:F2} ms", _count, median, p95)
                : " | 无成功耗时样本";
            return string.Format(CultureInfo.InvariantCulture, "请求 {0} / 合并 {1} / 成功 {2} / 失败 {3}", Requests, Coalesced, Succeeded, Failed) + timing;
        }

        #endregion
    }
}
