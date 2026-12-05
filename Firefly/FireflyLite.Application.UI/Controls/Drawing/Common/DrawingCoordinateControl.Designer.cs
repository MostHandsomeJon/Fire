using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class DrawingCoordinateControl
    {
        private TableLayoutPanel layout;
        private Label xLabel;
        private DarkNumericUpDown x;
        private Label yLabel;
        private DarkNumericUpDown y;

        private void InitializeComponent()
        {
            this.layout = new TableLayoutPanel();
            this.xLabel = new Label();
            this.x = new DarkNumericUpDown();
            this.yLabel = new Label();
            this.y = new DarkNumericUpDown();
            this.layout.Dock = DockStyle.Fill;
            this.layout.AutoScroll = true;
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layout.RowCount = 2;
            this.layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            this.xLabel.Text = "X（mm）";
            this.xLabel.AutoSize = true;
            this.xLabel.Anchor = AnchorStyles.Left;
            this.x.Minimum = -1000000m;
            this.x.Maximum = 1000000m;
            this.x.DecimalPlaces = 3;
            this.x.Dock = DockStyle.Fill;
            this.layout.Controls.Add(this.xLabel, 0, 0);
            this.layout.Controls.Add(this.x, 1, 0);
            this.layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            this.yLabel.Text = "Y（mm）";
            this.yLabel.AutoSize = true;
            this.yLabel.Anchor = AnchorStyles.Left;
            this.y.Minimum = -1000000m;
            this.y.Maximum = 1000000m;
            this.y.DecimalPlaces = 3;
            this.y.Dock = DockStyle.Fill;
            this.layout.Controls.Add(this.yLabel, 0, 1);
            this.layout.Controls.Add(this.y, 1, 1);
            this.Controls.Add(this.layout);
            this.Size = new Size(270, 72);
        }
    }
}

