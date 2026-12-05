using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 数据表格。列头、隔行、选中色、网格线已按主题设好。
    /// </summary>
    public class DataTableGrid : DataGridView
    {
        public DataTableGrid()
        {
            // 1、整体字体和边框。
            Font = FireflyTheme.UiFont;
            BackgroundColor = FireflyTheme.ContentBack;
            BorderStyle = BorderStyle.FixedSingle;
            GridColor = FireflyTheme.GridLine;
            EnableHeadersVisualStyles = false;
            RowHeadersVisible = false;
            AllowUserToResizeRows = false;
            SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            MultiSelect = false;
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // 2、列头。
            ColumnHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            ColumnHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            ColumnHeadersDefaultCellStyle.Font = FireflyTheme.UiFont;
            ColumnHeadersDefaultCellStyle.SelectionBackColor = FireflyTheme.GridHeaderBack;
            ColumnHeadersDefaultCellStyle.SelectionForeColor = FireflyTheme.GridHeaderText;
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            ColumnHeadersHeight = 32;

            // 3、单元格与隔行。
            DefaultCellStyle.BackColor = FireflyTheme.ContentBack;
            DefaultCellStyle.ForeColor = FireflyTheme.Text;
            DefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            DefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            AlternatingRowsDefaultCellStyle.BackColor = FireflyTheme.GridRowAlt;
            AlternatingRowsDefaultCellStyle.ForeColor = FireflyTheme.Text;
            AlternatingRowsDefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            AlternatingRowsDefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            RowTemplate.Height = 28;
        }
    }
}
