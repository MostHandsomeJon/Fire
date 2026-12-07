using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class TextPropertiesControl
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>文字属性区域的公共深色页签容器。</summary>
        private TabControl _tabs;
        private TableLayoutPanel _root;
        private Label _status;
        /// <summary>公共主操作按钮；仅调整显示样式，原有事件保持不变。</summary>
        private Button _apply;
        private DataGridViewComboBoxColumn _sourceKind;
        private DataGridViewTextBoxColumn _sourceKey;
        private DataGridViewTextBoxColumn _sourceSample;
        private TabPage _contentTab;
        private TableLayoutPanel _contentLayout;
        /// <summary>固定文字输入区的可见标题，区分实际输入与人工示例。</summary>
        private Label _contentCaption;
        /// <summary>只读人工示例区域的可见标题，不代表实际渲染结果。</summary>
        private Label _sampleCaption;
        /// <summary>保留原有多行编辑行为的普通文字输入框。</summary>
        private TextBox _content;
        /// <summary>只读人工示例显示框。</summary>
        private TextBox _sample;
        /// <summary>人工示例显示按钮，复用公共次要操作样式。</summary>
        private Button _previewButton;
        private TabPage _layoutTab;
        private TableLayoutPanel _fontLayout;
        private ComboBox _fontKind;
        private TextBox _family;
        /// <summary>本机字体检查按钮，复用公共次要操作样式。</summary>
        private Button _fontCheck;
        /// <summary>字体检查结果的单行显示标签；完整文字通过悬停提示查看。</summary>
        private Label _fontStatus;
        private CheckBox _bold;
        private CheckBox _italic;
        private TextBox _height;
        private TextBox _width;
        private TextBox _space;
        private TextBox _slant;
        private ComboBox _spacingMode;
        private TextBox _spacing;
        private TextBox _lineSpacing;
        private ComboBox _alignment;
        private ComboBox _arrangement;
        private TextBox _fixedLength;
        private TabPage _shapeTab;
        private TableLayoutPanel _shapeLayout;
        private ComboBox _shapeKind;
        private TextBox _diameter;
        private TextBox _referenceAngle;
        private TextBox _angleLimit;
        private CheckBox _reverse;
        private CheckBox _flip;
        private Label _curveHint;
        private TabPage _variableTab;
        private TableLayoutPanel _variableLayout;
        private CheckBox _variableEnabled;
        private DataGridView _variables;
        private Label _label_fontKind;
        private Label _label_family;
        private Label _label_height;
        private Label _label_width;
        private Label _label_space;
        private Label _label_slant;
        private Label _label_spacingMode;
        private Label _label_spacing;
        private Label _label_lineSpacing;
        private Label _label_alignment;
        private Label _label_arrangement;
        private Label _label_fixedLength;
        private Label _label_shapeKind;
        private Label _label_diameter;
        private Label _label_referenceAngle;
        private Label _label_angleLimit;

        /// <summary>释放文字属性面板拥有的提示组件及子控件。</summary>
        /// <param name="disposing">是否显式释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    // 1、先解除提示事件，避免组件释放后仍有文字变化回调。
                    DetachFontFeedback();

                    // 2、提示组件归容器所有；清空引用后统一释放，避免重复释放。
                    var ownedComponents = components;
                    components = null;
                    ownedComponents?.Dispose();
                }
            }
            finally
            {
                // 3、始终交由基类释放子控件，不释放全局共享主题字体。
                base.Dispose(disposing);
            }
        }

        #region 组件设计器生成的代码

        /// <summary>初始化文字属性界面，统一公共控件、字体及内容区显示样式。</summary>
        private void InitializeComponent()
        {
            // 1、复用公共深色页签，避免原生页签条和外围出现系统白色背景。
            this._tabs = new PageTabControl();
            this._root = new TableLayoutPanel();
            this._status = new Label();
            // 2、主操作及次要显示按钮采用现有公共控件，不改变事件绑定。
            this._apply = new PrimaryButton();
            this._sourceKind = new DataGridViewComboBoxColumn();
            this._sourceKey = new DataGridViewTextBoxColumn();
            this._sourceSample = new DataGridViewTextBoxColumn();
            this._contentTab = new TabPage();
            this._contentLayout = new TableLayoutPanel();
            // 内容和人工示例分别提供可见标题，沿用公共说明标签。
            this._contentCaption = new MutedLabel();
            this._sampleCaption = new MutedLabel();
            this._content = new TextBox();
            this._sample = new TextBox();
            this._previewButton = new SecondaryButton();
            this._layoutTab = new TabPage();
            this._fontLayout = new TableLayoutPanel();
            this._fontKind = new ComboBox();
            this._family = new TextBox();
            this._fontCheck = new SecondaryButton();
            this._fontStatus = new Label();
            this._bold = new CheckBox();
            this._italic = new CheckBox();
            this._height = new TextBox();
            this._width = new TextBox();
            this._space = new TextBox();
            this._slant = new TextBox();
            this._spacingMode = new ComboBox();
            this._spacing = new TextBox();
            this._lineSpacing = new TextBox();
            this._alignment = new ComboBox();
            this._arrangement = new ComboBox();
            this._fixedLength = new TextBox();
            this._shapeTab = new TabPage();
            this._shapeLayout = new TableLayoutPanel();
            this._shapeKind = new ComboBox();
            this._diameter = new TextBox();
            this._referenceAngle = new TextBox();
            this._angleLimit = new TextBox();
            this._reverse = new CheckBox();
            this._flip = new CheckBox();
            this._curveHint = new Label();
            this._variableTab = new TabPage();
            this._variableLayout = new TableLayoutPanel();
            this._variableEnabled = new CheckBox();
            this._variables = new DataGridView();
            this._label_fontKind = new Label();
            this._label_family = new Label();
            this._label_height = new Label();
            this._label_width = new Label();
            this._label_space = new Label();
            this._label_slant = new Label();
            this._label_spacingMode = new Label();
            this._label_spacing = new Label();
            this._label_lineSpacing = new Label();
            this._label_alignment = new Label();
            this._label_arrangement = new Label();
            this._label_fixedLength = new Label();
            this._label_shapeKind = new Label();
            this._label_diameter = new Label();
            this._label_referenceAngle = new Label();
            this._label_angleLimit = new Label();
            ((System.ComponentModel.ISupportInitialize)(this._variables)).BeginInit();
            this.SuspendLayout();
            this._root.SuspendLayout();
            // 3、外壳与页签内容统一从 FireflyTheme 取色，保留原布局行列及滚动设置。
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
            // 四个文字页签使用较紧凑的统一宽度，避免沿用通用控件默认的 120 像素。
            this._tabs.ItemSize = new Size(84, 28);
            // 窄面板允许公共页签自动换行，避免四个固定宽度标题争用同一行。
            // 只调整页签显示方式，保留原有页签集合及各内容区滚动设置。
            this._tabs.Multiline = true;
            this._contentTab.Text = "文字内容";
            this._contentTab.Name = "_contentTab";
            this._contentTab.BackColor = FireflyTheme.ContentBack;
            this._contentTab.AutoScroll = true;
            this._contentTab.Controls.Add(this._contentLayout);
            this._tabs.TabPages.Add(this._contentTab);
            this._contentLayout.Dock = DockStyle.Top;
            this._contentLayout.AutoSize = true;
            this._contentLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._contentLayout.Padding = new Padding(6);
            this._contentLayout.ColumnCount = 2;
            this._contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            this._contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            // 内容区依次排列标题、输入、示例标题、只读示例及显示按钮。
            // 保留原有输入区高度；较窄或较矮的宿主仍使用页签自身滚动。
            this._contentLayout.BackColor = FireflyTheme.ContentBack;
            this._contentLayout.RowCount = 5;
            this._contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._contentCaption.Name = "_contentCaption";
            this._contentCaption.Text = "固定文字（可编辑）";
            this._contentCaption.Dock = DockStyle.Fill;
            this._contentCaption.AutoSize = false;
            this._contentCaption.TextAlign = ContentAlignment.MiddleLeft;
            this._contentLayout.Controls.Add(this._contentCaption, 0, 0);
            this._contentLayout.SetColumnSpan(this._contentCaption, 2);
            this._contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 108F));
            this._content.Name = "_content";
            this._content.Dock = DockStyle.Fill;
            this._content.AccessibleName = "固定文字（保留空格及换行）";
            this._contentLayout.Controls.Add(this._content, 0, 1);
            this._contentLayout.SetColumnSpan(this._content, 2);
            this._content.BackColor = FireflyTheme.PrimaryButton;
            this._content.ForeColor = FireflyTheme.Text;
            this._content.BorderStyle = BorderStyle.FixedSingle;
            this._contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._sampleCaption.Name = "_sampleCaption";
            this._sampleCaption.Text = "人工示例（只读，不渲染字体）";
            this._sampleCaption.Dock = DockStyle.Fill;
            this._sampleCaption.AutoSize = false;
            this._sampleCaption.TextAlign = ContentAlignment.MiddleLeft;
            this._contentLayout.Controls.Add(this._sampleCaption, 0, 2);
            this._contentLayout.SetColumnSpan(this._sampleCaption, 2);
            this._contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F));
            this._sample.Name = "_sample";
            this._sample.Dock = DockStyle.Fill;
            this._sample.AccessibleName = "离线示例（非实际字体渲染）";
            this._contentLayout.Controls.Add(this._sample, 0, 3);
            this._contentLayout.SetColumnSpan(this._sample, 2);
            // 只读区保留原有深色对比度，颜色统一引用现有主题。
            this._sample.BackColor = FireflyTheme.PrimaryButton;
            this._sample.ForeColor = FireflyTheme.Text;
            this._sample.BorderStyle = BorderStyle.FixedSingle;
            this._contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._previewButton.Name = "_previewButton";
            this._previewButton.Dock = DockStyle.Fill;
            this._contentLayout.Controls.Add(this._previewButton, 0, 4);
            this._contentLayout.SetColumnSpan(this._previewButton, 2);
            this._layoutTab.Text = "字体与排版";
            this._layoutTab.Name = "_layoutTab";
            this._layoutTab.BackColor = FireflyTheme.ContentBack;
            this._layoutTab.AutoScroll = true;
            this._layoutTab.Controls.Add(this._fontLayout);
            this._tabs.TabPages.Add(this._layoutTab);
            // 内容布局统一采用公共背景；滚动仍由所属页签负责。
            this._fontLayout.BackColor = FireflyTheme.ContentBack;
            this._fontLayout.Dock = DockStyle.Top;
            this._fontLayout.AutoSize = true;
            this._fontLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._fontLayout.Padding = new Padding(6);
            this._fontLayout.ColumnCount = 2;
            this._fontLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            this._fontLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            this._fontLayout.RowCount = 15;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._fontKind.Name = "_fontKind";
            this._fontKind.Dock = DockStyle.Fill;
            this._label_fontKind.Name = "_label_fontKind";
            this._label_fontKind.Text = "字体类别";
            this._label_fontKind.Dock = DockStyle.Fill;
            this._label_fontKind.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_fontKind, 0, 0);
            this._fontLayout.Controls.Add(this._fontKind, 1, 0);
            this._fontKind.BackColor = Color.FromArgb(32, 43, 62);
            this._fontKind.ForeColor = Color.White;
            this._fontKind.DropDownStyle = ComboBoxStyle.DropDownList;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._family.Name = "_family";
            this._family.Dock = DockStyle.Fill;
            this._label_family.Name = "_label_family";
            this._label_family.Text = "字体名称";
            this._label_family.Dock = DockStyle.Fill;
            this._label_family.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_family, 0, 1);
            this._fontLayout.Controls.Add(this._family, 1, 1);
            this._family.BackColor = Color.FromArgb(32, 43, 62);
            this._family.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._bold.Name = "_bold";
            this._bold.Dock = DockStyle.Fill;
            this._fontLayout.Controls.Add(this._bold, 0, 2);
            this._fontLayout.SetColumnSpan(this._bold, 2);
            this._bold.Text = "粗体";
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._italic.Name = "_italic";
            this._italic.Dock = DockStyle.Fill;
            this._fontLayout.Controls.Add(this._italic, 0, 3);
            this._fontLayout.SetColumnSpan(this._italic, 2);
            this._italic.Text = "斜体";
            this._fontCheck.Name = "_fontCheck";
            this._fontCheck.Text = "检查字体";
            this._fontCheck.Dock = DockStyle.Fill;
            this._fontCheck.AccessibleName = this._fontCheck.Text;
            this._fontStatus.Name = "_fontStatus";
            this._fontStatus.Text = "待检查";
            this._fontStatus.Dock = DockStyle.Fill;
            this._fontStatus.TextAlign = ContentAlignment.MiddleLeft;
            // 单行状态采用公共次要文字色；完整原因由字体提示组件同步显示。
            this._fontStatus.AutoEllipsis = true;
            this._fontStatus.ForeColor = FireflyTheme.MutedText;
            this._fontLayout.Controls.Add(this._fontCheck, 0, 4);
            this._fontLayout.Controls.Add(this._fontStatus, 1, 4);
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._height.Name = "_height";
            this._height.Dock = DockStyle.Fill;
            this._label_height.Name = "_label_height";
            this._label_height.Text = "字符高度 (mm)";
            this._label_height.Dock = DockStyle.Fill;
            this._label_height.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_height, 0, 5);
            this._fontLayout.Controls.Add(this._height, 1, 5);
            this._height.BackColor = Color.FromArgb(32, 43, 62);
            this._height.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._width.Name = "_width";
            this._width.Dock = DockStyle.Fill;
            this._label_width.Name = "_label_width";
            this._label_width.Text = "字符宽度（空=字体比例）";
            this._label_width.Dock = DockStyle.Fill;
            this._label_width.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_width, 0, 6);
            this._fontLayout.Controls.Add(this._width, 1, 6);
            this._width.BackColor = Color.FromArgb(32, 43, 62);
            this._width.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._space.Name = "_space";
            this._space.Dock = DockStyle.Fill;
            this._label_space.Name = "_label_space";
            this._label_space.Text = "空格宽度（空=默认）";
            this._label_space.Dock = DockStyle.Fill;
            this._label_space.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_space, 0, 7);
            this._fontLayout.Controls.Add(this._space, 1, 7);
            this._space.BackColor = Color.FromArgb(32, 43, 62);
            this._space.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._slant.Name = "_slant";
            this._slant.Dock = DockStyle.Fill;
            this._label_slant.Name = "_label_slant";
            this._label_slant.Text = "字符倾斜角 (°)";
            this._label_slant.Dock = DockStyle.Fill;
            this._label_slant.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_slant, 0, 8);
            this._fontLayout.Controls.Add(this._slant, 1, 8);
            this._slant.BackColor = Color.FromArgb(32, 43, 62);
            this._slant.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._spacingMode.Name = "_spacingMode";
            this._spacingMode.Dock = DockStyle.Fill;
            this._label_spacingMode.Name = "_label_spacingMode";
            this._label_spacingMode.Text = "字距模式";
            this._label_spacingMode.Dock = DockStyle.Fill;
            this._label_spacingMode.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_spacingMode, 0, 9);
            this._fontLayout.Controls.Add(this._spacingMode, 1, 9);
            this._spacingMode.BackColor = Color.FromArgb(32, 43, 62);
            this._spacingMode.ForeColor = Color.White;
            this._spacingMode.DropDownStyle = ComboBoxStyle.DropDownList;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._spacing.Name = "_spacing";
            this._spacing.Dock = DockStyle.Fill;
            this._label_spacing.Name = "_label_spacing";
            this._label_spacing.Text = "字距 (mm)";
            this._label_spacing.Dock = DockStyle.Fill;
            this._label_spacing.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_spacing, 0, 10);
            this._fontLayout.Controls.Add(this._spacing, 1, 10);
            this._spacing.BackColor = Color.FromArgb(32, 43, 62);
            this._spacing.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._lineSpacing.Name = "_lineSpacing";
            this._lineSpacing.Dock = DockStyle.Fill;
            this._label_lineSpacing.Name = "_label_lineSpacing";
            this._label_lineSpacing.Text = "附加行距 (mm)";
            this._label_lineSpacing.Dock = DockStyle.Fill;
            this._label_lineSpacing.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_lineSpacing, 0, 11);
            this._fontLayout.Controls.Add(this._lineSpacing, 1, 11);
            this._lineSpacing.BackColor = Color.FromArgb(32, 43, 62);
            this._lineSpacing.ForeColor = Color.White;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._alignment.Name = "_alignment";
            this._alignment.Dock = DockStyle.Fill;
            this._label_alignment.Name = "_label_alignment";
            this._label_alignment.Text = "对齐";
            this._label_alignment.Dock = DockStyle.Fill;
            this._label_alignment.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_alignment, 0, 12);
            this._fontLayout.Controls.Add(this._alignment, 1, 12);
            this._alignment.BackColor = Color.FromArgb(32, 43, 62);
            this._alignment.ForeColor = Color.White;
            this._alignment.DropDownStyle = ComboBoxStyle.DropDownList;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._arrangement.Name = "_arrangement";
            this._arrangement.Dock = DockStyle.Fill;
            this._label_arrangement.Name = "_label_arrangement";
            this._label_arrangement.Text = "排列";
            this._label_arrangement.Dock = DockStyle.Fill;
            this._label_arrangement.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_arrangement, 0, 13);
            this._fontLayout.Controls.Add(this._arrangement, 1, 13);
            this._arrangement.BackColor = Color.FromArgb(32, 43, 62);
            this._arrangement.ForeColor = Color.White;
            this._arrangement.DropDownStyle = ComboBoxStyle.DropDownList;
            this._fontLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._fixedLength.Name = "_fixedLength";
            this._fixedLength.Dock = DockStyle.Fill;
            this._label_fixedLength.Name = "_label_fixedLength";
            this._label_fixedLength.Text = "固定长度（空=自然）";
            this._label_fixedLength.Dock = DockStyle.Fill;
            this._label_fixedLength.TextAlign = ContentAlignment.MiddleLeft;
            this._fontLayout.Controls.Add(this._label_fixedLength, 0, 14);
            this._fontLayout.Controls.Add(this._fixedLength, 1, 14);
            this._fixedLength.BackColor = Color.FromArgb(32, 43, 62);
            this._fixedLength.ForeColor = Color.White;
            this._shapeTab.Text = "文字造型";
            this._shapeTab.Name = "_shapeTab";
            this._shapeTab.BackColor = FireflyTheme.ContentBack;
            this._shapeTab.AutoScroll = true;
            this._shapeTab.Controls.Add(this._shapeLayout);
            this._tabs.TabPages.Add(this._shapeTab);
            this._shapeLayout.BackColor = FireflyTheme.ContentBack;
            this._shapeLayout.Dock = DockStyle.Top;
            this._shapeLayout.AutoSize = true;
            this._shapeLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._shapeLayout.Padding = new Padding(6);
            this._shapeLayout.ColumnCount = 2;
            this._shapeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            this._shapeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            this._shapeLayout.RowCount = 7;
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._shapeKind.Name = "_shapeKind";
            this._shapeKind.Dock = DockStyle.Fill;
            this._label_shapeKind.Name = "_label_shapeKind";
            this._label_shapeKind.Text = "造型类型";
            this._label_shapeKind.Dock = DockStyle.Fill;
            this._label_shapeKind.TextAlign = ContentAlignment.MiddleLeft;
            this._shapeLayout.Controls.Add(this._label_shapeKind, 0, 0);
            this._shapeLayout.Controls.Add(this._shapeKind, 1, 0);
            this._shapeKind.BackColor = Color.FromArgb(32, 43, 62);
            this._shapeKind.ForeColor = Color.White;
            this._shapeKind.DropDownStyle = ComboBoxStyle.DropDownList;
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._diameter.Name = "_diameter";
            this._diameter.Dock = DockStyle.Fill;
            this._label_diameter.Name = "_label_diameter";
            this._label_diameter.Text = "参考圆直径 (mm)";
            this._label_diameter.Dock = DockStyle.Fill;
            this._label_diameter.TextAlign = ContentAlignment.MiddleLeft;
            this._shapeLayout.Controls.Add(this._label_diameter, 0, 1);
            this._shapeLayout.Controls.Add(this._diameter, 1, 1);
            this._diameter.BackColor = Color.FromArgb(32, 43, 62);
            this._diameter.ForeColor = Color.White;
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._referenceAngle.Name = "_referenceAngle";
            this._referenceAngle.Dock = DockStyle.Fill;
            this._label_referenceAngle.Name = "_label_referenceAngle";
            this._label_referenceAngle.Text = "基准角 (°)";
            this._label_referenceAngle.Dock = DockStyle.Fill;
            this._label_referenceAngle.TextAlign = ContentAlignment.MiddleLeft;
            this._shapeLayout.Controls.Add(this._label_referenceAngle, 0, 2);
            this._shapeLayout.Controls.Add(this._referenceAngle, 1, 2);
            this._referenceAngle.BackColor = Color.FromArgb(32, 43, 62);
            this._referenceAngle.ForeColor = Color.White;
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._angleLimit.Name = "_angleLimit";
            this._angleLimit.Dock = DockStyle.Fill;
            this._label_angleLimit.Name = "_label_angleLimit";
            this._label_angleLimit.Text = "角度限制（空=不限）";
            this._label_angleLimit.Dock = DockStyle.Fill;
            this._label_angleLimit.TextAlign = ContentAlignment.MiddleLeft;
            this._shapeLayout.Controls.Add(this._label_angleLimit, 0, 3);
            this._shapeLayout.Controls.Add(this._angleLimit, 1, 3);
            this._angleLimit.BackColor = Color.FromArgb(32, 43, 62);
            this._angleLimit.ForeColor = Color.White;
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._reverse.Name = "_reverse";
            this._reverse.Dock = DockStyle.Fill;
            this._shapeLayout.Controls.Add(this._reverse, 0, 4);
            this._shapeLayout.SetColumnSpan(this._reverse, 2);
            this._reverse.Text = "反转字符排列";
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._flip.Name = "_flip";
            this._flip.Dock = DockStyle.Fill;
            this._shapeLayout.Controls.Add(this._flip, 0, 5);
            this._shapeLayout.SetColumnSpan(this._flip, 2);
            this._flip.Text = "反转字符上下朝向";
            this._shapeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            this._curveHint.Name = "_curveHint";
            this._curveHint.Dock = DockStyle.Fill;
            this._shapeLayout.Controls.Add(this._curveHint, 0, 6);
            this._shapeLayout.SetColumnSpan(this._curveHint, 2);
            this._variableTab.Text = "变量示例";
            this._variableTab.Name = "_variableTab";
            this._variableTab.BackColor = FireflyTheme.ContentBack;
            this._variableTab.AutoScroll = true;
            this._variableTab.Controls.Add(this._variableLayout);
            this._tabs.TabPages.Add(this._variableTab);
            this._variableLayout.BackColor = FireflyTheme.ContentBack;
            this._variableLayout.Dock = DockStyle.Top;
            this._variableLayout.AutoSize = true;
            this._variableLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this._variableLayout.Padding = new Padding(6);
            this._variableLayout.ColumnCount = 2;
            this._variableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            this._variableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            this._variableLayout.RowCount = 2;
            this._variableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._variableEnabled.Name = "_variableEnabled";
            this._variableEnabled.Dock = DockStyle.Fill;
            this._variableLayout.Controls.Add(this._variableEnabled, 0, 0);
            this._variableLayout.SetColumnSpan(this._variableEnabled, 2);
            this._variableEnabled.Text = "启用变量组合示例";
            this._variableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 230F));
            this._variables.Name = "_variables";
            this._variables.Dock = DockStyle.Fill;
            this._variables.AccessibleName = "仅配置逻辑键与人工示例，不读取来源";
            this._variableLayout.Controls.Add(this._variables, 0, 1);
            this._variableLayout.SetColumnSpan(this._variables, 2);
            this._content.Multiline = true;
            this._content.AcceptsReturn = true;
            this._content.ScrollBars = ScrollBars.Vertical;
            this._content.MaxLength = 65536;
            // 辅助访问说明与可见标题一致；不修改输入文字本身。
            this._content.AccessibleName = "固定文字（可编辑）";
            this._sample.Multiline = true;
            this._sample.ReadOnly = true;
            this._sample.ScrollBars = ScrollBars.Vertical;
            this._sample.AccessibleName = "人工示例（只读，不渲染字体）";
            this._previewButton.Text = "显示人工示例（不渲染字体）";
            this._previewButton.AccessibleName = this._previewButton.Text;
            // 4、仅统一人工示例表格的显示颜色。保留列定义、输入方式及行操作配置。
            //    关闭系统表头主题以使公共深色表头配置真正生效。
            this._variables.BackgroundColor = FireflyTheme.ContentBack;
            this._variables.EnableHeadersVisualStyles = false;
            this._variables.GridColor = FireflyTheme.GridLine;
            this._variables.DefaultCellStyle.BackColor = FireflyTheme.ContentBack;
            this._variables.DefaultCellStyle.ForeColor = FireflyTheme.Text;
            this._variables.DefaultCellStyle.SelectionBackColor = FireflyTheme.SelectionBack;
            this._variables.DefaultCellStyle.SelectionForeColor = FireflyTheme.SelectionText;
            this._variables.AlternatingRowsDefaultCellStyle.BackColor = FireflyTheme.GridRowAlt;
            this._variables.ColumnHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            this._variables.ColumnHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            this._variables.RowHeadersDefaultCellStyle.BackColor = FireflyTheme.GridHeaderBack;
            this._variables.RowHeadersDefaultCellStyle.ForeColor = FireflyTheme.GridHeaderText;
            this._variables.AllowUserToAddRows = true;
            this._variables.AllowUserToDeleteRows = true;
            this._variables.AllowUserToOrderColumns = false;
            this._variables.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this._sourceKind.HeaderText = "来源";
            this._sourceKind.Name = "_sourceKind";
            this._sourceKey.HeaderText = "逻辑键";
            this._sourceKey.Name = "_sourceKey";
            this._sourceKey.SortMode = DataGridViewColumnSortMode.NotSortable;
            this._sourceSample.HeaderText = "人工示例";
            this._sourceSample.Name = "_sourceSample";
            this._sourceSample.SortMode = DataGridViewColumnSortMode.NotSortable;
            this._variables.Columns.AddRange(new DataGridViewColumn[] { this._sourceKind, this._sourceKey, this._sourceSample });
            // 底部反馈允许省略长文本，完整状态由现有提示组件同步提供。
            this._status.Dock = DockStyle.Fill;
            this._status.AutoEllipsis = true;
            this._status.AccessibleName = "文字属性反馈";
            this._status.ForeColor = Color.FromArgb(225, 182, 118);
            this._apply.Dock = DockStyle.Fill;
            this._apply.Text = "应用全部文字属性";
            this._apply.AccessibleName = this._apply.Text;
            // 5、使用应用共享字体及正文色，不创建新的字体资源或独立主题。
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._root);
            this.Name = "TextPropertiesControl";
            this.Size = new Size(420, 440);
            ((System.ComponentModel.ISupportInitialize)(this._variables)).EndInit();
            this._root.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
