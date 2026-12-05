using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 只读矩阵表格。用来显示内参、旋转矩阵、平移向量这类小矩阵。
    /// 按单元格固定宽度排成紧凑格子，避免被拉成整行宽的大表。
    /// </summary>
    public class MatrixGrid : DataTableGrid
    {
        /// <summary>
        /// 数值显示格式。G10 最多保留 10 位有效数字。
        /// </summary>
        private const string ValueFormat = "G10";

        /// <summary>
        /// 单个格子的目标宽度。
        /// </summary>
        private const int CellWidth = 108;

        /// <summary>
        /// 单个格子的目标高度。
        /// </summary>
        private const int CellHeight = 32;

        /// <summary>
        /// 创建矩阵表格。
        /// </summary>
        public MatrixGrid()
        {
            ReadOnly = true;
            AllowUserToAddRows = false;
            AllowUserToDeleteRows = false;
            AllowUserToResizeColumns = false;
            AllowUserToResizeRows = false;
            AllowUserToOrderColumns = false;
            ColumnHeadersVisible = false;
            RowHeadersVisible = false;
            ScrollBars = ScrollBars.None;
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            BorderStyle = BorderStyle.FixedSingle;
            GridColor = Color.FromArgb(78, 84, 110);
            BackgroundColor = Color.FromArgb(35, 38, 54);
            Font = new Font("Consolas", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

            DefaultCellStyle.BackColor = Color.FromArgb(35, 38, 54);
            DefaultCellStyle.ForeColor = FireflyTheme.Text;
            DefaultCellStyle.SelectionBackColor = Color.FromArgb(35, 38, 54);
            DefaultCellStyle.SelectionForeColor = FireflyTheme.Text;
            DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
            DefaultCellStyle.Font = Font;

            AlternatingRowsDefaultCellStyle.BackColor = DefaultCellStyle.BackColor;
            AlternatingRowsDefaultCellStyle.ForeColor = DefaultCellStyle.ForeColor;
            AlternatingRowsDefaultCellStyle.SelectionBackColor = DefaultCellStyle.SelectionBackColor;
            AlternatingRowsDefaultCellStyle.SelectionForeColor = DefaultCellStyle.SelectionForeColor;

            RowTemplate.Height = CellHeight;
            Size = new Size(CellWidth * 3 + 2, CellHeight * 3 + 2);
        }

        /// <summary>
        /// 按当前行数算出刚好放下全部行的高度，包含边框。
        /// </summary>
        public int PreferredHeight
        {
            get
            {
                int rows = Math.Max(Rows.Count, 1);
                return rows * CellHeight + 2;
            }
        }

        /// <summary>
        /// 按当前列数算出刚好放下全部列的宽度，包含边框。
        /// </summary>
        public int PreferredWidth
        {
            get
            {
                int columns = Math.Max(Columns.Count, 1);
                return columns * CellWidth + 2;
            }
        }

        /// <summary>
        /// 显示一个矩阵。传 null 或空数组时清空表格。
        /// </summary>
        /// <param name="rows">按行存放的矩阵。</param>
        public void SetMatrix(double[][] rows)
        {
            Rows.Clear();
            Columns.Clear();
            if (rows == null || rows.Length == 0)
            {
                ApplyPreferredSize();
                return;
            }

            int columnCount = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] != null && rows[i].Length > columnCount)
                {
                    columnCount = rows[i].Length;
                }
            }

            for (int c = 0; c < columnCount; c++)
            {
                Columns.Add(new DataGridViewTextBoxColumn
                {
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    Width = CellWidth,
                    MinimumWidth = CellWidth,
                    AutoSizeMode = DataGridViewAutoSizeColumnMode.None
                });
            }

            for (int r = 0; r < rows.Length; r++)
            {
                object[] cells = new object[columnCount];
                for (int c = 0; c < columnCount; c++)
                {
                    bool has = rows[r] != null && c < rows[r].Length;
                    cells[c] = has ? rows[r][c].ToString(ValueFormat, CultureInfo.InvariantCulture) : string.Empty;
                }

                Rows.Add(cells);
            }

            ApplyPreferredSize();
            ClearSelection();
        }

        /// <summary>
        /// 显示一个行向量，如平移向量的三个元素。传 null 时清空表格。
        /// </summary>
        /// <param name="values">向量的各个元素。</param>
        public void SetVector(double[] values)
        {
            SetMatrix(values == null ? null : new[] { values });
        }

        private void ApplyPreferredSize()
        {
            Width = PreferredWidth;
            Height = PreferredHeight;
            MaximumSize = new Size(PreferredWidth, PreferredHeight);
            MinimumSize = new Size(PreferredWidth, PreferredHeight);
        }
    }
}
