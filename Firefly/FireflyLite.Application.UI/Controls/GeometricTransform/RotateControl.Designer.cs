using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class RotateControl
    {
        private TableLayoutPanel layout;
        private BodyLabel angleInputLabel;
        private DarkNumericUpDown angleInput;
        private BodyLabel presetsInputLabel;
        private FlowLayoutPanel presetsInput;
        private SecondaryButton preset0;
        private SecondaryButton preset1;
        private SecondaryButton preset2;
        private BodyLabel relativeInputLabel;
        private FlatCheckBox relativeInput;
        private BodyLabel pivotInputLabel;
        private AnchorSelector pivotInput;
        private BodyLabel centerXInputLabel;
        private DarkNumericUpDown centerXInput;
        private BodyLabel centerYInputLabel;
        private DarkNumericUpDown centerYInput;
        private AdaptivePairPanel centerBlock;
        private TableLayoutPanel pivotGroup;
        private TableLayoutPanel coordsGroup;

        private void InitializeComponent()
        {
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.centerBlock = new FireflyLite.Application.UI.ControlStyle.AdaptivePairPanel();
            this.pivotGroup = new System.Windows.Forms.TableLayoutPanel();
            this.coordsGroup = new System.Windows.Forms.TableLayoutPanel();
            this.angleInputLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.angleInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.presetsInputLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.presetsInput = new System.Windows.Forms.FlowLayoutPanel();
            this.preset0 = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.preset1 = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.preset2 = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.relativeInputLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.relativeInput = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this.pivotInputLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.pivotInput = new FireflyLite.Application.UI.Controls.AnchorSelector();
            this.centerXInputLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.centerXInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.centerYInputLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.centerYInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.layout.SuspendLayout();
            this.centerBlock.SuspendLayout();
            this.pivotGroup.SuspendLayout();
            this.coordsGroup.SuspendLayout();
            this.presetsInput.SuspendLayout();
            this.SuspendLayout();
            // 
            // layout
            // 
            this.layout.AutoScroll = true;
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.Controls.Add(this.angleInputLabel, 0, 0);
            this.layout.Controls.Add(this.angleInput, 1, 0);
            this.layout.Controls.Add(this.presetsInputLabel, 0, 1);
            this.layout.Controls.Add(this.presetsInput, 1, 1);
            this.layout.Controls.Add(this.centerBlock, 0, 2);
            this.layout.SetColumnSpan(this.centerBlock, 2);
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.Location = new System.Drawing.Point(0, 0);
            this.layout.Name = "layout";
            this.layout.Padding = new System.Windows.Forms.Padding(6);
            this.layout.RowCount = 4;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.Size = new System.Drawing.Size(360, 298);
            this.layout.TabIndex = 0;
            // 
            // centerBlock
            // 宽时左右排（九宫格在左、坐标在右），窄时上下排。排布由 AdaptivePairPanel 按自己的实际宽度切换，
            // 这里是宽布局的初始状态。两组控件始终是同一批实例，切换只改单元格位置。
            // 
            this.centerBlock.AutoSize = true;
            this.centerBlock.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.centerBlock.ColumnCount = 2;
            this.centerBlock.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.centerBlock.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.centerBlock.Controls.Add(this.pivotGroup, 0, 0);
            this.centerBlock.Controls.Add(this.coordsGroup, 1, 0);
            this.centerBlock.Dock = System.Windows.Forms.DockStyle.Fill;
            this.centerBlock.FirstControl = this.pivotGroup;
            this.centerBlock.SecondControl = this.coordsGroup;
            this.centerBlock.SecondMinWidth = 215;
            this.centerBlock.Location = new System.Drawing.Point(6, 82);
            this.centerBlock.Margin = new System.Windows.Forms.Padding(0);
            this.centerBlock.Name = "centerBlock";
            this.centerBlock.RowCount = 1;
            this.centerBlock.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.centerBlock.Size = new System.Drawing.Size(348, 116);
            this.centerBlock.TabIndex = 4;
            // 
            // pivotGroup
            // 
            this.pivotGroup.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
            this.pivotGroup.AutoSize = true;
            this.pivotGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.pivotGroup.ColumnCount = 1;
            this.pivotGroup.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.pivotGroup.Controls.Add(this.pivotInputLabel, 0, 0);
            this.pivotGroup.Controls.Add(this.pivotInput, 0, 1);
            this.pivotGroup.Location = new System.Drawing.Point(0, 0);
            this.pivotGroup.Margin = new System.Windows.Forms.Padding(0);
            this.pivotGroup.Name = "pivotGroup";
            this.pivotGroup.RowCount = 2;
            this.pivotGroup.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.pivotGroup.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.pivotGroup.Size = new System.Drawing.Size(90, 116);
            this.pivotGroup.TabIndex = 0;
            // 
            // coordsGroup
            // 
            this.coordsGroup.AutoSize = true;
            this.coordsGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.coordsGroup.ColumnCount = 2;
            this.coordsGroup.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.coordsGroup.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.coordsGroup.Controls.Add(this.relativeInputLabel, 0, 0);
            this.coordsGroup.Controls.Add(this.relativeInput, 1, 0);
            this.coordsGroup.Controls.Add(this.centerXInputLabel, 0, 1);
            this.coordsGroup.Controls.Add(this.centerXInput, 1, 1);
            this.coordsGroup.Controls.Add(this.centerYInputLabel, 0, 2);
            this.coordsGroup.Controls.Add(this.centerYInput, 1, 2);
            this.coordsGroup.Dock = System.Windows.Forms.DockStyle.Fill;
            this.coordsGroup.Location = new System.Drawing.Point(90, 0);
            this.coordsGroup.Margin = new System.Windows.Forms.Padding(0);
            this.coordsGroup.Name = "coordsGroup";
            this.coordsGroup.RowCount = 3;
            this.coordsGroup.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.coordsGroup.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.coordsGroup.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.coordsGroup.Size = new System.Drawing.Size(258, 114);
            this.coordsGroup.TabIndex = 1;
            // 
            // angleInputLabel
            // 
            this.angleInputLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.angleInputLabel.AutoSize = true;
            this.angleInputLabel.BackColor = System.Drawing.Color.Transparent;
            this.angleInputLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.angleInputLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.angleInputLabel.Location = new System.Drawing.Point(9, 15);
            this.angleInputLabel.Name = "angleInputLabel";
            this.angleInputLabel.Size = new System.Drawing.Size(105, 20);
            this.angleInputLabel.TabIndex = 0;
            this.angleInputLabel.Text = "旋转角度（°）";
            // 
            // angleInput
            // 
            this.angleInput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.angleInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.angleInput.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.angleInput.Location = new System.Drawing.Point(126, 9);
            this.angleInput.Maximum = new decimal(new int[] {
            360,
            0,
            0,
            0});
            this.angleInput.Minimum = new decimal(new int[] {
            360,
            0,
            0,
            -2147483648});
            this.angleInput.MinimumSize = new System.Drawing.Size(64, 24);
            this.angleInput.Name = "angleInput";
            this.angleInput.Size = new System.Drawing.Size(225, 32);
            this.angleInput.TabIndex = 1;
            this.angleInput.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // presetsInputLabel
            // 
            this.presetsInputLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.presetsInputLabel.AutoSize = true;
            this.presetsInputLabel.BackColor = System.Drawing.Color.Transparent;
            this.presetsInputLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.presetsInputLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.presetsInputLabel.Location = new System.Drawing.Point(9, 53);
            this.presetsInputLabel.Name = "presetsInputLabel";
            this.presetsInputLabel.Size = new System.Drawing.Size(69, 20);
            this.presetsInputLabel.TabIndex = 2;
            this.presetsInputLabel.Text = "快捷角度";
            // 
            // presetsInput
            // 
            this.presetsInput.Controls.Add(this.preset0);
            this.presetsInput.Controls.Add(this.preset1);
            this.presetsInput.Controls.Add(this.preset2);
            this.presetsInput.AutoSize = true;
            this.presetsInput.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.presetsInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.presetsInput.Location = new System.Drawing.Point(126, 47);
            this.presetsInput.Name = "presetsInput";
            this.presetsInput.Size = new System.Drawing.Size(225, 32);
            this.presetsInput.TabIndex = 3;
            // 
            // preset0
            // 
            this.preset0.Cursor = System.Windows.Forms.Cursors.Hand;
            this.preset0.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.preset0.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.preset0.Location = new System.Drawing.Point(3, 3);
            this.preset0.Name = "preset0";
            this.preset0.Size = new System.Drawing.Size(58, 28);
            this.preset0.TabIndex = 0;
            this.preset0.Text = "+90°";
            this.preset0.UseVisualStyleBackColor = false;
            // 
            // preset1
            // 
            this.preset1.Cursor = System.Windows.Forms.Cursors.Hand;
            this.preset1.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.preset1.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.preset1.Location = new System.Drawing.Point(67, 3);
            this.preset1.Name = "preset1";
            this.preset1.Size = new System.Drawing.Size(58, 28);
            this.preset1.TabIndex = 1;
            this.preset1.Text = "−90°";
            this.preset1.UseVisualStyleBackColor = false;
            // 
            // preset2
            // 
            this.preset2.Cursor = System.Windows.Forms.Cursors.Hand;
            this.preset2.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.preset2.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.preset2.Location = new System.Drawing.Point(131, 3);
            this.preset2.Name = "preset2";
            this.preset2.Size = new System.Drawing.Size(58, 28);
            this.preset2.TabIndex = 2;
            this.preset2.Text = "180°";
            this.preset2.UseVisualStyleBackColor = false;
            // 
            // relativeInputLabel
            // 
            this.relativeInputLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.relativeInputLabel.AutoSize = true;
            this.relativeInputLabel.BackColor = System.Drawing.Color.Transparent;
            this.relativeInputLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.relativeInputLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.relativeInputLabel.Location = new System.Drawing.Point(9, 91);
            this.relativeInputLabel.Name = "relativeInputLabel";
            this.relativeInputLabel.Size = new System.Drawing.Size(69, 20);
            this.relativeInputLabel.TabIndex = 4;
            this.relativeInputLabel.Text = "坐标基准";
            // 
            // relativeInput
            // 
            this.relativeInput.AutoSize = true;
            this.relativeInput.Padding = new System.Windows.Forms.Padding(0);
            this.relativeInput.BackColor = System.Drawing.Color.Transparent;
            this.relativeInput.Cursor = System.Windows.Forms.Cursors.Hand;
            this.relativeInput.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.relativeInput.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.relativeInput.Location = new System.Drawing.Point(126, 85);
            this.relativeInput.Name = "relativeInput";
            this.relativeInput.Size = new System.Drawing.Size(117, 24);
            this.relativeInput.TabIndex = 5;
            this.relativeInput.Text = "相对对象中心";
            // 
            // pivotInputLabel
            // 
            this.pivotInputLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.pivotInputLabel.AutoSize = true;
            this.pivotInputLabel.BackColor = System.Drawing.Color.Transparent;
            this.pivotInputLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.pivotInputLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.pivotInputLabel.Location = new System.Drawing.Point(9, 155);
            this.pivotInputLabel.Name = "pivotInputLabel";
            this.pivotInputLabel.Size = new System.Drawing.Size(69, 20);
            this.pivotInputLabel.TabIndex = 6;
            this.pivotInputLabel.Text = "旋转中心";
            // 
            // pivotInput
            // 
            this.pivotInput.AccessibleName = "对象定位点";
            this.pivotInput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.pivotInput.Cursor = System.Windows.Forms.Cursors.Hand;
            this.pivotInput.Location = new System.Drawing.Point(126, 123);
            this.pivotInput.MinimumSize = new System.Drawing.Size(60, 60);
            this.pivotInput.Name = "pivotInput";
            this.pivotInput.SelectedAnchor = FireflyLite.Application.UI.Controls.AnchorPoint.MiddleCenter;
            this.pivotInput.Size = new System.Drawing.Size(84, 84);
            this.pivotInput.TabIndex = 7;
            // 
            // centerXInputLabel
            // 
            this.centerXInputLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.centerXInputLabel.AutoSize = true;
            this.centerXInputLabel.BackColor = System.Drawing.Color.Transparent;
            this.centerXInputLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.centerXInputLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.centerXInputLabel.Location = new System.Drawing.Point(9, 219);
            this.centerXInputLabel.Name = "centerXInputLabel";
            this.centerXInputLabel.Size = new System.Drawing.Size(111, 20);
            this.centerXInputLabel.TabIndex = 8;
            this.centerXInputLabel.Text = "中心 X（mm）";
            // 
            // centerXInput
            // 
            this.centerXInput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.centerXInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.centerXInput.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.centerXInput.Location = new System.Drawing.Point(126, 213);
            this.centerXInput.Maximum = new decimal(new int[] {
            1000000,
            0,
            0,
            0});
            this.centerXInput.Minimum = new decimal(new int[] {
            1000000,
            0,
            0,
            -2147483648});
            this.centerXInput.MinimumSize = new System.Drawing.Size(64, 24);
            this.centerXInput.Name = "centerXInput";
            this.centerXInput.Size = new System.Drawing.Size(225, 32);
            this.centerXInput.TabIndex = 9;
            this.centerXInput.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // centerYInputLabel
            // 
            this.centerYInputLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.centerYInputLabel.AutoSize = true;
            this.centerYInputLabel.BackColor = System.Drawing.Color.Transparent;
            this.centerYInputLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.centerYInputLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.centerYInputLabel.Location = new System.Drawing.Point(9, 257);
            this.centerYInputLabel.Name = "centerYInputLabel";
            this.centerYInputLabel.Size = new System.Drawing.Size(110, 20);
            this.centerYInputLabel.TabIndex = 10;
            this.centerYInputLabel.Text = "中心 Y（mm）";
            // 
            // centerYInput
            // 
            this.centerYInput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.centerYInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.centerYInput.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.centerYInput.Location = new System.Drawing.Point(126, 251);
            this.centerYInput.Maximum = new decimal(new int[] {
            1000000,
            0,
            0,
            0});
            this.centerYInput.Minimum = new decimal(new int[] {
            1000000,
            0,
            0,
            -2147483648});
            this.centerYInput.MinimumSize = new System.Drawing.Size(64, 24);
            this.centerYInput.Name = "centerYInput";
            this.centerYInput.Size = new System.Drawing.Size(225, 32);
            this.centerYInput.TabIndex = 11;
            this.centerYInput.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // RotateControl
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this.layout);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "RotateControl";
            this.Size = new System.Drawing.Size(360, 298);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.centerBlock.ResumeLayout(false);
            this.centerBlock.PerformLayout();
            this.pivotGroup.ResumeLayout(false);
            this.pivotGroup.PerformLayout();
            this.coordsGroup.ResumeLayout(false);
            this.coordsGroup.PerformLayout();
            this.presetsInput.ResumeLayout(false);
            this.ResumeLayout(false);

        }
    }
}
