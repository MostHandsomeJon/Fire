namespace FireflyLite.Application.UI.ControlStyle
{
    partial class HorizontalScrollBar
    {
        /// <summary>
        /// 内部负责绘制滑块和两端圆点的子控件，铺满整个滚动条。
        /// </summary>
        private ScrollBarSurface surface;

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
            this.surface = new FireflyLite.Application.UI.ControlStyle.ScrollBarSurface();
            this.SuspendLayout();
            // 
            // surface
            // 
            this.surface.BackColor = System.Drawing.Color.Transparent;
            this.surface.Dock = System.Windows.Forms.DockStyle.Fill;
            this.surface.Location = new System.Drawing.Point(0, 0);
            this.surface.Name = "surface";
            this.surface.Orientation = System.Windows.Forms.ScrollOrientation.HorizontalScroll;
            this.surface.Size = new System.Drawing.Size(150, 8);
            this.surface.TabIndex = 0;
            // 
            // HorizontalScrollBar
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this.surface);
            this.Name = "HorizontalScrollBar";
            this.Size = new System.Drawing.Size(150, 8);
            this.ResumeLayout(false);

        }

        #endregion
    }
}
