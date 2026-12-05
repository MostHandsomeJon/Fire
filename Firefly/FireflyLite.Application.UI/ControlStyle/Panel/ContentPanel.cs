using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 内容面板。用来组合其它控件。
    /// </summary>
    public class ContentPanel : System.Windows.Forms.Panel
    {
        public ContentPanel()
        {
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
        }
    }
}
