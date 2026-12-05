namespace FireflyLite.Application.UI.ControlStyle
{
    partial class VerticalScrollBar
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
            ((System.ComponentModel.ISupportInitialize)(this.surface)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this)).BeginInit();
            this.SuspendLayout();
            // 
            // surface
            // 
            this.surface.BackColor = System.Drawing.Color.Transparent;
            this.surface.Dock = System.Windows.Forms.DockStyle.Fill;
            this.surface.Location = new System.Drawing.Point(0, 0);
            this.surface.Name = "surface";
            this.surface.Orientation = System.Windows.Forms.ScrollOrientation.VerticalScroll;
            this.surface.Size = new System.Drawing.Size(11, 150);
            this.surface.TabIndex = 0;
            this.surface.TabStop = false;
            this.surface.ThumbColor = System.Drawing.Color.FromArgb(((int)(((byte)(96)))), ((int)(((byte)(100)))), ((int)(((byte)(130)))));
            this.surface.ThumbHoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            // 
            // VerticalScrollBar
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this.surface);
            this.Name = "VerticalScrollBar";
            this.Size = new System.Drawing.Size(11, 150);
            ((System.ComponentModel.ISupportInitialize)(this.surface)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
    }
}
