namespace FireflyLite.Application.UI.ControlStyle
{
    partial class FlatCheckBox
    {
        /// <summary>
        /// 内部负责绘制方框和文字的子控件，铺满整个复选框。
        /// </summary>
        private FlatCheckSurface surface;

        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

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
        /// 设计器生成的外观设置。只包含属性赋值，请在设计器的属性窗口中调整。
        /// </summary>
        private void InitializeComponent()
        {
            this.surface = new FireflyLite.Application.UI.ControlStyle.FlatCheckSurface();
            this.SuspendLayout();
            // 
            // surface
            // 
            this.surface.Dock = System.Windows.Forms.DockStyle.Fill;
            this.surface.Location = new System.Drawing.Point(0, 0);
            this.surface.Name = "surface";
            this.surface.Size = new System.Drawing.Size(104, 24);
            this.surface.TabIndex = 0;
            // 
            // FlatCheckBox
            // 
            this.AutoSize = false;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this.surface);
            this.Cursor = System.Windows.Forms.Cursors.Hand;
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.Name = "FlatCheckBox";
            this.Size = new System.Drawing.Size(104, 24);
            this.Text = "启用";
            this.ResumeLayout(false);

        }

        #endregion
    }
}
