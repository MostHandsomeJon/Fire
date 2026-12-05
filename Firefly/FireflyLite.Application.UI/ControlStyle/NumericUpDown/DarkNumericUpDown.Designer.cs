namespace FireflyLite.Application.UI.ControlStyle
{
    partial class DarkNumericUpDown
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox _text;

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
            this._text = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            // 
            // _text
            // 
            this._text.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._text.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this._text.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._text.Location = new System.Drawing.Point(6, 6);
            this._text.Name = "_text";
            this._text.Size = new System.Drawing.Size(78, 16);
            this._text.TabIndex = 0;
            this._text.TextChanged += new System.EventHandler(this.OnTextChanged);
            this._text.KeyDown += new System.Windows.Forms.KeyEventHandler(this.OnTextKeyDown);
            this._text.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.OnTextKeyPress);
            this._text.GotFocus += new System.EventHandler(this.OnTextFocusChanged);
            this._text.LostFocus += new System.EventHandler(this.OnTextFocusChanged);
            this._text.MouseEnter += new System.EventHandler(this.OnTextMouseEnter);
            this._text.MouseLeave += new System.EventHandler(this.OnTextMouseLeave);
            this._text.MouseWheel += new System.Windows.Forms.MouseEventHandler(this.OnTextMouseWheel);
            // 
            // DarkNumericUpDown
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this.Controls.Add(this._text);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.MinimumSize = new System.Drawing.Size(64, 24);
            this.Name = "DarkNumericUpDown";
            this.Size = new System.Drawing.Size(104, 28);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion
    }
}
