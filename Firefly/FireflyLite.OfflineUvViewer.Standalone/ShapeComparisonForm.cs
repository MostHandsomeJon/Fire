using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>独立的固定形状变形指标说明窗口，与实际模型处理无关。</summary>
    internal sealed class ShapeComparisonForm : Form
    {
        #region 字段

        /// <summary>当前窗口唯一的固定样本选择会话。</summary>
        private readonly ShapeComparisonSession _session = new ShapeComparisonSession();

        /// <summary>当前分析窗口的显示偏好快照，供父窗口在正常关闭后接收。</summary>
        internal PreviewDisplayPreferences Preferences { get; private set; }

        #endregion

        #region 构造与交互

        /// <summary>初始化公共主题、固定样本选择器、画布与指标说明。</summary>
        /// <param name="preferences">父窗口当前的普通显示偏好。</param>
        internal ShapeComparisonForm(PreviewDisplayPreferences preferences)
        {
            Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            _session.Select(Preferences.SampleIndex);
            Text = "FIREFLY · 固定图形变形指标与报告";
            ClientSize = new Size(860, 620);
            MinimumSize = new Size(620, 480);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;

            // 1、固定样本选择、导航和报告范围各自独立，不修改样本数据。
            var choices = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = FireflyTheme.InputFill, ForeColor = FireflyTheme.Text };
            FireflyTheme.Apply(choices);
            foreach (var item in _session.Samples) choices.Items.Add(item.Name);
            var previous = MakeButton("上一项");
            var next = MakeButton("下一项");
            var copy = MakeButton("复制报告");
            var all = new CheckBox { Text = "汇总全部样本", AutoSize = true, Checked = Preferences.AllSamples };
            FireflyTheme.Apply(all);
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8, 4, 8, 4),
                WrapContents = true };
            toolbar.Controls.AddRange(new Control[] { choices, previous, next, all, copy });

            var canvas = new ComparisonCanvas { Dock = DockStyle.Fill };
            var report = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                WordWrap = false, ScrollBars = ScrollBars.Both, BackColor = FireflyTheme.InputFill,
                AccessibleName = "固定图形指标报告", ShortcutsEnabled = true };
            FireflyTheme.Apply(report);
            var note = new Label { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(8),
                ForeColor = FireflyTheme.MutedText };

            // 2、选择改变后统一刷新画布、按钮、状态和报告；报告范围不改变当前绘图样本。
            EventHandler refresh = (sender, args) =>
            {
                if (choices.SelectedIndex != _session.SelectedIndex)
                    choices.SelectedIndex = _session.SelectedIndex;
                Preferences = Preferences.WithAnalysis(_session.SelectedIndex, all.Checked);
                canvas.SetSample(_session.Current);
                previous.Enabled = _session.CanPrevious;
                next.Enabled = _session.CanNext;
                report.Text = ShapeComparisonReport.Build(_session, all.Checked);
                report.SelectionStart = 0;
                report.SelectionLength = 0;
                report.ScrollToCaret();
                note.Text = "当前样本 " + (_session.SelectedIndex + 1) + "/" + _session.Samples.Count +
                    " | 固定无量纲示例，不是 STL 展开误差。";
            };
            _session.Changed += refresh;
            choices.SelectedIndexChanged += (sender, args) =>
            {
                if (choices.SelectedIndex >= 0) _session.Select(choices.SelectedIndex);
            };
            previous.Click += (sender, args) => _session.Previous();
            next.Click += (sender, args) => _session.Next();
            all.CheckedChanged += refresh;

            // 3、只有用户主动点击才访问剪贴板，复制的内容与报告预览完全一致。
            copy.Click += (sender, args) =>
            {
                try
                {
                    Clipboard.SetText(report.Text);
                    note.Text = "已复制当前显示的报告 | 固定无量纲示例。";
                }
                catch (ExternalException)
                {
                    note.Text = "剪贴板暂时不可用；可选中文本后手动复制。";
                }
            };

            // 4、工具区、等比例对比画布、报告区和状态栏分行布局。
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(canvas, 0, 1);
            layout.Controls.Add(report, 0, 2);
            layout.Controls.Add(note, 0, 3);
            Controls.Add(layout);
            refresh(this, EventArgs.Empty);
        }

        #endregion

        #region 界面辅助

        /// <summary>创建符合公共主题的普通次级按钮。</summary>
        /// <param name="text">按钮文字。</param>
        /// <returns>应用现有主题的独立按钮。</returns>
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

        #endregion

        #region 私有显示控件

        /// <summary>独立双缓冲画布，只接收固定样本。</summary>
        private sealed class ComparisonCanvas : Control
        {
            /// <summary>当前固定示例。</summary>
            private SyntheticShapeComparison _sample;

            /// <summary>初始化普通显示控件。</summary>
            internal ComparisonCanvas()
            {
                FireflyTheme.Apply(this);
                BackColor = FireflyTheme.ReferenceCanvasBack;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            /// <summary>切换固定样本并请求重绘。</summary>
            /// <param name="sample">固定样本。</param>
            internal void SetSample(SyntheticShapeComparison sample)
            {
                if (ReferenceEquals(sample, _sample)) return;
                _sample = sample;
                Invalidate();
            }

            /// <summary>使用独立绘制器显示选定示例。</summary>
            /// <param name="e">绘制事件。</param>
            protected override void OnPaint(PaintEventArgs e)
            {
                if (_sample != null) ShapeComparisonPainter.Draw(e.Graphics, ClientRectangle, _sample);
                base.OnPaint(e);
            }
        }

        #endregion
    }
}
