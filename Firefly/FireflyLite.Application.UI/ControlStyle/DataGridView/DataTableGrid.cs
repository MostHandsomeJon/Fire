using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 公共深色数据表格。默认配置适用于普通详情数据；
    /// 已有业务编辑表可调用 ApplyTheme，只统一视觉而不改变选择和编辑方式。
    /// </summary>
    public class DataTableGrid : DataGridView
    {
        /// <summary>建立原有默认表格行为及公共显示样式。</summary>
        public DataTableGrid()
        {
            ApplyTheme(this);
            BorderStyle = BorderStyle.FixedSingle;
            RowHeadersVisible = false;
            AllowUserToResizeRows = false;
            SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            MultiSelect = false;
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            ColumnHeadersHeight = 32;
            DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            RowTemplate.Height = 28;
        }

        /// <summary>
        /// 统一已有原生表格的字体与颜色。保留列、数据源、单元格编辑、
        /// 行增删、选中方式、滚动方向及尺寸；可重复调用。
        /// </summary>
        /// <param name="grid">需要应用公共外观的真实表格。</param>
        /// <param name="highlightHeaders">是否在选中时同步高亮行头、列头。</param>
        public static void ApplyTheme(DataGridView grid, bool highlightHeaders = false)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            // 1、只修改视觉属性，不改变业务表格的原生交互配置。
            grid.Font = FireflyTheme.UiFont;
            grid.BackgroundColor = FireflyTheme.ContentBack;
            grid.GridColor = FireflyTheme.GridLine;
            grid.EnableHeadersVisualStyles = false;

            // 2、行头与列头共用同一色彩来源；保留调用方选择是否高亮。
            foreach (var header in new[] { grid.ColumnHeadersDefaultCellStyle, grid.RowHeadersDefaultCellStyle })
            {
                header.BackColor = FireflyTheme.GridHeaderBack;
                header.ForeColor = FireflyTheme.GridHeaderText;
                header.Font = FireflyTheme.UiFont;
                header.SelectionBackColor = highlightHeaders ? FireflyTheme.SelectionBack : FireflyTheme.GridHeaderBack;
                header.SelectionForeColor = highlightHeaders ? FireflyTheme.SelectionText : FireflyTheme.GridHeaderText;
            }

            // 3、普通行和交替行分别指定完整配色，避免编辑器回退到系统白色。
            grid.DefaultCellStyle.BackColor = FireflyTheme.ContentBack;
            grid.DefaultCellStyle.ForeColor = FireflyTheme.Text;
            grid.DefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            grid.DefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            grid.AlternatingRowsDefaultCellStyle.BackColor = FireflyTheme.GridRowAlt;
            grid.AlternatingRowsDefaultCellStyle.ForeColor = FireflyTheme.Text;
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
        }
    }
}
