using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 深色工业风格下拉框。外壳自绘边框/箭头，内部仍用原生 ComboBox（键盘、绑定、滚动保留）。
    /// 不包含业务逻辑，仅外观与通用交互。
    /// </summary>
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("Items")]
    [DefaultBindingProperty("SelectedValue")]
    [ToolboxItem(true)]
    public class DarkComboBox : UserControl
    {
        /// <summary>
        /// 真正干活的原生 ComboBox；本控件只包一层外观与事件转发。
        /// </summary>
        private readonly NativeCombo _combo;

        /// <summary>
        /// 鼠标是否在外壳或内部 Combo 上；用于切换悬停边框色。
        /// </summary>
        private bool _hover;

        /// <summary>
        /// 创建深色下拉：双缓冲自绘外壳，内嵌 DropDownList + OwnerDraw 列表项。
        /// </summary>
        public DarkComboBox()
        {
            // 外壳自己画边框，避免闪烁；尺寸变化时重绘。
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(34, 35, 55);
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
            // Tab 焦点交给内部 _combo，外壳不截获。
            TabStop = false;
            Padding = new Padding(1);
            MinimumSize = new Size(80, 32);
            Size = new Size(260, 42);

            _combo = new NativeCombo(this);
            // 仅可选列表，不可手输；固定行高自绘下拉项。
            _combo.DropDownStyle = ComboBoxStyle.DropDownList;
            _combo.DrawMode = DrawMode.OwnerDrawFixed;
            _combo.FlatStyle = FlatStyle.Flat;
            // OwnerDraw 时 IntegralHeight 会把列表高度算矮一截，改为手动设 DropDownHeight。
            _combo.IntegralHeight = false;
            _combo.ItemHeight = 30;
            _combo.MaxDropDownItems = 8;
            _combo.TabStop = true;
            _combo.BackColor = BackColor;
            _combo.ForeColor = ForeColor;
            _combo.AccessibleName = "选择项";

            // 列表项自绘 + 选择/展开事件冒泡到外层。
            _combo.DrawItem += DrawListItem;
            _combo.SelectedIndexChanged += OnInnerSelectedIndexChanged;
            _combo.SelectedValueChanged += OnInnerSelectedValueChanged;
            _combo.SelectionChangeCommitted += OnInnerSelectionChangeCommitted;
            _combo.DropDown += OnInnerDropDown;
            _combo.DropDownClosed += OnInnerDropDownClosed;
            // 焦点与悬停变化会影响边框色。
            _combo.GotFocus += OnInnerFocusChanged;
            _combo.LostFocus += OnInnerFocusChanged;
            _combo.MouseEnter += OnInnerMouseEnter;
            _combo.MouseLeave += OnInnerMouseLeave;
            Controls.Add(_combo);
        }

        #region 外观

        /// <summary>
        /// 未选中时显示的占位提示（默认「请选择」）。
        /// </summary>
        private string _placeholderText = "请选择";

        /// <summary>
        /// 未选中时显示的占位提示。
        /// </summary>
        [Category("外观")]
        [Description("未选择时的提示文字。")]
        [DefaultValue("请选择")]
        public string PlaceholderText
        {
            get
            {
                return _placeholderText;
            }
            set
            {
                _placeholderText = value ?? string.Empty;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 占位提示文字颜色。
        /// </summary>
        private Color _placeholderColor = Color.FromArgb(193, 202, 221);

        /// <summary>
        /// 占位提示文字颜色。
        /// </summary>
        [Category("外观")]
        [Description("提示文字颜色。")]
        public Color PlaceholderColor
        {
            get
            {
                return _placeholderColor;
            }
            set
            {
                _placeholderColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 默认边框色（非悬停、非焦点）。
        /// </summary>
        private Color _borderColor = Color.FromArgb(102, 105, 129);

        /// <summary>
        /// 默认边框色（非悬停、非焦点）。
        /// </summary>
        [Category("外观")]
        [Description("默认边框颜色。")]
        public Color BorderColor
        {
            get
            {
                return _borderColor;
            }
            set
            {
                _borderColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 鼠标悬停时的边框色。
        /// </summary>
        private Color _hoverBorderColor = Color.FromArgb(136, 153, 184);

        /// <summary>
        /// 鼠标悬停时的边框色。
        /// </summary>
        [Category("外观")]
        [Description("鼠标悬停边框颜色。")]
        public Color HoverBorderColor
        {
            get
            {
                return _hoverBorderColor;
            }
            set
            {
                _hoverBorderColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 获得焦点或下拉展开时的边框色。
        /// </summary>
        private Color _focusBorderColor = Color.FromArgb(80, 180, 222);

        /// <summary>
        /// 获得焦点或下拉展开时的边框色。
        /// </summary>
        [Category("外观")]
        [Description("显示键盘焦点提示或列表展开时的边框颜色。")]
        public Color FocusBorderColor
        {
            get
            {
                return _focusBorderColor;
            }
            set
            {
                _focusBorderColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 折叠态右侧箭头颜色。
        /// </summary>
        private Color _arrowColor = Color.FromArgb(220, 227, 242);

        /// <summary>
        /// 折叠态右侧箭头颜色。
        /// </summary>
        [Category("外观")]
        [Description("下拉箭头颜色。")]
        public Color ArrowColor
        {
            get
            {
                return _arrowColor;
            }
            set
            {
                _arrowColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 下拉列表未选中行背景。
        /// </summary>
        private Color _itemBackColor = Color.FromArgb(42, 44, 70);

        /// <summary>
        /// 下拉列表未选中行背景。
        /// </summary>
        [Category("外观")]
        [Description("下拉列表背景色。")]
        public Color ItemBackColor
        {
            get
            {
                return _itemBackColor;
            }
            set
            {
                _itemBackColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 下拉列表选中/高亮行背景。
        /// </summary>
        private Color _selectedItemBackColor = Color.FromArgb(39, 71, 98);

        /// <summary>
        /// 下拉列表选中/高亮行背景。
        /// </summary>
        [Category("外观")]
        [Description("选中项背景色。")]
        public Color SelectedItemBackColor
        {
            get
            {
                return _selectedItemBackColor;
            }
            set
            {
                _selectedItemBackColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 下拉列表选中/高亮行文字色。
        /// </summary>
        private Color _selectedItemForeColor = Color.FromArgb(240, 246, 255);

        /// <summary>
        /// 下拉列表选中/高亮行文字色。
        /// </summary>
        [Category("外观")]
        [Description("选中项文字颜色。")]
        public Color SelectedItemForeColor
        {
            get
            {
                return _selectedItemForeColor;
            }
            set
            {
                _selectedItemForeColor = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 下拉列表每一行的固定高度；改后需重新布局外壳。
        /// </summary>
        [Category("外观")]
        [Description("下拉列表行高。")]
        [DefaultValue(30)]
        public int ItemHeight
        {
            get
            {
                return _combo.ItemHeight;
            }
            set
            {
                _combo.ItemHeight = value;
                PerformLayout();
                RefreshAppearance();
            }
        }

        #endregion

        #region 数据

        /// <summary>选择框保持仅从列表选取的原生语义，不开放自由文本输入。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ComboBoxStyle DropDownStyle { get { return _combo.DropDownStyle; } }

        /// <summary>启用原生列表项格式化，用于显示枚举的中文名称等。</summary>
        [Category("数据")]
        [DefaultValue(false)]
        public bool FormattingEnabled
        {
            get { return _combo.FormattingEnabled; }
            set { _combo.FormattingEnabled = value; RefreshAppearance(); }
        }

        /// <summary>复用原生 Format 事件，保持列表项身份与显示文字独立。</summary>
        [Category("数据")]
        public event ListControlConvertEventHandler Format
        {
            add { _combo.Format += value; RefreshAppearance(); }
            remove { _combo.Format -= value; RefreshAppearance(); }
        }

        /// <summary>按原生 DisplayMember 和 Format 规则获得显示文本，不改变选项对象。</summary>
        public string GetItemText(object item)
        {
            return _combo.GetItemText(item);
        }


        /// <summary>
        /// 选项集合，直接转发内部 ComboBox.Items。
        /// </summary>
        [Category("数据")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ComboBox.ObjectCollection Items
        {
            get
            {
                return _combo.Items;
            }
        }

        /// <summary>
        /// 数据绑定源；赋值后刷新折叠态显示。
        /// </summary>
        [Category("数据")]
        [DefaultValue(null)]
        [AttributeProvider(typeof(IListSource))]
        [RefreshProperties(RefreshProperties.Repaint)]
        public object DataSource
        {
            get
            {
                return _combo.DataSource;
            }
            set
            {
                _combo.DataSource = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 绑定对象上用于显示的属性名。
        /// </summary>
        [Category("数据")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get
            {
                return _combo.DisplayMember;
            }
            set
            {
                _combo.DisplayMember = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 绑定对象上用于取值的属性名。
        /// </summary>
        [Category("数据")]
        [DefaultValue("")]
        public string ValueMember
        {
            get
            {
                return _combo.ValueMember;
            }
            set
            {
                _combo.ValueMember = value;
            }
        }

        /// <summary>
        /// 当前选中索引；-1 表示未选，显示占位文字。
        /// </summary>
        [Category("行为")]
        [DefaultValue(-1)]
        [Bindable(true)]
        public int SelectedIndex
        {
            get
            {
                return _combo.SelectedIndex;
            }
            set
            {
                _combo.SelectedIndex = value;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 当前选中项对象。
        /// </summary>
        [Browsable(false)]
        [Bindable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedItem
        {
            get
            {
                return _combo.SelectedItem;
            }
            set
            {
                _combo.SelectedItem = value;
            }
        }

        /// <summary>
        /// 当前选中值（按 ValueMember 解析）。
        /// </summary>
        [Browsable(false)]
        [Bindable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedValue
        {
            get
            {
                return _combo.SelectedValue;
            }
            set
            {
                _combo.SelectedValue = value;
            }
        }

        /// <summary>
        /// 当前选中项的显示文本；未选中时为空串。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedText
        {
            get
            {
                if (_combo.SelectedIndex < 0)
                {
                    return string.Empty;
                }
                return _combo.GetItemText(_combo.SelectedItem);
            }
        }

        /// <summary>
        /// 下拉一次最多显示的行数，超出则滚动。
        /// </summary>
        [Category("行为")]
        [DefaultValue(8)]
        public int MaxDropDownItems
        {
            get
            {
                return _combo.MaxDropDownItems;
            }
            set
            {
                _combo.MaxDropDownItems = value;
            }
        }

        /// <summary>是否按列表文字宽度扩展弹出的列表，默认关闭以保持已有控件布局。</summary>
        [Category("行为")]
        [Description("展开时按文字宽度扩展列表，不改变控件自身宽度。")]
        [DefaultValue(false)]
        public bool AutoExpandDropDownWidth { get; set; }

        /// <summary>
        /// 下拉列表是否处于展开状态。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool DroppedDown
        {
            get
            {
                return _combo.DroppedDown;
            }
            set
            {
                _combo.DroppedDown = value;
            }
        }

        #endregion

        #region 事件

        /// <summary>
        /// 选中索引变化（含代码赋值与用户选择）。
        /// </summary>
        [Category("操作")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>
        /// 选中项对象变化；与 SelectedIndexChanged 同步触发。
        /// </summary>
        [Category("操作")]
        public event EventHandler SelectedItemChanged;

        /// <summary>
        /// 选中值（SelectedValue）变化。
        /// </summary>
        [Category("操作")]
        public event EventHandler SelectedValueChanged;

        /// <summary>
        /// 用户确认一次选择后触发（键盘/鼠标提交）。
        /// </summary>
        [Category("操作")]
        public event EventHandler SelectionChangeCommitted;

        /// <summary>
        /// 下拉列表即将展开。
        /// </summary>
        [Category("操作")]
        public event EventHandler DropDown;

        /// <summary>
        /// 下拉列表已关闭。
        /// </summary>
        [Category("操作")]
        public event EventHandler DropDownClosed;

        #endregion

        /// <summary>
        /// 清除当前选择，显示占位文字。
        /// </summary>
        public void ClearSelection()
        {
            SelectedIndex = -1;
        }

        /// <summary>
        /// 右侧留给外壳自绘箭头；内部 Combo 不再盖住箭头区域。
        /// </summary>
        private int ArrowStripWidth
        {
            get
            {
                return Math.Max(28, SystemInformation.VerticalScrollBarWidth + 10);
            }
        }

        /// <summary>
        /// 内部 Combo 垂直居中；右侧留出箭头带，避免原生按钮把箭头遮住。
        /// </summary>
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_combo == null)
            {
                return;
            }

            // 内嵌列表往里收，圆角边框才露得出来。
            // 紧凑工具栏保留较小留白；大尺寸仍保持原有视觉节奏。
            int inset = ClientSize.Height <= 32 ? 4 : 8;
            int arrow = ArrowStripWidth;
            int width = Math.Max(1, ClientSize.Width - inset - arrow);
            int height = Math.Min(_combo.PreferredHeight, Math.Max(1, ClientSize.Height - inset));
            int y = Math.Max(1, (ClientSize.Height - height) / 2);
            _combo.SetBounds(inset, y, width, height);

            // 原生 DropDownList 按首选高度显示。行高不足时，限制子窗口的可见区域，保留外壳底边。
            int visibleHeight = Math.Max(0, ClientSize.Height - y - 1);
            // Region 由控件持有；替换时释放旧裁切区域，不在每次布局中泄漏 GDI 资源。
            var previous = _combo.Region;
            _combo.Region = visibleHeight < _combo.Height
                ? new Region(new Rectangle(0, 0, _combo.Width, visibleHeight))
                : null;
            if (previous != null && !ReferenceEquals(previous, _combo.Region)) previous.Dispose();
        }

        /// <summary>
        /// 画外壳边框 + 右侧下拉箭头（画在外壳层，不会被内部 Combo 盖住）。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width < 2 || ClientSize.Height < 2)
            {
                return;
            }

            Color color;
            if (!Enabled)
            {
                color = Color.FromArgb(75, 78, 99);
            }
            else if (_combo != null && (_combo.DroppedDown || (_combo.Focused && ShowFocusCues)))
            {
                color = FocusBorderColor;
            }
            else if (_hover && ClientRectangle.Contains(PointToClient(Cursor.Position)))
            {
                color = HoverBorderColor;
            }
            else
            {
                color = BorderColor;
            }

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle outline = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            using (System.Drawing.Drawing2D.GraphicsPath path = RoundedTextBox.CreatePath(outline, 8))
            using (SolidBrush fill = new SolidBrush(BackColor))
            using (Pen pen = new Pen(color))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }

            DrawShellArrow(e.Graphics);
        }

        /// <summary>
        /// 在外壳右侧画 V/Λ；展开时翻转。
        /// </summary>
        private void DrawShellArrow(Graphics g)
        {
            if (g == null || ClientSize.Width < 16)
            {
                return;
            }

            float scale = Math.Max(1f, g.DpiX / 96f);
            float cx = ClientSize.Width - ArrowStripWidth / 2f - 1f;
            float cy = ClientSize.Height / 2f;
            Color arrow = Enabled ? ArrowColor : Color.FromArgb(125, 130, 150);
            bool dropped = _combo != null && _combo.DroppedDown;
            float direction = dropped ? -1f : 1f;

            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(arrow, 1.6f * scale))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(
                    pen,
                    new[]
                    {
                        new PointF(cx - 4.5f * scale, cy - 2.2f * scale * direction),
                        new PointF(cx, cy + 2.2f * scale * direction),
                        new PointF(cx + 4.5f * scale, cy - 2.2f * scale * direction)
                    });
            }

            g.SmoothingMode = old;
        }

        /// <summary>
        /// 外壳底色变化时同步到内部 Combo，避免漏色。
        /// </summary>
        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (_combo != null)
            {
                _combo.BackColor = BackColor;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 外壳文字色变化时同步到内部 Combo。
        /// </summary>
        protected override void OnForeColorChanged(EventArgs e)
        {
            base.OnForeColorChanged(e);
            if (_combo != null)
            {
                _combo.ForeColor = ForeColor;
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 字体变化影响 PreferredHeight，需重新布局并重绘文字。
        /// </summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_combo != null)
            {
                _combo.Font = Font;
                PerformLayout();
                RefreshAppearance();
            }
        }

        /// <summary>
        /// 启用/禁用切换后重绘边框与内部灰态。
        /// </summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            // 禁用后清除悬停反馈，避免重新启用时遗留旧外观。
            if (!Enabled) _hover = false;
            RefreshAppearance();
        }

        /// <summary>
        /// 鼠标进入外壳区域 → 悬停态。
        /// </summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            SetHover(true);
        }

        /// <summary>
        /// 鼠标离开外壳时：若指针仍在客户区内（例如移到内部 Combo 上）则保持悬停。
        /// </summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }

        /// <summary>
        /// 点外壳空白（边框附近）时聚焦内部 Combo，并切换下拉开/关。
        /// </summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left || _combo == null)
            {
                return;
            }

            _combo.Focus();
            _combo.DroppedDown = !_combo.DroppedDown;
        }

        /// <summary>
        /// 内部索引变化 → 刷新显示，并对外抛出 Index/Item 两个事件。
        /// </summary>
        private void OnInnerSelectedIndexChanged(object sender, EventArgs e)
        {
            RefreshAppearance();
            if (SelectedIndexChanged != null)
            {
                SelectedIndexChanged(this, e);
            }
            if (SelectedItemChanged != null)
            {
                SelectedItemChanged(this, e);
            }
        }

        /// <summary>
        /// 内部 SelectedValue 变化 → 原样转发。
        /// </summary>
        private void OnInnerSelectedValueChanged(object sender, EventArgs e)
        {
            if (SelectedValueChanged != null)
            {
                SelectedValueChanged(this, e);
            }
        }

        /// <summary>
        /// 用户确认选择 → 原样转发。
        /// </summary>
        private void OnInnerSelectionChangeCommitted(object sender, EventArgs e)
        {
            if (SelectionChangeCommitted != null)
            {
                SelectionChangeCommitted(this, e);
            }
        }

        /// <summary>
        /// 下拉展开：按项高算足列表高度（避免底部一行被裁），宽度对齐外壳，并转发 DropDown。
        /// </summary>
        private void OnInnerDropDown(object sender, EventArgs e)
        {
            FitDropDownSize();
            RefreshAppearance();
            if (DropDown != null)
            {
                DropDown(this, e);
            }
        }

        /// <summary>
        /// OwnerDrawFixed 下列表高度常小于 ItemHeight×条数，末行会被切掉；展开前按条数补足。
        /// </summary>
        private void FitDropDownSize()
        {
            if (_combo == null)
            {
                return;
            }

            int count = _combo.Items.Count;
            if (count < 1)
            {
                count = 1;
            }

            int visible = count;
            if (visible > _combo.MaxDropDownItems)
            {
                visible = _combo.MaxDropDownItems;
            }

            // 边框 + 余量，保证最后一项完整可见。
            _combo.DropDownHeight = visible * _combo.ItemHeight + 6;

            // 列表宽度跟外壳对齐，不跟被压缩后的内部 Combo 走。
            int width = ClientSize.Width - 2;
            if (width < _combo.Width)
            {
                width = _combo.Width;
            }
            if (width < 80)
            {
                width = 80;
            }
            // 仅显式启用的场景扩大弹出列表，长文本仍使用已有省略绘制。
            if (AutoExpandDropDownWidth)
                width = MeasureExpandedDropDownWidth(width);
            _combo.DropDownWidth = width;
        }

        /// <summary>按当前 DPI 字体实测文字宽度，并限制于控件所在显示器工作区。</summary>
        /// <param name="minimumWidth">原有外壳对齐宽度。</param>
        /// <returns>不改变外壳宽度的弹出列表宽度。</returns>
        private int MeasureExpandedDropDownWidth(int minimumWidth)
        {
            // 1、保留原有外壳宽度；工作区过窄时不主动增加弹出宽度。
            int maximumWidth = Math.Max(minimumWidth, Screen.FromControl(this).WorkingArea.Width);
            int width = minimumWidth;
            int allowance = (int)Math.Ceiling(24 * DeviceDpi / 96d) + SystemInformation.VerticalScrollBarWidth;

            // 2、使用真实显示文本测量，达到工作区上限即停止，避免继续扫描长列表。
            foreach (var item in _combo.Items)
            {
                int textWidth = TextRenderer.MeasureText(_combo.GetItemText(item), Font,
                    new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
                width = Math.Max(width, Math.Min(maximumWidth, textWidth + allowance));
                if (width >= maximumWidth) break;
            }
            return width;
        }

        /// <summary>
        /// 下拉关闭：恢复边框态，并转发 DropDownClosed。
        /// </summary>
        private void OnInnerDropDownClosed(object sender, EventArgs e)
        {
            RefreshAppearance();
            if (DropDownClosed != null)
            {
                DropDownClosed(this, e);
            }
        }

        /// <summary>
        /// 内部获得/失去焦点时重绘外壳边框。
        /// </summary>
        private void OnInnerFocusChanged(object sender, EventArgs e)
        {
            RefreshAppearance();
        }

        /// <summary>
        /// 鼠标进入内部 Combo → 同样算悬停。
        /// </summary>
        private void OnInnerMouseEnter(object sender, EventArgs e)
        {
            SetHover(true);
        }

        /// <summary>
        /// 鼠标离开内部 Combo：若仍在外壳客户区内则保持悬停，否则取消。
        /// </summary>
        private void OnInnerMouseLeave(object sender, EventArgs e)
        {
            SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }

        /// <summary>
        /// 更新悬停标志；有变化才 Invalidate，避免多余重绘。
        /// </summary>
        private void SetHover(bool value)
        {
            if (_hover == value)
            {
                return;
            }
            _hover = value;
            RefreshAppearance();
        }

        /// <summary>
        /// 同时 Invalidate 外壳与内部 Combo（边框 + 折叠态文字/箭头）。
        /// </summary>
        private void RefreshAppearance()
        {
            if (IsDisposed)
            {
                return;
            }
            Invalidate();
            if (_combo != null && !_combo.IsDisposed)
            {
                _combo.Invalidate();
            }
        }

        /// <summary>
        /// OwnerDraw 下拉行：按选中态填背景，再画左对齐、垂直居中、超长省略的文字。
        /// </summary>
        private void DrawListItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _combo.Items.Count)
            {
                return;
            }

            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color bg = selected ? SelectedItemBackColor : ItemBackColor;
            Color fg = selected ? SelectedItemForeColor : ForeColor;

            using (var brush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            // 左右内边距，避免文字贴边。
            Rectangle rect = Rectangle.Inflate(e.Bounds, -Math.Min(10, Math.Max(0, (e.Bounds.Width - 1) / 2)), 0);
            TextRenderer.DrawText(
                e.Graphics,
                _combo.GetItemText(_combo.Items[e.Index]),
                Font,
                rect,
                fg,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix |
                TextFormatFlags.SingleLine);
        }

        /// <summary>
        /// 内部原生 ComboBox：折叠态由本控件绘制；
        /// 下拉列表仍由系统托管（本类只负责 DrawItem）。
        /// </summary>
        private sealed class NativeCombo : ComboBox
        {
            private readonly DarkComboBox _owner;

            public NativeCombo(DarkComboBox owner)
            {
                _owner = owner;
            }

            /// <summary>
            /// 接管折叠态重绘，避免悬停时闪出原生样式。
            /// </summary>
            protected override void WndProc(ref Message m)
            {
                const int WmPaint = 0x000F;
                const int WmPrintClient = 0x0318;

                if (_owner == null || !IsHandleCreated || IsDisposed || Width < 2 || Height < 2)
                {
                    base.WndProc(ref m);
                    return;
                }

                if (m.Msg == WmPaint)
                {
                    ValidateRect(Handle, IntPtr.Zero);
                    using (Graphics g = Graphics.FromHwnd(Handle))
                    {
                        PaintField(g);
                    }
                    m.Result = IntPtr.Zero;
                    return;
                }
                else if (m.Msg == WmPrintClient && m.WParam != IntPtr.Zero)
                {
                    // 打印/镜像绘制走 HDC，设计器预览等场景需要。
                    using (Graphics g = Graphics.FromHdc(m.WParam))
                    {
                        PaintField(g);
                    }
                    m.Result = IntPtr.Zero;
                    return;
                }

                const int WmEraseBkgnd = 0x0014;
                if (m.Msg == WmEraseBkgnd)
                {
                    m.Result = new IntPtr(1);
                    return;
                }

                base.WndProc(ref m);
            }

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool ValidateRect(IntPtr window, IntPtr rectangle);

            /// <summary>
            /// 折叠态：铺底 → 画选中文字或占位 → 右侧画 V/Λ 箭头（展开时翻转）。
            /// </summary>
            private void PaintField(Graphics g)
            {
                Rectangle bounds = ClientRectangle;
                using (var brush = new SolidBrush(_owner.BackColor))
                {
                    g.FillRectangle(brush, bounds);
                }

                // 未选中显示占位文案。
                bool placeholder = SelectedIndex < 0;
                string text = placeholder
                    ? _owner.PlaceholderText
                    : GetItemText(SelectedItem);

                Color fg;
                if (!Enabled)
                {
                    fg = Color.FromArgb(125, 130, 150);
                }
                else if (placeholder)
                {
                    fg = _owner.PlaceholderColor;
                }
                else
                {
                    fg = _owner.ForeColor;
                }

                // 文字在箭头左侧的可见输入区居中。原生窗口被裁短时，按裁切后的高度计算。
                int visibleHeight = Math.Max(0, Math.Min(bounds.Height, _owner.ClientSize.Height - Top - 1));
                var textRect = new Rectangle(
                    8,
                    0,
                    Math.Max(0, bounds.Width - 16),
                    visibleHeight);

                if (textRect.Width > 0 && textRect.Height > 0)
                {
                    TextRenderer.DrawText(
                        g,
                        text,
                        Font,
                        textRect,
                        fg,
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine |
                        TextFormatFlags.EndEllipsis |
                        TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
