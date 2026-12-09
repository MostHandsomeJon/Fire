using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>独立的固定 UV 图集浏览窗口，只包含普通二维显示及选项。</summary>
    internal sealed class OfflineUvViewerForm : Form
    {
        #region 构造与布局

        /// <summary>创建沿用萤火公共主题的二维图集演示窗口。</summary>
        internal OfflineUvViewerForm()
        {
            Text = "FIREFLY · 固定 UV 图集预览";
            ClientSize = new Size(760, 580);
            MinimumSize = new Size(360, 300);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;

            // 1、工具区、画布及状态区独立排列，避免调整窗口时覆盖画布。
            var canvas = new UvAtlasControl { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true,
                Padding = new Padding(8, 4, 8, 4), WrapContents = true };
            var mesh = new CheckBox { Text = "三角网格", AutoSize = true, Checked = true };
            var labels = new CheckBox { Text = "区域编号", AutoSize = true, Checked = true };
            FireflyTheme.Apply(mesh);
            FireflyTheme.Apply(labels);
            toolbar.Controls.Add(mesh);
            toolbar.Controls.Add(labels);
            var status = new Label { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(8),
                Text = "固定合成立方体 | 6 个区域 | 归一化 UV | 仅二维显示",
                ForeColor = FireflyTheme.MutedText };

            // 2、复选项只改变显示，不修改 Geometry 数据，也不调用原生组件。
            mesh.CheckedChanged += (sender, args) => canvas.SetDisplayOptions(mesh.Checked, labels.Checked);
            labels.CheckedChanged += (sender, args) => canvas.SetDisplayOptions(mesh.Checked, labels.Checked);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(canvas, 0, 1);
            layout.Controls.Add(status, 0, 2);
            Controls.Add(layout);
        }

        #endregion
    }
}
