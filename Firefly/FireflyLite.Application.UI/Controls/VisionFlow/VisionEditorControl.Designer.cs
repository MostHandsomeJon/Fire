namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    partial class VisionEditorControl
    {
        #region 字段与属性

        /// <summary>设计器组件容器，由窗体或控件负责释放。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>三栏主布局。</summary>
        private System.Windows.Forms.TableLayoutPanel layout;

        /// <summary>顶部操作栏。</summary>
        private System.Windows.Forms.FlowLayoutPanel toolbar;

        /// <summary>左侧算子工具箱。</summary>
        private FireflyLite.Application.UI.Controls.VisionFlow.OperatorToolboxControl toolbox;

        /// <summary>中央自绘流程画布。</summary>
        private FireflyLite.Application.UI.Controls.VisionFlow.VisionFlowCanvas canvas;

        /// <summary>右侧只读节点详情。</summary>
        private System.Windows.Forms.TextBox details;

        /// <summary>底部状态栏。</summary>
        private System.Windows.Forms.Label status;

        /// <summary>连接节点按钮。</summary>
        private System.Windows.Forms.Button connectButton;

        /// <summary>断开执行线按钮。</summary>
        private System.Windows.Forms.Button disconnectButton;

        /// <summary>输入绑定按钮。</summary>
        private System.Windows.Forms.Button bindingButton;

        /// <summary>打开算子参数配置。</summary>
        private System.Windows.Forms.Button parameterButton;

        /// <summary>复制节点按钮。</summary>
        private System.Windows.Forms.Button copyButton;

        /// <summary>删除节点按钮。</summary>
        private System.Windows.Forms.Button deleteButton;

        /// <summary>复位视口按钮。</summary>
        private System.Windows.Forms.Button resetButton;

        /// <summary>检查流程按钮。</summary>
        private System.Windows.Forms.Button validateButton;

        /// <summary>流程输出配置入口。</summary>
        private System.Windows.Forms.Button outputButton;

        /// <summary>独立离线示例入口。</summary>
        private System.Windows.Forms.Button offlineButton;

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
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.toolbar = new System.Windows.Forms.FlowLayoutPanel();
            this.toolbox = new FireflyLite.Application.UI.Controls.VisionFlow.OperatorToolboxControl();
            this.canvas = new FireflyLite.Application.UI.Controls.VisionFlow.VisionFlowCanvas();
            this.details = new System.Windows.Forms.TextBox();
            this.status = new System.Windows.Forms.Label();
            this.connectButton = new System.Windows.Forms.Button();
            this.disconnectButton = new System.Windows.Forms.Button();
            this.bindingButton = new System.Windows.Forms.Button();
            this.parameterButton = new System.Windows.Forms.Button();
            this.copyButton = new System.Windows.Forms.Button();
            this.deleteButton = new System.Windows.Forms.Button();
            this.resetButton = new System.Windows.Forms.Button();
            this.validateButton = new System.Windows.Forms.Button();
            this.outputButton = new System.Windows.Forms.Button();
            this.offlineButton = new System.Windows.Forms.Button();
            this.layout.SuspendLayout();
            this.toolbar.SuspendLayout();
            this.SuspendLayout();
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.ColumnCount = 3;
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 205F));
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 230F));
            this.layout.RowCount = 3;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.layout.Padding = new System.Windows.Forms.Padding(4);
            this.toolbar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolbar.WrapContents = false;
            this.toolbar.AutoScroll = true;
            this.connectButton.Text = "连接节点";
            this.connectButton.AutoSize = true;
            this.connectButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.connectButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.connectButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.connectButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.connectButton);
            this.disconnectButton.Text = "断开执行线";
            this.disconnectButton.AutoSize = true;
            this.disconnectButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.disconnectButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.disconnectButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.disconnectButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.disconnectButton);
            this.bindingButton.Text = "输入绑定";
            this.bindingButton.AutoSize = true;
            this.bindingButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.bindingButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.bindingButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.bindingButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.bindingButton);
            this.parameterButton.Name = "parameterButton";
            this.parameterButton.Text = "参数配置";
            this.parameterButton.AutoSize = true;
            this.parameterButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.parameterButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.parameterButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.toolbar.Controls.Add(this.parameterButton);
            this.copyButton.Text = "复制节点";
            this.copyButton.AutoSize = true;
            this.copyButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.copyButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.copyButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.copyButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.copyButton);
            this.deleteButton.Text = "删除节点";
            this.deleteButton.AutoSize = true;
            this.deleteButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.deleteButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.deleteButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.deleteButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.deleteButton);
            this.resetButton.Text = "复位视口";
            this.resetButton.AutoSize = true;
            this.resetButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.resetButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.resetButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.resetButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.resetButton);
            this.validateButton.Text = "检查流程";
            this.validateButton.AutoSize = true;
            this.validateButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.validateButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.validateButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.validateButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(70, 74, 100);
            this.toolbar.Controls.Add(this.validateButton);
            this.outputButton.Name = "outputButton";
            this.outputButton.Text = "输出配置";
            this.outputButton.AutoSize = true;
            this.outputButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.outputButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.outputButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.toolbar.Controls.Add(this.outputButton);
            this.offlineButton.Name = "offlineButton";
            this.offlineButton.Text = "离线示例";
            this.offlineButton.AutoSize = true;
            this.offlineButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.offlineButton.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.offlineButton.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.toolbar.Controls.Add(this.offlineButton);
            this.toolbox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.canvas.Dock = System.Windows.Forms.DockStyle.Fill;
            this.details.Dock = System.Windows.Forms.DockStyle.Fill;
            this.status.Dock = System.Windows.Forms.DockStyle.Fill;
            this.details.Multiline = true;
            this.details.ReadOnly = true;
            this.details.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.details.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this.details.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.details.Text = "请选择一个节点。";
            this.status.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.status.AutoEllipsis = true;
            this.status.Text = "拖入算子；左键移动，中键平移，滚轮缩放。";
            this.layout.Controls.Add(this.toolbar, 0, 0);
            this.layout.SetColumnSpan(this.toolbar, 3);
            this.layout.Controls.Add(this.toolbox, 0, 1);
            this.layout.Controls.Add(this.canvas, 1, 1);
            this.layout.Controls.Add(this.details, 2, 1);
            this.layout.Controls.Add(this.status, 0, 2);
            this.layout.SetColumnSpan(this.status, 3);
            this.Controls.Add(this.layout);
            this.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this.ForeColor = System.Drawing.Color.FromArgb(238, 238, 238);
            this.Size = new System.Drawing.Size(1140, 650);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Name = "VisionEditorControl";
            this.toolbar.ResumeLayout(false);
            this.layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
