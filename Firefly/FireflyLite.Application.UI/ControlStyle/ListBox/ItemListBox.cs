using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 条目列表。
    /// </summary>
    public class ItemListBox : ListBox
    {
        public ItemListBox()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
            IntegralHeight = false;
        }
    }
}
