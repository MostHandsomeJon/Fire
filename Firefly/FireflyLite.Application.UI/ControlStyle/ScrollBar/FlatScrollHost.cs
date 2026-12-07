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
            _bar.Dock = DockStyle.Right;
            _bar.Visible = false;
            _bar.SmallChange = WheelStep;
            _bar.ValueChanged += OnBarValueChanged;

            _view = new System.Windows.Forms.Panel();
            _view.Dock = DockStyle.Fill;
            _view.BackColor = FireflyTheme.ContentBack;
            _view.Resize += OnViewResize;

            // 先放可视区再放滚动条：停靠时后加入的先分配空间，滚动条占右侧，可视区取剩余。
            Controls.Add(_view);
            Controls.Add(_bar);
        }

        /// <summary>
        /// 把面板里靠 AutoScroll 滚动的内容控件换成扁平滚动条。运行时调用一次。
        /// </summary>
        /// <param name="owner">内容控件现在的父控件。</param>
        /// <param name="content">被滚动的内容控件。</param>
        /// <returns>接好的滚动容器。</returns>
        public static FlatScrollHost Adopt(Control owner, ScrollableControl content)
        {
            FlatScrollHost host = new FlatScrollHost();
            host.Dock = DockStyle.Fill;
            host._content = content;

            // 1、关掉系统滚动条，改由本容器定位。
            content.AutoScroll = false;
            content.Dock = DockStyle.None;
            content.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            content.Parent = host._view;
            content.Layout += host.OnContentLayout;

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

            _content.Top = -_bar.Value;
        }

        private void OnViewResize(object sender, EventArgs e)
        {
            Sync();
        }

        private void OnContentLayout(object sender, LayoutEventArgs e)
        {
            Sync();
        }

        /// <summary>
        /// 内容比可视区高时显示滚动条并限制滚动范围，否则隐藏并把内容回到顶部。
        /// </summary>
        private void Sync()
        {
            if (_syncing || _content == null)
            {
                return;
            }

            _syncing = true;
            try
            {
                int viewW = _view.ClientSize.Width;
                int viewH = _view.ClientSize.Height;
                if (viewW <= 0 || viewH <= 0)
                {
                    return;
                }

                // 1、先按当前可视宽度排一次。关掉自动尺寸，百分比列才会铺满，而不是缩在左边。
                //    高度按表格行高累加，不用控件被压扁后的当前高度，否则滚动条不会出现。
                _content.AutoSize = false;
                _content.Width = viewW;
                int contentH = MeasureHeight(_content, viewW);
                bool need = contentH > viewH;

                // 2、滚动条出现或消失会改变可视宽度，按新宽度再算一次。
                if (_bar.Visible != need)
                {
                    _bar.Visible = need;
                    PerformLayout();
                    viewW = _view.ClientSize.Width;
                    viewH = _view.ClientSize.Height;
                    _content.Width = viewW;
                    contentH = MeasureHeight(_content, viewW);
                    need = contentH > viewH;
                    if (_bar.Visible != need)
                    {
                        _bar.Visible = need;
                        PerformLayout();
                    }
                }

                // 3、能滚到的最大值是内容高度减去可视高度。
                if (need)
                {
                    // 使用批量赋值保留当前位置，避免先改页长时按旧范围提前截断。
                    _bar.BeginInit();
                    try
                    {
                        _bar.LargeChange = Math.Max(1, viewH);
                        _bar.Maximum = contentH - 1;
                    }
                    finally { _bar.EndInit(); }
                }
                else
                {
                    _bar.Value = 0;
                    _wheelRemainder = 0;
                }

                // 高度只用内容本身。短内容不要拉到可视区那么高，否则表格最后一行会吃掉多余高度。
                _content.Bounds = new Rectangle(0, need ? -_bar.Value : 0, viewW, contentH);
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
            if (!Enabled || !_bar.Visible || delta == 0)
            {
                return false;
            }

            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines == 0) { _wheelRemainder = 0; return false; }
            // 保留高精度滚轮余量，边界处交还外层滚动容器处理。
            if ((delta > 0 && _bar.Value <= _bar.Minimum) ||
                (delta < 0 && _bar.Value >= _bar.MaximumValue))
            {
                _wheelRemainder = 0;
                return false;
            }
            long total = (long)_wheelRemainder + delta;
            long notches = total / 120L;
            _wheelRemainder = (int)(total % 120L);
            long step = lines < 0 ? _bar.LargeChange : (long)_bar.SmallChange * lines;
            step = Math.Min(step, (long)int.MaxValue * 2L + 1L);
            long target = (long)_bar.Value - step * notches;
            _bar.Value = (int)Math.Max((long)_bar.Minimum, Math.Min((long)_bar.MaximumValue, target));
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
                if (_content != null) _content.Layout -= OnContentLayout;
                _view.Resize -= OnViewResize;
                _bar.ValueChanged -= OnBarValueChanged;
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
                if (m.Msg != WheelMessage || !_host.IsHandleCreated)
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
                // 内部文本框、复合数值/选择控件及原生列表保留各自的滚轮语义。
                for (Control current = target; current != null && current != _host; current = current.Parent)
                {
                    if (current is TextBoxBase || current is NumericUpDown || current is ComboBox ||
                        current is ListControl || current is ListView || current is DataGridView ||
                        current is DarkNumericUpDown || current is DarkComboBox || current is ScrollBarSurface)
                        return false;
                }

                int delta = WheelDelta(m.WParam);
                return _host.HandleWheel(delta);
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
