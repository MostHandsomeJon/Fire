using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 数值输入框。
    /// </summary>
    public class NumberInput : NumericUpDown
    {
        public NumberInput()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
        }
    }
}
