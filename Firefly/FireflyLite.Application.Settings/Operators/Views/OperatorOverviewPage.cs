using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Windows.Forms;
using FireflyLite.Application.Settings.Operators.Services;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.Operators.Views
{
    /// <summary>
    /// 2D / 3D 算子配置页面。支持离线 JSON 编辑与保存，不加载 DLL、不执行视觉算子。
    /// 算子级 enabled 只在算子列表中维护；参数对象没有独立使能字段。
    /// </summary>
    internal sealed class OperatorOverviewPage : UserControl
    {
        #region 页面状态

        /// <summary>当前页面维度，2D 与 3D 使用各自独立的 JSON 草稿。</summary>
        private readonly string _dimension;

        /// <summary>只读 JSON 原文浏览器，导入成功后显示相同文件。</summary>
        private readonly SettingsTextPreview _document;

        /// <summary>当前配置的内存副本；编辑期间不直接写源文件。</summary>
        private JObject _root;

        /// <summary>最近一次成功导入或保存的文件路径。</summary>
        private string _currentPath;

        /// <summary>是否存在尚未保存的界面修改。</summary>
        private bool _dirty;

        /// <summary>当前选中的算子 JSON 对象。</summary>
        private JObject _selectedOperator;

        /// <summary>刷新 ListView 时抑制 ItemChecked 回写。</summary>
        private bool _refreshingList;

        /// <summary>刷新动态属性时抑制控件事件回写。</summary>
        private bool _refreshingFields;

        /// <summary>算子实例列表；复选框对应算子级 enabled。</summary>
        private ListView _operatorList;

        /// <summary>当前算子的 DLL 函数名输入框。</summary>
        private TextBox _functionName;

        /// <summary>当前算子参数动态编辑行。</summary>
        private FlowLayoutPanel _parameterRows;

        /// <summary>参数列表的新增按钮。</summary>
        private SecondaryButton _addParameterButton;

        /// <summary>顶部导入、保存、另存为按钮。</summary>
        private SecondaryButton _importButton, _saveButton, _saveAsButton;

        /// <summary>页面当前文件及草稿状态。</summary>
        private MutedLabel _status;

        #endregion

        #region 构造方法

        /// <summary>建立独立算子配置编辑页，保留右侧预览及左侧原文资料浏览。</summary>
        /// <param name="dimension">页面维度，只能为 2D 或 3D。</param>
        /// <param name="split">本页独立的资料及显示分栏。</param>
        /// <param name="document">本页独立的只读 JSON 原文浏览器。</param>
        internal OperatorOverviewPage(string dimension, SplitContainer split, Control document)
        {
            if (dimension != "2D" && dimension != "3D")
                throw new ArgumentException("算子页面维度只能为 2D 或 3D。", nameof(dimension));
            if (split == null) throw new ArgumentNullException(nameof(split));
            _dimension = dimension;
            _document = document as SettingsTextPreview ??
                throw new ArgumentException("JSON 资料控件类型不正确。", nameof(document));
            _root = OperatorJsonSchema.CreateEmpty(dimension);

            Name = "operatorPage" + dimension;
            Dock = DockStyle.Fill;
            BackColor = FireflyTheme.ContentBack;
            Font = FireflyTheme.UiFont;

            // 1、顶部文件栏提供真实的本地 JSON 导入、保存及另存为入口。
            var layout = new TableLayoutPanel
            {
                Name = "operatorLayout", Dock = DockStyle.Fill, ColumnCount = 1,
                RowCount = 3, Padding = new Padding(6), BackColor = FireflyTheme.ContentBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var header = new FlowLayoutPanel
            {
                Name = "operatorFileBar", Dock = DockStyle.Fill, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true
            };
            header.Controls.Add(new BodyLabel
            {
                Text = dimension + " 算子配置", Margin = new Padding(4, 8, 10, 4)
            });
            _importButton = new SecondaryButton { Name = "importOperatorJson", Text = "导入 JSON", AutoSize = true };
            _saveButton = new SecondaryButton { Name = "saveOperator", Text = "保存", AutoSize = true, Enabled = false };
            _saveAsButton = new SecondaryButton { Name = "saveOperatorAs", Text = "另存为", AutoSize = true, Enabled = true };
            var browse = new SecondaryButton { Name = "browseDocuments", Text = "浏览原文", AutoSize = true };
            var execute = CreateUnavailableButton("executeOperators", "执行全部");
            var step = CreateUnavailableButton("stepOperator", "单步执行");
            var viewOnly = new CheckBox
            {
                Name = "viewOnly", Text = "仅显示预览", AccessibleName = "仅显示普通预览",
                AutoSize = true, Font = FireflyTheme.UiFont, ForeColor = FireflyTheme.Text,
                Margin = new Padding(8, 8, 4, 4)
            };
            header.Controls.Add(_importButton);
            header.Controls.Add(_saveButton);
            header.Controls.Add(_saveAsButton);
            header.Controls.Add(browse);
            header.Controls.Add(execute);
            header.Controls.Add(step);
            header.Controls.Add(viewOnly);

            // 2、左侧提供算子编辑和原始 JSON 浏览两个页签，右侧仍由调用方持有预览控件。
            var tabs = new PageTabControl
            {
                Name = "operatorDetailTabs", Dock = DockStyle.Fill, ItemSize = new Size(92, 28)
            };
            var overview = new TabPage("算子编辑") { Name = "operatorOverview" };
            var documentsPage = new TabPage("资料浏览") { Name = "operatorDocuments" };
            overview.Controls.Add(CreateOverview());
            split.Panel1.Controls.Remove(document);
            documentsPage.Controls.Add(document);
            tabs.TabPages.Add(overview);
            tabs.TabPages.Add(documentsPage);
            split.Panel1.Controls.Add(tabs);

            _status = new MutedLabel
            {
                Name = "operatorPageStatus", Dock = DockStyle.Fill, UseMnemonic = false,
                Text = "尚未导入配置；可以新增本地算子草稿。视觉执行服务未接入。"
            };
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(split, 0, 1);
            layout.Controls.Add(_status, 0, 2);
            Controls.Add(layout);

            // 3、绑定页面事件；所有修改只作用于当前维度的内存 JSON 草稿。
            _importButton.Click += (sender, args) => ImportJsonWithDialog();
            _saveButton.Click += (sender, args) => SaveCurrent();
            _saveAsButton.Click += (sender, args) => SaveAsWithDialog();
            browse.Click += (sender, args) =>
            {
                viewOnly.Checked = false;
                tabs.SelectedTab = documentsPage;
            };
            viewOnly.CheckedChanged += (sender, args) => split.Panel1Collapsed = viewOnly.Checked;
            RefreshOperatorList(null);
            UpdateFileCommands();
        }

        #endregion

        #region 算子列表及属性布局

        /// <summary>创建算子列表、顺序管理、函数名和动态参数编辑区域。</summary>
        /// <returns>由「算子编辑」页签拥有的编辑布局。</returns>
        private Control CreateOverview()
        {
            var layout = new TableLayoutPanel
            {
                Name = "operatorOverviewLayout", Dock = DockStyle.Fill, ColumnCount = 1,
                RowCount = 3, Padding = new Padding(6), BackColor = FireflyTheme.ContentBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var commands = new FlowLayoutPanel
            {
                Name = "operatorListToolbar", Dock = DockStyle.Fill, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true
            };
            commands.Controls.Add(new BodyLabel
            {
                Text = "算子列表", Font = FireflyTheme.SectionTitleFont,
                Margin = new Padding(4, 8, 10, 4)
            });
            commands.Controls.Add(CreateButton("addOperator", "新增算子", true, AddOperator));
            commands.Controls.Add(CreateButton("removeOperator", "删除", false, RemoveSelectedOperator));
            commands.Controls.Add(CreateButton("moveOperatorUp", "上移", false, () => MoveSelectedOperator(-1)));
            commands.Controls.Add(CreateButton("moveOperatorDown", "下移", false, () => MoveSelectedOperator(1)));

            var editorSplit = new SplitContainer
            {
                Name = "operatorEditorSplit", Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal, Size = new Size(420, 520),
                SplitterWidth = 5, Panel1MinSize = 110, Panel2MinSize = 190,
                SplitterDistance = 175, BackColor = FireflyTheme.ContentBack
            };
            _operatorList = new ListView
            {
                Name = "operatorList", Dock = DockStyle.Fill, View = View.Details,
                CheckBoxes = true, FullRowSelect = true, MultiSelect = false,
                HideSelection = false, HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BackColor = FireflyTheme.ReferenceCanvasBack, ForeColor = FireflyTheme.Text,
                BorderStyle = BorderStyle.FixedSingle
            };
            _operatorList.Columns.Add("序号", 52, HorizontalAlignment.Center);
            _operatorList.Columns.Add("DLL 函数名", 250, HorizontalAlignment.Left);
            editorSplit.Panel1.Controls.Add(_operatorList);

            var properties = CreatePropertiesPanel();
            properties.Name = "operatorProperties";
            editorSplit.Panel2.Controls.Add(properties);

            var footer = new FlowLayoutPanel
            {
                Name = "operatorOverviewFooter", Dock = DockStyle.Fill,
                AutoSize = true, WrapContents = true
            };
            var apply = CreateUnavailableButton("applyOperator", "应用 / 执行当前算子");
            footer.Controls.Add(apply);
            footer.Controls.Add(new MutedLabel
            {
                Name = "operatorExecutionNotice",
                Text = "执行与单步结果需接入视觉服务后启用。",
                AutoSize = true, Margin = new Padding(8, 8, 4, 4)
            });

            layout.Controls.Add(commands, 0, 0);
            layout.Controls.Add(editorSplit, 0, 1);
            layout.Controls.Add(footer, 0, 2);

            _operatorList.ItemChecked += OnOperatorItemChecked;
            _operatorList.SelectedIndexChanged += OnOperatorSelectionChanged;
            return layout;
        }

        /// <summary>创建当前算子的 DLL 函数名和动态参数编辑区。</summary>
        private Control CreatePropertiesPanel()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                BackColor = FireflyTheme.ContentBack, Padding = new Padding(4)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var functionPanel = new TableLayoutPanel
            {
                Name = "operatorFunctionPanel", Dock = DockStyle.Fill,
                ColumnCount = 2, RowCount = 2, AutoSize = true,
                BackColor = FireflyTheme.ContentBack
            };
            functionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            functionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            functionPanel.Controls.Add(new MutedLabel { Text = "DLL 函数名", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            _functionName = CreateEditorTextBox("operatorFunctionName");
            _functionName.Enabled = false;
            functionPanel.Controls.Add(_functionName, 1, 0);
            functionPanel.Controls.Add(new MutedLabel
            {
                Name = "operatorEnableHint", Text = "使能状态由上方算子列表复选框控制（不是参数使能）。",
                AutoSize = true
            }, 0, 1);
            functionPanel.SetColumnSpan(functionPanel.GetControlFromPosition(0, 1), 2);

            var parameterHeader = new FlowLayoutPanel
            {
                Name = "operatorParameterToolbar", Dock = DockStyle.Fill,
                AutoSize = true, WrapContents = true
            };
            parameterHeader.Controls.Add(new BodyLabel
            {
                Text = "当前算子参数", Font = FireflyTheme.SectionTitleFont,
                Margin = new Padding(2, 7, 8, 4)
            });
            _addParameterButton = CreateButton("addParameter", "新增参数", false, AddParameter);
            parameterHeader.Controls.Add(_addParameterButton);

            var scroll = new Panel
            {
                Name = "operatorParameterScroll", Dock = DockStyle.Fill,
                AutoScroll = true, BackColor = FireflyTheme.ContentBack
            };
            _parameterRows = new FlowLayoutPanel
            {
                Name = "operatorParameterRows", Dock = DockStyle.Top,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown, WrapContents = false,
                BackColor = FireflyTheme.ContentBack
            };
            scroll.Controls.Add(_parameterRows);
            _parameterRows.SizeChanged += (sender, args) => ResizeParameterRows();

            layout.Controls.Add(functionPanel, 0, 0);
            layout.Controls.Add(parameterHeader, 0, 1);
            layout.Controls.Add(new MutedLabel
            {
                Name = "operatorParameterHint",
                Text = "参数类型：string / integer / number / boolean；单位和数值范围来自配置文件。",
                AutoSize = true
            }, 0, 2);
            layout.Controls.Add(scroll, 0, 3);

            _functionName.TextChanged += OnFunctionNameChanged;
            return layout;
        }

        #endregion

        #region 列表交互

        /// <summary>创建页面内通用按钮。</summary>
        private static SecondaryButton CreateButton(string name, string text, bool enabled, Action action)
        {
            var button = new SecondaryButton
            {
                Name = name, Text = text, AutoSize = true, Enabled = enabled,
                AccessibleName = text, Margin = new Padding(3)
            };
            button.Click += (sender, args) => action();
            return button;
        }

        /// <summary>创建明确不可用的视觉执行按钮，不绑定任何执行事件。</summary>
        private static SecondaryButton CreateUnavailableButton(string name, string text)
        {
            return new SecondaryButton
            {
                Name = name, Text = text, AutoSize = true, Enabled = false,
                AccessibleName = text + "（视觉服务未接入）"
            };
        }

        /// <summary>刷新算子列表；保留传入的对象引用作为当前选择。</summary>
        private void RefreshOperatorList(JObject selected)
        {
            _refreshingList = true;
            _operatorList.BeginUpdate();
            try
            {
                _operatorList.Items.Clear();
                JArray operators = (JArray)_root["operators"];
                foreach (JObject op in operators)
                {
                    string functionName = (string)op["dllFunctionName"] ?? string.Empty;
                    var item = new ListViewItem(((int)op["sequence"]).ToString(CultureInfo.InvariantCulture))
                    {
                        Tag = op,
                        Checked = (bool)op["enabled"]
                    };
                    item.SubItems.Add(string.IsNullOrWhiteSpace(functionName) ? "（未填写函数名）" : functionName);
                    _operatorList.Items.Add(item);
                    if (ReferenceEquals(op, selected))
                    {
                        item.Selected = true;
                        item.Focused = true;
                    }
                }
                if (selected != null && _operatorList.SelectedItems.Count > 0)
                    _operatorList.SelectedItems[0].EnsureVisible();
            }
            finally
            {
                _operatorList.EndUpdate();
                _refreshingList = false;
            }

            _selectedOperator = selected;
            BindSelectedOperator();
            UpdateListCommands();
        }

        /// <summary>算子列表勾选发生变化时，仅更新当前算子的 enabled 字段。</summary>
        private void OnOperatorItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_refreshingList || !(e.Item.Tag is JObject)) return;
            JObject op = (JObject)e.Item.Tag;
            op["enabled"] = e.Item.Checked;
            MarkDirty("算子使能已修改；使能属于算子实例。");
        }

        /// <summary>切换列表选择时重建对应的动态参数编辑行。</summary>
        private void OnOperatorSelectionChanged(object sender, EventArgs e)
        {
            if (_refreshingList) return;
            _selectedOperator = _operatorList.SelectedItems.Count == 0
                ? null : _operatorList.SelectedItems[0].Tag as JObject;
            BindSelectedOperator();
            UpdateListCommands();
        }

        /// <summary>根据当前选择更新函数名和参数控件。</summary>
        private void BindSelectedOperator()
        {
            _refreshingFields = true;
            _parameterRows.SuspendLayout();
            try
            {
                _functionName.Text = _selectedOperator == null
                    ? string.Empty : (string)_selectedOperator["dllFunctionName"] ?? string.Empty;
                _functionName.Enabled = _selectedOperator != null;
                _addParameterButton.Enabled = _selectedOperator != null;
                while (_parameterRows.Controls.Count > 0)
                    _parameterRows.Controls[0].Dispose();

                if (_selectedOperator == null)
                {
                    _parameterRows.Controls.Add(new MutedLabel
                    {
                        Name = "noOperatorSelected",
                        Text = "请选择一个算子，查看或编辑其 DLL 函数名和参数。",
                        AutoSize = true, Margin = new Padding(8)
                    });
                    return;
                }

                JArray parameters = (JArray)_selectedOperator["parameters"];
                foreach (JObject parameter in parameters)
                    _parameterRows.Controls.Add(CreateParameterRow(parameter));
            }
            finally
            {
                _parameterRows.ResumeLayout(true);
                _refreshingFields = false;
            }
            ResizeParameterRows();
        }

        /// <summary>根据列表宽度同步参数卡片宽度，避免窗口缩小时输入控件被裁切。</summary>
        private void ResizeParameterRows()
        {
            if (_parameterRows == null) return;
            int width = Math.Max(300, _parameterRows.ClientSize.Width - 22);
            foreach (Control row in _parameterRows.Controls)
                row.Width = width;
        }

        /// <summary>根据当前选择更新删除和排序命令的可用状态。</summary>
        private void UpdateListCommands()
        {
            var layout = Controls.Find("operatorLayout", true);
            if (layout.Length == 0) return;
            var listToolbar = Controls.Find("operatorListToolbar", true);
            if (listToolbar.Length == 0) return;
            var operators = (JArray)_root["operators"];
            int index = _selectedOperator == null ? -1 : operators.IndexOf(_selectedOperator);
            listToolbar[0].Controls["removeOperator"].Enabled = index >= 0;
            listToolbar[0].Controls["moveOperatorUp"].Enabled = index > 0;
            listToolbar[0].Controls["moveOperatorDown"].Enabled = index >= 0 && index < operators.Count - 1;
        }

        /// <summary>函数名输入变化时回写当前算子 JSON 草稿，不触碰 DLL。</summary>
        private void OnFunctionNameChanged(object sender, EventArgs e)
        {
            if (_refreshingFields || _selectedOperator == null) return;
            _selectedOperator["dllFunctionName"] = _functionName.Text;
            if (_operatorList.SelectedItems.Count > 0)
                _operatorList.SelectedItems[0].SubItems[1].Text =
                    string.IsNullOrWhiteSpace(_functionName.Text) ? "（未填写函数名）" : _functionName.Text;
            MarkDirty("DLL 函数名已修改；尚未调用该函数。");
        }

        /// <summary>在当前文档末尾添加一个默认禁用的算子配置项。</summary>
        private void AddOperator()
        {
            JArray operators = (JArray)_root["operators"];
            var op = new JObject
            {
                ["sequence"] = operators.Count + 1,
                ["dllFunctionName"] = string.Empty,
                ["enabled"] = false,
                ["parameters"] = new JArray()
            };
            operators.Add(op);
            MarkDirty("已新增一个未配置函数名的禁用算子。");
            RefreshOperatorList(op);
        }

        /// <summary>删除当前选中的算子及其参数，不影响其他算子。</summary>
        private void RemoveSelectedOperator()
        {
            if (_selectedOperator == null) return;
            JArray operators = (JArray)_root["operators"];
            int index = operators.IndexOf(_selectedOperator);
            if (index < 0) return;
            operators.RemoveAt(index);
            RenumberOperators();
            JObject next = operators.Count == 0 ? null : (JObject)operators[Math.Min(index, operators.Count - 1)];
            MarkDirty("已删除选中的算子配置。");
            RefreshOperatorList(next);
        }

        /// <summary>按执行顺序上移或下移当前算子，并同步重排序号。</summary>
        /// <param name="direction">-1 上移，1 下移。</param>
        private void MoveSelectedOperator(int direction)
        {
            if (_selectedOperator == null) return;
            JArray operators = (JArray)_root["operators"];
            int index = operators.IndexOf(_selectedOperator);
            int target = index + direction;
            if (index < 0 || target < 0 || target >= operators.Count) return;

            // 先从原位置移除，再插入新位置；对象引用及其参数内容保持不变。
            operators.RemoveAt(index);
            operators.Insert(target, _selectedOperator);
            RenumberOperators();
            MarkDirty("算子执行顺序已调整。");
            RefreshOperatorList(_selectedOperator);
        }

        /// <summary>重排后统一写入连续的执行序号。</summary>
        private void RenumberOperators()
        {
            JArray operators = (JArray)_root["operators"];
            for (int i = 0; i < operators.Count; i++)
                ((JObject)operators[i])["sequence"] = i + 1;
        }

        #endregion

        #region 动态参数编辑

        /// <summary>为当前算子添加一项默认 string 参数。</summary>
        private void AddParameter()
        {
            if (_selectedOperator == null) return;
            JArray parameters = (JArray)_selectedOperator["parameters"];
            int index = parameters.Count + 1;
            string key;
            do { key = "parameter" + index++; }
            while (ContainsParameterKey(parameters, key));

            var parameter = new JObject
            {
                ["key"] = key,
                ["name"] = "参数 " + (parameters.Count + 1).ToString(CultureInfo.InvariantCulture),
                ["type"] = "string",
                ["value"] = string.Empty,
                ["unit"] = string.Empty
            };
            parameters.Add(parameter);
            MarkDirty("已新增参数；参数使能由所属算子统一控制。");
            BindSelectedOperator();
        }

        /// <summary>判断当前算子是否已经使用指定参数键。</summary>
        private static bool ContainsParameterKey(JArray parameters, string key)
        {
            foreach (JObject parameter in parameters)
                if (string.Equals((string)parameter["key"], key, StringComparison.Ordinal))
                    return true;
            return false;
        }

        /// <summary>建立一张动态参数卡片，按类型生成不同的值编辑控件。</summary>
        /// <param name="parameter">被编辑的参数 JSON 对象。</param>
        /// <returns>由滚动面板拥有的参数卡片。</returns>
        private Control CreateParameterRow(JObject parameter)
        {
            var row = new TableLayoutPanel
            {
                Name = "parameterRow_" + ((string)parameter["key"] ?? "unknown"),
                ColumnCount = 3, RowCount = 4, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = FireflyTheme.ReferenceCanvasBack,
                Padding = new Padding(6), Margin = new Padding(2, 2, 2, 8),
                Width = Math.Max(300, _parameterRows.ClientSize.Width - 22)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            for (int i = 0; i < 4; i++) row.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            row.Controls.Add(CreateFieldLabel("参数键"), 0, 0);
            row.Controls.Add(CreateFieldLabel("显示名称"), 1, 0);
            row.Controls.Add(CreateFieldLabel("参数类型"), 2, 0);

            var keyBox = CreateEditorTextBox("parameterKey");
            var nameBox = CreateEditorTextBox("parameterName");
            keyBox.Text = (string)parameter["key"] ?? string.Empty;
            nameBox.Text = (string)parameter["name"] ?? string.Empty;
            var typeBox = new ComboBox
            {
                Name = "parameterType", Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = FireflyTheme.PrimaryButton, ForeColor = FireflyTheme.Text
            };
            typeBox.Items.AddRange(new object[] { "string", "integer", "number", "boolean", "choice" });
            typeBox.SelectedItem = (string)parameter["type"];
            row.Controls.Add(keyBox, 0, 1);
            row.Controls.Add(nameBox, 1, 1);
            row.Controls.Add(typeBox, 2, 1);

            row.Controls.Add(CreateFieldLabel("参数值"), 0, 2);
            row.Controls.Add(CreateFieldLabel("单位"), 2, 2);
            var remove = CreateButton("removeParameter", "删除参数", true, () =>
            {
                ((JArray)_selectedOperator["parameters"]).Remove(parameter);
                MarkDirty("已删除当前参数。");
                BindSelectedOperator();
            });
            row.Controls.Add(remove, 1, 2);

            Control valueEditor = CreateParameterValueEditor(parameter);
            row.Controls.Add(valueEditor, 0, 3);
            row.SetColumnSpan(valueEditor, 2);
            var unitBox = CreateEditorTextBox("parameterUnit");
            unitBox.Text = (string)parameter["unit"] ?? string.Empty;
            row.Controls.Add(unitBox, 2, 3);

            keyBox.TextChanged += (sender, args) =>
            {
                if (_refreshingFields) return;
                parameter["key"] = keyBox.Text;
                row.Name = "parameterRow_" + keyBox.Text;
                MarkDirty("参数键已修改；保存时会检查同一算子内的键是否重复。");
            };
            nameBox.TextChanged += (sender, args) =>
            {
                if (_refreshingFields) return;
                parameter["name"] = nameBox.Text;
                MarkDirty("参数显示名称已修改。");
            };
            typeBox.SelectedIndexChanged += (sender, args) =>
            {
                if (_refreshingFields || typeBox.SelectedItem == null) return;
                string type = (string)typeBox.SelectedItem;

                // 1、Choice 的可选值来自算法定义；本页面不凭空生成选项，也不把显示名称当作值。
                JArray choices = parameter["choices"] as JArray;
                if (type == "choice" && (choices == null || choices.Count == 0))
                {
                    _refreshingFields = true;
                    typeBox.SelectedItem = (string)parameter["type"];
                    _refreshingFields = false;
                    _status.Text = "Choice 参数必须先由算子定义提供 choices 稳定选项，当前不能空建选项。";
                    return;
                }

                // 2、切换类型时移除不再适用的选项元数据，并写入合法默认值。
                if (type != "choice") parameter.Remove("choices");
                parameter["type"] = type;
                parameter["value"] = type == "choice"
                    ? (JToken)new JValue((string)choices[0]["value"])
                    : DefaultValue(type);
                MarkDirty("参数类型已修改，参数值已重置为对应类型默认值。");
                BindSelectedOperator();
            };
            unitBox.TextChanged += (sender, args) =>
            {
                if (_refreshingFields) return;
                parameter["unit"] = unitBox.Text;
                MarkDirty("参数单位已修改。");
            };
            return row;
        }

        /// <summary>按 string / integer / number / boolean / choice 类型创建真实的输入控件。</summary>
        private Control CreateParameterValueEditor(JObject parameter)
        {
            string type = (string)parameter["type"];
            JToken value = parameter["value"];
            if (type == "choice")
            {
                // 1、选择框显示本地化名称，但向配置写回稳定值，避免语言切换破坏工程。
                var combo = new ComboBox
                {
                    Name = "parameterChoiceValue", Dock = DockStyle.Fill,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = FireflyTheme.PrimaryButton,
                    ForeColor = FireflyTheme.Text,
                    DisplayMember = "Name"
                };
                JArray choices = parameter["choices"] as JArray;
                foreach (JObject choice in choices)
                    combo.Items.Add(new OperatorChoiceItem((string)choice["value"], (string)choice["name"]));
                string current = value == null ? string.Empty : (string)value;
                for (int i = 0; i < combo.Items.Count; i++)
                {
                    if (string.Equals(((OperatorChoiceItem)combo.Items[i]).Value, current, StringComparison.Ordinal))
                    {
                        combo.SelectedIndex = i;
                        break;
                    }
                }
                combo.SelectedIndexChanged += (sender, args) =>
                {
                    if (_refreshingFields || !(combo.SelectedItem is OperatorChoiceItem)) return;
                    parameter["value"] = ((OperatorChoiceItem)combo.SelectedItem).Value;
                    MarkDirty("选择参数值已修改。");
                };
                return combo;
            }

            if (type == "boolean")
            {
                var check = new CheckBox
                {
                    Name = "parameterBooleanValue", AutoSize = true,
                    Text = "true / false", ForeColor = FireflyTheme.Text,
                    Checked = value != null && value.Type == JTokenType.Boolean && value.Value<bool>()
                };
                check.CheckedChanged += (sender, args) =>
                {
                    if (_refreshingFields) return;
                    parameter["value"] = check.Checked;
                    MarkDirty("布尔参数值已修改。");
                };
                return check;
            }

            if (type == "integer" || type == "number")
            {
                decimal minimum = ReadOptionalBound(parameter["minimum"], -100000000m);
                decimal maximum = ReadOptionalBound(parameter["maximum"], 100000000m);
                if (minimum > maximum) { minimum = -100000000m; maximum = 100000000m; }
                decimal current = value == null ? 0m : value.Value<decimal>();
                current = Math.Max(minimum, Math.Min(maximum, current));
                var number = new NumberInput
                {
                    Name = "parameterNumericValue", Dock = DockStyle.Fill,
                    Minimum = minimum, Maximum = maximum,
                    DecimalPlaces = type == "integer" ? 0 : 4,
                    Increment = type == "integer" ? 1m : 0.1m,
                    Value = type == "integer" ? decimal.Truncate(current) : current,
                    ThousandsSeparator = false,
                    TextAlign = HorizontalAlignment.Right
                };
                number.ValueChanged += (sender, args) =>
                {
                    if (_refreshingFields) return;
                    parameter["value"] = type == "integer"
                        ? new JValue(decimal.ToInt64(number.Value))
                        : new JValue(number.Value);
                    MarkDirty("数值参数已修改。");
                };
                return number;
            }

            var text = CreateEditorTextBox("parameterStringValue");
            text.Text = value == null ? string.Empty : (string)value;
            text.TextChanged += (sender, args) =>
            {
                if (_refreshingFields) return;
                parameter["value"] = text.Text;
                MarkDirty("文本参数已修改。");
            };
            return text;
        }

        /// <summary>算子 Choice 选项的界面项；显示名称与工程稳定值分离。</summary>
        private sealed class OperatorChoiceItem
        {
            /// <summary>写入工程及传给视觉适配器的稳定值。</summary>
            public string Value { get; private set; }

            /// <summary>当前语言下显示给用户的名称。</summary>
            public string Name { get; private set; }

            /// <summary>创建一项只读的显示值与稳定值映射。</summary>
            public OperatorChoiceItem(string value, string name)
            {
                Value = value;
                Name = name;
            }
        }

        /// <summary>读取参数可选数值边界；缺失时使用界面允许的宽范围。</summary>
        private static decimal ReadOptionalBound(JToken token, decimal fallback)
        {
            if (token == null) return fallback;
            if (token.Type != JTokenType.Integer && token.Type != JTokenType.Float) return fallback;
            return token.Value<decimal>();
        }

        /// <summary>返回各类型参数的默认 JSON 值。</summary>
        private static JToken DefaultValue(string type)
        {
            switch (type)
            {
                case "integer": return new JValue(0);
                case "number": return new JValue(0.0m);
                case "boolean": return new JValue(false);
                default: return new JValue(string.Empty);
            }
        }

        /// <summary>创建深色主题的字段标签。</summary>
        private static MutedLabel CreateFieldLabel(string text)
        {
            return new MutedLabel
            {
                Text = text, AutoSize = true, UseMnemonic = false,
                Anchor = AnchorStyles.Left, Margin = new Padding(2, 5, 2, 2)
            };
        }

        /// <summary>创建深色主题的单行文本编辑框。</summary>
        private static TextBox CreateEditorTextBox(string name)
        {
            return new TextBox
            {
                Name = name, Dock = DockStyle.Fill,
                BackColor = FireflyTheme.PrimaryButton,
                ForeColor = FireflyTheme.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(2)
            };
        }

        #endregion

        #region JSON 文件持久化

        /// <summary>从本地文件导入并校验算子 JSON；失败时保留当前文档与选择。</summary>
        /// <param name="path">配置文件路径。</param>
        /// <returns>成功返回 true。</returns>
        internal bool TryLoadJsonFile(string path)
        {
            try
            {
                JObject candidate = OperatorJsonSchema.Load(path, _dimension);
                // 1、只有完整校验成功后才替换当前草稿，未知扩展字段随 JObject 保留。
                _root = candidate;
                _currentPath = path;
                _dirty = false;
                _document.TryPreviewFile(path);
                JObject first = ((JArray)_root["operators"]).Count == 0
                    ? null : (JObject)((JArray)_root["operators"])[0];
                RefreshOperatorList(first);
                _status.Text = _dimension + " 配置已导入，共 " +
                    ((JArray)_root["operators"]).Count.ToString(CultureInfo.InvariantCulture) +
                    " 个算子；当前只编辑配置，不执行视觉处理。";
                UpdateFileCommands();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidDataException || ex is JsonException ||
                ex is SecurityException || ex is OverflowException)
            {
                _status.Text = "导入 " + _dimension + " 算子 JSON 失败：" + ex.Message + "；当前草稿保持不变。";
                return false;
            }
        }

        /// <summary>校验并保存当前算子 JSON 草稿；不调用 DLL 或视觉执行服务。</summary>
        /// <param name="path">目标 JSON 文件路径。</param>
        /// <returns>保存成功返回 true。</returns>
        internal bool TrySaveJsonFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                // 1、保存前再次完整校验；非法草稿不覆盖任何文件。
                OperatorJsonSchema.Validate(_root, _dimension);
                File.WriteAllText(path, _root.ToString(Formatting.Indented), new UTF8Encoding(false));
                _currentPath = path;
                _dirty = false;
                _document.TryPreviewFile(path);
                _status.Text = _dimension + " 算子配置已保存；未加载 DLL，也未执行算子。";
                UpdateFileCommands();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidDataException || ex is JsonException ||
                ex is SecurityException || ex is OverflowException)
            {
                _status.Text = "保存 " + _dimension + " 算子 JSON 失败：" + ex.Message + "；原文件未被覆盖。";
                return false;
            }
        }

        /// <summary>显示导入文件对话框，存在未保存草稿时先征求确认。</summary>
        private void ImportJsonWithDialog()
        {
            if (_dirty && MessageBox.Show(this, "当前算子配置有未保存修改，继续导入会放弃这些修改。是否继续？",
                "导入算子 JSON", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var dialog = new OpenFileDialog
            {
                Filter = "算子配置 JSON (*.json)|*.json",
                CheckFileExists = true, Multiselect = false, RestoreDirectory = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) TryLoadJsonFile(dialog.FileName);
            }
        }

        /// <summary>保存到当前文件；尚未导入时自动转入另存为流程。</summary>
        private void SaveCurrent()
        {
            if (string.IsNullOrWhiteSpace(_currentPath))
            {
                SaveAsWithDialog();
                return;
            }
            TrySaveJsonFile(_currentPath);
        }

        /// <summary>显示另存为对话框并保存当前维度的 JSON 草稿。</summary>
        private void SaveAsWithDialog()
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = "算子配置 JSON (*.json)|*.json",
                DefaultExt = "json", AddExtension = true,
                FileName = _dimension.ToLowerInvariant() + "-operators.json",
                OverwritePrompt = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) TrySaveJsonFile(dialog.FileName);
            }
        }

        /// <summary>根据文档是否已修改更新保存按钮。</summary>
        private void UpdateFileCommands()
        {
            if (_saveButton != null)
                _saveButton.Enabled = _dirty && !string.IsNullOrWhiteSpace(_currentPath);
        }

        /// <summary>标记当前 JSON 草稿已修改，并同步保存按钮和页面状态。</summary>
        private void MarkDirty(string message)
        {
            _dirty = true;
            _status.Text = message + " 尚未保存；执行入口保持禁用。";
            UpdateFileCommands();
        }

        #endregion
    }
}
