namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class OperatorOutputSelector
    {
        #region 字段与属性

        /// <summary>主布局。</summary>
        private System.Windows.Forms.TableLayoutPanel layout;

        /// <summary>输出名称标题。</summary>
        private System.Windows.Forms.Label nameLabel;

        /// <summary>输出名称。</summary>
        private System.Windows.Forms.TextBox nameBox;

        /// <summary>来源标题。</summary>
        private System.Windows.Forms.Label sourceLabel;

        /// <summary>来源端口。</summary>
        private System.Windows.Forms.ComboBox sourceBox;

        /// <summary>已配置输出。</summary>
        private System.Windows.Forms.ListBox outputList;

        /// <summary>状态提示。</summary>
        private System.Windows.Forms.Label statusLabel;

        /// <summary>操作区。</summary>
        private System.Windows.Forms.FlowLayoutPanel buttons;

        /// <summary>应用。</summary>
        private System.Windows.Forms.Button applyButton;

        /// <summary>删除。</summary>
        private System.Windows.Forms.Button removeButton;

        /// <summary>关闭。</summary>
        private System.Windows.Forms.Button closeButton;

        #endregion

        #region 组件设计器生成的代码

        /// <summary>静态界面布局，不加载流程数据。</summary>
        private void InitializeComponent()
        {
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.nameLabel = new System.Windows.Forms.Label();
            this.nameBox = new System.Windows.Forms.TextBox();
            this.sourceLabel = new System.Windows.Forms.Label();
            this.sourceBox = new System.Windows.Forms.ComboBox();
            this.outputList = new System.Windows.Forms.ListBox();
            this.statusLabel = new System.Windows.Forms.Label();
            this.buttons = new System.Windows.Forms.FlowLayoutPanel();
            this.applyButton = new System.Windows.Forms.Button();
            this.removeButton = new System.Windows.Forms.Button();
            this.closeButton = new System.Windows.Forms.Button();
            this.layout.SuspendLayout();
            this.buttons.SuspendLayout();
            this.SuspendLayout();
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.Padding = new System.Windows.Forms.Padding(8);
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 105F));
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.RowCount = 5;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.layout.Name = "layout";
            this.nameLabel.Name = "nameLabel";
            this.nameBox.Name = "nameBox";
            this.sourceLabel.Name = "sourceLabel";
            this.sourceBox.Name = "sourceBox";
            this.outputList.Name = "outputList";
            this.statusLabel.Name = "statusLabel";
            this.buttons.Name = "buttons";
            this.applyButton.Name = "applyButton";
            this.removeButton.Name = "removeButton";
            this.closeButton.Name = "closeButton";
            this.nameLabel.Text = "输出名称";
            this.sourceLabel.Text = "来源端口";
            this.nameLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.sourceLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.sourceBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.outputList.HorizontalScrollbar = true;
            this.statusLabel.Text = "选择输出端口并指定名称。";
            this.nameLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sourceLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.nameBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sourceBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.outputList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.applyButton.Text = "应用输出";
            this.applyButton.AutoSize = true;
            this.removeButton.Text = "删除输出";
            this.removeButton.AutoSize = true;
            this.closeButton.Text = "关闭";
            this.closeButton.AutoSize = true;
            this.applyButton.Enabled = false;
            this.removeButton.Enabled = false;
            this.buttons.Controls.Add(this.closeButton);
            this.buttons.Controls.Add(this.removeButton);
            this.buttons.Controls.Add(this.applyButton);
            this.layout.Controls.Add(this.nameLabel, 0, 0);
            this.layout.Controls.Add(this.nameBox, 1, 0);
            this.layout.Controls.Add(this.sourceLabel, 0, 1);
            this.layout.Controls.Add(this.sourceBox, 1, 1);
            this.layout.Controls.Add(this.outputList, 0, 2);
            this.layout.SetColumnSpan(this.outputList, 2);
            this.layout.Controls.Add(this.statusLabel, 0, 3);
            this.layout.SetColumnSpan(this.statusLabel, 2);
            this.layout.Controls.Add(this.buttons, 0, 4);
            this.layout.SetColumnSpan(this.buttons, 2);
            this.Controls.Add(this.layout);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(720, 440);
            this.MinimumSize = new System.Drawing.Size(550, 350);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "流程输出配置";
            this.Name = "OperatorOutputSelector";
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.nameBox.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.nameBox.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.sourceBox.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.sourceBox.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.outputList.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.outputList.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.applyButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.applyButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.removeButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.removeButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.closeButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.closeButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.buttons.ResumeLayout(false);
            this.buttons.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
