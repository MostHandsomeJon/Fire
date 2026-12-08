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
        public TransformApplyEventArgs(TransformApplyTarget target) : this(target, null)
        {
        }

        /// <summary>创建带冻结参数的应用事件，保留原有仅目标构造入口兼容旧宿主。</summary>
        /// <param name="target">提交目标。</param>
        /// <param name="parameters">当前页的不可变快照；旧调用允许为空。</param>
        public TransformApplyEventArgs(TransformApplyTarget target, TransformParametersSnapshot parameters)
        {
            Target=target;
            Parameters=parameters;
        }

        /// <summary>本次事件的冻结输入；旧构造入口可能为空。</summary>
        public TransformParametersSnapshot Parameters { get; }

        /// <summary>
        /// 提交目标：原对象，或副本。
        /// </summary>
        public TransformApplyTarget Target { get; private set; }
    }
}
