using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class ImagePropertiesControl
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>公共深色属性页签容器；保留原有动态页签显示规则。</summary>
        private TabControl _tabs;
        private TableLayoutPanel _root;
        /// <summary>底部只读属性反馈；完整消息通过悬停和辅助访问说明读取。</summary>
        private Label _status;
        /// <summary>公共主操作按钮，原有点击事件保持不变。</summary>
        private Button _apply;
        private DataGridViewTextBoxColumn _layerName;
        private TabPage _resourceTab;
        private TableLayoutPanel _resourceLayout;
        /// <summary>只读资源引用区域的可见标题，用于区分引用信息和实际图片预览。</summary>
        private Label _resourceCaption;
        /// <summary>只读多行资源说明；仅呈现已有文字，不解析文件。</summary>
        private TextBox _resource;
        /// <summary>资源选择的公共次要操作按钮。</summary>
        private Button _select;
        /// <summary>清除引用的公共次要操作按钮。</summary>
        private Button _clear;
        private Label _hint;
        private TextBox _opacity;
        private Label _label_opacity;
        private TabPage _rasterTab;
        private TableLayoutPanel _rasterLayout;
        private ComboBox _mode;
        private Label _label_mode;
        private CheckBox _invert;
        private TextBox _brightness;
        private Label _label_brightness;
        private TextBox _contrast;
        private Label _label_contrast;
        private TextBox _threshold;
        private Label _label_threshold;
        private TabPage _vectorTab;
        private TableLayoutPanel _vectorLayout;
        private CheckBox _preserve;
        private CheckBox _allLayers;
        private Label _layerHint;
        private DataGridView _layers;

        /// <summary>释放本面板拥有的提示组件、动态子页和普通控件树。</summary>
        /// <param name="disposing">是否显式释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    // 1、先解除动态反馈监听，再释放提示所属组件容器。
                    DetachDisplayFeedback();
                    var ownedComponents = components;
                    components = null;

                    // 2、提示组件与动态移出的子页分别属于本面板。
                    //    即使组件释放发生异常，也继续执行子页及基类清理。
                    try
                    {
                        ownedComponents?.Dispose();
                    }
                    finally
                    {
                        // 动态移除的子页不再由 TabControl 自动释放。
                        try
                        {
                            if (_rasterTab != null && _rasterTab.Parent == null && !_rasterTab.IsDisposed)
                                _rasterTab.Dispose();
                        }
                        finally
                        {
                            if (_vectorTab != null && _vectorTab.Parent == null && !_vectorTab.IsDisposed)
                                _vectorTab.Dispose();
                        }
                    }
                }
            }
            finally
            {
                // 3、附着的子页及普通子控件交由基类释放；共享主题字体不由本面板释放。
                base.Dispose(disposing);
            }
        }

        #region 组件设计器生成的代码

        /// <summary>初始化图片属性显示布局，复用应用公共主题及控件。</summary>
        private void InitializeComponent()
        {
            // 1、复用公共深色页签，保留原有页签集合及动态显示行为。
            this._tabs = new PageTabControl();
            this._root = new TableLayoutPanel();
            this._status = new Label();
            // 2、统一主次操作按钮的外观，不改变已有事件及处理逻辑。
            this._apply = new PrimaryButton();
            this._layerName = new DataGridViewTextBoxColumn();
            this._resourceTab = new TabPage();
            this._resourceLayout = new TableLayoutPanel();
            // 资源信息增加可见标题，复用公共说明标签，不新增独立字体资源。
            this._resourceCaption = new MutedLabel();
            this._resource = new TextBox();
            this._select = new SecondaryButton();
            this._clear = new SecondaryButton();
            this._hint = new Label();
            this._opacity = new TextBox();
            this._label_opacity = new Label();
            this._rasterTab = new TabPage();
            this._rasterLayout = new TableLayoutPanel();
            this._mode = new ComboBox();
            this._label_mode = new Label();
            this._invert = new CheckBox();
            this._brightness = new TextBox();
            this._label_brightness = new Label();
            this._contrast = new TextBox();
            this._label_contrast = new Label();
            this._threshold = new TextBox();
            this._label_threshold = new Label();
            this._vectorTab = new TabPage();
            this._vectorLayout = new TableLayoutPanel();
            this._preserve = new CheckBox();
            this._allLayers = new CheckBox();
            this._layerHint = new Label();
            this._layers = new DataGridView();
            ((System.ComponentModel.ISupportInitialize)this._layers).BeginInit();
            this.SuspendLayout();
            this._root.SuspendLayout();
            // 3、外壳及内容布局使用共享背景，保留已有尺寸及滚动设置。
            this._root.Dock = DockStyle.Fill;
            this._root.BackColor = FireflyTheme.ContentBack;
            this._root.ColumnCount = 1;
            this._root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._root.RowCount = 3;
            this._root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            this._root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._root.Controls.Add(this._tabs, 0, 0);
            this._root.Controls.Add(this._status, 0, 1);
            this._root.Controls.Add(this._apply, 0, 2);
            this._tabs.Dock = DockStyle.Fill;
            this._tabs.ItemSize = new Size(84, 28);
            this._tabs.Multiline = true;
            this._tabs.AccessibleName = "图片属性页签";
            this._resourceTab.Text = "资源";
            this._resourceTab.Name = "_resourceTab";
            this._resourceTab.BackColor = FireflyTheme.ContentBack;
            this._resourceTab.AccessibleName = this._resourceTab.Text;
            this._resourceTab.AutoScroll = true;
            this._resourceTab.Controls.Add(this._resourceLayout);
            this._tabs.TabPages.Add(this._resourceTab);
            this._resourceLayout.BackColor = FireflyTheme.ContentBack;
            this._resourceLayout.Dock = DockStyle.Top;
            this._resourceLayout.AutoSize = true;
            this._resourceLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._resourceLayout.Padding = new Padding(6);
            this._resourceLayout.ColumnCount = 2;
            this._resourceLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            this._resourceLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            // 将只读资源说明与操作按钮明确区分，新增标题行，保持原有信息区高度。
            // 内容高度不足时仍由资源页签滚动，不挤压信息文本区域。
            this._resourceLayout.RowCount = 6;
            this._resourceLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._resourceCaption.Name = "_resourceCaption";
            this._resourceCaption.Text = "资源引用信息（只读）";
            this._resourceCaption.AccessibleName = this._resourceCaption.Text;
            this._resourceCaption.AutoSize = false;
            this._resourceCaption.AutoEllipsis = true;
            this._resourceCaption.Dock = DockStyle.Fill;
            this._resourceCaption.TextAlign = ContentAlignment.MiddleLeft;
            this._resourceLayout.Controls.Add(this._resourceCaption, 0, 0);
            this._resourceLayout.SetColumnSpan(this._resourceCaption, 2);
            this._resourceLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 160F));
            this._resource.Name = "_resource";
            this._resource.AccessibleName = this._resourceCaption.Text;
            // 初始无资源时给出明确占位文字；与既有无资源回显保持一致。
            this._resource.Text = "尚未选择资源";
            this._resource.Dock = DockStyle.Fill;
            this._resourceLayout.Controls.Add(this._resource, 0, 1);
            this._resourceLayout.SetColumnSpan(this._resource, 2);
            // 只读资源信息统一深色文本区域的配色，不更改原文及只读状态。
            this._resource.BackColor = FireflyTheme.PrimaryButton;
            this._resource.ForeColor = FireflyTheme.Text;
            this._resource.BorderStyle = BorderStyle.FixedSingle;
            this._resourceLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._select.Name = "_select";
            this._select.AccessibleName = "选择资源（由宿主提供）";
            this._select.Dock = DockStyle.Fill;
            this._resourceLayout.Controls.Add(this._select, 0, 2);
            this._resourceLayout.SetColumnSpan(this._select, 2);
            this._select.Text = "选择资源（由宿主提供）";
            this._select.AccessibleName = this._select.Text;
            this._resourceLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._clear.Name = "_clear";
            this._clear.AccessibleName = "清除引用";
            this._clear.Dock = DockStyle.Fill;
            this._resourceLayout.Controls.Add(this._clear, 0, 3);
            this._resourceLayout.SetColumnSpan(this._clear, 2);
            this._clear.Text = "清除引用";
            this._clear.AccessibleName = this._clear.Text;
            this._resourceLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            this._hint.Name = "_hint";
            this._hint.AccessibleName = "宽高及比例锁位于公共位置尺寸页";
            this._hint.Dock = DockStyle.Fill;
            this._resourceLayout.Controls.Add(this._hint, 0, 4);
            this._resourceLayout.SetColumnSpan(this._hint, 2);
            this._hint.Text = "宽高及比例锁位于公共位置尺寸页";
            this._hint.ForeColor = FireflyTheme.MutedText;
            this._hint.AutoEllipsis = true;
            this._resourceLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._opacity.Name = "_opacity";
            this._opacity.AccessibleName = "不透明度 (0—1)";
            this._opacity.Dock = DockStyle.Fill;
            this._label_opacity.Text = "不透明度 (0—1)";
            this._label_opacity.Dock = DockStyle.Fill;
            this._label_opacity.TextAlign = ContentAlignment.MiddleLeft;
            this._resourceLayout.Controls.Add(this._label_opacity, 0, 5);
            this._resourceLayout.Controls.Add(this._opacity, 1, 5);
            // 普通输入区域与只读资源信息共用公共深色配色及边框。
            // 保留输入控件类型、默认文本、原有事件及属性校验逻辑。
            this._opacity.BackColor = FireflyTheme.PrimaryButton;
            this._opacity.ForeColor = FireflyTheme.Text;
            this._opacity.BorderStyle = BorderStyle.FixedSingle;
            this._rasterTab.Text = "像素外观";
            this._rasterTab.Name = "_rasterTab";
            this._rasterTab.BackColor = FireflyTheme.ContentBack;
            this._rasterTab.AccessibleName = this._rasterTab.Text;
            this._rasterTab.AutoScroll = true;
            this._rasterTab.Controls.Add(this._rasterLayout);
            this._tabs.TabPages.Add(this._rasterTab);
            this._rasterLayout.BackColor = FireflyTheme.ContentBack;
            this._rasterLayout.Dock = DockStyle.Top;
            this._rasterLayout.AutoSize = true;
            this._rasterLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._rasterLayout.Padding = new Padding(6);
            this._rasterLayout.ColumnCount = 2;
            this._rasterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            this._rasterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            this._rasterLayout.RowCount = 5;
            this._rasterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._mode.Name = "_mode";
            this._mode.AccessibleName = "显示模式";
            this._mode.Dock = DockStyle.Fill;
            this._label_mode.Text = "显示模式";
            this._label_mode.Dock = DockStyle.Fill;
            this._label_mode.TextAlign = ContentAlignment.MiddleLeft;
            this._rasterLayout.Controls.Add(this._label_mode, 0, 0);
            this._rasterLayout.Controls.Add(this._mode, 1, 0);
            // 原生下拉框仅统一颜色，保留原来的列表选择行为和显示格式。
            this._mode.BackColor = FireflyTheme.PrimaryButton;
            this._mode.ForeColor = FireflyTheme.Text;
            this._mode.DropDownStyle = ComboBoxStyle.DropDownList;
            this._rasterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._invert.Name = "_invert";
            this._invert.AccessibleName = "反色预览";
            this._invert.Dock = DockStyle.Fill;
            this._rasterLayout.Controls.Add(this._invert, 0, 1);
            this._rasterLayout.SetColumnSpan(this._invert, 2);
            this._invert.Text = "反色预览";
            this._rasterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._brightness.Name = "_brightness";
            this._brightness.AccessibleName = "亮度 (-1—1)";
            this._brightness.Dock = DockStyle.Fill;
            this._label_brightness.Text = "亮度 (-1—1)";
            this._label_brightness.Dock = DockStyle.Fill;
            this._label_brightness.TextAlign = ContentAlignment.MiddleLeft;
            this._rasterLayout.Controls.Add(this._label_brightness, 0, 2);
            this._rasterLayout.Controls.Add(this._brightness, 1, 2);
            this._brightness.BackColor = FireflyTheme.PrimaryButton;
            this._brightness.ForeColor = FireflyTheme.Text;
            this._brightness.BorderStyle = BorderStyle.FixedSingle;
            this._rasterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._contrast.Name = "_contrast";
            this._contrast.AccessibleName = "对比度 (-1—1)";
            this._contrast.Dock = DockStyle.Fill;
            this._label_contrast.Text = "对比度 (-1—1)";
            this._label_contrast.Dock = DockStyle.Fill;
            this._label_contrast.TextAlign = ContentAlignment.MiddleLeft;
            this._rasterLayout.Controls.Add(this._label_contrast, 0, 3);
            this._rasterLayout.Controls.Add(this._contrast, 1, 3);
            this._contrast.BackColor = FireflyTheme.PrimaryButton;
            this._contrast.ForeColor = FireflyTheme.Text;
            this._contrast.BorderStyle = BorderStyle.FixedSingle;
            this._rasterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._threshold.Name = "_threshold";
            this._threshold.AccessibleName = "二值阈值 (0—255)";
            this._threshold.Dock = DockStyle.Fill;
            this._label_threshold.Text = "二值阈值 (0—255)";
            this._label_threshold.Dock = DockStyle.Fill;
            this._label_threshold.TextAlign = ContentAlignment.MiddleLeft;
            this._rasterLayout.Controls.Add(this._label_threshold, 0, 4);
            this._rasterLayout.Controls.Add(this._threshold, 1, 4);
            this._threshold.BackColor = FireflyTheme.PrimaryButton;
            this._threshold.ForeColor = FireflyTheme.Text;
            this._threshold.BorderStyle = BorderStyle.FixedSingle;
            this._vectorTab.Text = "矢量图层";
            this._vectorTab.Name = "_vectorTab";
            this._vectorTab.BackColor = FireflyTheme.ContentBack;
            this._vectorTab.AccessibleName = this._vectorTab.Text;
            this._vectorTab.AutoScroll = true;
            this._vectorTab.Controls.Add(this._vectorLayout);
            this._tabs.TabPages.Add(this._vectorTab);
            this._vectorLayout.BackColor = FireflyTheme.ContentBack;
            this._vectorLayout.Dock = DockStyle.Top;
            this._vectorLayout.AutoSize = true;
            this._vectorLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._vectorLayout.Padding = new Padding(6);
            this._vectorLayout.ColumnCount = 2;
            this._vectorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            this._vectorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            this._vectorLayout.RowCount = 4;
            this._vectorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._preserve.Name = "_preserve";
            this._preserve.AccessibleName = "保留原始颜色";
            this._preserve.Dock = DockStyle.Fill;
            this._vectorLayout.Controls.Add(this._preserve, 0, 0);
            this._vectorLayout.SetColumnSpan(this._preserve, 2);
            this._preserve.Text = "保留原始颜色";
            this._vectorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._allLayers.Name = "_allLayers";
            this._allLayers.AccessibleName = "显示全部图层";
            this._allLayers.Dock = DockStyle.Fill;
            this._vectorLayout.Controls.Add(this._allLayers, 0, 1);
            this._vectorLayout.SetColumnSpan(this._allLayers, 2);
            this._allLayers.Text = "显示全部图层";
            this._vectorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layerHint.Name = "_layerHint";
            this._layerHint.AccessibleName = "图层逻辑名称（需后续解析确认）";
            this._layerHint.Dock = DockStyle.Fill;
            this._vectorLayout.Controls.Add(this._layerHint, 0, 2);
            this._vectorLayout.SetColumnSpan(this._layerHint, 2);
            this._layerHint.Text = "图层逻辑名称（需后续解析确认）";
            this._layerHint.ForeColor = FireflyTheme.MutedText;
            this._layerHint.AutoEllipsis = true;
            this._vectorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 180F));
            this._layers.Name = "_layers";
            this._layers.AccessibleName = "选定图层";
            this._layers.Dock = DockStyle.Fill;
            this._vectorLayout.Controls.Add(this._layers, 0, 3);
            this._vectorLayout.SetColumnSpan(this._layers, 2);
            this._resource.Multiline = true;
            this._resource.ReadOnly = true;
            // 长文件名及格式说明允许自动折行，完整文本仍可选择复制或滚动查看。
            this._resource.WordWrap = true;
            this._resource.ScrollBars = ScrollBars.Vertical;
            this._resource.AccessibleDescription = "仅显示资源引用信息，不代表文件已读取或预览成功。";
            // 4、统一表格显示颜色，保留原有列、行操作和数据规则。
            //    关闭系统表头样式，确保公共深色表头可生效。
            this._layers.BackgroundColor = FireflyTheme.ContentBack;
            this._layers.EnableHeadersVisualStyles = false;
            this._layers.GridColor = FireflyTheme.GridLine;
            this._layers.DefaultCellStyle.BackColor = FireflyTheme.ContentBack;
            this._layers.DefaultCellStyle.ForeColor = FireflyTheme.Text;
            this._layers.DefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            this._layers.DefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            this._layers.AlternatingRowsDefaultCellStyle.BackColor = FireflyTheme.GridRowAlt;
            this._layers.ColumnHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            this._layers.ColumnHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            this._layers.RowHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            this._layers.RowHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            this._layers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this._layers.AllowUserToAddRows = true;
            this._layers.AllowUserToDeleteRows = true;
            this._layers.AllowUserToOrderColumns = false;
            this._layerName.HeaderText = "图层逻辑名称";
            this._layerName.SortMode = DataGridViewColumnSortMode.NotSortable;
            this._layers.Columns.Add(this._layerName);
            // 长反馈保持原有状态颜色；显示空间不足时允许省略，完整原文由提示组件提供。
            this._status.Dock = DockStyle.Fill;
            this._status.AutoEllipsis = true;
            this._status.AccessibleName = "图片属性反馈";
            this._status.ForeColor = Color.FromArgb(225, 182, 118);
            this._apply.Dock = DockStyle.Fill;
            this._apply.Text = "应用图片属性";
            this._apply.AccessibleName = this._apply.Text;
            // 5、使用应用共享字体及正文色，不创建局部字体资源。
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._root);
            this.Name = "ImagePropertiesControl";
            this.Size = new Size(420, 460);
            ((System.ComponentModel.ISupportInitialize)this._layers).EndInit();
            this._root.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
