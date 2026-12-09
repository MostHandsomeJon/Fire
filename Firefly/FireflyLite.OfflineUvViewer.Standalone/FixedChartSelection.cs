using System;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>单窗口的固定六区域选择状态；只保存显示编号，不持有几何、设备或原生资源。</summary>
    internal sealed class FixedChartSelection
    {
        #region 属性与事件

        /// <summary>当前选中区域；-1 表示未选中。</summary>
        internal int SelectedChart { get; private set; } = -1;

        /// <summary>是否显示另一组固定观察视图。</summary>
        internal bool Opposite { get; private set; }

        /// <summary>选择或观察视图发生有效变化时通知宿主；一次操作最多通知一次。</summary>
        internal event EventHandler Changed;

        #endregion

        #region 状态操作

        /// <summary>选中一个固定示意区域，并在必要时切换观察视图；-1 清除选择。</summary>
        /// <param name="chart">固定编号 0 至 5，或 -1。</param>
        /// <exception cref="ArgumentOutOfRangeException">编号超出固定示例范围。</exception>
        internal void Select(int chart)
        {
            if (chart < -1 || chart > 5) throw new ArgumentOutOfRangeException(nameof(chart));

            // 清除选择保留当前观察视图；有效区域选择自动确保其可见。
            bool opposite = chart == -1 ? Opposite : IsOppositeChart(chart);
            if (chart == SelectedChart && opposite == Opposite) return;
            SelectedChart = chart;
            Opposite = opposite;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>手动切换固定观察视图，保留已选区域编号。</summary>
        /// <param name="opposite">是否使用另一固定视图。</param>
        internal void SetOpposite(bool opposite)
        {
            if (Opposite == opposite) return;
            Opposite = opposite;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>判断区域是否在固定示例的另一组视图中。</summary>
        /// <param name="chart">固定区域编号。</param>
        /// <returns>区域 0、2、5 属于另一组时为 true。</returns>
        internal static bool IsOppositeChart(int chart) => chart == 0 || chart == 2 || chart == 5;

        #endregion
    }
}
