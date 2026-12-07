using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>公共对象列表。仅展示只读行、发布选择及操作意图，不直接修改集合。</summary>
    [ToolboxItem(true)]
    public partial class ObjectListControl : UserControl
    {
        #region 字段与属性

        /// <summary>最近一次由协调器确认的选中身份。</summary>
        private Guid? _selected;

        /// <summary>刷新行及恢复选中时抑制用户选择事件。</summary>
        private bool _updating;

        /// <summary>独占列表的协调器。</summary>
        private object _owner;

        /// <summary>保留图标原始位图至 ImageList 释放，兼容延迟创建原生句柄。</summary>
        private readonly List<Bitmap> _ownedIcons = new List<Bitmap>();

        /// <summary>当前正式行的独立数组。</summary>
        private ObjectListRow[] _rows = new ObjectListRow[0];
        private int _matchCount;

        /// <summary>调整列宽时避免原生列表客户区变化引起重复布局。</summary>
        private bool _adjustingColumns;
        private string _statusError = string.Empty;

        /// <summary>当前查询条件；筛选不改变正式集合、版本或选中身份。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SearchText
        {
            get { return _search.Query; }
            set { _search.Query = value; }
        }

        /// <summary>可见匹配行数；ObjectCount 和 GetRows 仍返回完整正式数据。</summary>
        [Browsable(false)]
        public int MatchCount => _matchCount;

        /// <summary>正式选中身份，不依赖列表行索引。</summary>
        [Browsable(false)]
        public Guid? SelectedId => _selected;

        /// <summary>当前显示行数。</summary>
        [Browsable(false)]
        public int ObjectCount => _rows.Length;

        /// <summary>用户选择意图。</summary>
        public event EventHandler<ObjectListSelectionEventArgs> SelectionRequested;

        /// <summary>工具栏操作意图。</summary>
        public event EventHandler<ObjectListActionEventArgs> ActionRequested;

        #endregion

        #region 构造函数

        /// <summary>初始化设计器布局、类型图标及事件连接。</summary>
        public ObjectListControl()
        {
            InitializeComponent();
            foreach (var type in ObjectFactory.SupportedTypes)
            {
                _type.Items.Add(type);
                var icon = CreateTypeIcon(type);
                _ownedIcons.Add(icon);
                _icons.Images.Add(type.ToString(), icon);
            }
            _type.FormattingEnabled = true;
            _type.Format += (sender, args) =>
            {
                if (args.ListItem is GeometryObjectType type)
                    args.Value = ObjectPropertyProfiles.CaptionFor(type);
            };
            if (_type.Items.Count > 0) _type.SelectedIndex = 0;
            _list.ItemSelectionChanged += OnItemSelectionChanged;
            _list.MouseUp += (sender, args) => ConfirmSelection(_selected);
            _list.KeyUp += (sender, args) => ConfirmSelection(_selected);
            _add.Click += (sender, args) => Request(ObjectListAction.Add);
            _duplicate.Click += (sender, args) => Request(ObjectListAction.Duplicate);
            _remove.Click += (sender, args) => Request(ObjectListAction.Remove);
            _up.Click += (sender, args) => Request(ObjectListAction.Up);
            _down.Click += (sender, args) => Request(ObjectListAction.Down);
            _top.Click += (sender, args) => Request(ObjectListAction.Top);
            _bottom.Click += (sender, args) => Request(ObjectListAction.Bottom);
            _visibility.Click += (sender, args) => Request(ObjectListAction.ToggleVisibility);
            _clear.Click += (sender, args) => Request(ObjectListAction.ClearSelection);
            _search.QueryChanged += (sender, args) => RefreshVisibleRows(_selected);
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode)
            {
                // 设计器保留参考列宽；实际窗口根据列表客户区重新分配。
                _list.ClientSizeChanged += OnListClientSizeChanged;
                _list.HandleCreated += OnListClientSizeChanged;
                UpdateColumnWidths();
                UpdateEmptyState();
            }
            UpdateButtons();
        }

        #endregion

        #region 公共方法

        /// <summary>取得列表独占权，避免重复事件订阅。</summary>
        internal void AcquireCoordinator(object owner)
        {
            if (_owner != null) throw new InvalidOperationException("对象列表已经存在协调器。");
            _owner = owner;
        }

        /// <summary>释放所属协调器的独占权。</summary>
        internal void ReleaseCoordinator(object owner)
        {
            if (ReferenceEquals(_owner, owner)) _owner = null;
        }

        /// <summary>读取当前显示行的只读快照。</summary>
        public IReadOnlyList<ObjectListRow> GetRows() => Array.AsReadOnly((ObjectListRow[])_rows.Clone());

        /// <summary>由协调器整体刷新正式行和选择，不触发用户操作。</summary>
        /// <param name="rows">有序正式行。</param>
        /// <param name="selected">正式选中身份。</param>
        internal void LoadRows(IEnumerable<ObjectListRow> rows, Guid? selected)
        {
            _rows = rows.ToArray();
            RefreshVisibleRows(selected);
        }

        /// <summary>只重建可见行，使用正式序号和身份；不通知协调器选择变化。</summary>
        private void RefreshVisibleRows(Guid? selected)
        {
            string query = (_search.Query ?? string.Empty).Trim();
            _updating = true;
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                for (int i = 0; i < _rows.Length; i++)
                {
                    var row = _rows[i];
                    if (!Matches(row, query)) continue;
                    var entry = new ListViewItem((i + 1).ToString()) { Tag = row.Id, ImageKey = row.Type.ToString() };
                    // 完整名称同时保留在名称列与原生行提示中。
                    // 仅复制已有显示文字，不截断原文，不改变 Tag、身份或选择规则。
                    entry.SubItems.Add(row.Name);
                    entry.ToolTipText = row.Name ?? string.Empty;
                    entry.SubItems.Add(ObjectPropertyProfiles.CaptionFor(row.Type));
                    entry.SubItems.Add(row.Visible ? "显示" : "隐藏");
                    entry.SubItems.Add("V" + row.Version.Version);
                    _list.Items.Add(entry);
                }
                _matchCount = _list.Items.Count;
                // 更新覆盖层后同步正式选中身份，整个过程禁止用户事件。
                UpdateEmptyState();
                SetSelectionCore(selected);
            }
            finally
            {
                _list.EndUpdate();
                _updating = false;
            }
            UpdateButtons();
            RefreshStatus();
        }

        /// <summary>恢复或确认选择，不重新构造列表。</summary>
        internal void ConfirmSelection(Guid? id)
        {
            _updating = true;
            try { SetSelectionCore(id); }
            finally { _updating = false; }
            UpdateButtons();
            RefreshStatus();
        }

        /// <summary>统一非阻塞状态提示。</summary>
        internal void SetStatus(string error)
        {
            _statusError = error ?? string.Empty;
            RefreshStatus();
        }

        /// <summary>保留宿主错误优先级；筛选仅改变数量说明，不清除错误。</summary>
        private void RefreshStatus()
        {
            if (_statusError.Length != 0) { _status.Text = _statusError; return; }
            string message = "对象数量：" + _rows.Length;
            if (!string.IsNullOrWhiteSpace(_search.Query))
            {
                message += " / 匹配：" + _matchCount;
                if (_selected.HasValue && !_rows.Any(r => r.Id == _selected.Value && Matches(r, _search.Query.Trim())))
                    message += "（选中对象未显示）";
            }
            _status.Text = message;
        }

        #endregion

        #region 私有方法

        /// <summary>列表尺寸或原生句柄变化后重新分配显示列。</summary>
        private void OnListClientSizeChanged(object sender, EventArgs e)
        {
            UpdateColumnWidths();
        }

        /// <summary>按实际 DPI 换算 96 DPI 下的参考列宽。</summary>
        private int ColumnPixels(int logical)
        {
            return Math.Max(1, (int)Math.Round(logical * _list.DeviceDpi / 96d));
        }

        /// <summary>优先让名称列获得剩余空间，始终保留序号、类型、状态及版本。</summary>
        private void UpdateColumnWidths()
        {
            if (_adjustingColumns || _list == null || _list.IsDisposed ||
                IsDisposed || Disposing || _list.Columns.Count != 5) return;
            int available = _list.ClientSize.Width;
            if (available <= 0) return;

            // 1、固定语义列采用可读的逻辑宽度；留出滚动条空间，避免内容增减时名称列反复跳动。
            int number = ColumnPixels(48);
            int kind = ColumnPixels(48);
            int visible = ColumnPixels(44);
            int version = ColumnPixels(46);
            int reserve = Math.Max(SystemInformation.VerticalScrollBarWidth, ColumnPixels(17));
            int name = Math.Max(ColumnPixels(64), available - reserve - number - kind - visible - version);

            // 2、极窄区域保留最小可读宽度，必要时允许原生横向滚动，不隐藏列或截断正式名称。
            _adjustingColumns = true;
            try
            {
                SetColumnWidth(_number, number);
                SetColumnWidth(_name, name);
                SetColumnWidth(_kind, kind);
                SetColumnWidth(_visible, visible);
                SetColumnWidth(_version, version);
            }
            finally { _adjustingColumns = false; }
        }

        /// <summary>只在值变化时更新原生列，避免不必要的重绘与尺寸消息。</summary>
        private static void SetColumnWidth(ColumnHeader column, int width)
        {
            if (column.Width != width) column.Width = width;
        }

        /// <summary>名称、中文类型及枚举名采用不区分大小写的子串匹配。</summary>
        private static bool Matches(ObjectListRow row, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            return (row.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                ObjectPropertyProfiles.CaptionFor(row.Type).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                row.Type.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>覆盖无对象或无匹配状态；保留原生列表句柄和布局，禁止被覆盖的列表交互。</summary>
        private void UpdateEmptyState()
        {
            bool empty = _matchCount == 0;
            _list.Visible = true;
            _list.Enabled = !empty;
            _list.TabStop = !empty;
            _emptyState.SetMessage(_rows.Length == 0 ? "暂无对象" : "未找到匹配对象",
                _rows.Length == 0 ? "请选择对象类型，再点击添加。" : "请修改或清除搜索条件。");
            _emptyState.Visible = empty;
            if (empty) _emptyState.BringToFront();
        }

        /// <summary>选择请求返回前恢复旧选择，由协调器明确确认新选择。</summary>
        private void OnItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e)
        {
            if (_updating || !e.IsSelected || !(e.Item.Tag is Guid id) || id == _selected) return;
            SelectionRequested?.Invoke(this, new ObjectListSelectionEventArgs(id));
            // 未接入宿主或拒绝时仍恢复确认过的身份。
            ConfirmSelection(_selected);
        }

        /// <summary>按正式对象身份同步原生选中行及键盘焦点行。</summary>
        /// <param name="id">协调器确认的对象编号；空值或未知编号表示取消选择。</param>
        private void SetSelectionCore(Guid? id)
        {
            _selected = id.HasValue && _rows.Any(r => r.Id == id.Value) ? id : null;
            ListViewItem target = null;

            // 1、仅使用正式身份，不依赖名称、排序位置或原生列表的临时选择。
            foreach (ListViewItem entry in _list.Items)
            {
                bool matches = _selected.HasValue && (Guid)entry.Tag == _selected.Value;
                if (entry.Selected != matches) entry.Selected = matches;
                if (matches) target = entry;
            }

            // 2、原生焦点行与选中行是不同状态。外部选择或拒绝选择后，
            //    键盘导航应从已确认的行开始，而非之前尝试选择的行。
            //    不主动取得控件焦点，也不在设计器或未创建句柄时强制创建窗口。
            if (_list.IsHandleCreated)
            {
                if (target != null)
                    target.Focused = true;
                else if (_list.FocusedItem != null)
                    _list.FocusedItem.Focused = false;
            }
        }

        /// <summary>发送当前工具栏意图。</summary>
        private void Request(ObjectListAction action)
        {
            var type = _type.SelectedItem is GeometryObjectType selected ? (GeometryObjectType?)selected : null;
            ActionRequested?.Invoke(this, new ObjectListActionEventArgs(action, _selected, type));
        }

        /// <summary>根据正式选择及位置更新按钮可用状态。</summary>
        private void UpdateButtons()
        {
            int index = Array.FindIndex(_rows, r => r.Id == _selected);
            // 筛选隐藏正式选中对象时，禁用作用于该对象的按钮；仍允许明确取消选择。
            bool selected = index >= 0 && Matches(_rows[index], (_search.Query ?? string.Empty).Trim());
            _clear.Enabled = index >= 0;
            _duplicate.Enabled = _remove.Enabled = _visibility.Enabled = selected;
            _up.Enabled = _top.Enabled = selected && index > 0;
            _down.Enabled = _bottom.Enabled = selected && index < _rows.Length - 1;
        }

        /// <summary>绘制仅用于列表分类的小图标，不代表实际对象轮廓。</summary>
        private static Bitmap CreateTypeIcon(GeometryObjectType type)
        {
            var image = new Bitmap(18, 18);
            using (var g = Graphics.FromImage(image))
            using (var pen = new Pen(Color.FromArgb(153, 197, 227), 1.5f))
            using (var brush = new SolidBrush(pen.Color))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                switch (type)
                {
                    case GeometryObjectType.Point: g.FillEllipse(brush, 7, 7, 4, 4); break;
                    case GeometryObjectType.Line: g.DrawLine(pen, 3, 14, 15, 4); break;
                    case GeometryObjectType.Rectangle: g.DrawRectangle(pen, 3, 4, 12, 10); break;
                    case GeometryObjectType.Circle: g.DrawEllipse(pen, 3, 3, 12, 12); break;
                    case GeometryObjectType.Ellipse: g.DrawEllipse(pen, 2, 5, 14, 8); break;
                    case GeometryObjectType.Polygon:
                        g.DrawPolygon(pen, new[] { new Point(9,2), new Point(15,6), new Point(13,15), new Point(5,15), new Point(2,6) }); break;
                    case GeometryObjectType.Curve: g.DrawBezier(pen, 2, 14, 5, 0, 13, 18, 16, 4); break;
                    case GeometryObjectType.Spiral:
                        g.DrawArc(pen, 2, 2, 14, 14, 0, 300);
                        g.DrawArc(pen, 5, 5, 8, 8, 0, 280); break;
                    case GeometryObjectType.Text:
                        g.DrawLine(pen, 3, 3, 15, 3); g.DrawLine(pen, 9, 3, 9, 15); break;
                    case GeometryObjectType.Barcode:
                        for (int x = 3; x <= 15; x += 3) g.DrawLine(pen, x, 3, x, 14); break;
                    case GeometryObjectType.Image:
                        g.DrawRectangle(pen, 2, 3, 14, 12);
                        g.DrawLines(pen, new[] { new Point(3,13), new Point(7,7), new Point(11,12), new Point(14,9) }); break;
                }
            }
            return image;
        }

        #endregion
    }
}
