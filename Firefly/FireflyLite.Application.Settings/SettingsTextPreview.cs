using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings
{
    /// <summary>系统设置中的普通 JSON 文本查看区域，仅展示本地原文及通用 JSON 层级，不解释业务字段或执行配置。</summary>
    internal sealed class SettingsTextPreview : UserControl
    {
        #region 字段

        /// <summary>普通文本文件预览的字节上限。</summary>
        private const int MaxBytes = 256 * 1024;

        /// <summary>层级预览的最大节点数，超限时保留原文。</summary>
        private const int MaxNodes = 1000;

        /// <summary>通用树形浏览的最大 JSON 嵌套深度。</summary>
        private const int MaxDepth = 32;

        /// <summary>当前预览文件名称或空状态说明。</summary>
        private readonly MutedLabel _status;

        /// <summary>只读原文；不绑定设备、算子或工程模型。</summary>
        private readonly TextBox _text;

        /// <summary>只读通用 JSON 层级树，不持有业务模型。</summary>
        private readonly OutlineTreeView _tree;

        /// <summary>选中节点的完整通用 JSON 内容，仅供阅读。</summary>
        private readonly TextBox _nodeDetail;

        /// <summary>原文与通用层级的显示切换。</summary>
        private readonly PageTabControl _views;

        /// <summary>原文页，用于语法不支持时自动回退。</summary>
        private readonly TabPage _rawPage;

        /// <summary>层级页，仅在构建完整树后显示有效节点。</summary>
        private readonly TabPage _treePage;

        /// <summary>当前成功读取的文件路径，独立于错误或查找提示。</summary>
        private readonly TextBox _filePath;

        /// <summary>当前页签独立的普通原文查找输入。</summary>
        private readonly TextBox _searchText;

        /// <summary>原文查找按钮，仅存在可读文本和关键字时启用。</summary>
        private readonly SecondaryButton _findNext;

        /// <summary>复制原文按钮，仅复制当前显示的文本，不修改文件。</summary>
        private readonly SecondaryButton _copyRaw;

        /// <summary>复制节点按钮，仅复制当前显示的通用节点文字。</summary>
        private readonly SecondaryButton _copyNode;

        #endregion

        #region 构造与普通浏览

        /// <summary>初始化独立的只读文本预览，复用现有公共控件和主题。</summary>
        internal SettingsTextPreview()
        {
            Dock = DockStyle.Fill;
            BackColor = FireflyTheme.ContentBack;
            Font = FireflyTheme.UiFont;
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                BackColor = FireflyTheme.ContentBack, Padding = new Padding(10)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, WrapContents = true
            };
            var open = new SecondaryButton { Text = "打开 JSON（只读）", AutoSize = true };
            open.Name = "openJson";
            open.AccessibleName = open.Text;
            open.Click += OpenFile;
            toolbar.Controls.Add(open);
            var clear = new SecondaryButton { Text = "清空预览", AutoSize = true };
            clear.AccessibleName = clear.Text;
            clear.Click += (sender, args) => ClearPreview();
            toolbar.Controls.Add(clear);
            _copyRaw = new SecondaryButton { Name = "copyJsonRaw", Text = "复制原文", AutoSize = true, Enabled = false };
            _copyRaw.AccessibleName = _copyRaw.Text;
            _copyRaw.Click += (sender, args) => CopyDisplayedText(_text.Text);
            toolbar.Controls.Add(_copyRaw);
            _copyNode = new SecondaryButton { Name = "copyJsonNode", Text = "复制节点", AutoSize = true, Enabled = false };
            _copyNode.AccessibleName = _copyNode.Text;
            _copyNode.Click += (sender, args) => CopyDisplayedText(_nodeDetail.Text);
            toolbar.Controls.Add(_copyNode);

            // 文件路径与临时提示分开，失败时仍能确认正在浏览哪份文件。
            _filePath = new TextBox
            {
                Name = "jsonFilePath", Dock = DockStyle.Fill, ReadOnly = true,
                BackColor = FireflyTheme.ContentBack, ForeColor = FireflyTheme.Text,
                AccessibleName = "当前预览文件完整路径", Margin = new Padding(3, 4, 3, 4)
            };
            var searchBar = new FlowLayoutPanel
            {
                Name = "jsonSearchBar", Dock = DockStyle.Fill, AutoSize = true, WrapContents = true
            };
            _searchText = new TextBox
            {
                Name = "jsonSearchText", Width = 112,
                BackColor = FireflyTheme.ContentBack, ForeColor = FireflyTheme.Text,
                AccessibleName = "原文查找关键字"
            };
            _findNext = new SecondaryButton
            {
                Name = "findNextJson", Text = "查找下一个", AutoSize = true, Enabled = false
            };
            _findNext.AccessibleName = _findNext.Text;
            _findNext.Click += (sender, args) => FindNext();
            searchBar.Controls.Add(_searchText);
            searchBar.Controls.Add(_findNext);

            _text = new TextBox
            {
                Name = "jsonText", Dock = DockStyle.Fill, Multiline = true,
                ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both,
                BackColor = FireflyTheme.ContentBack, ForeColor = FireflyTheme.Text,
                AccessibleName = "JSON 文件原文", Font = FireflyTheme.UiFont
            };
            // 原文始终保留；层级树只是辅助阅读，不覆盖原始文本。
            _tree = new OutlineTreeView
            {
                Name = "jsonTree", Dock = DockStyle.Fill, LabelEdit = false,
                AccessibleName = "只读 JSON 层级"
            };
            _views = new PageTabControl { Dock = DockStyle.Fill, ItemSize = new Size(92, 28) };
            _rawPage = new TabPage("原文");
            _treePage = new TabPage("层级");
            _rawPage.Controls.Add(_text);
            // 上方保留紧凑层级，下方提供可选择、可滚动的完整节点文字。
            var treeLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = FireflyTheme.ContentBack
            };
            treeLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            treeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            treeLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            var detailCaption = new MutedLabel { Text = "选中节点内容（只读，格式化显示）", UseMnemonic = false };
            _nodeDetail = new TextBox
            {
                Name = "jsonNodeDetail", Dock = DockStyle.Fill, ReadOnly = true,
                Multiline = true, WordWrap = false, ScrollBars = ScrollBars.Both,
                BackColor = FireflyTheme.ContentBack, ForeColor = FireflyTheme.Text,
                Font = FireflyTheme.UiFont, AccessibleName = "选中节点内容"
            };
            _tree.AfterSelect += (sender, args) => ShowNodeDetail(args.Node);
            treeLayout.Controls.Add(_tree, 0, 0);
            treeLayout.Controls.Add(detailCaption, 0, 1);
            treeLayout.Controls.Add(_nodeDetail, 0, 2);
            _treePage.Controls.Add(treeLayout);
            _views.TabPages.Add(_rawPage);
            _views.TabPages.Add(_treePage);
            _status = new MutedLabel
            {
                Name = "jsonStatus", Dock = DockStyle.Fill,
                UseMnemonic = false, Text = "未打开文件；仅浏览文本，不导入或执行配置。"
            };
            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(_filePath, 0, 1);
            layout.Controls.Add(searchBar, 0, 2);
            layout.Controls.Add(_views, 0, 3);
            layout.Controls.Add(_status, 0, 4);
            Controls.Add(layout);

            // 所有字段初始化后才注册状态更新事件；两页不共享查找或路径状态。
            _searchText.TextChanged += (sender, args) => UpdateBrowseCommands();
            _searchText.KeyDown += OnSearchKeyDown;
            UpdateBrowseCommands();
        }

        /// <summary>由用户显式选择普通 JSON 文本，取消时保留现有预览。</summary>
        /// <param name="sender">打开按钮。</param>
        /// <param name="e">点击事件。</param>
        private void OpenFile(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "JSON 文件 (*.json)|*.json",
                CheckFileExists = true, Multiselect = false, RestoreDirectory = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                TryPreviewFile(dialog.FileName);
            }
        }

        /// <summary>读取有限长度的 UTF-8 原文及通用层级，不解析业务语义、不加载程序集、不修改文件。</summary>
        /// <param name="path">用户明确选择的普通文本文件。</param>
        /// <returns>成功替换预览为 true，失败保留旧原文为 false。</returns>
        internal bool TryPreviewFile(string path)
        {
            try
            {
                if (!string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("仅支持 JSON 扩展名的普通文本。");
                string fullPath = Path.GetFullPath(path);
                string candidate;
                // 1、在同一只读流内检查长度并读取，避免无界分配或修改原文件。
                using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length <= 0 || stream.Length > MaxBytes)
                        throw new InvalidDataException("文件为空或超过 256 KiB 预览上限。");
                    var bytes = new byte[(int)stream.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int count = stream.Read(bytes, offset, bytes.Length - offset);
                        if (count == 0) throw new EndOfStreamException();
                        offset += count;
                    }
                    if (stream.ReadByte() != -1) throw new InvalidDataException("文件读取期间发生变化。");
                    // 2、严格解码 UTF-8；BOM 仅为编码标记，不显示在文本开头。
                    candidate = new UTF8Encoding(false, true).GetString(bytes);
                    if (candidate.Length > 0 && candidate[0] == '\uFEFF') candidate = candidate.Substring(1);
                    if (string.IsNullOrWhiteSpace(candidate)) throw new InvalidDataException("文件没有可显示的内容。");
                }
                // 3、完整读取成功后才替换可见内容，不生成任何业务数据。
                var root = TryBuildTree(candidate);
                _text.Text = candidate;
                _text.Select(0, 0);
                _filePath.Text = fullPath;
                ReplaceTree(root);
                _views.SelectedTab = root == null ? _rawPage : _treePage;
                _status.Text = Path.GetFileName(path) + (root == null
                    ? " · 仅原文（层级无法显示或超限）"
                    : " · 通用只读层级（非业务校验）");
                UpdateBrowseCommands();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                _status.Text = "读取失败；保留原预览。仅支持有限长度的 UTF-8 JSON 文本。";
                return false;
            }
        }

        /// <summary>只清除当前显示区，不修改文件或其他页签。</summary>
        private void ClearPreview()
        {
            _text.Clear();
            _filePath.Clear();
            _searchText.Clear();
            ReplaceTree(null);
            _views.SelectedTab = _rawPage;
            _status.Text = "未打开文件；仅浏览文本，不导入或执行配置。";
            UpdateBrowseCommands();
        }

        #endregion

        #region 普通文件信息与原文查找

        /// <summary>根据当前只读显示内容同步浏览按钮可用性。</summary>
        private void UpdateBrowseCommands()
        {
            _copyRaw.Enabled = _text.TextLength > 0;
            _copyNode.Enabled = _nodeDetail.TextLength > 0;
            _findNext.Enabled = _copyRaw.Enabled && _searchText.TextLength > 0;
        }

        /// <summary>回车查找下一处普通文字，不执行或解释 JSON 字段。</summary>
        /// <param name="sender">查找输入框。</param>
        /// <param name="e">按键参数。</param>
        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (_findNext.Enabled) FindNext();
        }

        /// <summary>忽略大小写查找下一处文字，到末尾后从开头继续。</summary>
        /// <returns>找到文字为 true；无匹配或无有效输入为 false。</returns>
        private bool FindNext()
        {
            string query = _searchText.Text;
            string source = _text.Text;
            if (query.Length == 0 || source.Length == 0) return false;

            // 1、从当前选区末尾开始；如果已到末尾则回到原文开头。
            int start = Math.Min(source.Length, _text.SelectionStart + _text.SelectionLength);
            int index = source.IndexOf(query, start, StringComparison.OrdinalIgnoreCase);
            if (index < 0 && start > 0)
                index = source.IndexOf(query, StringComparison.OrdinalIgnoreCase);

            // 2、没有匹配时保留已有选区、原文及文件身份。
            if (index < 0)
            {
                _status.Text = "原文中未找到匹配文字。";
                return false;
            }

            // 3、定位只读原文中的匹配项，不修改文本或节点内容。
            _views.SelectedTab = _rawPage;
            _text.HideSelection = false;
            _text.Select(index, query.Length);
            _text.ScrollToCaret();
            _status.Text = "已定位原文匹配文字；可继续查找。";
            return true;
        }

        /// <summary>用户点击复制时仅复制显示文字；剪贴板不可用时明确提示。</summary>
        /// <param name="text">当前原文或通用节点显示内容。</param>
        private void CopyDisplayedText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                Clipboard.SetText(text, TextDataFormat.UnicodeText);
                _status.Text = "已复制显示文字；未修改原文件。";
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException ||
                ex is System.Threading.ThreadStateException)
            {
                _status.Text = "剪贴板暂不可用；原文件未修改。";
            }
        }

        #endregion

        #region 通用层级展示

        /// <summary>尝试建立完整的普通 JSON 层级；不识别任何特定字段或执行顺序。</summary>
        /// <param name="text">已经读取的原文。</param>
        /// <returns>可显示的根节点；不支持、重复键、超限或解析失败返回 null。</returns>
        private static TreeNode TryBuildTree(string text)
        {
            try
            {
                using (var source = new StringReader(text))
                using (var reader = new JsonTextReader(source))
                {
                    // 1、只读取通用 JSON token；禁止日期自动解释，限制深度。
                    //    不使用对象反序列化，不启用类型名处理，也不加载程序集。
                    reader.DateParseHandling = DateParseHandling.None;
                    reader.MaxDepth = MaxDepth;
                    var token = JToken.Load(reader, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });
                    if (reader.Read()) return null;

                    // 2、先构建完整候选树，超限或失败时不发布部分层级。
                    int count = 0;
                    return BuildNode("根", token, ref count);
                }
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidDataException ||
                ex is ArgumentException || ex is OverflowException)
            {
                return null;
            }
        }

        /// <summary>递归生成有数量上限的普通展示节点；数组保持文件顺序。</summary>
        /// <param name="label">属性名称或数组下标。</param>
        /// <param name="token">当前通用 JSON token。</param>
        /// <param name="count">已经建立的节点计数。</param>
        /// <returns>普通只读树节点。</returns>
        private static TreeNode BuildNode(string label, JToken token, ref int count)
        {
            if (++count > MaxNodes) throw new InvalidDataException("层级节点超限。");
            // 保存当前通用 token 的引用，不为各节点重复保存整份序列化文本。
            var node = new TreeNode(Shorten(label)) { Tag = token };
            if (token is JObject obj)
            {
                node.Text += " · 对象";
                foreach (var property in obj.Properties())
                    node.Nodes.Add(BuildNode(property.Name, property.Value, ref count));
            }
            else if (token is JArray array)
            {
                node.Text += " · 数组 (" + array.Count + ")";
                for (int i = 0; i < array.Count; i++)
                    node.Nodes.Add(BuildNode("[" + i + "]", array[i], ref count));
            }
            else
            {
                // 叶节点仅显示 token 的简略文本；精确字面表示以原文页为准。
                node.Text += " : " + Shorten(token.ToString(Formatting.None));
            }
            return node;
        }

        /// <summary>限制节点单行显示长度；完整内容始终在原文页。</summary>
        /// <param name="value">待显示文字。</param>
        /// <returns>适合树节点的一行简略文字。</returns>
        private static string Shorten(string value)
        {
            value = value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
            return value.Length <= 160 ? value : value.Substring(0, 160) + "…";
        }

        /// <summary>替换当前层级树，失败时清除旧节点，避免串文件。</summary>
        /// <param name="root">新根节点；null 表示没有可显示层级。</param>
        private void ReplaceTree(TreeNode root)
        {
            _tree.BeginUpdate();
            try
            {
                // 清除旧节点及详情，防止文件切换后显示旧数据。
                _nodeDetail.Clear();
                _tree.Nodes.Clear();
                UpdateBrowseCommands();
                if (root != null)
                {
                    _tree.Nodes.Add(root);
                    root.Expand();
                    _tree.SelectedNode = root;
                    ShowNodeDetail(root);
                }
            }
            finally { _tree.EndUpdate(); }
        }

        /// <summary>显示当前通用节点的完整格式化内容；文件原始字面形式仍以原文页为准。</summary>
        /// <param name="node">当前选中节点；无节点时清空详情。</param>
        private void ShowNodeDetail(TreeNode node)
        {
            var token = node?.Tag as JToken;
            _nodeDetail.Text = token == null ? string.Empty : token.ToString(Formatting.Indented);
            UpdateBrowseCommands();
        }

        #endregion
    }
}
