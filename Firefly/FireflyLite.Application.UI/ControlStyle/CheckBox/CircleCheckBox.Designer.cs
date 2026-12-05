namespace FireflyLite.Application.UI.ControlStyle
{
    partial class CircleCheckBox
    {
        private CircleCheckGlyph glyph;
        private System.Windows.Forms.Label caption;
        private System.Windows.Forms.TableLayoutPanel layout;

        private void InitializeComponent()
        {
            this.glyph = new CircleCheckGlyph();
            this.caption = new System.Windows.Forms.Label();
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.layout.SuspendLayout();
            this.SuspendLayout();
            this.layout.AutoSize = true;
            this.layout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.layout.RowCount = 1;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.Controls.Add(this.glyph, 0, 0);
            this.layout.Controls.Add(this.caption, 1, 0);
            this.glyph.Name = "glyph";
            this.glyph.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.glyph.Margin = new System.Windows.Forms.Padding(2);
            this.glyph.BackColor = System.Drawing.Color.Transparent;
            this.glyph.TabIndex = 0;
            this.caption.Name = "caption";
            this.caption.AutoSize = true;
            this.caption.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.caption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.caption.Margin = new System.Windows.Forms.Padding(3, 0, 2, 0);
            this.layout.Name = "layout";
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Inherit;
            this.AutoSize = true;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowOnly;
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Controls.Add(this.layout);
            this.Name = "CircleCheckBox";
            this.Text = "选项";
            this.TabStop = false;
            this.Size = new System.Drawing.Size(120, 32);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
