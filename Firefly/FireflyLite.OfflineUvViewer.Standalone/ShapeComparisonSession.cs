using System;
using System.Collections.Generic;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>独立窗口的固定图形样本会话；不接收外部模型、文件或业务数据。</summary>
    internal sealed class ShapeComparisonSession
    {
        #region 属性与事件

        /// <summary>窗口私有的固定只读样本集合。</summary>
        internal IReadOnlyList<SyntheticShapeComparison> Samples { get; } = SyntheticShapeComparison.CreateExamples();

        /// <summary>当前固定样本编号，初始为第一项。</summary>
        internal int SelectedIndex { get; private set; }

        /// <summary>当前用于绘制及报告的同一份只读样本。</summary>
        internal SyntheticShapeComparison Current => Samples[SelectedIndex];

        /// <summary>是否允许切换到上一项。</summary>
        internal bool CanPrevious => SelectedIndex > 0;

        /// <summary>是否允许切换到下一项。</summary>
        internal bool CanNext => SelectedIndex < Samples.Count - 1;

        /// <summary>选择有效改变后通知窗口刷新。</summary>
        internal event EventHandler Changed;

        #endregion

        #region 样本选择

        /// <summary>选择固定样本；重复选择不发送通知。</summary>
        /// <param name="index">固定样本编号。</param>
        /// <exception cref="ArgumentOutOfRangeException">编号不在固定集合内。</exception>
        internal void Select(int index)
        {
            // 1、先校验编号，异常时保留原状态及当前报告来源。
            if (index < 0 || index >= Samples.Count) throw new ArgumentOutOfRangeException(nameof(index));
            if (SelectedIndex == index) return;

            // 2、先更新唯一选择状态，再通知绘制和报告宿主。
            SelectedIndex = index;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>切换到上一项；到达首项时不循环。</summary>
        internal void Previous()
        {
            if (CanPrevious) Select(SelectedIndex - 1);
        }

        /// <summary>切换到下一项；到达末项时不循环。</summary>
        internal void Next()
        {
            if (CanNext) Select(SelectedIndex + 1);
        }

        #endregion
    }
}
