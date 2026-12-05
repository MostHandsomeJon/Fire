using System;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 一页几何变换参数。五个参数页都实现它，组合控件和 Presenter 不必逐个处理。
    /// </summary>
    public interface ITransformParameters
    {
        /// <summary>
        /// 用户改了任何一项参数，或某个输入框的文字合法性发生变化。
        /// </summary>
        event EventHandler ParametersChanged;

        /// <summary>
        /// 这一页对应的变换种类。
        /// </summary>
        TransformKind Kind { get; }

        /// <summary>
        /// 有输入框里的文字还不是合法数字。为 true 时不能应用。
        /// </summary>
        bool HasInvalidInput { get; }

        /// <summary>
        /// 把正在输入的文字收成数值。有一个框收不进去时返回 false，参数保持上一次合法值。
        /// </summary>
        bool TryAccept();

        /// <summary>
        /// 把这一页的参数恢复成默认值。
        /// </summary>
        void ResetParameters();
    }
}
