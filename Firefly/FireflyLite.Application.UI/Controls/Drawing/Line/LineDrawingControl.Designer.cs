using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class LineDrawingControl
    {
        private TableLayoutPanel layout;
        private Label title;
        private DrawingCoordinateControl coordinates;
        private FlowLayoutPanel actions;
        private Button add;
        private Button finish;
        private CheckBox arc;
        private Button closePath;

        private void InitializeComponent()
        {
            this.layout = new TableLayoutPanel();
            this.title = new Label();
            this.coordinates = new DrawingCoordinateControl();
            this.actions = new FlowLayoutPanel();
            this.add = new Button();
            this.finish = new Button();
            this.arc = new CheckBox();
            this.closePath = new Button();
            this.layout.Dock = DockStyle.Fill;
            this.layout.Padding = new Padding(6);
            this.layout.AutoScroll = true;
            this.layout.ColumnCount = 1;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layout.RowCount = 4;
            this.layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            this.title.Text = "直线绘制";
            this.title.AutoSize = true;
            this.layout.Controls.Add(this.title, 0, 0);
            this.coordinates.Dock = DockStyle.Fill;
            this.layout.Controls.Add(this.coordinates, 0, 1);
            this.layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.arc.Text = "三点圆弧模式";
            this.arc.AutoSize = true;
            this.layout.Controls.Add(this.arc, 0, 2);
            this.layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.actions.AutoSize = true;
            this.actions.Dock = DockStyle.Top;
            this.layout.Controls.Add(this.actions, 0, 3);
            this.add.Text = "输入坐标";
            this.add.FlatStyle = FlatStyle.Flat;
            this.add.AutoSize = true;
            this.actions.Controls.Add(this.add);
            this.finish.Text = "结束";
            this.finish.FlatStyle = FlatStyle.Flat;
            this.finish.AutoSize = true;
            this.actions.Controls.Add(this.finish);
            this.closePath.Text = "闭合结束";
            this.closePath.FlatStyle = FlatStyle.Flat;
            this.closePath.AutoSize = true;
            this.actions.Controls.Add(this.closePath);
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.ForeColor = Color.Gainsboro;
            this.Controls.Add(this.layout);
            this.Size = new Size(320, 195);
        }
    }
}

