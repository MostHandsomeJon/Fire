using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    partial class SearchBox
    {
        private IContainer components;
        private TableLayoutPanel _layout;
        private MutedLabel _caption;
        private InputTextBox _input;
        private SecondaryButton _clear;

        /// <summary>释放本控件独占组件，由父控件释放子控件。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
                components = null;
            }
            base.Dispose(disposing);
        }

        /// <summary>声明可视化设计器布局，复用公共输入框和按钮。</summary>
        private void InitializeComponent()
        {
            this.components = new Container();
            this._layout = new TableLayoutPanel();
            this._caption = new MutedLabel();
            this._input = new InputTextBox();
            this._clear = new SecondaryButton();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._layout.Name = "_layout";
            this._layout.Dock = DockStyle.Fill;
            this._layout.ColumnCount = 3;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this._layout.RowCount = 1;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._caption.Name = "_caption";
            this._caption.Text = "搜索";
            this._caption.AutoSize = true;
            this._caption.Anchor = AnchorStyles.Left;
            // 搜索说明是普通文字，不将 & 解释为键盘助记符。
            this._caption.UseMnemonic = false;
            this._caption.TabStop = false;
            this._input.Name = "_input";
            this._input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            this._input.AccessibleName = "搜索";
            this._input.TabIndex = 0;
            this._clear.Name = "_clear";
            this._clear.Text = "清除搜索";
            this._clear.AccessibleName = "清除搜索";
            this._clear.ToolbarIcon = ButtonIconKind.ClearSelection;
            this._clear.ShowIconText = false;
            this._clear.AutoSize = true;
            this._clear.Anchor = AnchorStyles.Right;
            this._clear.TabIndex = 1;
            this._layout.Controls.Add(this._caption, 0, 0);
            this._layout.Controls.Add(this._input, 1, 0);
            this._layout.Controls.Add(this._clear, 2, 0);
            this.Controls.Add(this._layout);
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Name = "SearchBox";
            this.Size = new Size(300, 38);
            this.TabStop = false;
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
