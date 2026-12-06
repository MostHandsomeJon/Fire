namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class VisionDisconnectForm
    {
        #region 字段与属性

        /// <summary>设计器组件容器，由窗体或控件负责释放。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>执行线列表。</summary>
        private System.Windows.Forms.ListBox list;

        /// <summary>确认与取消区。</summary>
        private System.Windows.Forms.FlowLayoutPanel buttons;

        /// <summary>确认断开。</summary>
        private System.Windows.Forms.Button confirm;

        /// <summary>取消选择。</summary>
        private System.Windows.Forms.Button cancel;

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
            this.list = new System.Windows.Forms.ListBox();
            this.buttons = new System.Windows.Forms.FlowLayoutPanel();
            this.confirm = new System.Windows.Forms.Button();
            this.cancel = new System.Windows.Forms.Button();
            this.buttons.SuspendLayout();
            this.SuspendLayout();
            this.list.Dock = System.Windows.Forms.DockStyle.Fill;
            this.list.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.list.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.buttons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttons.Height = 42;
            this.confirm.Text = "断开";
            this.confirm.AutoSize = true;
            this.confirm.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.confirm.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.confirm.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.confirm.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.cancel.Text = "取消";
            this.cancel.AutoSize = true;
            this.cancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cancel.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.cancel.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.cancel.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.confirm.Enabled = false;
            this.confirm.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.buttons.Controls.Add(this.confirm);
            this.buttons.Controls.Add(this.cancel);
            this.Controls.Add(this.list);
            this.Controls.Add(this.buttons);
            this.AcceptButton = this.confirm;
            this.CancelButton = this.cancel;
            this.Text = "选择待断开的执行线";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.ClientSize = new System.Drawing.Size(524, 251);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "VisionDisconnectForm";
            this.buttons.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
