using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 大纲树。
    /// </summary>
    public class OutlineTreeView : TreeView
    {
        public OutlineTreeView()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
            HideSelection = false;
            ShowLines = true;
            ShowPlusMinus = true;
        }
    }
}
