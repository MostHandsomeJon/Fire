namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class VisionExecutionForm
    {
        #region 字段与属性

        /// <summary>主布局。</summary>
        private System.Windows.Forms.TableLayoutPanel layout;
        /// <summary>离线示例操作栏。</summary>
        private System.Windows.Forms.FlowLayoutPanel buttons;
        /// <summary>运行独立示例。</summary>
        private System.Windows.Forms.Button runButton;
        /// <summary>请求取消。</summary>
        private System.Windows.Forms.Button cancelButton;
        /// <summary>节点诊断表。</summary>
        private System.Windows.Forms.ListView results;
        /// <summary>命名输出展示。</summary>
        private System.Windows.Forms.TextBox outputBox;
        /// <summary>当前运行状态。</summary>
        private System.Windows.Forms.Label statusLabel;
        /// <summary>节点名称列。</summary>
        private System.Windows.Forms.ColumnHeader nameColumn;
        /// <summary>运行终态列。</summary>
        private System.Windows.Forms.ColumnHeader stateColumn;
        /// <summary>耗时列。</summary>
        private System.Windows.Forms.ColumnHeader timeColumn;
        /// <summary>诊断列。</summary>
        private System.Windows.Forms.ColumnHeader messageColumn;

        #endregion

        #region 组件设计器生成的代码

        /// <summary>初始化静态布局，不创建运行会话。</summary>
        private void InitializeComponent()
        {
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.buttons = new System.Windows.Forms.FlowLayoutPanel();
            this.runButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.results = new System.Windows.Forms.ListView();
            this.outputBox = new System.Windows.Forms.TextBox();
            this.statusLabel = new System.Windows.Forms.Label();
            this.nameColumn = new System.Windows.Forms.ColumnHeader();
            this.stateColumn = new System.Windows.Forms.ColumnHeader();
            this.timeColumn = new System.Windows.Forms.ColumnHeader();
            this.messageColumn = new System.Windows.Forms.ColumnHeader();
            this.layout.SuspendLayout();
            this.buttons.SuspendLayout();
            this.SuspendLayout();
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.ColumnCount = 1;
            this.layout.RowCount = 4;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 100F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.layout.Padding = new System.Windows.Forms.Padding(8);
            this.buttons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.runButton.Text = "运行独立示例";
            this.runButton.AutoSize = true;
            this.cancelButton.Text = "取消";
            this.cancelButton.AutoSize = true;
            this.cancelButton.Enabled = false;
            this.buttons.Controls.Add(this.runButton);
            this.buttons.Controls.Add(this.cancelButton);
            this.results.Dock = System.Windows.Forms.DockStyle.Fill;
            this.results.View = System.Windows.Forms.View.Details;
            this.results.FullRowSelect = true;
            this.nameColumn.Text = "节点";
            this.nameColumn.Width = 160;
            this.stateColumn.Text = "状态";
            this.stateColumn.Width = 100;
            this.timeColumn.Text = "耗时(ms)";
            this.timeColumn.Width = 100;
            this.messageColumn.Text = "诊断";
            this.messageColumn.Width = 300;
            this.results.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
                this.nameColumn, this.stateColumn, this.timeColumn, this.messageColumn });
            this.outputBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.outputBox.Multiline = true;
            this.outputBox.ReadOnly = true;
            this.outputBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.statusLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusLabel.Text = "仅运行独立标量示例，不执行当前工程。";
            this.layout.Controls.Add(this.buttons, 0, 0);
            this.layout.Controls.Add(this.results, 0, 1);
            this.layout.Controls.Add(this.outputBox, 0, 2);
            this.layout.Controls.Add(this.statusLabel, 0, 3);
            this.Controls.Add(this.layout);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(850, 500);
            this.MinimumSize = new System.Drawing.Size(620, 380);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Name = "VisionExecutionForm";
            this.Text = "离线调试 · 独立标量示例";
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.results.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.results.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.outputBox.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.outputBox.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.runButton.ForeColor = System.Drawing.Color.Black;
            this.cancelButton.ForeColor = System.Drawing.Color.Black;
            this.layout.ResumeLayout(false);
            this.buttons.ResumeLayout(false);
            this.buttons.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
