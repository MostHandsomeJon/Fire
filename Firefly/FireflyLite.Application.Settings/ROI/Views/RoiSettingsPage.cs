using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings.ROI.Views
{
    /// <summary>
    /// 单相机、单 ROI 的正式设置页布局。
    /// 当前仅展示页面结构及未接入状态，不包含采集、区域计算、配置保存或设备指令。
    /// </summary>
    internal sealed class RoiSettingsPage : UserControl
    {
        #region 构造与页面布局

        /// <summary>创建统一深色主题的 ROI 设置页，所有未接入操作均保持禁用。</summary>
        internal RoiSettingsPage()
        {
            Name = "roiSettingsPage";
            Dock = DockStyle.Fill;
            Font = FireflyTheme.UiFont;
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;

            var layout = new TableLayoutPanel
            {
                Name = "roiLayout", Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3,
                Padding = new Padding(8), BackColor = FireflyTheme.ContentBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // 1、顶部工具栏横跨两栏，窄窗口允许换行；没有服务时不绑定任何命令。
            var toolbar = CreateToolbar();
            layout.Controls.Add(toolbar, 0, 0);
            layout.SetColumnSpan(toolbar, 2);

            // 2、左侧保留三维视口的布局空间，不构造虚假的点云或区域结果。
            var viewport = new Panel
            {
                Name = "roiViewport", Dock = DockStyle.Fill,
                BackColor = FireflyTheme.ReferenceCanvasBack, Margin = new Padding(0, 4, 8, 4)
            };
            var notice = new EmptyStateControl { Dock = DockStyle.Fill };
            notice.SetMessage("三维视口尚未接入", "暂无点云；此页仅展示界面布局。");
            viewport.Controls.Add(notice);
            layout.Controls.Add(viewport, 0, 1);

            // 3、原 WPF 右侧固定宽度的滚动区域在 WinForms 中独立布局。
            layout.Controls.Add(CreatePropertyPanel(), 1, 1);

            // 4、只显示真实的未加载状态，不声称相机已连接或配置已保存。
            var status = new MutedLabel
            {
                Name = "roiStatus", AutoSize = true, Dock = DockStyle.Fill, UseMnemonic = false,
                Text = "相机：未接入  |  点云数量：—  |  ROI：未加载  |  操作不可用",
                Margin = new Padding(0, 6, 0, 2)
            };
            layout.Controls.Add(status, 0, 2);
            layout.SetColumnSpan(status, 2);
            Controls.Add(layout);
        }

        /// <summary>创建普通工具栏；所有业务入口只作为禁用的布局占位。</summary>
        /// <returns>由页面拥有的工具栏。</returns>
        private static FlowLayoutPanel CreateToolbar()
        {
            var panel = new FlowLayoutPanel
            {
                Name = "roiToolbar", Dock = DockStyle.Fill, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true,
                Padding = new Padding(0, 2, 0, 2)
            };
            // 拍照采用现有主按钮外观，其他入口采用次要按钮外观。
            panel.Controls.Add(new PrimaryButton
            {
                Name = "captureButton", Text = "拍照", AccessibleName = "拍照（未接入）",
                AutoSize = true, Enabled = false
            });
            AddUnavailableButton(panel, "importButton", "导入点云");
            AddUnavailableButton(panel, "viewResetButton", "视图复位");
            AddUnavailableButton(panel, "roiResetButton", "重置 ROI");
            AddUnavailableButton(panel, "saveButton", "保存 ROI");
            return panel;
        }

        /// <summary>添加无执行逻辑的禁用按钮。</summary>
        /// <param name="parent">工具栏容器。</param>
        /// <param name="name">控件唯一名称。</param>
        /// <param name="caption">按钮显示文字。</param>
        private static void AddUnavailableButton(Control parent, string name, string caption)
        {
            parent.Controls.Add(new SecondaryButton
            {
                Name = name, Text = caption, AccessibleName = caption + "（未接入）",
                AutoSize = true, Enabled = false
            });
        }

        #endregion

        #region 只读属性区域

        /// <summary>创建右侧滚动信息区，保留尺寸、位置、姿态及原界面调整分组。</summary>
        /// <returns>只读属性布局容器。</returns>
        private static Panel CreatePropertyPanel()
        {
            var host = new Panel
            {
                Name = "roiPropertyScroll", Dock = DockStyle.Fill, AutoScroll = true,
                BackColor = FireflyTheme.ContentBack, Margin = new Padding(0, 4, 0, 4)
            };
            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1, RowCount = 0, Padding = new Padding(4),
                BackColor = FireflyTheme.ContentBack
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddSection(stack, "尺寸信息（mm）", new[] { "长度 L", "宽度 W", "高度 H" });
            AddSection(stack, "中心位置（mm）", new[] { "X", "Y", "Z" });
            AddSection(stack, "旋转姿态（°）", new[] { "RX", "RY", "RZ" });
            AddSection(stack, "调整步长", new[] { "当前步长" });
            AddSection(stack, "调整区域（未接入）", new[] { "旋转", "位移", "正方向拉伸", "负方向拉伸" });

            host.Controls.Add(stack);
            return host;
        }

        /// <summary>添加一组只读信息；无真实数据时使用破折号，不填入模拟参数。</summary>
        /// <param name="parent">右侧纵向布局。</param>
        /// <param name="heading">分组标题。</param>
        /// <param name="fields">该组的可见字段名称。</param>
        private static void AddSection(TableLayoutPanel parent, string heading, string[] fields)
        {
            var group = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = fields.Length + 1,
                Padding = new Padding(6), Margin = new Padding(0, 0, 0, 8),
                BackColor = FireflyTheme.ContentBack, CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i <= fields.Length; i++)
                group.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var title = new BodyLabel
            {
                Text = heading, AccessibleName = heading, Dock = DockStyle.Fill,
                UseMnemonic = false, Margin = new Padding(4, 6, 4, 6)
            };
            group.Controls.Add(title, 0, 0);
            group.SetColumnSpan(title, 2);

            // 每个字段只有显示名称和未加载值；不提供设备参数写入或事件。
            for (int i = 0; i < fields.Length; i++)
            {
                group.Controls.Add(new MutedLabel
                {
                    Text = fields[i], Dock = DockStyle.Fill, UseMnemonic = false,
                    Margin = new Padding(4)
                }, 0, i + 1);
                group.Controls.Add(new BodyLabel
                {
                    Text = "—", AccessibleName = fields[i] + "：未加载",
                    Dock = DockStyle.Fill, UseMnemonic = false,
                    TextAlign = ContentAlignment.MiddleRight, Margin = new Padding(4)
                }, 1, i + 1);
            }
            int row = parent.RowCount++;
            parent.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            parent.Controls.Add(group, 0, row);
        }

        #endregion
    }
}
