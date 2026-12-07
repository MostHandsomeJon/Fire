using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.ControlStyle.Panel;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Forms
{
    partial class UiGalleryForm
    {
        private IContainer components;
        private TableLayoutPanel _root;
        private PageTabControl _tabs;
        private Label _status;
        private TabPage _buttonsPage;
        private FlowLayoutPanel _buttonFlow;
        private PrimaryButton _primary;
        private SecondaryButton _secondary;
        private SecondaryButton _disabled;
        private IconButton _icon;
        private SecondaryButton _enableToggle;
        private TabPage _inputPage;
        private FlowLayoutPanel _inputFlow;
        private InputTextBox _input;
        private RoundedTextBox _rounded;
        private DarkNumericUpDown _numeric;
        private DarkNumericUpDown _blank;
        private DarkComboBox _choice;
        private TabPage _listPage;
        private TableLayoutPanel _listLayout;
        private SearchBox _search;
        private DetailListView _list;
        private DataTableGrid _grid;
        private TabPage _scrollPage;
        private TableLayoutPanel _scrollLayout;
        private Panel _scrollArea;
        private Panel _scrollContent;
        private Label _scrollCaption;
        private Label _scrollEnd;
        private VerticalScrollBar _vertical;
        private HorizontalScrollBar _horizontal;
        private TabPage _toolPage;
        private TableLayoutPanel _toolLayout;
        private ResponsiveToolPanel _toolSample;
        private SecondaryButton _toolAdd;
        private SecondaryButton _toolCopy;
        private SecondaryButton _toolUndo;
        private SecondaryButton _compactToggle;
        private TabPage _statePage;
        private TableLayoutPanel _stateLayout;
        private EmptyStateControl _empty;
        private SectionPanel _section;
        private InputTextBox _draft;
        private SecondaryButton _stateToggle;

        /// <summary>释放本窗口组件，原生容器负责其子控件。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
                components = null;
            }
            base.Dispose(disposing);
        }

        /// <summary>声明分类及全部真实示例控件，保留可视化设计器结构。</summary>
        private void InitializeComponent()
        {
            this.components = new Container();
            this._root = new TableLayoutPanel();
            this._tabs = new PageTabControl();
            this._status = new Label();
            this._buttonsPage = new TabPage();
            this._buttonFlow = new FlowLayoutPanel();
            this._primary = new PrimaryButton();
            this._secondary = new SecondaryButton();
            this._disabled = new SecondaryButton();
            this._icon = new IconButton();
            this._enableToggle = new SecondaryButton();
            this._inputPage = new TabPage();
            this._inputFlow = new FlowLayoutPanel();
            this._input = new InputTextBox();
            this._rounded = new RoundedTextBox();
            this._numeric = new DarkNumericUpDown();
            this._blank = new DarkNumericUpDown();
            this._choice = new DarkComboBox();
            this._listPage = new TabPage();
            this._listLayout = new TableLayoutPanel();
            this._search = new SearchBox();
            this._list = new DetailListView();
            this._grid = new DataTableGrid();
            this._scrollPage = new TabPage();
            this._scrollLayout = new TableLayoutPanel();
            this._scrollArea = new Panel();
            this._scrollContent = new Panel();
            this._scrollCaption = new Label();
            this._scrollEnd = new Label();
            this._vertical = new VerticalScrollBar();
            this._horizontal = new HorizontalScrollBar();
            this._toolPage = new TabPage();
            this._toolLayout = new TableLayoutPanel();
            this._toolSample = new ResponsiveToolPanel();
            this._toolAdd = new SecondaryButton();
            this._toolCopy = new SecondaryButton();
            this._toolUndo = new SecondaryButton();
            this._compactToggle = new SecondaryButton();
            this._statePage = new TabPage();
            this._stateLayout = new TableLayoutPanel();
            this._empty = new EmptyStateControl();
            this._section = new SectionPanel();
            this._draft = new InputTextBox();
            this._stateToggle = new SecondaryButton();
            this.SuspendLayout();
            this.contentHost.SuspendLayout();
            this._root.SuspendLayout();
            this._tabs.SuspendLayout();
            // _root：真实公共控件及其示例外观。
            this._root.Name = "_root";
            this._root.Dock = DockStyle.Fill;
            this._root.ColumnCount = 1;
            this._root.RowCount = 2;
            this._root.BackColor = FireflyTheme.ContentBack;
            // _tabs：真实公共控件及其示例外观。
            this._tabs.Name = "_tabs";
            this._tabs.Dock = DockStyle.Fill;
            this._tabs.ItemSize = new Size(112, 30);
            // _status：真实公共控件及其示例外观。
            this._status.Name = "_status";
            this._status.Dock = DockStyle.Fill;
            this._status.TextAlign = ContentAlignment.MiddleLeft;
            this._status.ForeColor = FireflyTheme.MutedText;
            this._status.AutoEllipsis = true;
            this._status.TabStop = false;
            this._status.Text = "离线展示";
            // _buttonsPage：真实公共控件及其示例外观。
            this._buttonsPage.Name = "_buttonsPage";
            this._buttonsPage.Text = "按钮";
            this._buttonsPage.BackColor = FireflyTheme.ContentBack;
            this._buttonsPage.UseVisualStyleBackColor = false;
            this._buttonsPage.Padding = new Padding(12);
            // _buttonFlow：真实公共控件及其示例外观。
            this._buttonFlow.Name = "_buttonFlow";
            this._buttonFlow.Dock = DockStyle.Fill;
            this._buttonFlow.FlowDirection = FlowDirection.LeftToRight;
            this._buttonFlow.WrapContents = true;
            this._buttonFlow.BackColor = FireflyTheme.ContentBack;
            this._buttonFlow.Padding = new Padding(4);
            // _primary：真实公共控件及其示例外观。
            this._primary.Name = "_primary";
            this._primary.Text = "主按钮";
            this._primary.Size = new Size(130, 34);
            this._primary.Margin = new Padding(4);
            // _secondary：真实公共控件及其示例外观。
            this._secondary.Name = "_secondary";
            this._secondary.Text = "次按钮";
            this._secondary.Size = new Size(130, 34);
            this._secondary.Margin = new Padding(4);
            // _disabled：真实公共控件及其示例外观。
            this._disabled.Name = "_disabled";
            this._disabled.Text = "禁用示例";
            this._disabled.Size = new Size(130, 34);
            this._disabled.Margin = new Padding(4);
            this._disabled.Enabled = false;
            // _icon：真实公共控件及其示例外观。
            this._icon.Name = "_icon";
            this._icon.Text = "图标按钮";
            this._icon.Size = new Size(130, 34);
            this._icon.Margin = new Padding(4);
            this._icon.IconKind = ButtonIconKind.Copy;
            // _enableToggle：真实公共控件及其示例外观。
            this._enableToggle.Name = "_enableToggle";
            this._enableToggle.Text = "禁用示例";
            this._enableToggle.Size = new Size(130, 34);
            this._enableToggle.Margin = new Padding(4);
            // _inputPage：真实公共控件及其示例外观。
            this._inputPage.Name = "_inputPage";
            this._inputPage.Text = "输入与选择";
            this._inputPage.BackColor = FireflyTheme.ContentBack;
            this._inputPage.UseVisualStyleBackColor = false;
            this._inputPage.Padding = new Padding(12);
            // _inputFlow：真实公共控件及其示例外观。
            this._inputFlow.Name = "_inputFlow";
            this._inputFlow.Dock = DockStyle.Fill;
            this._inputFlow.FlowDirection = FlowDirection.TopDown;
            this._inputFlow.WrapContents = true;
            this._inputFlow.BackColor = FireflyTheme.ContentBack;
            this._inputFlow.Padding = new Padding(4);
            // _input：真实公共控件及其示例外观。
            this._input.Name = "_input";
            this._input.Text = "普通输入";
            this._input.Width = 260;
            this._input.AccessibleName = "普通输入";
            // _rounded：真实公共控件及其示例外观。
            this._rounded.Name = "_rounded";
            this._rounded.Text = "125.000";
            this._rounded.Suffix = "mm";
            this._rounded.Size = new Size(260, 32);
            // _numeric：真实公共控件及其示例外观。
            this._numeric.Name = "_numeric";
            this._numeric.Minimum = -100m;
            this._numeric.Maximum = 100m;
            this._numeric.Value = 12.345m;
            this._numeric.DecimalPlaces = 3;
            this._numeric.Size = new Size(260, 32);
            this._numeric.AccessibleName = "示例数值";
            // _blank：真实公共控件及其示例外观。
            this._blank.Name = "_blank";
            this._blank.Blank = true;
            this._blank.ReadOnly = true;
            this._blank.Size = new Size(260, 32);
            this._blank.AccessibleName = "空值只读";
            // _choice：真实公共控件及其示例外观。
            this._choice.Name = "_choice";
            this._choice.PlaceholderText = "选择示例";
            this._choice.Size = new Size(260, 32);
            this._choice.AccessibleName = "示例选择";
            // _listPage：真实公共控件及其示例外观。
            this._listPage.Name = "_listPage";
            this._listPage.Text = "列表与搜索";
            this._listPage.BackColor = FireflyTheme.ContentBack;
            this._listPage.UseVisualStyleBackColor = false;
            this._listPage.Padding = new Padding(12);
            // _listLayout：真实公共控件及其示例外观。
            this._listLayout.Name = "_listLayout";
            this._listLayout.Dock = DockStyle.Fill;
            this._listLayout.ColumnCount = 2;
            this._listLayout.RowCount = 2;
            this._listLayout.BackColor = FireflyTheme.ContentBack;
            // _search：真实公共控件及其示例外观。
            this._search.Name = "_search";
            this._search.Dock = DockStyle.Fill;
            this._search.Caption = "搜索示例";
            // _list：真实公共控件及其示例外观。
            this._list.Name = "_list";
            this._list.Dock = DockStyle.Fill;
            this._list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            this._list.MultiSelect = false;
            this._list.ShowItemToolTips = true;
            // _grid：真实公共控件及其示例外观。
            this._grid.Name = "_grid";
            this._grid.Dock = DockStyle.Fill;
            this._grid.AllowUserToAddRows = false;
            // _scrollPage：真实公共控件及其示例外观。
            this._scrollPage.Name = "_scrollPage";
            this._scrollPage.Text = "滚动与标签页";
            this._scrollPage.BackColor = FireflyTheme.ContentBack;
            this._scrollPage.UseVisualStyleBackColor = false;
            this._scrollPage.Padding = new Padding(12);
            // _scrollLayout：真实公共控件及其示例外观。
            this._scrollLayout.Name = "_scrollLayout";
            this._scrollLayout.Dock = DockStyle.Fill;
            this._scrollLayout.ColumnCount = 2;
            this._scrollLayout.RowCount = 2;
            this._scrollLayout.BackColor = FireflyTheme.ContentBack;
            // _scrollArea：真实公共控件及其示例外观。
            this._scrollArea.Name = "_scrollArea";
            this._scrollArea.Dock = DockStyle.Fill;
            this._scrollArea.BackColor = FireflyTheme.ContentBack;
            // _scrollContent：真实公共控件及其示例外观。
            this._scrollContent.Name = "_scrollContent";
            this._scrollContent.BackColor = FireflyTheme.GridRowAlt;
            this._scrollContent.Size = new Size(780, 620);
            this._scrollContent.MinimumSize = new Size(780, 0);
            // _scrollCaption：真实公共控件及其示例外观。
            this._scrollCaption.Name = "_scrollCaption";
            this._scrollCaption.Text = "真实双向滚动内容：拖动滑块或缩放窗口";
            this._scrollCaption.AutoSize = true;
            this._scrollCaption.Location = new Point(16, 16);
            this._scrollCaption.ForeColor = FireflyTheme.Text;
            // _scrollEnd：真实公共控件及其示例外观。
            this._scrollEnd.Name = "_scrollEnd";
            this._scrollEnd.Text = "内容右下角";
            this._scrollEnd.AutoSize = true;
            this._scrollEnd.Location = new Point(650, 580);
            this._scrollEnd.ForeColor = FireflyTheme.Text;
            // _vertical：真实公共控件及其示例外观。
            this._vertical.Name = "_vertical";
            this._vertical.Dock = DockStyle.Fill;
            this._vertical.Minimum = 0;
            this._vertical.Maximum = 100;
            this._vertical.LargeChange = 20;
            this._vertical.Value = 30;
            // _horizontal：真实公共控件及其示例外观。
            this._horizontal.Name = "_horizontal";
            this._horizontal.Dock = DockStyle.Fill;
            this._horizontal.Minimum = 0;
            this._horizontal.Maximum = 100;
            this._horizontal.LargeChange = 20;
            this._horizontal.Value = 30;
            // _toolPage：真实公共控件及其示例外观。
            this._toolPage.Name = "_toolPage";
            this._toolPage.Text = "紧凑工具栏";
            this._toolPage.BackColor = FireflyTheme.ContentBack;
            this._toolPage.UseVisualStyleBackColor = false;
            this._toolPage.Padding = new Padding(12);
            // _toolLayout：真实公共控件及其示例外观。
            this._toolLayout.Name = "_toolLayout";
            this._toolLayout.Dock = DockStyle.Fill;
            this._toolLayout.ColumnCount = 1;
            this._toolLayout.RowCount = 3;
            this._toolLayout.BackColor = FireflyTheme.ContentBack;
            // _toolSample：真实公共控件及其示例外观。
            this._toolSample.Name = "_toolSample";
            this._toolSample.Dock = DockStyle.Fill;
            this._toolSample.CompactIcons = true;
            // _toolAdd：真实公共控件及其示例外观。
            this._toolAdd.Name = "_toolAdd";
            this._toolAdd.Text = "添加";
            this._toolAdd.Size = new Size(130, 34);
            this._toolAdd.Margin = new Padding(4);
            this._toolAdd.AutoSize = true;
            this._toolAdd.ToolbarIcon = ButtonIconKind.Add;
            // _toolCopy：真实公共控件及其示例外观。
            this._toolCopy.Name = "_toolCopy";
            this._toolCopy.Text = "复制";
            this._toolCopy.Size = new Size(130, 34);
            this._toolCopy.Margin = new Padding(4);
            this._toolCopy.AutoSize = true;
            this._toolCopy.ToolbarIcon = ButtonIconKind.Copy;
            // _toolUndo：真实公共控件及其示例外观。
            this._toolUndo.Name = "_toolUndo";
            this._toolUndo.Text = "撤销";
            this._toolUndo.Size = new Size(130, 34);
            this._toolUndo.Margin = new Padding(4);
            this._toolUndo.AutoSize = true;
            this._toolUndo.ToolbarIcon = ButtonIconKind.Undo;
            // _compactToggle：真实公共控件及其示例外观。
            this._compactToggle.Name = "_compactToggle";
            this._compactToggle.Text = "切换图标文字模式";
            this._compactToggle.AutoSize = true;
            this._compactToggle.Anchor = AnchorStyles.Left;
            // _statePage：真实公共控件及其示例外观。
            this._statePage.Name = "_statePage";
            this._statePage.Text = "空状态与分组";
            this._statePage.BackColor = FireflyTheme.ContentBack;
            this._statePage.UseVisualStyleBackColor = false;
            this._statePage.Padding = new Padding(12);
            // _stateLayout：真实公共控件及其示例外观。
            this._stateLayout.Name = "_stateLayout";
            this._stateLayout.Dock = DockStyle.Fill;
            this._stateLayout.ColumnCount = 2;
            this._stateLayout.RowCount = 2;
            this._stateLayout.BackColor = FireflyTheme.ContentBack;
            // _empty：真实公共控件及其示例外观。
            this._empty.Name = "_empty";
            this._empty.Heading = "暂无数据";
            this._empty.Detail = "此处只展示公共空状态。";
            this._empty.Dock = DockStyle.Fill;
            // _section：真实公共控件及其示例外观。
            this._section.Name = "_section";
            this._section.Title = "可折叠分组";
            this._section.Collapsible = true;
            this._section.Dock = DockStyle.Top;
            this._section.Height = 180;
            this._section.ContentBackColor = FireflyTheme.GridRowAlt;
            // _draft：真实公共控件及其示例外观。
            this._draft.Name = "_draft";
            this._draft.Text = "折叠后保留此文字";
            this._draft.Dock = DockStyle.Top;
            // _stateToggle：真实公共控件及其示例外观。
            this._stateToggle.Name = "_stateToggle";
            this._stateToggle.Text = "切换空状态";
            this._stateToggle.AutoSize = true;
            this._stateToggle.Anchor = AnchorStyles.Left;
            this._tabs.TabPages.Add(this._buttonsPage);
            this._buttonsPage.Controls.Add(this._buttonFlow);
            this._buttonFlow.Controls.Add(this._primary);
            this._buttonFlow.Controls.Add(this._secondary);
            this._buttonFlow.Controls.Add(this._disabled);
            this._buttonFlow.Controls.Add(this._icon);
            this._buttonFlow.Controls.Add(this._enableToggle);
            this._tabs.TabPages.Add(this._inputPage);
            this._inputPage.Controls.Add(this._inputFlow);
            this._inputFlow.Controls.Add(this._input);
            this._inputFlow.Controls.Add(this._rounded);
            this._inputFlow.Controls.Add(this._numeric);
            this._inputFlow.Controls.Add(this._blank);
            this._inputFlow.Controls.Add(this._choice);
            this._tabs.TabPages.Add(this._listPage);
            this._listPage.Controls.Add(this._listLayout);
            this._tabs.TabPages.Add(this._scrollPage);
            this._scrollPage.Controls.Add(this._scrollLayout);
            this._scrollArea.Controls.Add(this._scrollContent);
            this._scrollContent.Controls.Add(this._scrollCaption);
            this._scrollContent.Controls.Add(this._scrollEnd);
            this._tabs.TabPages.Add(this._toolPage);
            this._toolPage.Controls.Add(this._toolLayout);
            this._toolSample.Controls.Add(this._toolAdd);
            this._toolSample.Controls.Add(this._toolCopy);
            this._toolSample.Controls.Add(this._toolUndo);
            this._tabs.TabPages.Add(this._statePage);
            this._statePage.Controls.Add(this._stateLayout);
            this._section.ContentPanel.Controls.Add(this._draft);
            this._root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            this._root.Controls.Add(this._tabs, 0, 0);
            this._root.Controls.Add(this._status, 0, 1);
            this._listLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._listLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            this._listLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._listLayout.Controls.Add(this._search, 0, 0);
            this._listLayout.SetColumnSpan(this._search, 2);
            this._listLayout.Controls.Add(this._list, 0, 1);
            this._listLayout.Controls.Add(this._grid, 1, 1);
            this._scrollLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._scrollLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 24F));
            this._scrollLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._scrollLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._scrollLayout.Controls.Add(this._scrollArea, 0, 0);
            this._scrollLayout.Controls.Add(this._vertical, 1, 0);
            this._scrollLayout.Controls.Add(this._horizontal, 0, 1);
            this._toolLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._toolLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._toolLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            this._toolLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._toolLayout.Controls.Add(this._toolSample, 0, 0);
            this._toolLayout.Controls.Add(this._compactToggle, 0, 1);
            this._stateLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._stateLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this._stateLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._stateLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            this._stateLayout.Controls.Add(this._empty, 0, 0);
            this._stateLayout.Controls.Add(this._section, 1, 0);
            this._stateLayout.Controls.Add(this._stateToggle, 0, 1);
            this.contentHost.Controls.Add(this._root);
            this.ShowLanguageButton = false;
            this.LogLifecycle = false;
            this.Text = "Firefly 公共控件展示";
            this.Name = "UiGalleryForm";
            this.MinimumSize = new Size(800, 540);
            this.ClientSize = new Size(1020, 680);
            this._tabs.ResumeLayout(false);
            this._root.ResumeLayout(false);
            this.contentHost.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
