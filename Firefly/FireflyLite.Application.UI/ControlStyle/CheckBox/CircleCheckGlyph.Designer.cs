namespace FireflyLite.Application.UI.ControlStyle
{
    partial class CircleCheckGlyph
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private CircleCheckSymbol symbolView;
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
            this.symbolView = new CircleCheckSymbol();
            this.SuspendLayout();
            this.symbolView.Name = "symbolView";
            this.symbolView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.Controls.Add(this.symbolView);
            // 
            // CircleCheckGlyph
            // 
            this.AutoSize = false;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "CircleCheckGlyph";
            this.MinimumSize = new System.Drawing.Size(28, 28);
            this.Size = new System.Drawing.Size(28, 28);
            this.ResumeLayout(false);

        }

        #endregion
    }
}
