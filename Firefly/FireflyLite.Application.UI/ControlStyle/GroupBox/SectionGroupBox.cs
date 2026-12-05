using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 分区分组框。
    /// </summary>
    public class SectionGroupBox : GroupBox
    {
        public SectionGroupBox()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            FlatStyle = FlatStyle.Flat;
        }
    }
}
