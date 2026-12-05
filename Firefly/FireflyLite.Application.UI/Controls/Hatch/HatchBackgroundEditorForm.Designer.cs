using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    partial class HatchBackgroundEditorForm
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private BodyLabel title;
        private MutedLabel subtitle;
        private HatchBoundsPreview preview;
        private BodyLabel xLabel;
        private BodyLabel yLabel;
        private BodyLabel widthLabel;
        private BodyLabel heightLabel;
        private DarkNumericUpDown xInput;
        private DarkNumericUpDown yInput;
        private DarkNumericUpDown widthInput;
        private DarkNumericUpDown heightInput;
        private FlatCheckBox lockAspect;
        private SecondaryButton centerButton;
        private SecondaryButton fitButton;
        private SecondaryButton resetButton;
        private MutedLabel relationLabel;
        private PrimaryButton okButton;
        private SecondaryButton cancelButton;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>
        /// 设计器生成的控件布局。只包含属性赋值，请在设计器中调整。
        /// </summary>
        private void InitializeComponent()
        {
            this.title = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.subtitle = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this.preview = new FireflyLite.Application.UI.Controls.Hatch.HatchBoundsPreview();
            this.xLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.yLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.widthLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.heightLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this.xInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.yInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.widthInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.heightInput = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this.lockAspect = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this.centerButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.fitButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.resetButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.relationLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this.okButton = new FireflyLite.Application.UI.ControlStyle.PrimaryButton();
            this.cancelButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this.SuspendLayout();
            // 
            // title
            // 
            this.title.AutoSize = true;
            this.title.Location = new System.Drawing.Point(16, 12);
            this.title.Name = "title";
            this.title.Text = "背景曲线配置";
            // 
            // subtitle
            // 
            this.subtitle.AutoSize = true;
            this.subtitle.Location = new System.Drawing.Point(16, 36);
            this.subtitle.Name = "subtitle";
            this.subtitle.Text = "";
            // 
            // preview
            // 
            this.preview.Location = new System.Drawing.Point(16, 62);
            this.preview.Name = "preview";
            this.preview.Size = new System.Drawing.Size(420, 200);
            // 
            // xLabel
            // 
            this.xLabel.AutoSize = true;
            this.xLabel.Location = new System.Drawing.Point(16, 280);
            this.xLabel.Name = "xLabel";
            this.xLabel.Text = "X";
            // 
            // yLabel
            // 
            this.yLabel.AutoSize = true;
            this.yLabel.Location = new System.Drawing.Point(220, 280);
            this.yLabel.Name = "yLabel";
            this.yLabel.Text = "Y";
            // 
            // widthLabel
            // 
            this.widthLabel.AutoSize = true;
            this.widthLabel.Location = new System.Drawing.Point(16, 316);
            this.widthLabel.Name = "widthLabel";
            this.widthLabel.Text = "宽度";
            // 
            // heightLabel
            // 
            this.heightLabel.AutoSize = true;
            this.heightLabel.Location = new System.Drawing.Point(196, 316);
            this.heightLabel.Name = "heightLabel";
            this.heightLabel.Text = "高度";
            // 
            // xInput
            // 
            this.xInput.DecimalPlaces = 3;
            this.xInput.Location = new System.Drawing.Point(60, 276);
            this.xInput.Name = "xInput";
            this.xInput.Size = new System.Drawing.Size(120, 26);
            // 
            // yInput
            // 
            this.yInput.DecimalPlaces = 3;
            this.yInput.Location = new System.Drawing.Point(240, 276);
            this.yInput.Name = "yInput";
            this.yInput.Size = new System.Drawing.Size(120, 26);
            // 
            // widthInput
            // 
            this.widthInput.DecimalPlaces = 3;
            this.widthInput.Location = new System.Drawing.Point(60, 312);
            this.widthInput.Name = "widthInput";
            this.widthInput.Size = new System.Drawing.Size(120, 26);
            // 
            // heightInput
            // 
            this.heightInput.DecimalPlaces = 3;
            this.heightInput.Location = new System.Drawing.Point(240, 312);
            this.heightInput.Name = "heightInput";
            this.heightInput.Size = new System.Drawing.Size(120, 26);
            // 
            // lockAspect
            // 
            this.lockAspect.AutoSize = true;
            this.lockAspect.Padding = new System.Windows.Forms.Padding(0);
            this.lockAspect.Location = new System.Drawing.Point(16, 352);
            this.lockAspect.Name = "lockAspect";
            this.lockAspect.Text = "锁定宽高比";
            // 
            // centerButton
            // 
            this.centerButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.centerButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.centerButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.centerButton.Location = new System.Drawing.Point(16, 384);
            this.centerButton.Name = "centerButton";
            this.centerButton.Size = new System.Drawing.Size(90, 30);
            this.centerButton.Text = "居中";
            this.centerButton.UseVisualStyleBackColor = false;
            // 
            // fitButton
            // 
            this.fitButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.fitButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.fitButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.fitButton.Location = new System.Drawing.Point(112, 384);
            this.fitButton.Name = "fitButton";
            this.fitButton.Size = new System.Drawing.Size(90, 30);
            this.fitButton.Text = "适配目标";
            this.fitButton.UseVisualStyleBackColor = false;
            // 
            // resetButton
            // 
            this.resetButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.resetButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.resetButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.resetButton.Location = new System.Drawing.Point(208, 384);
            this.resetButton.Name = "resetButton";
            this.resetButton.Size = new System.Drawing.Size(90, 30);
            this.resetButton.Text = "重置";
            this.resetButton.UseVisualStyleBackColor = false;
            // 
            // relationLabel
            // 
            this.relationLabel.AutoSize = false;
            this.relationLabel.Location = new System.Drawing.Point(16, 424);
            this.relationLabel.Name = "relationLabel";
            this.relationLabel.Size = new System.Drawing.Size(420, 40);
            this.relationLabel.Text = "";
            // 
            // okButton
            // 
            this.okButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.okButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.okButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.okButton.Location = new System.Drawing.Point(250, 472);
            this.okButton.Name = "okButton";
            this.okButton.Size = new System.Drawing.Size(90, 32);
            this.okButton.Text = "确定";
            this.okButton.UseVisualStyleBackColor = false;
            // 
            // cancelButton
            // 
            this.cancelButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cancelButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.cancelButton.Location = new System.Drawing.Point(346, 472);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(90, 32);
            this.cancelButton.Text = "取消";
            this.cancelButton.UseVisualStyleBackColor = false;
            // 
            // HatchBackgroundEditorForm
            // 
            this.AcceptButton = this.okButton;
            this.BackColor = System.Drawing.Color.FromArgb(28, 29, 44);
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(452, 520);
            this.Controls.Add(this.title);
            this.Controls.Add(this.subtitle);
            this.Controls.Add(this.preview);
            this.Controls.Add(this.xLabel);
            this.Controls.Add(this.xInput);
            this.Controls.Add(this.yLabel);
            this.Controls.Add(this.yInput);
            this.Controls.Add(this.widthLabel);
            this.Controls.Add(this.widthInput);
            this.Controls.Add(this.heightLabel);
            this.Controls.Add(this.heightInput);
            this.Controls.Add(this.lockAspect);
            this.Controls.Add(this.centerButton);
            this.Controls.Add(this.fitButton);
            this.Controls.Add(this.resetButton);
            this.Controls.Add(this.relationLabel);
            this.Controls.Add(this.okButton);
            this.Controls.Add(this.cancelButton);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(220, 227, 241);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "HatchBackgroundEditorForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "背景曲线配置";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion
    }
}
