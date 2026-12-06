namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class OperatorEditorForm
    {
        #region 字段与属性

        /// <summary>设计器组件容器。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>窗体主布局。</summary>
        private System.Windows.Forms.TableLayoutPanel layout;

        /// <summary>算子名称及类型。</summary>
        private System.Windows.Forms.Label titleLabel;

        /// <summary>输入输出契约。</summary>
        private System.Windows.Forms.TextBox contractBox;

        /// <summary>预览区未接入提示。</summary>
        private System.Windows.Forms.Label previewLabel;

        /// <summary>动态参数编辑区。</summary>
        private FireflyLite.Application.UI.Controls.VisionFlow.ParameterEditorControl parameterEditor;

        /// <summary>草稿及校验状态。</summary>
        private System.Windows.Forms.Label statusLabel;

        /// <summary>底部操作区。</summary>
        private System.Windows.Forms.FlowLayoutPanel buttons;

        /// <summary>恢复默认按钮。</summary>
        private System.Windows.Forms.Button defaultButton;

        /// <summary>取消修改按钮。</summary>
        private System.Windows.Forms.Button revertButton;

        /// <summary>应用参数按钮。</summary>
        private System.Windows.Forms.Button applyButton;

        /// <summary>关闭按钮。</summary>
        private System.Windows.Forms.Button closeButton;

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
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.titleLabel = new System.Windows.Forms.Label();
            this.contractBox = new System.Windows.Forms.TextBox();
            this.previewLabel = new System.Windows.Forms.Label();
            this.parameterEditor = new FireflyLite.Application.UI.Controls.VisionFlow.ParameterEditorControl();
            this.statusLabel = new System.Windows.Forms.Label();
            this.buttons = new System.Windows.Forms.FlowLayoutPanel();
            this.defaultButton = new System.Windows.Forms.Button();
            this.revertButton = new System.Windows.Forms.Button();
            this.applyButton = new System.Windows.Forms.Button();
            this.closeButton = new System.Windows.Forms.Button();
            this.layout.SuspendLayout();
            this.buttons.SuspendLayout();
            this.SuspendLayout();
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.Padding = new System.Windows.Forms.Padding(8);
            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 52F));
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 48F));
            this.layout.RowCount = 5;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 54F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.layout.Name = "layout";
            this.titleLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.titleLabel.Text = "算子配置";
            this.titleLabel.Name = "titleLabel";
            this.contractBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contractBox.Multiline = true;
            this.contractBox.ReadOnly = true;
            this.contractBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.contractBox.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.contractBox.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.contractBox.Name = "contractBox";
            this.previewLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.previewLabel.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.previewLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.previewLabel.Text = "2D / 3D 预览区\r\n当前阶段尚未接入结果显示";
            this.previewLabel.Name = "previewLabel";
            this.parameterEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.parameterEditor.Name = "parameterEditor";
            this.statusLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusLabel.AutoEllipsis = true;
            this.statusLabel.Text = "尚未绑定算子。";
            this.statusLabel.Name = "statusLabel";
            this.buttons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.buttons.WrapContents = false;
            this.buttons.Name = "buttons";
            this.defaultButton.Name = "defaultButton";
            this.defaultButton.Text = "恢复默认";
            this.defaultButton.AutoSize = true;
            this.defaultButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.defaultButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.defaultButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.revertButton.Name = "revertButton";
            this.revertButton.Text = "取消修改";
            this.revertButton.AutoSize = true;
            this.revertButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.revertButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.revertButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.applyButton.Name = "applyButton";
            this.applyButton.Text = "应用参数";
            this.applyButton.AutoSize = true;
            this.applyButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.applyButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.applyButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.closeButton.Name = "closeButton";
            this.closeButton.Text = "关闭";
            this.closeButton.AutoSize = true;
            this.closeButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.closeButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.closeButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.defaultButton.Enabled = false;
            this.revertButton.Enabled = false;
            this.applyButton.Enabled = false;
            this.buttons.Controls.Add(this.closeButton);
            this.buttons.Controls.Add(this.applyButton);
            this.buttons.Controls.Add(this.revertButton);
            this.buttons.Controls.Add(this.defaultButton);
            this.layout.Controls.Add(this.titleLabel, 0, 0);
            this.layout.SetColumnSpan(this.titleLabel, 2);
            this.layout.Controls.Add(this.contractBox, 0, 1);
            this.layout.SetColumnSpan(this.contractBox, 2);
            this.layout.Controls.Add(this.previewLabel, 0, 2);
            this.layout.Controls.Add(this.parameterEditor, 1, 2);
            this.layout.Controls.Add(this.statusLabel, 0, 3);
            this.layout.SetColumnSpan(this.statusLabel, 2);
            this.layout.Controls.Add(this.buttons, 0, 4);
            this.layout.SetColumnSpan(this.buttons, 2);
            this.Controls.Add(this.layout);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.ClientSize = new System.Drawing.Size(1000, 650);
            this.MinimumSize = new System.Drawing.Size(760, 480);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Name = "OperatorEditorForm";
            this.Text = "算子配置";
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.buttons.ResumeLayout(false);
            this.buttons.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
