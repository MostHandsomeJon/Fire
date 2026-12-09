using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 次要说明标签。颜色比正文更浅。
    /// </summary>
    public class MutedLabel : BodyLabel
    {
        #region 构造方法

        /// <summary>继承正文标签布局默认值，仅覆盖为公共次要文字颜色。</summary>
        public MutedLabel()
        {
            ForeColor = FireflyTheme.MutedText;
        }

        #endregion
    }
}
