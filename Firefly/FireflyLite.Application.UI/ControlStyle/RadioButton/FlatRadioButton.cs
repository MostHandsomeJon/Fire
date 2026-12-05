using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 扁平单选框。
    /// </summary>
    public class FlatRadioButton : RadioButton
    {
        public FlatRadioButton()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = Color.Transparent;
            AutoSize = true;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderColor = FireflyTheme.Border;
            FlatAppearance.CheckedBackColor = FireflyTheme.SelectionBack;
        }
    }
}
