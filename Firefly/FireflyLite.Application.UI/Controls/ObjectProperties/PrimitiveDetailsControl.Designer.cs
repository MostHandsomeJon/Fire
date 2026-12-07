using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class PrimitiveDetailsControl
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>显示区域的布局容器，沿用公共主题背景。</summary>
        private TableLayoutPanel _layout;
        private ComboBox _mode;
        /// <summary>当前显示说明标签，保留原有文字来源。</summary>
        private Label _hint;
        /// <summary>当前显示说明的完整文字提示，由独占组件容器管理。</summary>
        private ToolTip _hintTip;
        /// <summary>普通属性表格，公共主题只负责外观。</summary>
        private DataGridView _grid;
        /// <summary>公共主操作按钮；不改变现有点击事件。</summary>
        private Button _apply;

        /// <summary>解除显示说明监听并释放当前面板拥有的组件。</summary>
        /// <param name="disposing">是否显式释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    // 1、先解除显示事件，避免释放过程中再次访问提示资源。
                    if (_hintTip != null) _hint.TextChanged -= OnHintPresentationChanged;
                    _hintTip = null;

                    // 2、容器统一释放独占提示；重复释放时容器已为空。
                    var ownedComponents = components;
                    components = null;
                    ownedComponents?.Dispose();
                }
            }
            finally
            {
                // 3、始终由基类释放普通控件树，不释放应用共享字体。
                base.Dispose(disposing);
            }
        }

        #region 组件设计器生成的代码

        /// <summary>初始化基础图形属性面板的显示布局及公共控件。</summary>
        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._mode = new ComboBox();
            this._hint = new Label();
            this._grid = new DataGridView();
            // 1、复用公共主按钮，保留原有布局及事件入口。
            this._apply = new PrimaryButton();
            ((System.ComponentModel.ISupportInitialize)(this._grid)).BeginInit();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            // 2、布局容器沿用共享背景，不改变行列尺寸及子控件顺序。
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.Padding = new Padding(6);
            this._layout.Controls.Add(this._mode, 0, 0);
            this._layout.Controls.Add(this._hint, 0, 1);
            this._layout.Controls.Add(this._grid, 0, 2);
            this._layout.Controls.Add(this._apply, 0, 3);
            this._mode.Dock = DockStyle.Fill;
            this._mode.DropDownStyle = ComboBoxStyle.DropDownList;
            this._mode.Name = "_mode";
            // 3、仅统一原生下拉框和说明标签的显示色，保留选项与原有选择行为。
            this._mode.BackColor = FireflyTheme.PrimaryButton;
            this._mode.ForeColor = FireflyTheme.Text;
            this._mode.AccessibleName = "图形属性模式";
            // 说明区域始终作为只读文字呈现，与下方可编辑表格区分。
            // 保持原有行高及文字来源，不增加额外的业务状态。
            this._hint.Dock = DockStyle.Fill;
            this._hint.AutoSize = false;
            this._hint.TextAlign = ContentAlignment.MiddleLeft;
            this._hint.BackColor = FireflyTheme.ContentBack;
            this._hint.ForeColor = FireflyTheme.MutedText;
            this._hint.AccessibleName = "图形属性说明";
            this._hint.TabStop = false;
            this._grid.Dock = DockStyle.Fill;
            this._grid.Name = "_grid";
            // 4、统一表格外观，保持原有列宽策略、行操作限制和数据规则。
            this._grid.BackgroundColor = FireflyTheme.ContentBack;
            this._grid.EnableHeadersVisualStyles = false;
            this._grid.GridColor = FireflyTheme.GridLine;
            this._grid.AccessibleName = "图形属性表格";
            // 显式保留原生表格双向滚动配置；列宽不随宿主宽度被强制重分配。
            // 仅设置显示属性，不修改现有列定义、单元格内容及行操作规则。
            this._grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            this._grid.ScrollBars = ScrollBars.Both;
            this._grid.RowHeadersWidth = 36;
            this._grid.AllowUserToOrderColumns = false;
            this._grid.AllowUserToAddRows = false;
            this._grid.AllowUserToDeleteRows = false;
            this._grid.DefaultCellStyle.BackColor = FireflyTheme.ContentBack;
            this._grid.DefaultCellStyle.ForeColor = FireflyTheme.Text;
            this._grid.DefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            this._grid.DefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            this._grid.AlternatingRowsDefaultCellStyle.BackColor = FireflyTheme.GridRowAlt;
            this._grid.ColumnHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            this._grid.ColumnHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            this._grid.RowHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            this._grid.RowHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            // 表头选中时仍采用公共主题，避免系统默认高亮色与深色背景冲突。
            this._grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            this._grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            this._grid.RowHeadersDefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            this._grid.RowHeadersDefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            this._apply.Dock = DockStyle.Fill;
            this._apply.Name = "_apply";
            this._apply.Text = "应用";
            this._apply.AccessibleName = this._apply.Text;
            // 5、共享字体由应用统一拥有，不创建局部字体或独立主题。
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._layout);
            this.Name = "PrimitiveDetailsControl";
            this.Size = new Size(420, 340);
            ((System.ComponentModel.ISupportInitialize)(this._grid)).EndInit();
            // 所有显示控件就绪后，连接已有说明文字的完整提示。
            InitializeHintPresentation();
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        /// <summary>初始化已有说明标签的完整提示，不改变说明文字来源。</summary>
        private void InitializeHintPresentation()
        {
            // 1、当前面板独占一个提示组件，避免每次文字变化重新分配。
            if (components == null) components = new System.ComponentModel.Container();
            _hintTip = new ToolTip(components);

            // 2、说明区域保留原有高度；长内容通过悬停及辅助访问查看。
            _hint.AutoEllipsis = true;
            _hint.TextChanged += OnHintPresentationChanged;
            OnHintPresentationChanged(this, System.EventArgs.Empty);
        }

        /// <summary>同步当前说明原文，空字符串同时清除旧提示。</summary>
        /// <param name="sender">触发显示文字变化的控件。</param>
        /// <param name="e">文字变化事件参数。</param>
        private void OnHintPresentationChanged(object sender, System.EventArgs e)
        {
            // 1、关闭面板后不再操作提示组件。
            if (_hintTip == null || IsDisposed || Disposing) return;

            // 2、仅复制现有文字，不执行属性判断、数据处理或提交。
            _hintTip.SetToolTip(_hint, _hint.Text);
            _hint.AccessibleDescription = _hint.Text;
        }
    }
}
