using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class MoveControl
    {
        private TableLayoutPanel layout;
        private BodyLabel deltaXInputLabel;
        private DarkNumericUpDown deltaXInput;
        private BodyLabel deltaYInputLabel;
        private DarkNumericUpDown deltaYInput;

        private void InitializeComponent()
        {
            this.layout = new TableLayoutPanel();
            this.deltaXInputLabel = new BodyLabel();
            this.deltaXInput = new DarkNumericUpDown();
            this.deltaYInputLabel = new BodyLabel();
            this.deltaYInput = new DarkNumericUpDown();
            this.layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // layout
            // 
            this.layout.AutoScroll = true;
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layout.Controls.Add(this.deltaXInputLabel, 0, 0);
            this.layout.Controls.Add(this.deltaXInput, 1, 0);
            this.layout.Controls.Add(this.deltaYInputLabel, 0, 1);
            this.layout.Controls.Add(this.deltaYInput, 1, 1);
            this.layout.Dock = DockStyle.Fill;
            this.layout.Name = "layout";
            this.layout.Padding = new Padding(6);
            this.layout.RowCount = 3;
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.layout.TabIndex = 0;
            // 
            // deltaXInputLabel
            // 
            this.deltaXInputLabel.Anchor = AnchorStyles.Left;
            this.deltaXInputLabel.Name = "deltaXInputLabel";
            this.deltaXInputLabel.TabIndex = 0;
            this.deltaXInputLabel.Text = "X 增量（mm）";
            // 
            // deltaXInput
            // 
            this.deltaXInput.DecimalPlaces = 3;
            this.deltaXInput.Dock = DockStyle.Fill;
            this.deltaXInput.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.deltaXInput.Minimum = new decimal(new int[] { 1000000, 0, 0, -2147483648 });
            this.deltaXInput.Name = "deltaXInput";
            this.deltaXInput.TabIndex = 1;
            // 
            // deltaYInputLabel
            // 
            this.deltaYInputLabel.Anchor = AnchorStyles.Left;
            this.deltaYInputLabel.Name = "deltaYInputLabel";
            this.deltaYInputLabel.TabIndex = 2;
            this.deltaYInputLabel.Text = "Y 增量（mm）";
            // 
            // deltaYInput
            // 
            this.deltaYInput.DecimalPlaces = 3;
            this.deltaYInput.Dock = DockStyle.Fill;
            this.deltaYInput.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.deltaYInput.Minimum = new decimal(new int[] { 1000000, 0, 0, -2147483648 });
            this.deltaYInput.Name = "deltaYInput";
            this.deltaYInput.TabIndex = 3;
            // 
            // MoveControl
            // 
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this.layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "MoveControl";
            this.Size = new Size(360, 94);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
