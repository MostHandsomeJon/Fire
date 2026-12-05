using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Forms
{
    partial class FireflyForm
    {
        /// <summary>
        /// 设计器所需容器。
        /// </summary>
        private IContainer components = null;

        /// <summary>
        /// 标题栏。设计器里可改高度、颜色；标题文字改窗体的 Text。
        /// </summary>
        protected Panel titleBar;

        /// <summary>
        /// 标题栏右侧按钮区。不用 FlowLayoutPanel，避免它把按钮尺寸改回去。
        /// </summary>
        protected Panel titleButtonHost;

        /// <summary>
        /// 语言切换按钮。
        /// </summary>
        protected TitleBarButton languageButton;

        /// <summary>
        /// 最小化按钮。
        /// </summary>
        protected TitleBarButton minButton;

        /// <summary>
        /// 最大化/还原按钮。
        /// </summary>
        protected TitleBarButton maxButton;

        /// <summary>
        /// 关闭按钮。
        /// </summary>
        protected TitleBarButton closeButton;

        /// <summary>
        /// 标题栏底部分界线。用独立 Panel，避免被按钮/状态 Label 盖住 Paint 笔画。
        /// </summary>
        protected Panel titleSeparator;

        /// <summary>
        /// 内容区。子类和设计器把页面、工具条放这里。
        /// </summary>
        protected Panel contentHost;

        /// <summary>
        /// 清理设计器资源。
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// 设计器支持所需的方法。不要用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.titleBar = new System.Windows.Forms.Panel();
            this.titleSeparator = new System.Windows.Forms.Panel();
            this.titleButtonHost = new System.Windows.Forms.Panel();
            this.closeButton = new FireflyLite.Application.UI.ControlStyle.TitleBarButton();
            this.maxButton = new FireflyLite.Application.UI.ControlStyle.TitleBarButton();
            this.minButton = new FireflyLite.Application.UI.ControlStyle.TitleBarButton();
            this.languageButton = new FireflyLite.Application.UI.ControlStyle.TitleBarButton();
            this.contentHost = new System.Windows.Forms.Panel();
            this.titleBar.SuspendLayout();
            this.titleButtonHost.SuspendLayout();
            this.SuspendLayout();
            //
            // titleBar
            //
            this.titleBar.BackColor = FireflyTheme.TitleBack;
            this.titleBar.Controls.Add(this.titleButtonHost);
            this.titleBar.Controls.Add(this.titleSeparator);
            this.titleBar.Dock = System.Windows.Forms.DockStyle.Top;
            // 默认与火星人 panelHeader 一致：高 72、标题微软雅黑 24 粗体。
            this.titleBar.Font = new System.Drawing.Font("Microsoft YaHei UI", 24F, System.Drawing.FontStyle.Bold);
            this.titleBar.Location = new System.Drawing.Point(0, 0);
            this.titleBar.Name = "titleBar";
            // 不要左侧 Padding：否则底部分界线会被裁短。标题文字缩进在 Paint 里处理。
            this.titleBar.Padding = new System.Windows.Forms.Padding(0);
            this.titleBar.Size = new System.Drawing.Size(800, 72);
            this.titleBar.TabIndex = 1;
            //
            // titleSeparator：贴在标题栏底边，横跨整宽，盖在其他子控件之上。
            //
            this.titleSeparator.BackColor = FireflyTheme.Divider;
            this.titleSeparator.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.titleSeparator.Location = new System.Drawing.Point(0, 71);
            this.titleSeparator.Name = "titleSeparator";
            this.titleSeparator.Size = new System.Drawing.Size(800, 1);
            this.titleSeparator.TabIndex = 99;
            //
            // titleButtonHost
            //
            this.titleButtonHost.BackColor = FireflyTheme.TitleBack;
            this.titleButtonHost.Controls.Add(this.languageButton);
            this.titleButtonHost.Controls.Add(this.minButton);
            this.titleButtonHost.Controls.Add(this.maxButton);
            this.titleButtonHost.Controls.Add(this.closeButton);
            this.titleButtonHost.Dock = System.Windows.Forms.DockStyle.Right;
            this.titleButtonHost.Location = new System.Drawing.Point(512, 0);
            this.titleButtonHost.Name = "titleButtonHost";
            this.titleButtonHost.Size = new System.Drawing.Size(288, 72);
            this.titleButtonHost.TabIndex = 0;
            //
            // closeButton：尺寸、字体、颜色都写在这里，设计器可改，运行时不再覆盖。
            //
            this.closeButton.BackColor = FireflyTheme.TitleButton;
            this.closeButton.CloseHoverBackColor = FireflyTheme.CloseHover;
            this.closeButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.closeButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 14F);
            this.closeButton.ForeColor = FireflyTheme.TitleText;
            this.closeButton.HoverBackColor = FireflyTheme.TitleButtonHover;
            this.closeButton.IsCloseButton = true;
            this.closeButton.Location = new System.Drawing.Point(216, 0);
            this.closeButton.Name = "closeButton";
            this.closeButton.Size = new System.Drawing.Size(72, 72);
            this.closeButton.TabIndex = 0;
            this.closeButton.Text = "×";
            //
            // maxButton
            //
            this.maxButton.BackColor = FireflyTheme.TitleButton;
            this.maxButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.maxButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 14F);
            this.maxButton.ForeColor = FireflyTheme.TitleText;
            this.maxButton.HoverBackColor = FireflyTheme.TitleButtonHover;
            this.maxButton.Location = new System.Drawing.Point(144, 0);
            this.maxButton.Name = "maxButton";
            this.maxButton.Size = new System.Drawing.Size(72, 72);
            this.maxButton.TabIndex = 1;
            this.maxButton.Text = "□";
            //
            // minButton
            //
            this.minButton.BackColor = FireflyTheme.TitleButton;
            this.minButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.minButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 14F);
            this.minButton.ForeColor = FireflyTheme.TitleText;
            this.minButton.HoverBackColor = FireflyTheme.TitleButtonHover;
            this.minButton.Location = new System.Drawing.Point(72, 0);
            this.minButton.Name = "minButton";
            this.minButton.Size = new System.Drawing.Size(72, 72);
            this.minButton.TabIndex = 2;
            this.minButton.Text = "—";
            //
            // languageButton
            //
            this.languageButton.BackColor = FireflyTheme.TitleButton;
            this.languageButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.languageButton.Font = new System.Drawing.Font("Microsoft YaHei UI", 12F);
            this.languageButton.ForeColor = FireflyTheme.TitleText;
            this.languageButton.HoverBackColor = FireflyTheme.TitleButtonHover;
            this.languageButton.Location = new System.Drawing.Point(0, 0);
            this.languageButton.Name = "languageButton";
            this.languageButton.Size = new System.Drawing.Size(72, 72);
            this.languageButton.TabIndex = 3;
            this.languageButton.Text = "EN";
            //
            // contentHost
            //
            this.contentHost.BackColor = FireflyTheme.ContentBack;
            this.contentHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contentHost.Location = new System.Drawing.Point(0, 72);
            this.contentHost.Name = "contentHost";
            this.contentHost.Size = new System.Drawing.Size(800, 408);
            this.contentHost.TabIndex = 0;
            //
            // FireflyForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = FireflyTheme.WindowBack;
            this.ClientSize = new System.Drawing.Size(800, 480);
            this.Controls.Add(this.contentHost);
            this.Controls.Add(this.titleBar);
            this.Font = FireflyTheme.UiFont;
            this.ForeColor = FireflyTheme.Text;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MinimumSize = new System.Drawing.Size(640, 480);
            this.Name = "FireflyForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Firefly";
            this.titleBar.ResumeLayout(false);
            this.titleButtonHost.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
