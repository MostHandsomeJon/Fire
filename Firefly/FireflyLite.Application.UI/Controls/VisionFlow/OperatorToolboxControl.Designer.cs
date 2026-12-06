namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class OperatorToolboxControl
    {
        #region 字段与属性

        /// <summary>设计器组件容器，由窗体或控件负责释放。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>算子搜索框。</summary>
        private System.Windows.Forms.TextBox searchBox;

        /// <summary>算子分类树。</summary>
        private System.Windows.Forms.TreeView tree;

        #endregion

        /// <summary>释放设计器创建的非可视组件；子控件由基类释放。</summary>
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

        /// <summary>初始化静态界面布局；不读取工程、注册器或运行数据。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.searchBox = new System.Windows.Forms.TextBox();
            this.tree = new System.Windows.Forms.TreeView();
            this.SuspendLayout();
            this.searchBox.Dock = System.Windows.Forms.DockStyle.Top;
            this.searchBox.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.searchBox.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.searchBox.Name = "searchBox";
            this.tree.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tree.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.tree.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.tree.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.tree.HideSelection = false;
            this.tree.Name = "tree";
            this.Controls.Add(this.tree);
            this.Controls.Add(this.searchBox);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.Size = new System.Drawing.Size(205, 500);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "OperatorToolboxControl";
            this.ResumeLayout(false);
        }

        #endregion
    }
}
