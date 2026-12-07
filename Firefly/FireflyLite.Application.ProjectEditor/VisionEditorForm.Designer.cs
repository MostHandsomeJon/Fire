namespace FireflyLite.Application.ProjectEditor
{
    partial class VisionEditorForm
    {
        #region 字段与属性

        /// <summary>设计器组件容器，由窗体或控件负责释放。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>公共视觉编辑工作区。</summary>
        private FireflyLite.Application.UI.Controls.VisionFlow.VisionEditorControl _workspace;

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
            this._workspace = new FireflyLite.Application.UI.Controls.VisionFlow.VisionEditorControl();
            this.SuspendLayout();
            this._workspace.Dock = System.Windows.Forms.DockStyle.Fill;
            this.Controls.Add(this._workspace);
            this.Text = "视觉流程配置 · 离线临时草稿";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.ClientSize = new System.Drawing.Size(1184, 741);
            this.MinimumSize = new System.Drawing.Size(800, 500);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "VisionEditorForm";
            this.ResumeLayout(false);
        }

        #endregion
    }
}
