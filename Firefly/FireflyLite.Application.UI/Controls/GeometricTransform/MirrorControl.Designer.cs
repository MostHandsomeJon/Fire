using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class MirrorControl
    {
        private TableLayoutPanel layout;
        private BodyLabel directionInputLabel;
        private SegmentChoice directionInput;
        private BodyLabel pivotInputLabel;
        private AnchorSelector pivotInput;

        private void InitializeComponent()
        {
            this.layout = new TableLayoutPanel();
            this.directionInputLabel = new BodyLabel();
            this.directionInput = new SegmentChoice();
            this.pivotInputLabel = new BodyLabel();
            this.pivotInput = new AnchorSelector();
            this.layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // layout
            // 
            this.layout.AutoScroll = true;
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layout.Controls.Add(this.directionInputLabel, 0, 0);
            this.layout.Controls.Add(this.directionInput, 1, 0);
            this.layout.Controls.Add(this.pivotInputLabel, 0, 1);
            this.layout.Controls.Add(this.pivotInput, 1, 1);
            this.layout.Dock = DockStyle.Fill;
            this.layout.Name = "layout";
            this.layout.Padding = new Padding(6);
            this.layout.RowCount = 3;
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            this.layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.layout.TabIndex = 0;
            // 
            // directionInputLabel
            // 
            this.directionInputLabel.Anchor = AnchorStyles.Left;
            this.directionInputLabel.Name = "directionInputLabel";
            this.directionInputLabel.TabIndex = 0;
            this.directionInputLabel.Text = "翻转方向";
            // 
            // directionInput
            // 
            this.directionInput.Dock = DockStyle.Fill;
            this.directionInput.LeftCaption = "左右翻转";
            this.directionInput.Margin = new Padding(3, 3, 3, 3);
            this.directionInput.Name = "directionInput";
            this.directionInput.RightCaption = "上下翻转";
            this.directionInput.TabIndex = 1;
            // 
            // pivotInputLabel
            // 
            this.pivotInputLabel.Anchor = AnchorStyles.Left;
            this.pivotInputLabel.Name = "pivotInputLabel";
            this.pivotInputLabel.TabIndex = 2;
            this.pivotInputLabel.Text = "镜像基准";
            // 
            // pivotInput
            // 
            this.pivotInput.Name = "pivotInput";
            this.pivotInput.SelectedAnchor = AnchorPoint.MiddleCenter;
            this.pivotInput.Size = new Size(84, 84);
            this.pivotInput.TabIndex = 3;
            // 
            // MirrorControl
            // 
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this.layout);
            this.ForeColor = Color.Gainsboro;
            this.Name = "MirrorControl";
            this.Size = new Size(360, 146);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
