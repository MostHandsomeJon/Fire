using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class ObjectListControl
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>列表、工具区及状态区的公共显示布局。</summary>
        private TableLayoutPanel _layout;
        /// <summary>普通文档列表工具区，采用公共换行及自动高度布局。</summary>
        private ResponsiveToolPanel _tools;
        private DarkComboBox _type;
        /// <summary>复用已有公共详情列表，公共控件负责显示，原生列表负责选择。</summary>
        private DetailListView _list;
        private System.Windows.Forms.Panel _listHost;
        private EmptyStateControl _emptyState;
        private SearchBox _search;
        private ImageList _icons;
        private ColumnHeader _number;
        private ColumnHeader _name;
        private ColumnHeader _kind;
        private ColumnHeader _visible;
        private ColumnHeader _version;
        /// <summary>只读列表数量及状态说明。</summary>
        private Label _status;
        /// <summary>当前列表独占的完整状态提示，由组件容器统一释放。</summary>
        private ToolTip _statusTip;
        private SecondaryButton _add;
        private SecondaryButton _duplicate;
        private SecondaryButton _remove;
        private SecondaryButton _up;
        private SecondaryButton _down;
        private SecondaryButton _top;
        private SecondaryButton _bottom;
        private SecondaryButton _visibility;
        private SecondaryButton _clear;

        protected override void Dispose(bool disposing)
        {
            // 1、先解除状态文字监听，再释放组件容器拥有的提示资源。
            //    重复释放时不再访问已经释放的提示实例，不影响其他列表窗口。
            if (disposing)
            {
                if (_status != null) _status.TextChanged -= StatusTextChanged;
                if (_list != null)
                {
                    _list.ClientSizeChanged -= OnListClientSizeChanged;
                    _list.HandleCreated -= OnListClientSizeChanged;
                }
                if (components != null)
                {
                    components.Dispose();
                    components = null;
                }
                _statusTip = null;
            }
            if (disposing)
            {
                foreach (var icon in _ownedIcons) icon.Dispose();
                _ownedIcons.Clear();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>初始化对象列表的公共显示样式，保留原有控件及事件入口。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._layout = new TableLayoutPanel();
            this._tools = new ResponsiveToolPanel();
            this._type = new DarkComboBox();
            this._list = new DetailListView();
            this._listHost = new System.Windows.Forms.Panel();
            this._emptyState = new EmptyStateControl();
            this._search = new SearchBox();
            this._icons = new ImageList(this.components);
            this._number = new ColumnHeader();
            this._name = new ColumnHeader();
            this._kind = new ColumnHeader();
            this._visible = new ColumnHeader();
            this._version = new ColumnHeader();
            this._status = new Label();
            this._statusTip = new ToolTip(this.components);
            this._add = new SecondaryButton();
            this._duplicate = new SecondaryButton();
            this._remove = new SecondaryButton();
            this._up = new SecondaryButton();
            this._down = new SecondaryButton();
            this._top = new SecondaryButton();
            this._bottom = new SecondaryButton();
            this._visibility = new SecondaryButton();
            this._clear = new SecondaryButton();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._tools.SuspendLayout();
            // 1、外壳及工具区沿用共享背景，工具行按内容自动高度，避免原生滚动条。
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            this._layout.Controls.Add(this._tools, 0, 0);
            // 空提示与列表共享内容区；列表实例和列配置保持原样。
            this._listHost.Name = "_listHost";
            this._listHost.Dock = DockStyle.Fill;
            this._listHost.BackColor = FireflyTheme.ContentBack;
            this._listHost.Margin = Padding.Empty;
            this._emptyState.Name = "_emptyState";
            this._emptyState.Dock = DockStyle.Fill;
            this._emptyState.Heading = "暂无对象";
            this._emptyState.Detail = "请选择对象类型，再点击添加。";
            this._emptyState.Visible = false;
            this._listHost.Controls.Add(this._emptyState);
            this._listHost.Controls.Add(this._list);
            this._search.Name = "_search";
            this._search.Caption = "搜索";
            this._search.Dock = DockStyle.Fill;
            this._search.Margin = Padding.Empty;
            this._layout.Controls.Add(this._search, 0, 1);
            this._layout.Controls.Add(this._listHost, 0, 2);
            this._layout.Controls.Add(this._status, 0, 3);
            this._tools.Dock = DockStyle.Fill;
            this._tools.BackColor = FireflyTheme.ContentBack;
            this._tools.WrapContents = true;
            this._tools.AutoScroll = false;
            this._tools.AutoSize = true;
            this._tools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._tools.CompactIcons = true;
            this._tools.Controls.Add(this._type);
            // 紧凑公共选择框保留原有枚举选项及中文格式化。
            this._type.Size = new Size(116, 32);
            this._type.ItemHeight = 22;
            this._type.PlaceholderText = "对象类型";
            // 2、原生下拉框只统一公共颜色和辅助访问名称，保留选择行为。
            this._type.BackColor = FireflyTheme.PrimaryButton;
            this._type.ForeColor = FireflyTheme.Text;
            this._type.AccessibleName = "对象类型";
            this._add.Name = "_add";
            this._add.Text = "添加";
            this._add.ToolbarIcon = ButtonIconKind.Add;
            this._add.AutoSize = true;
            this._add.Margin = new Padding(2);
            this._add.FlatStyle = FlatStyle.Flat;
            this._add.BackColor = FireflyTheme.GridHeaderBack;
            this._add.ForeColor = FireflyTheme.Text;
            this._add.AccessibleName = this._add.Text;
            this._add.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._add);
            this._duplicate.Name = "_duplicate";
            this._duplicate.Text = "复制";
            this._duplicate.ToolbarIcon = ButtonIconKind.Copy;
            this._duplicate.AutoSize = true;
            this._duplicate.Margin = new Padding(2);
            this._duplicate.FlatStyle = FlatStyle.Flat;
            this._duplicate.BackColor = FireflyTheme.GridHeaderBack;
            this._duplicate.ForeColor = FireflyTheme.Text;
            this._duplicate.AccessibleName = this._duplicate.Text;
            this._duplicate.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._duplicate);
            this._remove.Name = "_remove";
            this._remove.Text = "删除";
            this._remove.ToolbarIcon = ButtonIconKind.Remove;
            this._remove.AutoSize = true;
            this._remove.Margin = new Padding(2);
            this._remove.FlatStyle = FlatStyle.Flat;
            this._remove.BackColor = FireflyTheme.GridHeaderBack;
            this._remove.ForeColor = FireflyTheme.Text;
            this._remove.AccessibleName = this._remove.Text;
            this._remove.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._remove);
            // 第一组为类型、添加、复制、删除；顺序与可见性操作从下一行开始。
            // 保留公共工具栏的窄窗自动换行及原有按钮命令。
            this._tools.SetFlowBreak(this._remove, true);
            this._up.Name = "_up";
            this._up.Text = "上移";
            this._up.ToolbarIcon = ButtonIconKind.MoveUp;
            this._up.AutoSize = true;
            this._up.Margin = new Padding(2);
            this._up.FlatStyle = FlatStyle.Flat;
            this._up.BackColor = FireflyTheme.GridHeaderBack;
            this._up.ForeColor = FireflyTheme.Text;
            this._up.AccessibleName = this._up.Text;
            this._up.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._up);
            this._down.Name = "_down";
            this._down.Text = "下移";
            this._down.ToolbarIcon = ButtonIconKind.MoveDown;
            this._down.AutoSize = true;
            this._down.Margin = new Padding(2);
            this._down.FlatStyle = FlatStyle.Flat;
            this._down.BackColor = FireflyTheme.GridHeaderBack;
            this._down.ForeColor = FireflyTheme.Text;
            this._down.AccessibleName = this._down.Text;
            this._down.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._down);
            this._top.Name = "_top";
            this._top.Text = "置顶";
            this._top.ToolbarIcon = ButtonIconKind.MoveTop;
            this._top.AutoSize = true;
            this._top.Margin = new Padding(2);
            this._top.FlatStyle = FlatStyle.Flat;
            this._top.BackColor = FireflyTheme.GridHeaderBack;
            this._top.ForeColor = FireflyTheme.Text;
            this._top.AccessibleName = this._top.Text;
            this._top.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._top);
            this._bottom.Name = "_bottom";
            this._bottom.Text = "置底";
            this._bottom.ToolbarIcon = ButtonIconKind.MoveBottom;
            this._bottom.AutoSize = true;
            this._bottom.Margin = new Padding(2);
            this._bottom.FlatStyle = FlatStyle.Flat;
            this._bottom.BackColor = FireflyTheme.GridHeaderBack;
            this._bottom.ForeColor = FireflyTheme.Text;
            this._bottom.AccessibleName = this._bottom.Text;
            this._bottom.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._bottom);
            this._visibility.Name = "_visibility";
            this._visibility.Text = "显示/隐藏";
            this._visibility.ToolbarIcon = ButtonIconKind.Visibility;
            this._visibility.AutoSize = true;
            this._visibility.Margin = new Padding(2);
            this._visibility.FlatStyle = FlatStyle.Flat;
            this._visibility.BackColor = FireflyTheme.GridHeaderBack;
            this._visibility.ForeColor = FireflyTheme.Text;
            this._visibility.AccessibleName = this._visibility.Text;
            this._visibility.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._visibility);
            this._clear.Name = "_clear";
            this._clear.Text = "取消选择";
            this._clear.ToolbarIcon = ButtonIconKind.ClearSelection;
            this._clear.AutoSize = true;
            this._clear.Margin = new Padding(2);
            this._clear.FlatStyle = FlatStyle.Flat;
            this._clear.BackColor = FireflyTheme.GridHeaderBack;
            this._clear.ForeColor = FireflyTheme.Text;
            this._clear.AccessibleName = this._clear.Text;
            this._clear.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._clear);
            this._icons.ImageSize = new Size(18,18);
            this._icons.ColorDepth = ColorDepth.Depth32Bit;
            // 3、已有 DetailListView 提供公共字体及颜色，并保留系统原生选择与表头绘制。
            //    不接管绘制事件，不改变列定义、选择逻辑或图标所有权。
            this._list.Dock = DockStyle.Fill;
            this._list.AccessibleName = "对象列表";
            // 原生列表保留整行选中及失焦后可见的选择样式。
            // 明确启用每行完整名称提示，不接管选择事件或系统绘制。
            this._list.FullRowSelect = true;
            this._list.HideSelection = false;
            this._list.ShowItemToolTips = true;
            this._list.MultiSelect = false;
            this._list.LabelEdit = false;
            this._list.Sorting = SortOrder.None;
            this._list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            this._list.SmallImageList = this._icons;
            this._number.Text = "序号";
            this._number.Width = 58;
            this._name.Text = "对象名称";
            // Designer 参考宽度；运行时名称列按可用宽度扩展，完整名称保留在原生行提示。
            this._name.Width = 125;
            this._kind.Text = "类型";
            this._kind.Width = 66;
            this._visible.Text = "状态";
            this._visible.Width = 54;
            this._version.Text = "版本";
            this._version.Width = 54;
            this._list.Columns.AddRange(new[] { this._number, this._name, this._kind, this._visible, this._version });
            this._status.Dock = DockStyle.Fill;
            // 4、状态区仅采用公共说明色，保留原有文字来源。
            this._status.ForeColor = FireflyTheme.MutedText;
            this._status.AccessibleName = "对象列表状态";
            this._status.TabStop = false;
            this._status.Text = "对象数量：0";
            // 只处理只读文字的呈现，避免长说明改变既有行高或遮挡列表。
            this._status.AutoSize = false;
            this._status.AutoEllipsis = true;
            this._status.TextAlign = ContentAlignment.MiddleLeft;
            this._status.BackColor = FireflyTheme.ContentBack;
            this._status.AccessibleRole = AccessibleRole.StaticText;
            this._status.TextChanged += StatusTextChanged;
            StatusTextChanged(this._status, System.EventArgs.Empty);
            // 5、共享字体由应用主题拥有；本面板不创建或释放共享字体。
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._layout);
            this.Name = "ObjectListControl";
            this.Size = new Size(390,500);
            this._tools.ResumeLayout(false);
            this._tools.PerformLayout();
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        /// <summary>将只读状态文字原样同步至完整提示及辅助访问说明。</summary>
        /// <param name="sender">触发变化的只读状态标签。</param>
        /// <param name="e">原生文字变化事件参数。</param>
        private void StatusTextChanged(object sender, System.EventArgs e)
        {
            // 1、只接受当前窗口的状态标签；释放期间或资源不可用时直接返回。
            if (!ReferenceEquals(sender, _status) || _status == null || _statusTip == null ||
                _status.IsDisposed || IsDisposed || Disposing) return;

            // 2、保留原始文字及换行。可见区域由系统处理省略，完整提示不参与布局。
            //    空文字同步为空，避免继续暴露上一次状态，不改变对象或选择数据。
            string message = _status.Text;
            _statusTip.SetToolTip(_status, message);
            _status.AccessibleDescription = message;
        }
    }
}
