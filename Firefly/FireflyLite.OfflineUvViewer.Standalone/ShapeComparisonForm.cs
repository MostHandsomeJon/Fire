using System;
using System.Collections.Generic;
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

        /// <summary>固定六项只读对比样本。</summary>
        private readonly IReadOnlyList<SyntheticShapeComparison> _samples = SyntheticShapeComparison.CreateExamples();

        #endregion

        #region 构造与交互

        /// <summary>初始化公共主题、固定样本选择器、画布与指标说明。</summary>
        internal ShapeComparisonForm()
        {
            Text = "FIREFLY · 固定图形变形指标演示";
            ClientSize = new Size(760, 450);
            MinimumSize = new Size(540, 340);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;

            var choices = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = FireflyTheme.InputFill, ForeColor = FireflyTheme.Text };
            FireflyTheme.Apply(choices);
            foreach (var item in _samples) choices.Items.Add(item.Name);
            var canvas = new ComparisonCanvas { Dock = DockStyle.Fill };
            var metrics = new Label { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(8) };
            FireflyTheme.Apply(metrics);
            var note = new Label { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(8),
                Text = "固定无量纲二维图形，仅说明指标，不是 STL 展开误差。",
                ForeColor = FireflyTheme.MutedText };

            // 1、一次选择同时更新绘制数据和指标说明，避免显示与统计属于不同样本。
            choices.SelectedIndexChanged += (sender, args) =>
            {
                if (choices.SelectedIndex < 0) return;
                var sample = _samples[choices.SelectedIndex];
                canvas.SetSample(sample);
                string angle = sample.MaxAngleChangeDegrees.HasValue
                    ? sample.MaxAngleChangeDegrees.Value.ToString("F2") + "°" : "不可用（退化）";
                metrics.Text = string.Format("边长比例 AB / BC / CA：{0:F3} / {1:F3} / {2:F3}\n面积比例：{3:F3}    最大内角差：{4}\n绕序：{5}    退化：{6}",
                    sample.EdgeRatios[0], sample.EdgeRatios[1], sample.EdgeRatios[2], sample.AreaRatio,
                    angle, sample.IsDegenerate ? "不可用" : sample.IsReversed ? "反向" : "正向",
                    sample.IsDegenerate ? "是" : "否");
            };

            // 2、工具区、画布和指标区各自占用独立布局行。
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(choices, 0, 0);
            layout.Controls.Add(canvas, 0, 1);
            layout.Controls.Add(metrics, 0, 2);
            layout.Controls.Add(note, 0, 3);
            Controls.Add(layout);
            choices.SelectedIndex = 0;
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
