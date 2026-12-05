using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class RectangleCornersControl
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private TableLayoutPanel layout;
        private MutedLabel title;
        private DarkNumericUpDown topLeft;
        private DarkNumericUpDown topRight;
        private RectangleCornersPreview preview;
        private DarkNumericUpDown bottomLeft;
        private DarkNumericUpDown bottomRight;
        private FlatCheckBox linkCorners;
        private PrimaryButton apply;
        private BodyLabel status;
        private ToolTip tips;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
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
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.layout = new TableLayoutPanel();
            this.title = new MutedLabel();
            this.topLeft = new DarkNumericUpDown();
            this.topRight = new DarkNumericUpDown();
            this.preview = new RectangleCornersPreview();
            this.bottomLeft = new DarkNumericUpDown();
            this.bottomRight = new DarkNumericUpDown();
            this.linkCorners = new FlatCheckBox();
            this.apply = new PrimaryButton();
            this.status = new BodyLabel();
            this.tips = new ToolTip(this.components);
            this.layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // layout
            // 
            this.layout.AutoScroll = true;
            this.layout.BackColor = Color.FromArgb(42, 44, 70);
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.layout.Controls.Add(this.title, 0, 0);
            this.layout.Controls.Add(this.topLeft, 0, 1);
            this.layout.Controls.Add(this.topRight, 1, 1);
            this.layout.Controls.Add(this.preview, 0, 2);
            this.layout.Controls.Add(this.bottomLeft, 0, 3);
            this.layout.Controls.Add(this.bottomRight, 1, 3);
            this.layout.Controls.Add(this.linkCorners, 0, 4);
            this.layout.Controls.Add(this.apply, 0, 5);
            this.layout.Controls.Add(this.status, 0, 6);
            this.layout.Dock = DockStyle.Fill;
            this.layout.Location = new Point(0, 0);
            this.layout.Name = "layout";
            this.layout.Padding = new Padding(8);
            this.layout.RowCount = 7;
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.RowStyles.Add(new RowStyle());
            this.layout.Size = new Size(320, 280);
            this.layout.TabIndex = 0;
            // 
            // title
            // 
            this.title.AutoSize = true;
            this.title.BackColor = Color.Transparent;
            this.layout.SetColumnSpan(this.title, 2);
            this.title.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            this.title.ForeColor = Color.FromArgb(160, 165, 180);
            this.title.Margin = new Padding(3, 4, 3, 2);
            this.title.Name = "title";
            this.title.TabIndex = 0;
            this.title.Text = "圆角程度（%）";
            // 
            // topLeft
            // 
            this.topLeft.BackColor = Color.FromArgb(34, 35, 55);
            this.topLeft.DecimalPlaces = 2;
            this.topLeft.Dock = DockStyle.Fill;
            this.topLeft.ForeColor = Color.FromArgb(232, 237, 248);
            this.topLeft.MinimumSize = new Size(64, 24);
            this.topLeft.Name = "topLeft";
            this.topLeft.Size = new Size(147, 32);
            this.topLeft.TabIndex = 1;
            this.tips.SetToolTip(this.topLeft, "左上角圆角程度（%）");
            // 
            // topRight
            // 
            this.topRight.BackColor = Color.FromArgb(34, 35, 55);
            this.topRight.DecimalPlaces = 2;
            this.topRight.Dock = DockStyle.Fill;
            this.topRight.ForeColor = Color.FromArgb(232, 237, 248);
            this.topRight.MinimumSize = new Size(64, 24);
            this.topRight.Name = "topRight";
            this.topRight.Size = new Size(147, 32);
            this.topRight.TabIndex = 2;
            this.tips.SetToolTip(this.topRight, "右上角圆角程度（%）");
            // 
            // preview
            // 
            this.preview.Anchor = AnchorStyles.None;
            this.layout.SetColumnSpan(this.preview, 2);
            this.preview.Margin = new Padding(3, 8, 3, 8);
            this.preview.Name = "preview";
            this.preview.Size = new Size(72, 72);
            this.preview.TabIndex = 3;
            this.preview.TabStop = false;
            // 
            // bottomLeft
            // 
            this.bottomLeft.BackColor = Color.FromArgb(34, 35, 55);
            this.bottomLeft.DecimalPlaces = 2;
            this.bottomLeft.Dock = DockStyle.Fill;
            this.bottomLeft.ForeColor = Color.FromArgb(232, 237, 248);
            this.bottomLeft.MinimumSize = new Size(64, 24);
            this.bottomLeft.Name = "bottomLeft";
            this.bottomLeft.Size = new Size(147, 32);
            this.bottomLeft.TabIndex = 4;
            this.tips.SetToolTip(this.bottomLeft, "左下角圆角程度（%）");
            // 
            // bottomRight
            // 
            this.bottomRight.BackColor = Color.FromArgb(34, 35, 55);
            this.bottomRight.DecimalPlaces = 2;
            this.bottomRight.Dock = DockStyle.Fill;
            this.bottomRight.ForeColor = Color.FromArgb(232, 237, 248);
            this.bottomRight.MinimumSize = new Size(64, 24);
            this.bottomRight.Name = "bottomRight";
            this.bottomRight.Size = new Size(147, 32);
            this.bottomRight.TabIndex = 5;
            this.tips.SetToolTip(this.bottomRight, "右下角圆角程度（%）");
            // 
            // linkCorners
            // 
            this.linkCorners.AutoSize = true;
            this.linkCorners.BackColor = Color.Transparent;
            this.layout.SetColumnSpan(this.linkCorners, 2);
            this.linkCorners.Cursor = Cursors.Hand;
            this.linkCorners.Font = new Font("Microsoft YaHei UI", 9F);
            this.linkCorners.ForeColor = Color.FromArgb(238, 238, 238);
            this.linkCorners.Margin = new Padding(3, 8, 3, 3);
            this.linkCorners.Name = "linkCorners";
            this.linkCorners.TabIndex = 6;
            this.linkCorners.Text = "全部边角圆形";
            this.tips.SetToolTip(this.linkCorners, "勾选后，改动任一个角，其余三个角增加相同的圆角程度");
            // 
            // apply
            // 
            this.apply.Anchor = AnchorStyles.Right;
            this.layout.SetColumnSpan(this.apply, 2);
            this.apply.Margin = new Padding(3, 8, 3, 3);
            this.apply.Name = "apply";
            this.apply.Size = new Size(72, 28);
            this.apply.TabIndex = 7;
            this.apply.Text = "应用";
            // 
            // status
            // 
            this.status.AutoSize = true;
            this.status.BackColor = Color.Transparent;
            this.layout.SetColumnSpan(this.status, 2);
            this.status.Font = new Font("Microsoft YaHei UI", 9F);
            this.status.ForeColor = Color.FromArgb(239, 166, 181);
            this.status.Margin = new Padding(3, 6, 3, 3);
            this.status.MaximumSize = new Size(300, 0);
            this.status.Name = "status";
            this.status.TabIndex = 8;
            this.status.Visible = false;
            // 
            // RectangleCornersControl
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this.layout);
            this.Font = new Font("Microsoft YaHei UI", 9F);
            this.Name = "RectangleCornersControl";
            this.Size = new Size(320, 280);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
    }
}
