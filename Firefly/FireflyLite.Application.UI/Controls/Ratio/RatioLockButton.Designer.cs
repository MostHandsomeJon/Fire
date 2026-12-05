namespace FireflyLite.Application.UI.Controls
{
    partial class RatioLockButton
    {
        private System.ComponentModel.IContainer components = null;
        private FireflyLite.Application.UI.ControlStyle.IconButton _button;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this._button = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.SuspendLayout();
            // 
            // _button
            // 
            this._button.AccessibleName = "未锁定宽高比";
            this._button.Cursor = System.Windows.Forms.Cursors.Hand;
            this._button.Dock = System.Windows.Forms.DockStyle.Fill;
            this._button.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._button.IconSize = 16;
            this._button.Location = new System.Drawing.Point(0, 0);
            this._button.MinimumSize = new System.Drawing.Size(24, 24);
            this._button.Name = "_button";
            this._button.NormalBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._button.NormalBorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this._button.Size = new System.Drawing.Size(28, 28);
            this._button.TabIndex = 0;
            this._button.Text = "";
            this._button.Click += new System.EventHandler(this.OnButtonClick);
            // 
            // RatioLockButton
            // 
            this.AccessibleName = "锁定宽高比";
            this.Controls.Add(this._button);
            this.MinimumSize = new System.Drawing.Size(24, 24);
            this.Name = "RatioLockButton";
            this.Size = new System.Drawing.Size(28, 28);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
