namespace FireflyLite.Application.UI.Controls
{
    partial class SegmentChoice
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TableLayoutPanel _layout;
        private System.Windows.Forms.Button _leftButton;
        private System.Windows.Forms.Button _rightButton;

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
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._leftButton = new System.Windows.Forms.Button();
            this._rightButton = new System.Windows.Forms.Button();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._layout.Controls.Add(this._leftButton, 0, 0);
            this._layout.Controls.Add(this._rightButton, 1, 0);
            this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._layout.Location = new System.Drawing.Point(1, 1);
            this._layout.Margin = new System.Windows.Forms.Padding(0);
            this._layout.Name = "_layout";
            this._layout.RowCount = 1;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Size = new System.Drawing.Size(238, 26);
            this._layout.TabIndex = 0;
            // 
            // _leftButton
            // 
            this._leftButton.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(110)))), ((int)(((byte)(150)))));
            this._leftButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._leftButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._leftButton.FlatAppearance.BorderSize = 0;
            this._leftButton.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(110)))), ((int)(((byte)(150)))));
            this._leftButton.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(110)))), ((int)(((byte)(150)))));
            this._leftButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._leftButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._leftButton.Location = new System.Drawing.Point(0, 0);
            this._leftButton.Margin = new System.Windows.Forms.Padding(0);
            this._leftButton.Name = "_leftButton";
            this._leftButton.Size = new System.Drawing.Size(119, 26);
            this._leftButton.TabIndex = 0;
            this._leftButton.Text = "左段";
            this._leftButton.UseVisualStyleBackColor = false;
            this._leftButton.Click += new System.EventHandler(this.OnLeftClick);
            this._leftButton.KeyDown += new System.Windows.Forms.KeyEventHandler(this.OnSegmentKeyDown);
            this._leftButton.PreviewKeyDown += new System.Windows.Forms.PreviewKeyDownEventHandler(this.OnSegmentPreviewKeyDown);
            // 
            // _rightButton
            // 
            this._rightButton.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._rightButton.Cursor = System.Windows.Forms.Cursors.Hand;
            this._rightButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rightButton.FlatAppearance.BorderSize = 0;
            this._rightButton.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(110)))), ((int)(((byte)(150)))));
            this._rightButton.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(52)))), ((int)(((byte)(78)))));
            this._rightButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._rightButton.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._rightButton.Location = new System.Drawing.Point(119, 0);
            this._rightButton.Margin = new System.Windows.Forms.Padding(0);
            this._rightButton.Name = "_rightButton";
            this._rightButton.Size = new System.Drawing.Size(119, 26);
            this._rightButton.TabIndex = 1;
            this._rightButton.Text = "右段";
            this._rightButton.UseVisualStyleBackColor = false;
            this._rightButton.Click += new System.EventHandler(this.OnRightClick);
            this._rightButton.KeyDown += new System.Windows.Forms.KeyEventHandler(this.OnSegmentKeyDown);
            this._rightButton.PreviewKeyDown += new System.Windows.Forms.PreviewKeyDownEventHandler(this.OnSegmentPreviewKeyDown);
            // 
            // SegmentChoice
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(102)))), ((int)(((byte)(105)))), ((int)(((byte)(129)))));
            this.Controls.Add(this._layout);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.MinimumSize = new System.Drawing.Size(80, 28);
            this.Name = "SegmentChoice";
            this.Padding = new System.Windows.Forms.Padding(1);
            this.Size = new System.Drawing.Size(240, 28);
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
