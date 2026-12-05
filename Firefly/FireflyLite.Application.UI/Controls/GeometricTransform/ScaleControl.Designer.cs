using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class ScaleControl
    {
        private TableLayoutPanel layout;
        private BodyLabel percentXInputLabel;
        private DarkNumericUpDown percentXInput;
        private BodyLabel percentYInputLabel;
        private DarkNumericUpDown percentYInput;
        private BodyLabel lockInputLabel;
        private RatioLockButton lockInput;
        private BodyLabel presetsInputLabel;
        private FlowLayoutPanel presetsInput;
        private SecondaryButton preset0;
        private SecondaryButton preset1;
        private SecondaryButton preset2;
        private BodyLabel pivotInputLabel;
        private AnchorSelector pivotInput;

        private void InitializeComponent()
        {
            this.layout = new TableLayoutPanel();
            this.percentXInputLabel = new BodyLabel();
            this.percentXInput = new DarkNumericUpDown();
            this.percentYInputLabel = new BodyLabel();
            this.percentYInput = new DarkNumericUpDown();
            this.lockInputLabel = new BodyLabel();
            this.lockInput = new RatioLockButton();
            this.presetsInputLabel = new BodyLabel();
            this.presetsInput = new FlowLayoutPanel();
            this.preset0 = new SecondaryButton();
            this.preset1 = new SecondaryButton();
            this.preset2 = new SecondaryButton();
            this.pivotInputLabel = new BodyLabel();
            this.pivotInput = new AnchorSelector();
            this.layout.SuspendLayout();
            this.presetsInput.SuspendLayout();
            this.SuspendLayout();
            // 
            // layout
            // 
            this.layout.AutoScroll = true;
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layout.Controls.Add(this.percentXInputLabel, 0, 0);
            this.layout.Controls.Add(this.percentXInput, 1, 0);
            this.layout.Controls.Add(this.percentYInputLabel, 0, 1);
            this.layout.Controls.Add(this.percentYInput, 1, 1);
            this.layout.Controls.Add(this.lockInputLabel, 0, 2);
            this.layout.Controls.Add(this.lockInput, 1, 2);
            this.layout.Controls.Add(this.presetsInputLabel, 0, 3);
            this.layout.Controls.Add(this.presetsInput, 1, 3);
            this.layout.Controls.Add(this.pivotInputLabel, 0, 4);
            this.layout.Controls.Add(this.pivotInput, 1, 4);
            this.layout.Dock = DockStyle.Fill;
            this.layout.Name = "layout";
            this.layout.Padding = new Padding(6);
            this.layout.RowCount = 6;
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.layout.TabIndex = 0;
            // 
            // percentXInputLabel
            // 
            this.percentXInputLabel.Anchor = AnchorStyles.Left;
            this.percentXInputLabel.Name = "percentXInputLabel";
            this.percentXInputLabel.TabIndex = 0;
            this.percentXInputLabel.Text = "X 比例（%）";
            // 
            // percentXInput
            // 
            this.percentXInput.DecimalPlaces = 3;
            this.percentXInput.Dock = DockStyle.Fill;
            this.percentXInput.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this.percentXInput.Minimum = new decimal(new int[] { 1, 0, 0, 196608 });
            this.percentXInput.Name = "percentXInput";
            this.percentXInput.TabIndex = 1;
            this.percentXInput.Value = new decimal(new int[] { 100, 0, 0, 0 });
            // 
            // percentYInputLabel
            // 
            this.percentYInputLabel.Anchor = AnchorStyles.Left;
            this.percentYInputLabel.Name = "percentYInputLabel";
            this.percentYInputLabel.TabIndex = 2;
            this.percentYInputLabel.Text = "Y 比例（%）";
            // 
            // percentYInput
            // 
            this.percentYInput.DecimalPlaces = 3;
            this.percentYInput.Dock = DockStyle.Fill;
            this.percentYInput.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this.percentYInput.Minimum = new decimal(new int[] { 1, 0, 0, 196608 });
            this.percentYInput.Name = "percentYInput";
            this.percentYInput.TabIndex = 3;
            this.percentYInput.Value = new decimal(new int[] { 100, 0, 0, 0 });
            // 
            // lockInputLabel
            // 
            this.lockInputLabel.Anchor = AnchorStyles.Left;
            this.lockInputLabel.Name = "lockInputLabel";
            this.lockInputLabel.TabIndex = 4;
            this.lockInputLabel.Text = "等比例";
            // 
            // lockInput
            // 
            this.lockInput.Name = "lockInput";
            this.lockInput.Size = new Size(30, 30);
            this.lockInput.TabIndex = 5;
            // 
            // presetsInputLabel
            // 
            this.presetsInputLabel.Anchor = AnchorStyles.Left;
            this.presetsInputLabel.Name = "presetsInputLabel";
            this.presetsInputLabel.TabIndex = 6;
            this.presetsInputLabel.Text = "快捷比例";
            // 
            // presetsInput
            // 
            this.presetsInput.Controls.Add(this.preset0);
            this.presetsInput.Controls.Add(this.preset1);
            this.presetsInput.Controls.Add(this.preset2);
            this.presetsInput.AutoSize = true;
            this.presetsInput.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.presetsInput.Dock = DockStyle.Fill;
            this.presetsInput.Name = "presetsInput";
            this.presetsInput.TabIndex = 7;
            // 
            // preset0
            // 
            this.preset0.Name = "preset0";
            this.preset0.Size = new Size(58, 28);
            this.preset0.TabIndex = 0;
            this.preset0.Text = "50%";
            // 
            // preset1
            // 
            this.preset1.Name = "preset1";
            this.preset1.Size = new Size(58, 28);
            this.preset1.TabIndex = 1;
            this.preset1.Text = "100%";
            // 
            // preset2
            // 
            this.preset2.Name = "preset2";
            this.preset2.Size = new Size(58, 28);
            this.preset2.TabIndex = 2;
            this.preset2.Text = "200%";
            // 
            // pivotInputLabel
            // 
            this.pivotInputLabel.Anchor = AnchorStyles.Left;
            this.pivotInputLabel.Name = "pivotInputLabel";
            this.pivotInputLabel.TabIndex = 8;
            this.pivotInputLabel.Text = "缩放中心";
            // 
            // pivotInput
            // 
            this.pivotInput.Name = "pivotInput";
            this.pivotInput.SelectedAnchor = AnchorPoint.MiddleCenter;
            this.pivotInput.Size = new Size(84, 84);
            this.pivotInput.TabIndex = 9;
            // 
            // ScaleControl
            // 
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this.layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "ScaleControl";
            this.Size = new Size(360, 260);
            this.presetsInput.ResumeLayout(false);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
