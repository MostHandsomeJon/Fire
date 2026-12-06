namespace FireflyLite.Application.ProjectEditor
{
    partial class ProjectEditorForm
    {
        #region 字段与属性

        /// <summary>设计器组件容器，由窗体或控件负责释放。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>工程工具栏。</summary>
        private System.Windows.Forms.FlowLayoutPanel toolbar;

        /// <summary>视觉配置入口。</summary>
        private System.Windows.Forms.Button visionButton;

        /// <summary>离线草稿说明。</summary>
        private System.Windows.Forms.Label notice;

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
            this.toolbar = new System.Windows.Forms.FlowLayoutPanel();
            this.visionButton = new System.Windows.Forms.Button();
            this.notice = new System.Windows.Forms.Label();
            this.toolbar.SuspendLayout();
            this.SuspendLayout();
            this.toolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.toolbar.Height = 44;
            this.toolbar.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
            this.visionButton.Text = "视觉流程配置（离线）";
            this.visionButton.AutoSize = true;
            this.visionButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.visionButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.visionButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.visionButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.visionButton);
            this.notice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.notice.Padding = new System.Windows.Forms.Padding(16);
            this.notice.TextAlign = System.Drawing.ContentAlignment.TopLeft;
            this.notice.Text = "当前阶段：视觉流程离线编辑。\r\n\r\n视觉草稿仅在本工程编辑窗内保留，关闭工程编辑窗后不会保存。\r\n二维对象编辑、工程资源保存及实际视觉接口尚未接入。";
            this.Controls.Add(this.notice);
            this.Controls.Add(this.toolbar);
            this.Text = "工程编辑";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.ClientSize = new System.Drawing.Size(984, 641);
            this.MinimumSize = new System.Drawing.Size(650, 420);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "ProjectEditorForm";
            this.toolbar.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
