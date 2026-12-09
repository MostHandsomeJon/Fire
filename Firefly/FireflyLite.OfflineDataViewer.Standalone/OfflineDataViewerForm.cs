using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineDataViewer.Standalone
{
    /// <summary>独立普通文本样本查看窗口。仅展示内置只读数据，不访问外部系统。</summary>
    internal sealed class OfflineDataViewerForm : Form
    {
        /// <summary>普通样本列表，当前选择仅决定显示内容。</summary>
        private readonly ItemListBox _resources = new ItemListBox
        {
            Dock = DockStyle.Fill, AccessibleName = "样本列表"
        };

        /// <summary>仅搜索当前窗口内置普通文本，不读取外部文件。</summary>
        private readonly InputTextBox _search = new InputTextBox
        {
            Width = 200, AccessibleName = "搜索样本"
        };

        /// <summary>当前窗口的样本数据及列表重建保护。</summary>
        private readonly System.Collections.Generic.List<Sample> _samples =
            new System.Collections.Generic.List<Sample>();
        private bool _refreshing;

        /// <summary>只读正文，保留原生文字选择和复制功能。</summary>
        private readonly InputTextBox _body = new InputTextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
            ScrollBars = ScrollBars.Vertical, AccessibleName = "样本正文"
        };

        /// <summary>普通文本样本的只读基本信息列表。</summary>
        private readonly DetailListView _details = new DetailListView
        {
            Dock = DockStyle.Fill, MultiSelect = false, AccessibleName = "基本信息"
        };

        /// <summary>底部反馈，只反映当前窗口显示情况。</summary>
        private readonly BodyLabel _status = new BodyLabel
        {
            Dock = DockStyle.Fill, AutoSize = false, AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft, AccessibleName = "显示状态",
            AccessibleRole = AccessibleRole.StaticText, TabStop = false, Height = 28
        };

        /// <summary>构建独立窗口并登记只读显示事件。</summary>
        internal OfflineDataViewerForm()
        {
            // 1、复用公共主题，不定义新的全局颜色或字体。
            FireflyTheme.Apply(this);
            // Apply 仅统一字体及前景色，窗体底色需明确使用公共主题。
            BackColor = FireflyTheme.WindowBack;
            Text = "离线数据查看器";
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 420);
            ClientSize = new Size(1050, 600);

            // 2、根容器分为工具栏、三列内容区和底部反馈。
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                Padding = new Padding(10), BackColor = FireflyTheme.ContentBack
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true, BackColor = FireflyTheme.ContentBack, AccessibleName = "查看工具栏"
            };
            AddAction(tools, new PrimaryButton(), "载入示例", LoadSamples);
            tools.Controls.Add(new BodyLabel { Text = "搜索：", AutoSize = true,
                Margin = new Padding(8, 8, 0, 0), TabStop = false });
            _search.TabIndex = tools.Controls.Count;
            tools.Controls.Add(_search);
            AddAction(tools, new SecondaryButton(), "重置搜索", ResetSearch);
            AddAction(tools, new SecondaryButton(), "清空显示", ClearSamples);
            AddAction(tools, new SecondaryButton(), "关闭", Close);

            // 3、标题与内容独立布局；中间正文获得主要显示空间。
            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2,
                BackColor = FireflyTheme.ContentBack
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.Controls.Add(CreateHeader("资源列表"), 0, 0);
            content.Controls.Add(CreateHeader("样本正文"), 1, 0);
            content.Controls.Add(CreateHeader("基本信息"), 2, 0);
            content.Controls.Add(_resources, 0, 1);
            content.Controls.Add(_body, 1, 1);
            content.Controls.Add(_details, 2, 1);
            _details.Columns.Add("项目", 90);
            _details.Columns.Add("内容", 150);

            root.Controls.Add(tools, 0, 0);
            root.Controls.Add(content, 0, 1);
            root.Controls.Add(_status, 0, 2);
            Controls.Add(root);

            // 4、选择事件只刷新显示，不写文件、不执行任何后台任务。
            _resources.SelectedIndexChanged += ResourceSelectionChanged;
            _search.TextChanged += SearchChanged;
            ClearSamples();
        }

        /// <summary>创建只读分组标题。</summary>
        /// <param name="caption">可见标题。</param>
        /// <returns>由布局容器拥有的公共正文标签。</returns>
        private static Label CreateHeader(string caption)
        {
            // 标题独立占据自动高度行，不加入键盘操作序列。
            return new BodyLabel
            {
                Text = caption, AutoSize = false, Dock = DockStyle.Fill,
                Height = Math.Max(28, TextRenderer.MeasureText(caption, FireflyTheme.UiFont).Height + 8),
                Padding = new Padding(6, 0, 6, 0), TextAlign = ContentAlignment.MiddleLeft,
                BackColor = FireflyTheme.GridHeaderBack, ForeColor = FireflyTheme.GridHeaderText,
                AutoEllipsis = true, TabStop = false, AccessibleRole = AccessibleRole.StaticText,
                AccessibleName = caption
            };
        }

        /// <summary>向工具栏添加公共按钮。</summary>
        /// <param name="host">工具栏容器。</param>
        /// <param name="button">公共按钮实例。</param>
        /// <param name="caption">按钮名称。</param>
        /// <param name="action">本窗口的普通显示操作。</param>
        private static void AddAction(FlowLayoutPanel host, Button button, string caption, Action action)
        {
            // 使用公共字体的实际度量，避免中文按钮文字被裁切。
            button.Text = caption;
            button.AccessibleName = caption;
            button.TabIndex = host.Controls.Count;
            var size = TextRenderer.MeasureText(caption, button.Font);
            button.Size = new Size(Math.Max(82, size.Width + 24), Math.Max(28, size.Height + 8));
            button.Click += (sender, args) => action();
            host.Controls.Add(button);
        }

        /// <summary>重新载入固定样本，不追加重复数据；保留当前搜索词。</summary>
        internal void LoadSamples()
        {
            _samples.Clear();
            _samples.Add(new Sample("阅读笔记", "普通文本", "第一条阅读记录。\r\n第二条阅读记录。"));
            _samples.Add(new Sample("展览简介", "普通文本", "示例展览介绍。"));
            RebuildList(true);
        }

        /// <summary>清空窗口内的数据与搜索词，不访问外部文件。</summary>
        internal void ClearSamples()
        {
            _samples.Clear();
            // 清空搜索词会同步触发 TextChanged，先暂停事件处理，最后统一刷新。
            _refreshing = true;
            try { _search.Clear(); }
            finally { _refreshing = false; }
            RebuildList(false);
        }

        /// <summary>清除搜索条件，恢复全部内置样本。</summary>
        private void ResetSearch()
        {
            _search.Clear();
        }

        /// <summary>搜索条件变更时，仅刷新当前窗口的显示列表。</summary>
        private void SearchChanged(object sender, EventArgs e)
        {
            if (!_refreshing && !IsDisposed && !Disposing) RebuildList(true);
        }

        /// <summary>根据名称、类别和正文过滤；保留仍可见的选中项。</summary>
        private void RebuildList(bool selectFirst)
        {
            string selectedName = (_resources.SelectedItem as Sample)?.Name;
            string query = _search.Text.Trim();
            _refreshing = true;
            _resources.BeginUpdate();
            try
            {
                // 1、逐项重建列表；搜索只影响显示，不修改样本数据。
                _resources.Items.Clear();
                int selected = -1;
                foreach (var sample in _samples)
                {
                    if (query.Length != 0 &&
                        sample.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                        sample.Category.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                        sample.Text.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    int index = _resources.Items.Add(sample);
                    if (string.Equals(sample.Name, selectedName, StringComparison.Ordinal)) selected = index;
                }
                // 2、原选择不再可见时选中首个结果；无结果时保持空选择。
                _resources.SelectedIndex = selected >= 0 ? selected
                    : selectFirst && _resources.Items.Count > 0 ? 0 : -1;
            }
            finally
            {
                _resources.EndUpdate();
                _refreshing = false;
            }
            // 3、列表中间状态不触发正文或详情更新，最终只刷新一次。
            RefreshSelection();
        }

        /// <summary>处理当前样本选择变化。</summary>
        /// <param name="sender">样本列表。</param>
        /// <param name="e">选择变化参数。</param>
        private void ResourceSelectionChanged(object sender, EventArgs e)
        {
            if (!_refreshing && !IsDisposed && !Disposing) RefreshSelection();
        }

        /// <summary>由当前选择一次性同步正文、详情与状态。</summary>
        private void RefreshSelection()
        {
            // 1、每次清除旧详情，防止取消选择后残留前一个样本的信息。
            var sample = _resources.SelectedItem as Sample;
            _body.Text = sample == null ? string.Empty : sample.Text;
            _details.BeginUpdate();
            try
            {
                _details.Items.Clear();
                if (sample != null)
                {
                    _details.Items.Add(new ListViewItem(new[] { "名称", sample.Name }));
                    _details.Items.Add(new ListViewItem(new[] { "类别", sample.Category }));
                    _details.Items.Add(new ListViewItem(new[] { "来源", "内置示例" }));
                }
            }
            finally { _details.EndUpdate(); }

            // 2、区分空列表和未选择；仅更新只读反馈。
            _status.Text = sample != null ? "只读模式 | 当前样本：" + sample.Name
                : _samples.Count == 0 ? "只读模式 | 尚未载入示例"
                : _resources.Items.Count == 0 ? "只读模式 | 无匹配样本"
                : "只读模式 | 尚未选择样本";
            _status.AccessibleDescription = _status.Text;
        }

        /// <summary>供独立自检读取实际控件树，不触发外部操作。</summary>
        internal ListBox Resources => _resources;
        internal TextBox Search => _search;
        internal TextBox Body => _body;
        internal ListView Details => _details;
        internal Label Status => _status;

        /// <summary>释放独立窗口的事件订阅及其拥有的控件。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            // 先解除选择监听，再交由 WinForms 释放子控件；共享字体由主题管理。
            if (disposing)
            {
                _resources.SelectedIndexChanged -= ResourceSelectionChanged;
                _search.TextChanged -= SearchChanged;
            }
            base.Dispose(disposing);
        }

        /// <summary>不可变的内置普通文本样本。</summary>
        private sealed class Sample
        {
            /// <summary>样本显示名称。</summary>
            internal string Name { get; }
            /// <summary>样本普通类别。</summary>
            internal string Category { get; }
            /// <summary>只读正文。</summary>
            internal string Text { get; }

            /// <summary>初始化普通文本样本。</summary>
            /// <param name="name">名称。</param>
            /// <param name="category">类别。</param>
            /// <param name="text">正文。</param>
            internal Sample(string name, string category, string text)
            {
                Name = name;
                Category = category;
                Text = text;
            }

            /// <summary>返回列表显示名称。</summary>
            public override string ToString() => Name;
        }
    }
}
