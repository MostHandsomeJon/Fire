using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// KWM HDR 参数区。排布与如本 HDR 一致：状态、有效组数下拉、全宽组别表。
    /// </summary>
    public partial class KwmHdrControl : UserControl
    {
        #region 字段/常量

        /// <summary>
        /// 未启用 HDR 时状态文字颜色。
        /// </summary>
        private static readonly Color StatusOff = Color.FromArgb(160, 165, 180);

        /// <summary>
        /// 已启用 HDR 时状态文字颜色。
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
        public KwmHdrControl()
        {
            // 1、加载设计器布局。
            InitializeComponent();
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 把 HDR 配置刷进有效组数下拉和组别表，并更新状态文字。
        /// </summary>
        /// <param name="data">HDR 曝光配置；为空时按 0 组处理。</param>
        public void SetData(KwmHdrExposure data)
        {
            // 1、有效组数写入下拉（只展示当前值）。
            int count = data == null ? 0 : data.Count;

            _activeCount.Items.Clear();
            _activeCount.SelectedIndex = _activeCount.Items.Add(
                count.ToString(CultureInfo.InvariantCulture));

            // 2、按组数刷新状态提示色。
            if (count <= 0)
            {
                _status.Text = "未启用 HDR 组";
                _status.ForeColor = StatusOff;
            }
            else
            {
                _status.Text = "已启用 HDR 组 × " + count.ToString(CultureInfo.InvariantCulture);
                _status.ForeColor = StatusOn;
            }

            // 3、按 Items 填表；前 count 行标为已启用。
            _exposureGroups.Rows.Clear();
            if (data?.Items != null)
            {
                for (int index = 0; index < data.Items.Count; index++)
                {
                    KwmHdrItem item = data.Items[index];
                    bool enabled = index < count;
                    int row = _exposureGroups.Rows.Add(
                        index + 1,
                        item == null ? "—" : item.ExposureTimeUs.ToString(CultureInfo.InvariantCulture),
                        item == null ? "—" : item.LedCurrent.ToString(CultureInfo.InvariantCulture),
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
        /// 切换只读 / 可编辑。有效组数下拉与组别表一并跟着变。
        /// </summary>
        /// <param name="editable">true 可改，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、有效组数下拉。
            EditFieldHelper.SetComboEditable(_activeCount, editable);

            // 2、组别表只读开关。
            _exposureGroups.ReadOnly = !editable;
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集 HDR 有效组数与各组曝光 / 亮度。
        /// </summary>
        /// <returns>当前界面上的 HDR 配置。</returns>
        public KwmHdrExposure GetData()
        {
            // 1、从下拉解析有效组数；解析失败按 0。
            int count = 0;
            string countText = _activeCount.SelectedItem == null
                ? null
                : Convert.ToString(_activeCount.SelectedItem, CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(countText))
            {
                int.TryParse(countText, NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
            }

            // 2、逐行收集曝光与亮度，跳过新建空行。
            List<KwmHdrItem> items = new List<KwmHdrItem>();
            foreach (DataGridViewRow row in _exposureGroups.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                items.Add(new KwmHdrItem
                {
                    ExposureTimeUs = EditFieldHelper.ParseInt(Convert.ToString(row.Cells[1].Value, CultureInfo.InvariantCulture), "HDR 曝光"),
                    LedCurrent = EditFieldHelper.ParseInt(Convert.ToString(row.Cells[2].Value, CultureInfo.InvariantCulture), "HDR 亮度")
                });
            }

            // 3、组装结果。
            return new KwmHdrExposure
            {
                Count = count,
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

        #endregion
    }
}
