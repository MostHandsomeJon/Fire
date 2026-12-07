using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 公共紧凑工具栏。使用原生 FlowLayoutPanel 排版及 Tab 顺序，
    /// 在单列 TableLayoutPanel 的自动高度行中按当前宽度换行，不创建业务命令。
    /// </summary>
    [ToolboxItem(true)]
    [DesignerCategory("Code")]
    public class ResponsiveToolPanel : FlowLayoutPanel
    {
        private readonly ToolTip _hints = new ToolTip();
        private bool _compactIcons;

        /// <summary>初始化可换行工具栏；外层自动高度行负责分配完整可见空间。</summary>
        public ResponsiveToolPanel()
        {
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
            FlowDirection = FlowDirection.LeftToRight;
            WrapContents = true;
            AutoScroll = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(2);
            Margin = Padding.Empty;
        }

        /// <summary>紧凑模式只隐藏有图标按钮的绘制文字，普通按钮仍显示完整说明。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(false)]
        public bool CompactIcons
        {
            get { return _compactIcons; }
            set
            {
                if (_compactIcons == value) return;
                _compactIcons = value;
                SuspendLayout();
                try
                {
                    foreach (Control child in Controls)
                        if (child is FireflyTextButton button) button.ShowIconText = !value;
                }
                finally { ResumeLayout(true); }
                if (Parent != null) Parent.PerformLayout(this, "PreferredSize");
            }
        }

        /// <summary>在当前单列父容器宽度内计算换行后的真实推荐高度。</summary>
        public override Size GetPreferredSize(Size proposedSize)
        {
            // 1、优先使用父表格已分配的有限列宽。原生自动尺寸的无界测量
            //    不能作为工具栏的一行宽度，否则下一轮布局会反复扩张。
            int width = proposedSize.Width;
            var table = Parent as TableLayoutPanel;
            if (table != null && table.ColumnCount == 1 && table.ClientSize.Width > 0)
            {
                int available = Math.Max(1, table.DisplayRectangle.Width - Margin.Horizontal);
                width = width > 0 ? Math.Min(width, available) : available;
            }
            if (width <= 0 || width == int.MaxValue)
                return base.GetPreferredSize(proposedSize);

            // 2、行高以实际子控件首选尺寸和边距为准，交还原生 FlowLayoutEngine
            //    完成定位；不手工移动控件、不改变命令或 TabIndex。
            Size measured = base.GetPreferredSize(new Size(width, 0));
            return new Size(Math.Min(width, Math.Max(1, measured.Width)), Math.Max(1, measured.Height));
        }

        /// <summary>加入按钮时记录完整操作说明，支持 Designer 后续设置文字。</summary>
        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            if (e.Control is FireflyTextButton button) button.ShowIconText = !_compactIcons;
            if (_hints == null || !(e.Control is ButtonBase)) return;
            e.Control.TextChanged += OnHintTextChanged;
            RefreshHint(e.Control);
        }

        /// <summary>移除时解除当前工具栏拥有的提示订阅。</summary>
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            if (_hints != null && e.Control is ButtonBase)
            {
                e.Control.TextChanged -= OnHintTextChanged;
                if (!Disposing && !IsDisposed) _hints.SetToolTip(e.Control, string.Empty);
            }
            base.OnControlRemoved(e);
        }

        /// <summary>同步按钮改名后的完整提示，不推断快捷键或更改辅助访问名称。</summary>
        private void OnHintTextChanged(object sender, EventArgs e)
        {
            if (sender is Control control && !IsDisposed && !Disposing) RefreshHint(control);
        }

        /// <summary>提示采用现有按钮文字，不创建额外业务状态。</summary>
        private void RefreshHint(Control control)
        {
            _hints.SetToolTip(control, control.Text ?? string.Empty);
        }

        /// <summary>查询实际提示，用于宿主检查及离线回归。</summary>
        public string GetToolHint(Control control)
        {
            return control == null ? string.Empty : _hints.GetToolTip(control);
        }

        /// <summary>先解除提示订阅并释放独占资源，再释放原生容器及其子控件。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !IsDisposed)
            {
                foreach (Control child in Controls)
                    if (child is ButtonBase) child.TextChanged -= OnHintTextChanged;
                _hints.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
