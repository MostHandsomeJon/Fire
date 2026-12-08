using System;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 设备装配总览控件。展示相机/振镜列表与配置、点云、网格输出路径。
    /// </summary>
    public partial class DeviceAssemblyControl : UserControl
    {
        #region 构造

        /// <summary>
        /// 创建设计器布局。总览只读，不提供换路径。
        /// </summary>
        public DeviceAssemblyControl()
        {
            // 1、先摆设计器里的控件。
            InitializeComponent();

            // 2、全局装配只展示当前程序使用的配置，不允许从任意盘符改路径冒充生效。
            _browseConfig.Visible = false;
            _browseConfig.Enabled = false;
            _browsePly.Visible = false;
            _browsePly.Enabled = false;
            _browseStl.Visible = false;
            _browseStl.Enabled = false;
        }

        #endregion

        #region 生命周期/加载

        /// <summary>
        /// 句柄创建后换掉系统滚动条。设计器里不换，避免保存时把内容表格的父级改掉。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            // 1、先走基类加载。
            base.OnLoad(e);

            // 2、运行时才换成扁平滚动宿主；设计器模式保持原样。
            if (!DesignMode)
            {
                AutoScroll = false;
                FlatScrollHost.Adopt(this, _layout);
            }
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 把装配视图数据填到表格与路径框。
        /// </summary>
        /// <param name="data">装配视图数据。可为 null。</param>
        public void SetData(AssemblyViewData data)
        {
            // 1、先清空两张表。
            _cameras.Rows.Clear();
            _galvos.Rows.Clear();

            // 2、有数据时写入相机与振镜行。
            if (data != null)
            {
                foreach (string[] camera in data.CameraRows)
                {
                    int rowIndex = _cameras.Rows.Add(Pad(camera, 4));
                    // 首列与设备树使用同一完整身份文案；截断时保留悬浮提示。
                    _cameras.Rows[rowIndex].Cells[0].ToolTipText = Convert.ToString(_cameras.Rows[rowIndex].Cells[0].Value);
                }

                foreach (string[] galvo in data.GalvoRows)
                {
                    int rowIndex = _galvos.Rows.Add(Pad(galvo, 3));
                    _galvos.Rows[rowIndex].Cells[0].ToolTipText = Convert.ToString(_galvos.Rows[rowIndex].Cells[0].Value);
                }
            }

            // 3、路径与摘要。
            _configPath.Text = Display(data?.ConfigPath);
            _plyPath.Text = Display(data?.PlyPath);
            _stlPath.Text = Display(data?.StlPath);
            _summary.Text = Display(data?.Summary);
            // 每次展示新概览时回到摘要首行，避免保留旧文档的滚动位置。
            _summary.Select(0, 0);
            _summary.ScrollToCaret();

            // 4、按行数撑开表格高度。
            FitGrid(_cameras, _cameraLayout);
            FitGrid(_galvos, _galvoLayout);
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 空或空白字符串显示为破折号。
        /// </summary>
        /// <param name="value">原始字符串。</param>
        /// <returns>有内容则原样，否则 "—"。</returns>
        private static string Display(string value)
        {
            // 1、能转成非空字符串就用原文，否则用占位。
            return Convert.ToString(value, CultureInfo.InvariantCulture) is string text && text.Length > 0
                ? text
                : "—";
        }

        /// <summary>
        /// 把行数据补齐到固定列数，缺列或空白填破折号。
        /// </summary>
        /// <param name="row">原始单元格。</param>
        /// <param name="columns">目标列数。</param>
        /// <returns>用于 DataGridView 的单元格数组。</returns>
        private static object[] Pad(string[] row, int columns)
        {
            // 1、按列数逐格取值，空则破折号。
            object[] cells = new object[columns];
            for (int i = 0; i < columns; i++)
            {
                string value = row != null && i < row.Length ? row[i] : null;
                cells[i] = string.IsNullOrWhiteSpace(value) ? "—" : value;
            }

            return cells;
        }

        /// <summary>
        /// 按全部行撑开表格。表格自己不再出滚动条。
        /// </summary>
        /// <param name="grid">数据表。</param>
        /// <param name="host">承载表格的布局面板。</param>
        private static void FitGrid(DataGridView grid, TableLayoutPanel host)
        {
            // 1、关掉表格滚动，按表头与各行高度求和。
            grid.ScrollBars = ScrollBars.None;
            int height = grid.ColumnHeadersHeight + 2;
            foreach (DataGridViewRow row in grid.Rows)
            {
                height += row.Height;
            }

            // 2、空表至少留一行模板高度。
            if (grid.Rows.Count == 0)
            {
                height += grid.RowTemplate.Height;
            }

            // 3、把宿主对应行改成绝对高度。
            int index = host.GetRow(grid);
            if (index >= 0 && index < host.RowStyles.Count)
            {
                host.RowStyles[index].SizeType = SizeType.Absolute;
                host.RowStyles[index].Height = height + 8;
            }
        }

        #endregion
    }
}
