using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls.ProjectionWrap
{
    partial class ProjectionModeSelector
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.TableLayoutPanel _layout;
        private IconButton _modeProjection;
        private IconButton _modeWrap;
        private IconButton _modeWrapXY;
        private IconButton _modeCylinder;
        private IconButton _modeSphere;
        private IconButton _modeRevolution;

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
            this._modeProjection = new IconButton();
            this._modeWrap = new IconButton();
            this._modeWrapXY = new IconButton();
            this._modeCylinder = new IconButton();
            this._modeSphere = new IconButton();
            this._modeRevolution = new IconButton();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.ColumnCount = 3;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this._layout.Controls.Add(this._modeProjection, 0, 0);
            this._layout.Controls.Add(this._modeWrap, 1, 0);
            this._layout.Controls.Add(this._modeWrapXY, 2, 0);
            this._layout.Controls.Add(this._modeCylinder, 0, 1);
            this._layout.Controls.Add(this._modeSphere, 1, 1);
            this._layout.Controls.Add(this._modeRevolution, 2, 1);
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
            // _modeProjection
            // 
            this._modeProjection.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeProjection.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeProjection.IconLayout = IconButtonLayout.Vertical;
            this._modeProjection.IconSize = 28;
            this._modeProjection.IconTextGap = 4;
            this._modeProjection.Margin = new System.Windows.Forms.Padding(2);
            this._modeProjection.Name = "_modeProjection";
            this._modeProjection.TabIndex = 0;
            this._modeProjection.Text = "投影";
            this._modeProjection.Variant = IconButtonVariant.Accent;
            // 
            // _modeWrap
            // 
            this._modeWrap.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeWrap.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeWrap.IconLayout = IconButtonLayout.Vertical;
            this._modeWrap.IconSize = 28;
            this._modeWrap.IconTextGap = 4;
            this._modeWrap.Margin = new System.Windows.Forms.Padding(2);
            this._modeWrap.Name = "_modeWrap";
            this._modeWrap.TabIndex = 1;
            this._modeWrap.Text = "包裹";
            this._modeWrap.Variant = IconButtonVariant.Secondary;
            // 
            // _modeWrapXY
            // 
            this._modeWrapXY.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeWrapXY.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeWrapXY.IconLayout = IconButtonLayout.Vertical;
            this._modeWrapXY.IconSize = 28;
            this._modeWrapXY.IconTextGap = 4;
            this._modeWrapXY.Margin = new System.Windows.Forms.Padding(2);
            this._modeWrapXY.Name = "_modeWrapXY";
            this._modeWrapXY.TabIndex = 2;
            this._modeWrapXY.Text = "包裹 XY";
            this._modeWrapXY.Variant = IconButtonVariant.Secondary;
            // 
            // _modeCylinder
            // 
            this._modeCylinder.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeCylinder.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeCylinder.IconLayout = IconButtonLayout.Vertical;
            this._modeCylinder.IconSize = 28;
            this._modeCylinder.IconTextGap = 4;
            this._modeCylinder.Margin = new System.Windows.Forms.Padding(2);
            this._modeCylinder.Name = "_modeCylinder";
            this._modeCylinder.TabIndex = 3;
            this._modeCylinder.Text = "圆柱包裹";
            this._modeCylinder.Variant = IconButtonVariant.Secondary;
            // 
            // _modeSphere
            // 
            this._modeSphere.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeSphere.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeSphere.IconLayout = IconButtonLayout.Vertical;
            this._modeSphere.IconSize = 28;
            this._modeSphere.IconTextGap = 4;
            this._modeSphere.Margin = new System.Windows.Forms.Padding(2);
            this._modeSphere.Name = "_modeSphere";
            this._modeSphere.TabIndex = 4;
            this._modeSphere.Text = "球面包裹";
            this._modeSphere.Variant = IconButtonVariant.Secondary;
            // 
            // _modeRevolution
            // 
            this._modeRevolution.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeRevolution.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeRevolution.IconLayout = IconButtonLayout.Vertical;
            this._modeRevolution.IconSize = 28;
            this._modeRevolution.IconTextGap = 4;
            this._modeRevolution.Margin = new System.Windows.Forms.Padding(2);
            this._modeRevolution.Name = "_modeRevolution";
            this._modeRevolution.TabIndex = 5;
            this._modeRevolution.Text = "旋转体包裹";
            this._modeRevolution.Variant = IconButtonVariant.Secondary;
            // 
            // ProjectionModeSelector
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._layout);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Name = "ProjectionModeSelector";
            this.Size = new System.Drawing.Size(300, 140);
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
