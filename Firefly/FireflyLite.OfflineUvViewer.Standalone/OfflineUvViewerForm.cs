using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定合成模型与二维图集的并排普通显示窗口。</summary>
    internal sealed class OfflineUvViewerForm : Form
    {
        #region 字段

        /// <summary>当前主窗口持有的普通显示偏好快照。</summary>
        private PreviewDisplayPreferences _preferences;

        #endregion

        #region 构造与布局

        /// <summary>初始化两个预览区、共享模型及统一显示开关。</summary>
        /// <param name="preferences">启动读取的普通显示偏好。</param>
        /// <param name="configurationPath">独立配置文件路径。</param>
        /// <param name="loadMessage">加载状态反馈。</param>
        internal OfflineUvViewerForm(PreviewDisplayPreferences preferences, string configurationPath, string loadMessage)
        {
            _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            string configMessage = loadMessage;
            Text = "FIREFLY · 固定 UV 图集与立方体预览";
            ClientSize = new Size(1000, 580);
            MinimumSize = new Size(640, 360);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;

            // 1、窗口创建唯一只读示例；两个控件共享它，不分别创建几何。
            var preview = SyntheticUvPreview.CreateCube();
            var selection = new FixedChartSelection();
            selection.SetOpposite(_preferences.Opposite);
            var atlas = new UvAtlasControl(preview) { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var cube = new CubePreviewControl(preview) { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true,
                Padding = new Padding(8, 4, 8, 4), WrapContents = true };
            var mesh = MakeOption("三角网格", _preferences.Mesh);
            var labels = MakeOption("区域编号", _preferences.Labels);
            var checker = MakeOption("固定棋盘", _preferences.Checker);
            var opposite = MakeOption("另一固定视图", _preferences.Opposite);
            var clear = new Button { Text = "取消选中", AutoSize = true,
                FlatStyle = FlatStyle.Flat, BackColor = FireflyTheme.SecondaryButtonBack,
                ForeColor = FireflyTheme.ActionButtonText, UseVisualStyleBackColor = false, Enabled = false };
            clear.FlatAppearance.BorderColor = FireflyTheme.SecondaryButtonBorder;
            clear.FlatAppearance.MouseOverBackColor = FireflyTheme.SecondaryButtonHover;
            clear.FlatAppearance.MouseDownBackColor = FireflyTheme.SecondaryButtonPressed;
            var comparison = new Button { Text = "变形指标演示", AutoSize = true,
                FlatStyle = FlatStyle.Flat, BackColor = FireflyTheme.SecondaryButtonBack,
                ForeColor = FireflyTheme.ActionButtonText, UseVisualStyleBackColor = false };
            comparison.FlatAppearance.BorderColor = FireflyTheme.SecondaryButtonBorder;
            comparison.FlatAppearance.MouseOverBackColor = FireflyTheme.SecondaryButtonHover;
            comparison.FlatAppearance.MouseDownBackColor = FireflyTheme.SecondaryButtonPressed;
            // 演示窗口只显示固定二维图形，不接收当前模型或选择数据。
            comparison.Click += (sender, args) =>
            {
                using (var demo = new ShapeComparisonForm(_preferences))
                {
                    demo.ShowDialog(this);
                    _preferences = demo.Preferences;
                }
            };
            var save = MakeButton("保存显示配置");
            var reset = MakeButton("恢复默认显示");
            toolbar.Controls.AddRange(new Control[] { mesh, labels, checker, opposite, clear, comparison, save, reset });
            var status = MakeLabel("");

            // 2、窗口统一维护选择及观察状态，两块控件只消费状态或提出选择请求。
            EventHandler update = (sender, args) =>
            {
                // 同值设置不会再触发有效状态变化，避免复选框事件形成递归。
                opposite.Checked = selection.Opposite;
                _preferences = _preferences.WithAtlas(mesh.Checked, labels.Checked, checker.Checked, selection.Opposite);
                atlas.SetDisplayOptions(mesh.Checked, labels.Checked, checker.Checked, selection.SelectedChart);
                cube.SetDisplayOptions(selection.Opposite, mesh.Checked, labels.Checked,
                    checker.Checked, selection.SelectedChart);
                clear.Enabled = selection.SelectedChart >= 0;
                bool hidden = selection.SelectedChart >= 0 &&
                    FixedChartSelection.IsOppositeChart(selection.SelectedChart) != selection.Opposite;
                status.Text = "固定合成模型 | 非 VTK 原生渲染 | " +
                    (selection.SelectedChart < 0 ? "未选中" : "选中区域 " + selection.SelectedChart +
                    (hidden ? "（当前立方体视图不可见）" : "")) + " | " + configMessage;
            };
            mesh.CheckedChanged += update;
            labels.CheckedChanged += update;
            checker.CheckedChanged += update;
            opposite.CheckedChanged += (sender, args) => selection.SetOpposite(opposite.Checked);
            selection.Changed += update;
            cube.ChartRequested += selection.Select;
            atlas.ChartRequested += selection.Select;
            clear.Click += (sender, args) => selection.Select(-1);
            // 只有主动保存才写入文件；关闭窗口、切换显示均不写磁盘。
            save.Click += (sender, args) =>
            {
                if (string.IsNullOrEmpty(configurationPath))
                    configMessage = "本地配置目录不可用，无法保存";
                else
                    PreviewPreferencesStore.Save(configurationPath, _preferences, out configMessage);
                update(this, EventArgs.Empty);
            };
            reset.Click += (sender, args) =>
            {
                // 恢复默认值只更新当前窗口；不删除或覆盖磁盘配置。
                _preferences = PreviewDisplayPreferences.Defaults();
                configMessage = "已恢复默认显示，尚未保存";
                mesh.Checked = _preferences.Mesh;
                labels.Checked = true;
                checker.Checked = true;
                selection.Select(-1);
                selection.SetOpposite(false);
                update(this, EventArgs.Empty);
            };
            KeyPreview = true;
            KeyDown += (sender, args) =>
            {
                if (args.KeyCode != Keys.Escape) return;
                selection.Select(-1);
                args.Handled = true;
                args.SuppressKeyPress = true;
            };
            update(this, EventArgs.Empty);

            // 3、工具栏与状态栏跨列，两块普通画布并排显示。
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(toolbar, 0, 0);
            layout.SetColumnSpan(toolbar, 2);
            layout.Controls.Add(MakeLabel("固定立方体（GDI+ 轴测示意）"), 0, 1);
            layout.Controls.Add(MakeLabel("二维 UV 图集"), 1, 1);
            layout.Controls.Add(cube, 0, 2);
            layout.Controls.Add(atlas, 1, 2);
            layout.Controls.Add(status, 0, 3);
            layout.SetColumnSpan(status, 2);
            Controls.Add(layout);
        }

        #endregion

        #region 界面辅助

        /// <summary>创建公共主题的普通配置操作按钮。</summary>
        /// <param name="text">按钮文字。</param>
        /// <returns>独立次级按钮。</returns>
        private static Button MakeButton(string text)
        {
            var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat,
                BackColor = FireflyTheme.SecondaryButtonBack, ForeColor = FireflyTheme.ActionButtonText,
                UseVisualStyleBackColor = false, AccessibleName = text };
            FireflyTheme.Apply(button);
            button.ForeColor = FireflyTheme.ActionButtonText;
            button.FlatAppearance.BorderColor = FireflyTheme.SecondaryButtonBorder;
            button.FlatAppearance.MouseOverBackColor = FireflyTheme.SecondaryButtonHover;
            button.FlatAppearance.MouseDownBackColor = FireflyTheme.SecondaryButtonPressed;
            return button;
        }

        /// <summary>创建使用公共主题的显示复选项。</summary>
        /// <param name="text">选项名称。</param>
        /// <param name="initial">初始选中状态。</param>
        /// <returns>独立复选框。</returns>
        private static CheckBox MakeOption(string text, bool initial)
        {
            var option = new CheckBox { Text = text, AutoSize = true, Checked = initial };
            FireflyTheme.Apply(option);
            return option;
        }

        /// <summary>创建普通分区或状态文字。</summary>
        /// <param name="text">显示文字。</param>
        /// <returns>使用公共主题的标签。</returns>
        private static Label MakeLabel(string text)
        {
            var label = new Label { Dock = DockStyle.Fill, AutoSize = true,
                Padding = new Padding(8), Text = text };
            FireflyTheme.Apply(label);
            label.ForeColor = FireflyTheme.MutedText;
            return label;
        }

        #endregion
    }
}
