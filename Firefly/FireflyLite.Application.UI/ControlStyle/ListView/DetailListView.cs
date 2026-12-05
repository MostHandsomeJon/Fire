using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 详情列表。默认详情视图、整行选中。
    /// </summary>
    public class DetailListView : ListView
    {
        public DetailListView()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            BackColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
            View = View.Details;
            FullRowSelect = true;
            HideSelection = false;
            GridLines = true;
        }
    }
}
