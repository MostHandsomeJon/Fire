namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class VisionInputBindingForm
    {
        #region 字段与属性

        /// <summary>设计器组件容器，由窗体或控件负责释放。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>目标输入端口。</summary>
        private System.Windows.Forms.ComboBox _inputBox;

        /// <summary>候选来源列表。</summary>
        private System.Windows.Forms.ListBox _sourceBox;

        /// <summary>绑定状态及错误提示。</summary>
        private System.Windows.Forms.Label _status;

        /// <summary>底部操作区。</summary>
        private System.Windows.Forms.FlowLayoutPanel buttons;

        /// <summary>提交绑定。</summary>
        private System.Windows.Forms.Button _bindButton;

        /// <summary>解除绑定。</summary>
        private System.Windows.Forms.Button _unbindButton;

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
            this._inputBox = new System.Windows.Forms.ComboBox();
            this._sourceBox = new System.Windows.Forms.ListBox();
            this._status = new System.Windows.Forms.Label();
            this.buttons = new System.Windows.Forms.FlowLayoutPanel();
            this._bindButton = new System.Windows.Forms.Button();
            this._unbindButton = new System.Windows.Forms.Button();
            this.cancel = new System.Windows.Forms.Button();
            this.buttons.SuspendLayout();
            this.SuspendLayout();
            this._inputBox.Dock = System.Windows.Forms.DockStyle.Top;
            this._inputBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._sourceBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sourceBox.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this._sourceBox.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this._sourceBox.Enabled = false;
            this._status.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._status.Height = 60;
            this._status.Text = "请选择输入端口。";
            this.buttons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttons.Height = 42;
            this._bindButton.Text = "绑定选中来源";
            this._bindButton.AutoSize = true;
            this._bindButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._bindButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this._bindButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this._bindButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this._unbindButton.Text = "解除绑定";
            this._unbindButton.AutoSize = true;
            this._unbindButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._unbindButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this._unbindButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this._unbindButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.cancel.Text = "取消";
            this.cancel.AutoSize = true;
            this.cancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cancel.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.cancel.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.cancel.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this._bindButton.Enabled = false;
            this._unbindButton.Enabled = false;
            this.cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.buttons.Controls.Add(this._bindButton);
            this.buttons.Controls.Add(this._unbindButton);
            this.buttons.Controls.Add(this.cancel);
            this.Controls.Add(this._sourceBox);
            this.Controls.Add(this._status);
            this.Controls.Add(this.buttons);
            this.Controls.Add(this._inputBox);
            this.CancelButton = this.cancel;
            this.Text = "输入数据绑定";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.ClientSize = new System.Drawing.Size(584, 371);
            this.MinimumSize = new System.Drawing.Size(480, 330);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "VisionInputBindingForm";
            this.buttons.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
