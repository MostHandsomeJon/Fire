using System;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 应用按钮的事件参数。每次点击只发出一次，参数里标明目标。
    /// </summary>
    public sealed class TransformApplyEventArgs : EventArgs
    {
        /// <summary>
        /// 创建参数。目标由按钮决定：「应用」是原对象，「应用至副本」是副本。
        /// </summary>
        /// <param name="target">提交目标。</param>
        public TransformApplyEventArgs(TransformApplyTarget target)
        {
            // 1、保存目标，外面按它决定改原对象还是改副本。
            Target = target;
        }

        /// <summary>
        /// 提交目标：原对象，或副本。
        /// </summary>
        public TransformApplyTarget Target { get; private set; }
    }
}
