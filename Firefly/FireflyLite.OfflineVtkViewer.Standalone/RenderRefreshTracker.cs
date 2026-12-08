using System;
using System.Globalization;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>单 UI 线程的主动刷新状态与有限容量统计；不依赖原生图形库。</summary>
    internal sealed class RenderRefreshTracker
    {
        private readonly double[] _samples = new double[120];
        private int _count, _next;
        private bool _pending, _running, _stopped;
        public long Requests { get; private set; }
        public long Coalesced { get; private set; }
        public long Succeeded { get; private set; }
        public long Failed { get; private set; }
        public bool HasPending => !_stopped && _pending;
        public int SampleCount => _count;

        /// <summary>返回是否新建待处理请求；多个请求合并，但不丢掉渲染期间的下一帧。</summary>
        public bool Request()
        {
            if (_stopped) return false;
            Requests++;
            if (_pending) { Coalesced++; return false; }
            _pending = true;
            return true;
        }

        /// <summary>取出一帧；禁止重入，释放后拒绝。</summary>
        public bool TryBegin()
        {
            if (_stopped || _running || !_pending) return false;
            _pending = false;
            _running = true;
            return true;
        }

        /// <summary>成功返回后记录耗时；无效样本不进入统计。</summary>
        public void Complete(double milliseconds)
        {
            if (!_running || _stopped) return;
            if (double.IsNaN(milliseconds) || double.IsInfinity(milliseconds) || milliseconds < 0)
                throw new ArgumentOutOfRangeException(nameof(milliseconds));
            _running = false;
            Succeeded++;
            // 固定环形缓冲，持续运行不会因统计样本无限增长而占用内存。
            _samples[_next] = milliseconds;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length) _count++;
        }

        /// <summary>失败结束当前调用，不计入成功耗时。</summary>
        public void Fail()
        {
            if (!_running || _stopped) return;
            _running = false;
            Failed++;
        }

        /// <summary>永久停止后取消待处理请求，并忽略迟到的完成通知。</summary>
        public void Stop()
        {
            _stopped = true;
            _pending = _running = false;
        }

        /// <summary>最近成功调用的中位数及 nearest-rank P95；没有样本时返回 false。</summary>
        public bool TryGetStatistics(out double median, out double p95)
        {
            median = p95 = 0;
            if (_count == 0) return false;
            var sorted = new double[_count];
            Array.Copy(_samples, sorted, _count);
            Array.Sort(sorted);
            int mid = _count / 2;
            median = _count % 2 == 0 ? sorted[mid - 1] / 2 + sorted[mid] / 2 : sorted[mid];
            p95 = sorted[(int)Math.Ceiling(_count * .95) - 1];
            return true;
        }

        /// <summary>输出明确限定为主动调用的统计摘要，避免将其当作完整帧率。</summary>
        public string Describe()
        {
            string timing = TryGetStatistics(out double median, out double p95)
                ? string.Format(CultureInfo.InvariantCulture, " | 最近 {0} 次主动调用 P50 {1:F2} ms / P95 {2:F2} ms", _count, median, p95)
                : " | 无成功耗时样本";
            return string.Format(CultureInfo.InvariantCulture, "请求 {0} / 合并 {1} / 成功 {2} / 失败 {3}", Requests, Coalesced, Succeeded, Failed) + timing;
        }
    }
}
