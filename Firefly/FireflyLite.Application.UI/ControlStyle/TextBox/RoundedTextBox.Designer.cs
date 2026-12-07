namespace FireflyLite.Application.UI.ControlStyle
{
    partial class RoundedTextBox
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            // 设计时内部输入框未挂载到控件树，必须显式释放；运行时由父控件释放。
            if (disposing && _box != null && _box.Parent == null && !_box.IsDisposed)
                _box.Dispose();
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>
        /// 设计器生成的外观设置。默认尺寸与主题色，可在属性窗口继续改。
        /// </summary>
        private void InitializeComponent()
        {
            this.SuspendLayout();
            //
            // RoundedTextBox
            //
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(26)))), ((int)(((byte)(46)))));
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Name = "RoundedTextBox";
            this.Size = new System.Drawing.Size(160, 32);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
