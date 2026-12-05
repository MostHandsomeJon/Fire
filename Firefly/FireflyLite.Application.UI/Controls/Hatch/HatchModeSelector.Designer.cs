using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    partial class HatchModeSelector
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.TableLayoutPanel _layout;
        private IconButton _modeUnidirectional;
        private IconButton _modeBidirectional;
        private IconButton _modePolyline;
        private IconButton _modeArbitraryAngle;
        private IconButton _modeContour;
        private IconButton _modeBow;
        private IconButton _modeOptimizedBow;
        private IconButton _modeBackground;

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
            this._modeUnidirectional = new IconButton();
            this._modeBidirectional = new IconButton();
            this._modePolyline = new IconButton();
            this._modeArbitraryAngle = new IconButton();
            this._modeContour = new IconButton();
            this._modeBow = new IconButton();
            this._modeOptimizedBow = new IconButton();
            this._modeBackground = new IconButton();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.ColumnCount = 4;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this._layout.Controls.Add(this._modeUnidirectional, 0, 0);
            this._layout.Controls.Add(this._modeBidirectional, 1, 0);
            this._layout.Controls.Add(this._modePolyline, 2, 0);
            this._layout.Controls.Add(this._modeArbitraryAngle, 3, 0);
            this._layout.Controls.Add(this._modeContour, 0, 1);
            this._layout.Controls.Add(this._modeBow, 1, 1);
            this._layout.Controls.Add(this._modeOptimizedBow, 2, 1);
            this._layout.Controls.Add(this._modeBackground, 3, 1);
            this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Margin = new System.Windows.Forms.Padding(0);
            this._layout.Name = "_layout";
            this._layout.RowCount = 2;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._layout.Size = new System.Drawing.Size(300, 140);
            this._layout.TabIndex = 0;
            // 
            // _modeUnidirectional
            // 
            this._modeUnidirectional.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeUnidirectional.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeUnidirectional.IconLayout = IconButtonLayout.Vertical;
            this._modeUnidirectional.IconSize = 28;
            this._modeUnidirectional.IconTextGap = 4;
            this._modeUnidirectional.Margin = new System.Windows.Forms.Padding(2);
            this._modeUnidirectional.Name = "_modeUnidirectional";
            this._modeUnidirectional.TabIndex = 0;
            this._modeUnidirectional.Text = "单向";
            this._modeUnidirectional.Variant = IconButtonVariant.Accent;
            // 
            // _modeBidirectional
            // 
            this._modeBidirectional.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeBidirectional.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeBidirectional.IconLayout = IconButtonLayout.Vertical;
            this._modeBidirectional.IconSize = 28;
            this._modeBidirectional.IconTextGap = 4;
            this._modeBidirectional.Margin = new System.Windows.Forms.Padding(2);
            this._modeBidirectional.Name = "_modeBidirectional";
            this._modeBidirectional.TabIndex = 1;
            this._modeBidirectional.Text = "双向";
            this._modeBidirectional.Variant = IconButtonVariant.Secondary;
            // 
            // _modePolyline
            // 
            this._modePolyline.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modePolyline.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modePolyline.IconLayout = IconButtonLayout.Vertical;
            this._modePolyline.IconSize = 28;
            this._modePolyline.IconTextGap = 4;
            this._modePolyline.Margin = new System.Windows.Forms.Padding(2);
            this._modePolyline.Name = "_modePolyline";
            this._modePolyline.TabIndex = 2;
            this._modePolyline.Text = "折线";
            this._modePolyline.Variant = IconButtonVariant.Secondary;
            // 
            // _modeArbitraryAngle
            // 
            this._modeArbitraryAngle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeArbitraryAngle.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeArbitraryAngle.IconLayout = IconButtonLayout.Vertical;
            this._modeArbitraryAngle.IconSize = 28;
            this._modeArbitraryAngle.IconTextGap = 4;
            this._modeArbitraryAngle.Margin = new System.Windows.Forms.Padding(2);
            this._modeArbitraryAngle.Name = "_modeArbitraryAngle";
            this._modeArbitraryAngle.TabIndex = 3;
            this._modeArbitraryAngle.Text = "任意角度";
            this._modeArbitraryAngle.Variant = IconButtonVariant.Secondary;
            // 
            // _modeContour
            // 
            this._modeContour.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeContour.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeContour.IconLayout = IconButtonLayout.Vertical;
            this._modeContour.IconSize = 28;
            this._modeContour.IconTextGap = 4;
            this._modeContour.Margin = new System.Windows.Forms.Padding(2);
            this._modeContour.Name = "_modeContour";
            this._modeContour.TabIndex = 4;
            this._modeContour.Text = "回形";
            this._modeContour.Variant = IconButtonVariant.Secondary;
            // 
            // _modeBow
            // 
            this._modeBow.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeBow.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeBow.IconLayout = IconButtonLayout.Vertical;
            this._modeBow.IconSize = 28;
            this._modeBow.IconTextGap = 4;
            this._modeBow.Margin = new System.Windows.Forms.Padding(2);
            this._modeBow.Name = "_modeBow";
            this._modeBow.TabIndex = 5;
            this._modeBow.Text = "弓形";
            this._modeBow.Variant = IconButtonVariant.Secondary;
            // 
            // _modeOptimizedBow
            // 
            this._modeOptimizedBow.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeOptimizedBow.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeOptimizedBow.IconLayout = IconButtonLayout.Vertical;
            this._modeOptimizedBow.IconSize = 28;
            this._modeOptimizedBow.IconTextGap = 4;
            this._modeOptimizedBow.Margin = new System.Windows.Forms.Padding(2);
            this._modeOptimizedBow.Name = "_modeOptimizedBow";
            this._modeOptimizedBow.TabIndex = 6;
            this._modeOptimizedBow.Text = "优化弓形";
            this._modeOptimizedBow.Variant = IconButtonVariant.Secondary;
            // 
            // _modeBackground
            // 
            this._modeBackground.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeBackground.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeBackground.IconLayout = IconButtonLayout.Vertical;
            this._modeBackground.IconSize = 28;
            this._modeBackground.IconTextGap = 4;
            this._modeBackground.Margin = new System.Windows.Forms.Padding(2);
            this._modeBackground.Name = "_modeBackground";
            this._modeBackground.TabIndex = 7;
            this._modeBackground.Text = "背景填充";
            this._modeBackground.Variant = IconButtonVariant.Secondary;
            // 
            // HatchModeSelector
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this._layout);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Name = "HatchModeSelector";
            this.Size = new System.Drawing.Size(300, 140);
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
