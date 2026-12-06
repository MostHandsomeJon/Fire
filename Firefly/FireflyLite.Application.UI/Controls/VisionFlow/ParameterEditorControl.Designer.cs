namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class ParameterEditorControl
    {
        #region 字段与属性

        /// <summary>设计器组件容器。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>参数区说明。</summary>
        private System.Windows.Forms.Label headerLabel;

        /// <summary>动态参数滚动容器。</summary>
        private System.Windows.Forms.Panel scrollPanel;

        /// <summary>运行时生成的参数行容器。</summary>
        private System.Windows.Forms.TableLayoutPanel parameterRows;

        /// <summary>无参数时的提示。</summary>
        private System.Windows.Forms.Label emptyLabel;

        #endregion

        /// <summary>释放设计器组件及子控件。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>初始化静态布局，不访问工程或运行数据。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.headerLabel = new System.Windows.Forms.Label();
            this.scrollPanel = new System.Windows.Forms.Panel();
            this.parameterRows = new System.Windows.Forms.TableLayoutPanel();
            this.emptyLabel = new System.Windows.Forms.Label();
            this.scrollPanel.SuspendLayout();
            this.SuspendLayout();
            this.headerLabel.Dock = System.Windows.Forms.DockStyle.Top;
            this.headerLabel.Height = 32;
            this.headerLabel.Text = "算子参数（数值使用小数点）";
            this.headerLabel.Name = "headerLabel";
            this.scrollPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scrollPanel.AutoScroll = true;
            this.scrollPanel.Name = "scrollPanel";
            this.parameterRows.Dock = System.Windows.Forms.DockStyle.Top;
            this.parameterRows.AutoSize = true;
            this.parameterRows.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.parameterRows.ColumnCount = 3;
            this.parameterRows.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 32F));
            this.parameterRows.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.parameterRows.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 26F));
            this.parameterRows.RowCount = 0;
            this.parameterRows.GrowStyle = System.Windows.Forms.TableLayoutPanelGrowStyle.AddRows;
            this.parameterRows.Name = "parameterRows";
            this.scrollPanel.Controls.Add(this.parameterRows);
            this.emptyLabel.Dock = System.Windows.Forms.DockStyle.Top;
            this.emptyLabel.Height = 28;
            this.emptyLabel.Text = "当前没有可编辑参数。";
            this.emptyLabel.Name = "emptyLabel";
            this.Controls.Add(this.scrollPanel);
            this.Controls.Add(this.emptyLabel);
            this.Controls.Add(this.headerLabel);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "ParameterEditorControl";
            this.Size = new System.Drawing.Size(460, 360);
            this.scrollPanel.ResumeLayout(false);
            this.scrollPanel.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
