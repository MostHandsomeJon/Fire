using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 如本 HDR 参数卡片：标题+状态、额外曝光次数、固定三组参数表。
    /// </summary>
    public partial class RvbHdrControl : UserControl
    {
        #region 字段/常量

        /// <summary>
        /// 未启用额外曝光时状态文字颜色。
        /// </summary>
        private static readonly Color StatusOff = Color.FromArgb(160, 165, 180);

        /// <summary>
        /// 已启用额外曝光时状态文字颜色。
        /// </summary>
        private static readonly Color StatusOn = Color.FromArgb(180, 210, 160);

        /// <summary>
        /// 未启用行的文字颜色。
        /// </summary>
        private static readonly Color RowOff = Color.FromArgb(120, 125, 140);

        /// <summary>
        /// 已启用行的文字颜色。
        /// </summary>
        private static readonly Color RowOn = Color.FromArgb(220, 227, 241);

        #endregion

        #region 构造

        /// <summary>
        /// 创建控件并加载设计器布局。
        /// </summary>
        public RvbHdrControl()
        {
            // 1、加载设计器布局。
            InitializeComponent();
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 把 HDR 配置刷进额外曝光次数下拉和组别表，并更新状态文字。
        /// </summary>
        /// <param name="data">如本 HDR 配置；为空时按 0 次处理。</param>
        public void SetData(RvbHdr data)
        {
            // 1、额外曝光次数写入下拉（只展示当前值）。
            int count = data == null ? 0 : data.ExtraExposureCount;

            _extraExposureCount.Items.Clear();
            _extraExposureCount.SelectedIndex = _extraExposureCount.Items.Add(
                count.ToString(CultureInfo.InvariantCulture));

            // 2、按次数刷新状态提示色。
            if (count <= 0)
            {
                _status.Text = "未启用额外曝光";
                _status.ForeColor = StatusOff;
            }
            else
            {
                _status.Text = "已启用额外曝光 × " + count.ToString(CultureInfo.InvariantCulture);
                _status.ForeColor = StatusOn;
            }

            // 3、按 Items 填表；前 count 行标为已启用。
            _exposureGroups.Rows.Clear();
            if (data?.Items != null)
            {
                for (int index = 0; index < data.Items.Count; index++)
                {
                    RvbHdrItem item = data.Items[index];
                    bool enabled = index < count;
                    int row = _exposureGroups.Rows.Add(
                        index + 1,
                        FormatNumber(item?.ExposureTimeMs),
                        FormatNumber(item?.Gain),
                        item == null ? "—" : item.ScanCount.ToString(CultureInfo.InvariantCulture),
                        item == null ? "—" : item.ProjectionBrightness.ToString(CultureInfo.InvariantCulture),
                        enabled ? "已启用" : "未启用");
                    _exposureGroups.Rows[row].DefaultCellStyle.ForeColor = enabled ? RowOn : RowOff;
                }
            }

            // 4、按行数撑开表格高度。
            FitGrid(_exposureGroups);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。额外曝光次数下拉与组别表一并跟着变。
        /// </summary>
        /// <param name="editable">true 可改，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、额外曝光次数下拉。
            EditFieldHelper.SetComboEditable(_extraExposureCount, editable);

            // 2、组别表只读开关。
            _exposureGroups.ReadOnly = !editable;
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集额外曝光次数与各组 HDR 参数。
        /// </summary>
        /// <returns>当前界面上的如本 HDR 配置。</returns>
        public RvbHdr GetData()
        {
            // 1、从下拉解析额外曝光次数；解析失败按 0。
            int count = 0;
            string countText = _extraExposureCount.SelectedItem == null
                ? null
                : Convert.ToString(_extraExposureCount.SelectedItem, CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(countText))
            {
                int.TryParse(countText, NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
            }

            // 2、逐行收集曝光、增益、扫描次数、投影亮度，跳过新建空行。
            var items = new System.Collections.Generic.List<RvbHdrItem>();
            foreach (DataGridViewRow row in _exposureGroups.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                items.Add(new RvbHdrItem
                {
                    ExposureTimeMs = EditFieldHelper.ParseDouble(Convert.ToString(row.Cells[1].Value, CultureInfo.InvariantCulture), "HDR 曝光"),
                    Gain = EditFieldHelper.ParseDouble(Convert.ToString(row.Cells[2].Value, CultureInfo.InvariantCulture), "HDR 增益"),
                    ScanCount = EditFieldHelper.ParseInt(Convert.ToString(row.Cells[3].Value, CultureInfo.InvariantCulture), "HDR 扫描次数"),
                    ProjectionBrightness = EditFieldHelper.ParseInt(Convert.ToString(row.Cells[4].Value, CultureInfo.InvariantCulture), "HDR 投影亮度")
                });
            }

            // 3、组装结果。
            return new RvbHdr
            {
                ExtraExposureCount = count,
                Items = items
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 按全部行撑开表格。表格自己不再出滚动条，由外层采集页滚动。
        /// </summary>
        /// <param name="grid">要撑开高度的表格。</param>
        private void FitGrid(DataGridView grid)
        {
            // 1、关掉表格自身滚动条。
            grid.ScrollBars = ScrollBars.None;

            // 2、表头高度加各行高度。
            int height = grid.ColumnHeadersHeight + 2;
            foreach (DataGridViewRow row in grid.Rows)
            {
                height += row.Height;
            }

            // 3、把所在行样式改成绝对高度，避免被布局挤扁。
            int index = _layout.GetRow(grid);
            if (index >= 0 && index < _layout.RowStyles.Count)
            {
                _layout.RowStyles[index].SizeType = SizeType.Absolute;
                _layout.RowStyles[index].Height = height;
            }
        }

        /// <summary>
        /// 数字转显示文本；空值用破折号占位。
        /// </summary>
        /// <param name="value">可空浮点。</param>
        /// <returns>不变文化格式字符串，或 "—"。</returns>
        private static string FormatNumber(double? value)
        {
            // 1、空值显示破折号，有值按不变文化写出。
            return value == null ? "—" : value.Value.ToString(CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
