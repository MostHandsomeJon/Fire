using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 用扁平滚动条替换系统滚动条。把一个原本靠 AutoScroll 滚动的控件接进来：
    /// 内容超出可视高度时，右侧显示 <see cref="VerticalScrollBar"/>，在内容上滚动滚轮也会滚动。
    /// 只在运行时接上。设计页面不替换，避免设计器保存时把内容控件的父级改写成这个容器。
    /// </summary>
    [ToolboxItem(false)]
    public class FlatScrollHost : UserControl
    {
        /// <summary>
        /// 滚轮一格滚动的像素。
        /// </summary>
        private const int WheelStep = 24;

        /// <summary>
        /// 滚动条的厚度。停靠时按它占位，不跟控件的默认宽度走。
        /// </summary>
        private const int BarThickness = 11;

        /// <summary>
        /// 裁剪内容的可视区域。
        /// </summary>
        private readonly System.Windows.Forms.Panel _view;

        /// <summary>
        /// 右侧的扁平滚动条。内容不超出时隐藏。
        /// </summary>
        private readonly VerticalScrollBar _bar;

        /// <summary>可选的横向滚动条；原有 Adopt 调用保持仅纵向布局。</summary>
        private readonly HorizontalScrollBar _horizontal;

        /// <summary>固定高度编辑器保留控件自身的自然高度，不以 PreferredSize 压缩。</summary>
        private bool _fixedHeight;
        private bool _allowHorizontal;
        private bool _needVertical;
        private bool _needHorizontal;

        /// <summary>
        /// 被滚动的内容控件。
        /// </summary>
        private Control _content;

        /// <summary>
        /// 正在根据尺寸重算滚动范围。期间忽略滚动条自己的值变化，避免互相触发。
        /// </summary>
        private bool _syncing;

        /// <summary>精细滚轮未达到一整格的增量。</summary>
        private int _wheelRemainder;

        /// <summary>
        /// 拦截滚轮消息的过滤器。控件创建句柄时装上，销毁时卸下。
        /// </summary>
        private WheelFilter _filter;

        /// <summary>创建深色裁剪区域和已有公共纵向滚动条。</summary>
        public FlatScrollHost()
        {
            BackColor = FireflyTheme.ContentBack;
            _bar = new VerticalScrollBar();
            _bar.Width = BarThickness;
            _bar.Dock = DockStyle.None;
            _bar.Visible = false;
            _bar.SmallChange = WheelStep;
            _bar.ValueChanged += OnBarValueChanged;

            _view = new System.Windows.Forms.Panel();
            _view.Dock = DockStyle.None;
            _view.BackColor = FireflyTheme.ContentBack;
            _view.Resize += OnViewResize;

            // 两个方向统一由 Sync 分配矩形，避免 Dock 顺序和隐藏页继承 Visible 影响范围。
            _horizontal = new HorizontalScrollBar();
            _horizontal.Visible = false;
            _horizontal.SmallChange = WheelStep;
            _horizontal.ValueChanged += OnBarValueChanged;
            Controls.Add(_view);
            Controls.Add(_bar);
            Controls.Add(_horizontal);
        }

        /// <summary>
        /// 把面板里靠 AutoScroll 滚动的内容控件换成扁平滚动条。运行时调用一次。
        /// </summary>
        /// <param name="owner">内容控件现在的父控件。</param>
        /// <param name="content">被滚动的内容控件。</param>
        /// <returns>接好的滚动容器。</returns>
        public static FlatScrollHost Adopt(Control owner, ScrollableControl content)
        {
            return AdoptCore(owner, content, false, false);
        }

        /// <summary>接入单个固定高度编辑器；允许按 MinimumSize.Width 启用横向滚动。</summary>
        public static FlatScrollHost AdoptFixed(Control owner, ScrollableControl content, bool allowHorizontal = true)
        {
            return AdoptCore(owner, content, true, allowHorizontal);
        }

        /// <summary>保持内容实例和原有事件，运行时统一接入裁剪容器。</summary>
        private static FlatScrollHost AdoptCore(Control owner, ScrollableControl content, bool fixedHeight, bool allowHorizontal)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (content == null) throw new ArgumentNullException(nameof(content));
            if (!ReferenceEquals(content.Parent, owner)) throw new ArgumentException("内容必须属于当前宿主。", nameof(content));
            // 旧调用仍使用自适应表格模式；新增固定高度模式仅用于单编辑器页。
            FlatScrollHost host = new FlatScrollHost();
            host.Dock = DockStyle.Fill;
            host._fixedHeight = fixedHeight;
            host._allowHorizontal = allowHorizontal;
            host._content = content;

            // 1、关掉系统滚动条，改由本容器定位。
            content.AutoScroll = false;
            content.Dock = DockStyle.None;
            content.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            content.Parent = host._view;
            content.Layout += host.OnContentLayout;
            content.SizeChanged += host.OnContentSizeChanged;

            // 2、容器铺满原面板，内容超出时再出现滚动条。
            owner.Controls.Add(host);
            host.Sync();
            return host;
        }

        /// <summary>
        /// 按当前尺寸重算滚动范围和内容位置。
        /// </summary>
        public void UpdateScroll()
        {
            Sync();
        }

        /// <summary>将直接内容子区定位到纵向视口起点，受现有滚动范围约束。</summary>
        /// <param name="child">当前滚动内容的直接子控件。</param>
        public void ScrollToContentChild(Control child)
        {
            if (child == null || _content == null || !ReferenceEquals(child.Parent, _content) ||
                IsDisposed || Disposing) return;
            // 先刷新范围，再限制滚动值；不改变横向偏移。
            Sync();
            _bar.Value = Math.Max(_bar.Minimum, Math.Min(_bar.MaximumValue, child.Top));
        }

        /// <summary>
        /// 内容实际需要的高度。表格布局按每一行的行高相加，避免被当前可视高度卡住。
        /// </summary>
        private static int MeasureHeight(Control content, int width)
        {
            content.Width = width;
            TableLayoutPanel table = content as TableLayoutPanel;
            if (table != null)
            {
                // 行高固定的表就用行高之和。不要用当前控件高度，否则最后一行会被拉高，字段中间空出一大块。
                table.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
                int sum = table.Padding.Vertical;
                bool flex = false;
                foreach (RowStyle style in table.RowStyles)
                {
                    if (style.SizeType == SizeType.Absolute)
                    {
                        sum += (int)Math.Ceiling(style.Height);
                    }
                    else
                    {
                        flex = true;
                    }
                }

                if (!flex)
                {
                    return Math.Max(sum, 1);
                }
            }

            int preferred = content.GetPreferredSize(new Size(width, 0)).Height;
            return Math.Max(preferred, 1);
        }

        private void OnBarValueChanged(object sender, EventArgs e)
        {
            // 重算过程中改动的值不在这里搬内容，由 Sync 统一摆放。
            if (_syncing || _content == null)
            {
                return;
            }

            _content.Location = new Point(-_horizontal.Value, -_bar.Value);
        }

        private void OnViewResize(object sender, EventArgs e)
        {
            Sync();
        }

        private void OnContentLayout(object sender, LayoutEventArgs e)
        {
            Sync();
        }

        /// <summary>固定高度编辑器改变内容尺寸后重算范围。</summary>
        private void OnContentSizeChanged(object sender, EventArgs e)
        {
            Sync();
        }

        /// <summary>页签重新显示时重新计算，不依赖隐藏子控件的有效 Visible 值。</summary>
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) Sync();
        }

        /// <summary>宿主尺寸变化后重新分配两个方向的视口。</summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Sync();
        }

        /// <summary>固定编辑器使用真实高度；自适应表格继续使用原有测量方法。</summary>
        private int ContentHeight(int width)
        {
            _content.Width = width;
            return _fixedHeight ? Math.Max(1, _content.Height) : MeasureHeight(_content, width);
        }

        /// <summary>统一更新单轴滚动范围，内容完全可见时同时清空范围及位置。</summary>
        private static void UpdateRange(FlatScrollBar bar, int content, int viewport, bool needed)
        {
            bar.BeginInit();
            try
            {
                bar.Minimum = 0;
                bar.Maximum = needed ? Math.Max(0, content - 1) : 0;
                bar.LargeChange = Math.Max(1, viewport);
                if (!needed) bar.Value = 0;
            }
            finally { bar.EndInit(); }
        }

        /// <summary>从完整宿主尺寸开始求解两个方向的滚动条占位。</summary>
        private void Sync()
        {
            if (_syncing || _content == null || IsDisposed || !Visible) return;
            _syncing = true;
            try
            {
                int fullW = ClientSize.Width;
                int fullH = ClientSize.Height;
                if (fullW <= 0 || fullH <= 0) return;

                // 1、从不占位的完整视口开始。只增加所需滚动条，避免临界宽度反复显示/隐藏。
                int thickness = Math.Max(1, (int)Math.Round(BarThickness * DeviceDpi / 96d));
                bool vertical = false, horizontal = false;
                int viewW = fullW, viewH = fullH, contentW = fullW, contentH = 1;
                _content.AutoSize = false;
                for (int pass = 0; pass < 3; pass++)
                {
                    viewW = Math.Max(1, fullW - (vertical ? thickness : 0));
                    viewH = Math.Max(1, fullH - (horizontal ? thickness : 0));
                    contentW = _allowHorizontal ? Math.Max(viewW, _content.MinimumSize.Width) : viewW;
                    contentH = ContentHeight(contentW);
                    bool nextV = vertical || contentH > viewH;
                    bool nextH = horizontal || (_allowHorizontal && contentW > viewW);
                    if (nextV == vertical && nextH == horizontal) break;
                    vertical = nextV;
                    horizontal = nextH;
                }

                // 2、最终视口与滚动范围来自同一组尺寸；隐藏页不会改变记录的逻辑需要状态。
                _needVertical = vertical;
                _needHorizontal = horizontal;
                _view.Bounds = new Rectangle(0, 0, viewW, viewH);
                _bar.Bounds = new Rectangle(viewW, 0, Math.Max(0, fullW - viewW), viewH);
                _horizontal.Bounds = new Rectangle(0, viewH, viewW, Math.Max(0, fullH - viewH));
                _bar.Visible = vertical;
                _horizontal.Visible = horizontal;
                UpdateRange(_bar, contentH, viewH, vertical);
                UpdateRange(_horizontal, contentW, viewW, horizontal);
                if (!vertical && !horizontal) _wheelRemainder = 0;

                // 3、始终使用已经限制的滚动值定位原编辑器，不重新创建或替换业务控件。
                _content.Bounds = new Rectangle(-_horizontal.Value, -_bar.Value, contentW, contentH);
            }
            finally
            {
                _syncing = false;
            }
        }

        /// <summary>
        /// 从滚轮消息的 WParam 取滚动量：在高 16 位，是有符号数，一格是 120。
        /// x64 下 WParam 是 64 位（还带着按键状态位），不能用 ToInt32，值大时会溢出。
        /// </summary>
        internal static int WheelDelta(IntPtr wParam)
        {
            return (short)((wParam.ToInt64() >> 16) & 0xFFFF);
        }

        /// <summary>
        /// 滚轮滚动一格。向上滚（delta 为正）往顶部走。
        /// </summary>
        /// <returns>是否由本容器处理了这次滚动。</returns>
        private bool HandleWheel(int delta)
        {
            if (!Enabled || !Visible || (!_needVertical && !_needHorizontal) || delta == 0)
            {
                return false;
            }

            // 优先纵向；仅横向溢出时滚轮移动横向内容。
            FlatScrollBar axis = _needVertical ? (FlatScrollBar)_bar : _horizontal;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines == 0) { _wheelRemainder = 0; return false; }
            // 保留高精度滚轮余量，边界处交还外层滚动容器处理。
            if ((delta > 0 && axis.Value <= axis.Minimum) ||
                (delta < 0 && axis.Value >= axis.MaximumValue))
            {
                _wheelRemainder = 0;
                return false;
            }
            long total = (long)_wheelRemainder + delta;
            long notches = total / 120L;
            _wheelRemainder = (int)(total % 120L);
            long step = lines < 0 ? axis.LargeChange : (long)axis.SmallChange * lines;
            step = Math.Min(step, (long)int.MaxValue * 2L + 1L);
            long target = (long)axis.Value - step * notches;
            axis.Value = (int)Math.Max((long)axis.Minimum, Math.Min((long)axis.MaximumValue, target));
            return true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_filter == null)
            {
                _filter = new WheelFilter(this);
                System.Windows.Forms.Application.AddMessageFilter(_filter);
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            RemoveFilter();
            base.OnHandleDestroyed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RemoveFilter();
                if (_content != null)
                {
                    _content.Layout -= OnContentLayout;
                    _content.SizeChanged -= OnContentSizeChanged;
                }
                _view.Resize -= OnViewResize;
                _bar.ValueChanged -= OnBarValueChanged;
                _horizontal.ValueChanged -= OnBarValueChanged;
            }

            base.Dispose(disposing);
        }

        private void RemoveFilter()
        {
            if (_filter != null)
            {
                System.Windows.Forms.Application.RemoveMessageFilter(_filter);
                _filter = null;
            }
        }

        /// <summary>原生滚动页在当前方向仍有可用范围时，将滚轮交给原生控件处理。</summary>
        /// <param name="control">鼠标所在祖先链中的控件。</param>
        /// <param name="delta">滚轮有符号增量。</param>
        private static bool CanKeepNativeWheel(Control control,int delta)
        {
            // 输入及列表已有单独保护；这里只识别真正可滚动的原生页或面板。
            if(delta==0||!(control is ScrollableControl page)||!page.AutoScroll||
                !page.Enabled||!page.Visible||!page.VerticalScroll.Visible)return false;
            var axis=page.VerticalScroll;
            int maximum=Math.Max(axis.Minimum,axis.Maximum-Math.Max(1,axis.LargeChange)+1);
            // 边界处仍允许外层公共容器接力，不修改原生范围和滚动位置。
            return delta>0?axis.Value>axis.Minimum:axis.Value<maximum;
        }

        /// <summary>
        /// 鼠标在内容上滚动滚轮时滚动本容器。输入框、列表和滚动条自身仍用滚轮做原来的事。
        /// </summary>
        private sealed class WheelFilter : IMessageFilter
        {
            private const int WheelMessage = 0x20A;

            private readonly FlatScrollHost _host;

            public WheelFilter(FlatScrollHost host)
            {
                _host = host;
            }

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg != WheelMessage || !_host.IsHandleCreated || !_host.Visible)
                {
                    return false;
                }

                // 1、只处理落在本容器里的滚轮。
                Point screen = Cursor.Position;
                if (!_host.RectangleToScreen(_host.ClientRectangle).Contains(screen))
                {
                    return false;
                }

                // 2、输入框和滚动条自己处理滚轮，其余位置滚动内容。
                Control target = DeepestAt(screen);
                int delta = WheelDelta(m.WParam);
                // 内部文本框、复合数值/选择控件及原生列表保留各自的滚轮语义。
                for (Control current = target; current != null && current != _host; current = current.Parent)
                {
                    if (current is TextBoxBase || current is NumericUpDown || current is ComboBox ||
                        current is ListControl || current is ListView || current is DataGridView ||
                        current is DarkNumericUpDown || current is DarkComboBox || current is ScrollBarSurface)
                        return false;
                    // 原生页签及长属性表单有自己的滚动范围，尚未到边界时不得被外层抢占。
                    if(CanKeepNativeWheel(current,delta))return false;
                }

                // 只有鼠标所在最内层容器处理本次消息；边界时沿祖先链交接，避免注册顺序决定滚动目标。
                FlatScrollHost nearest = null;
                for (Control current = target; current != null; current = current.Parent)
                    if (current is FlatScrollHost nested) { nearest = nested; break; }
                if (!ReferenceEquals(nearest, _host)) return false;
                for (Control current = nearest; current != null; current = current.Parent)
                    if (current is FlatScrollHost candidate && candidate.HandleWheel(delta)) return true;
                return false;
            }

            private Control DeepestAt(Point screen)
            {
                Control current = _host;
                while (true)
                {
                    Control child = current.GetChildAtPoint(
                        current.PointToClient(screen),
                        GetChildAtPointSkip.Invisible | GetChildAtPointSkip.Transparent);
                    if (child == null)
                    {
                        return current;
                    }

                    current = child;
                }
            }
        }
    }
}
