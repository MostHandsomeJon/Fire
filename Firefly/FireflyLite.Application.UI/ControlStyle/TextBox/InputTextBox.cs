using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 单行输入框。
    /// </summary>
    public class InputTextBox : TextBox
    {
        public InputTextBox()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
        }
    }
}
