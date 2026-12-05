using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 正文标签。
    /// </summary>
    public class BodyLabel : Label
    {
        public BodyLabel()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            AutoSize = true;
            BackColor = Color.Transparent;
        }
    }
}
