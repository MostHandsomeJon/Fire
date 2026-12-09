using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    partial class EmptyStateControl
    {
        private IContainer components;
        private TableLayoutPanel _layout;
        private BodyLabel _heading;
        private MutedLabel _detail;

        /// <summary>释放本控件独占组件，公共主题字体不在此释放。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
                components = null;
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>建立深色只读提示布局，避免占用键盘 Tab 顺序。</summary>
        private void InitializeComponent()
        {
            this.components = new Container();
            this._layout = new TableLayoutPanel();
            this._heading = new BodyLabel();
            this._detail = new MutedLabel();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._layout.Name = "_layout";
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.Padding = new Padding(12, 4, 12, 4);
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            // 上下弹性空间使提示居中，标签在窄窗口中由原生布局裁剪。
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            this._heading.Name = "_heading";
            this._heading.Dock = DockStyle.Fill;
            this._heading.Text = "暂无数据";
            // 公共标签默认自动尺寸；空状态使用既有固定布局与省略规则。
            this._heading.AutoSize = false;
            this._heading.TextAlign = ContentAlignment.MiddleCenter;
            this._heading.AutoEllipsis = true;
            this._heading.UseMnemonic = false;
            this._heading.TabStop = false;
            this._detail.Name = "_detail";
            this._detail.Dock = DockStyle.Fill;
            this._detail.Text = string.Empty;
            this._detail.AutoSize = false;
            this._detail.TextAlign = ContentAlignment.TopCenter;
            this._detail.AutoEllipsis = true;
            this._detail.UseMnemonic = false;
            this._detail.TabStop = false;
            this._layout.Controls.Add(this._heading, 0, 1);
            this._layout.Controls.Add(this._detail, 0, 2);
            this.Controls.Add(this._layout);
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.AccessibleRole = AccessibleRole.StaticText;
            this.TabStop = false;
            this.Name = "EmptyStateControl";
            this.Size = new Size(320, 180);
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
