using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 单行输入框。
    /// </summary>
    public class InputTextBox : TextBox
    {
        /// <summary>采用公共字体和深色主题，保留原生输入、校验和只读语义。</summary>
        public InputTextBox()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
        }
    }
}
