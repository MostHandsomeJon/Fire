using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 次要说明标签。颜色比正文更浅。
    /// </summary>
    public class MutedLabel : BodyLabel
    {
        public MutedLabel()
        {
            ForeColor = FireflyTheme.MutedText;
        }
    }
}
