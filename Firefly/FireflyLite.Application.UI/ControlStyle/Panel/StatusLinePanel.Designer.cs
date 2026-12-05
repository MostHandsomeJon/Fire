namespace FireflyLite.Application.UI.ControlStyle.Panel
{
    partial class StatusLinePanel
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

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
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._primaryLabel = new System.Windows.Forms.Label();
            this._rightFlow = new System.Windows.Forms.FlowLayoutPanel();
            this._secondary2 = new System.Windows.Forms.Label();
            this._secondary1 = new System.Windows.Forms.Label();
            this._layout.SuspendLayout();
            this._rightFlow.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this._layout.Controls.Add(this._primaryLabel, 0, 0);
            this._layout.Controls.Add(this._rightFlow, 1, 0);
            this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.RowCount = 1;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Size = new System.Drawing.Size(316, 40);
            this._layout.TabIndex = 0;
            // 
            // _primaryLabel
            // 
            this._primaryLabel.AutoSize = true;
            this._primaryLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._primaryLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))), ((int)(((byte)(126)))), ((int)(((byte)(34)))));
            this._primaryLabel.Location = new System.Drawing.Point(3, 0);
            this._primaryLabel.Name = "_primaryLabel";
            this._primaryLabel.Size = new System.Drawing.Size(120, 40);
            this._primaryLabel.TabIndex = 0;
            this._primaryLabel.Text = "主状态（占位）";
            this._primaryLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _rightFlow
            // 
            this._rightFlow.Controls.Add(this._secondary2);
            this._rightFlow.Controls.Add(this._secondary1);
            this._rightFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rightFlow.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this._rightFlow.Location = new System.Drawing.Point(129, 3);
            this._rightFlow.Name = "_rightFlow";
            this._rightFlow.Size = new System.Drawing.Size(184, 34);
            this._rightFlow.TabIndex = 1;
            this._rightFlow.WrapContents = false;
            // 
            // _secondary2
            // 
            this._secondary2.AutoSize = true;
            this._secondary2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._secondary2.Location = new System.Drawing.Point(136, 0);
            this._secondary2.Name = "_secondary2";
            this._secondary2.Size = new System.Drawing.Size(45, 15);
            this._secondary2.TabIndex = 1;
            this._secondary2.Text = "状态2";
            // 
            // _secondary1
            // 
            this._secondary1.AutoSize = true;
            this._secondary1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._secondary1.Location = new System.Drawing.Point(85, 0);
            this._secondary1.Name = "_secondary1";
            this._secondary1.Size = new System.Drawing.Size(45, 15);
            this._secondary1.TabIndex = 0;
            this._secondary1.Text = "状态1";
            // 
            // StatusLinePanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._layout);
            this.Name = "StatusLinePanel";
            this.Size = new System.Drawing.Size(316, 40);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._rightFlow.ResumeLayout(false);
            this._rightFlow.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel _layout;
        private System.Windows.Forms.Label _primaryLabel;
        private System.Windows.Forms.FlowLayoutPanel _rightFlow;
        private System.Windows.Forms.Label _secondary1;
        private System.Windows.Forms.Label _secondary2;
    }
}
