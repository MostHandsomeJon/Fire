using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 滚动条的绘制与交互子控件，铺满 <see cref="VerticalScrollBar"/> 或 <see cref="HorizontalScrollBar"/>。
    /// 样式取自 WPF 的细滚动条：只有一根圆角滑块，两端各一个小圆点代替箭头按钮，没有轨道底色；
    /// 鼠标移到滑块上或拖动时滑块变亮，点两端的圆点按小步长滚动（按住连续滚动），点滑块前后的空白按大步长翻页。
    /// 数值语义与系统 <see cref="ScrollBar"/> 一致：可取的最大值是 Maximum - LargeChange + 1，滑块长度按 LargeChange 占总量的比例算。
    /// 尺寸和线宽按 96 DPI 设计，随当前 DPI 换算。
    /// </summary>
    [ToolboxItem(false)]
    [DesignerCategory("Code")]
    public sealed class ScrollBarSurface : Control, ISupportInitialize
    {
        /// <summary>
        /// 滑块和圆点的默认颜色。
        /// </summary>
        public static readonly Color DefaultThumbColor = FireflyTheme.ScrollThumb;

        /// <summary>
        /// 鼠标悬停或拖动时的默认颜色。
        /// </summary>
        public static readonly Color DefaultThumbHoverColor = FireflyTheme.ScrollThumbHover;

        /// <summary>
        /// 滑块默认粗细（96 DPI 下的像素）。
        /// </summary>
        public const int DefaultThumbThickness = 5;

        /// <summary>
        /// 两端小圆点区域的长度（96 DPI 下的像素）。
        /// </summary>
        private const int EndButtonLength = 10;

        /// <summary>
        /// 滑块最短长度（96 DPI 下的像素），内容再多滑块也不会比它更短。
        /// </summary>
        private const int MinThumbLength = 16;

        /// <summary>
        /// 滑块圆角半径（96 DPI 下的像素）。
        /// </summary>
        private const int CornerRadius = 3;

        /// <summary>
        /// 按住后第一次重复前的等待时间，毫秒。
        /// </summary>
        private const int RepeatDelay = 400;

        /// <summary>
        /// 之后每次重复的间隔，毫秒。
        /// </summary>
        private const int RepeatInterval = 50;

        /// <summary>
        /// 滚动条上可以被指向或按下的部位。
        /// </summary>
        private enum Part
        {
            None,
            StartButton,
            EndButton,
            PageBefore,
            Thumb,
            PageAfter
        }

        /// <summary>
        /// 当前布局。每次绘制和命中测试时按当前尺寸与数值重新算。
        /// </summary>
        private struct Metrics
        {
            /// <summary>滚动方向上的总长度。</summary>
            public int Along;

            /// <summary>垂直于滚动方向的总厚度。</summary>
            public int Cross;

            /// <summary>两端圆点区域的长度。</summary>
            public int Button;

            /// <summary>轨道长度（总长减去两端）。</summary>
            public int TrackLength;

            /// <summary>滑块起点，从控件边缘算起。</summary>
            public int ThumbStart;

            /// <summary>滑块长度。</summary>
            public int ThumbLength;

            /// <summary>是否有可滚动的范围，并且控件可用。</summary>
            public bool CanScroll;
        }

        private ScrollOrientation _orientation = ScrollOrientation.VerticalScroll;
        private int _minimum;
        private int _maximum = 100;
        private int _smallChange = 1;
        private int _largeChange = 10;
        private int _value;
        private int _thumbThickness = DefaultThumbThickness;
        private Color _thumbColor = DefaultThumbColor;
        private Color _thumbHoverColor = DefaultThumbHoverColor;

        /// <summary>
        /// 设计器正在批量赋值。此时 Value 先原样记下，结束后再按范围收紧，避免属性赋值顺序影响结果。
        /// </summary>
        private bool _initializing;

        /// <summary>
        /// 鼠标正指着的部位。
        /// </summary>
        private Part _hotPart = Part.None;

        /// <summary>
        /// 正被按住的部位。
        /// </summary>
        private Part _pressedPart = Part.None;

        /// <summary>
        /// 拖动滑块时，鼠标按下处到滑块起点的距离。
        /// </summary>
        private int _dragOffset;

        /// <summary>精细滚轮未达到一整格的有符号余量。</summary>
        private int _wheelRemainder;

        /// <summary>
        /// 最近一次鼠标位置，按住翻页区时判断滑块有没有追上鼠标。
        /// </summary>
        private Point _lastMouse;

        /// <summary>
        /// 按住连续滚动用的计时器，第一次按下时才创建。
        /// </summary>
        private Timer _repeatTimer;

        /// <summary>
        /// 用户滚动时触发。可以在事件里改 <see cref="ScrollEventArgs.NewValue"/> 来限制或修正结果。
        /// </summary>
        [Category("Action")]
        [Description("用户拖动滑块、点两端圆点或翻页时触发。")]
        public event ScrollEventHandler Scroll;

        /// <summary>
        /// <see cref="Value"/> 变化时触发，无论是用户滚动还是代码赋值。
        /// </summary>
        [Category("Action")]
        [Description("当前值发生变化时触发。")]
        public event EventHandler ValueChanged;

        public ScrollBarSurface()
        {
            // 自己绘制全部内容，双缓冲避免拖动时闪烁；允许透明底色，画出父控件的背景；不抢键盘焦点。
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        /// <summary>
        /// 滚动方向。垂直滚动条的滑块上下移动，水平滚动条左右移动。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(ScrollOrientation.VerticalScroll)]
        [Description("滚动方向。")]
        public ScrollOrientation Orientation
        {
            get
            {
                return _orientation;
            }
            set
            {
                if (!Enum.IsDefined(typeof(ScrollOrientation), value))
                {
                    throw new InvalidEnumArgumentException("value", (int)value, typeof(ScrollOrientation));
                }

                if (_orientation == value)
                {
                    return;
                }

                _orientation = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 最小值。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(0)]
        [Description("可取的最小值。")]
        public int Minimum
        {
            get
            {
                return _minimum;
            }
            set
            {
                if (_minimum == value)
                {
                    return;
                }

                // 最小值超过最大值时，最大值跟着抬到最小值，与系统滚动条一致。
                _minimum = value;
                if (!_initializing && _maximum < _minimum)
                {
                    _maximum = _minimum;
                }

                ReclampValue();
            }
        }

        /// <summary>
        /// 最大值。注意用户实际能滚到的最大 Value 是 Maximum - LargeChange + 1。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(100)]
        [Description("范围上限。能滚到的最大值是 Maximum - LargeChange + 1。")]
        public int Maximum
        {
            get
            {
                return _maximum;
            }
            set
            {
                if (_maximum == value)
                {
                    return;
                }

                _maximum = value;
                if (!_initializing && _minimum > _maximum)
                {
                    _minimum = _maximum;
                }

                ReclampValue();
            }
        }

        /// <summary>
        /// 点两端圆点或滚轮一格滚动的量。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(1)]
        [Description("点两端圆点滚动一次的量。")]
        public int SmallChange
        {
            get
            {
                return _smallChange;
            }
            set
            {
                _smallChange = Math.Max(1, value);
            }
        }

        /// <summary>
        /// 点滑块前后空白翻页的量，同时决定滑块长度。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(10)]
        [Description("翻页滚动的量，也决定滑块占轨道的比例。")]
        public int LargeChange
        {
            get
            {
                return _largeChange;
            }
            set
            {
                _largeChange = Math.Max(1, value);
                ReclampValue();
            }
        }

        /// <summary>
        /// 当前值。超出范围时收紧到范围内，不抛异常。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(0)]
        [Bindable(true)]
        [Description("当前值。")]
        public int Value
        {
            get
            {
                return _value;
            }
            set
            {
                // 1、设计器批量赋值期间先原样记下，结束时再收紧。
                if (_initializing)
                {
                    _value = value;
                    return;
                }

                // 2、其余时候立即收紧，变了才通知。
                int clamped = Clamp(value);
                if (clamped == _value)
                {
                    return;
                }

                _value = clamped;
                Invalidate();
                OnValueChanged(EventArgs.Empty);
            }
        }

        /// <summary>
        /// 滑块和两端圆点平时的颜色。
        /// </summary>
        [Category("Appearance")]
        [Description("滑块和两端圆点的颜色。")]
        public Color ThumbColor
        {
            get
            {
                return _thumbColor;
            }
            set
            {
                _thumbColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 鼠标悬停或拖动时的颜色。
        /// </summary>
        [Category("Appearance")]
        [Description("鼠标悬停或拖动时滑块和圆点的颜色。")]
        public Color ThumbHoverColor
        {
            get
            {
                return _thumbHoverColor;
            }
            set
            {
                _thumbHoverColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 滑块粗细，96 DPI 下的像素。控件比它厚时滑块在中间。
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(DefaultThumbThickness)]
        [Description("滑块粗细（96 DPI 下的像素）。")]
        public int ThumbThickness
        {
            get
            {
                return _thumbThickness;
            }
            set
            {
                _thumbThickness = Math.Max(1, Math.Min(64, value));
                Invalidate();
            }
        }

        /// <summary>
        /// 当前能取到的最大值：Maximum - LargeChange + 1，不会小于 Minimum。
        /// </summary>
        public int MaximumValue
        {
            get
            {
                // 中间量使用 long，避免 int.MinValue 到 int.MaxValue 的范围溢出。
                return (int)Math.Max((long)_minimum, (long)_maximum - EffectiveLargeChange + 1L);
            }
        }

        /// <summary>
        /// 翻页量不能超过整个范围，否则滑块比轨道还长。
        /// </summary>
        private int EffectiveLargeChange
        {
            get
            {
                return (int)Math.Max(1L, Math.Min((long)_largeChange, (long)_maximum - _minimum + 1L));
            }
        }

        /// <summary>
        /// 开始批量赋值，由设计器生成的代码调用。
        /// </summary>
        public void BeginInit()
        {
            _initializing = true;
        }

        /// <summary>
        /// 批量赋值结束，按最终的范围收紧当前值。
        /// </summary>
        public void EndInit()
        {
            _initializing = false;
            if (_maximum < _minimum)
            {
                _maximum = _minimum;
            }

            _value = Clamp(_value);
            Invalidate();
        }

        /// <summary>在宽整数域限制目标位置，最后转换为公开 int 值。</summary>
        private int Clamp(long value)
        {
            return (int)Math.Max((long)_minimum, Math.Min((long)MaximumValue, value));
        }

        /// <summary>
        /// 范围或翻页量变化后，把当前值收紧到新范围并重画。
        /// </summary>
        private void ReclampValue()
        {
            if (_initializing)
            {
                Invalidate();
                return;
            }

            int clamped = Clamp(_value);
            if (clamped != _value)
            {
                _value = clamped;
                OnValueChanged(EventArgs.Empty);
            }

            Invalidate();
        }

        private void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private void OnScroll(ScrollEventArgs e)
        {
            ScrollEventHandler handler = Scroll;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>
        /// 把逻辑像素换算为当前 DPI 下的设备像素，最小为 1。
        /// </summary>
        private int Pixels(int logical)
        {
            return Math.Max(1, (int)Math.Round(logical * DeviceDpi / 96.0));
        }

        private bool IsVertical
        {
            get
            {
                return _orientation == ScrollOrientation.VerticalScroll;
            }
        }

        /// <summary>
        /// 按当前尺寸、范围和数值算出滑块位置。
        /// </summary>
        private Metrics Measure()
        {
            Metrics m = new Metrics();
            m.Along = IsVertical ? Height : Width;
            m.Cross = IsVertical ? Width : Height;

            // 1、两端圆点区域固定 10 像素；控件太短时缩小，至少给轨道留 1/3。
            m.Button = Math.Min(Pixels(EndButtonLength), m.Along / 3);
            m.TrackLength = Math.Max(0, m.Along - 2 * m.Button);

            // 2、可滚动的步数 = 最大可取值 - 最小值；没有步数或控件被禁用时不画滑块。
            long steps = (long)MaximumValue - _minimum;
            m.CanScroll = Enabled && steps > 0 && m.TrackLength > 0;
            if (!m.CanScroll)
            {
                return m;
            }

            // 3、滑块长度按 LargeChange 占总量的比例，但不短于最短长度，也不超过轨道。
            long total = (long)_maximum - _minimum + 1L;
            int length = (int)Math.Round((double)m.TrackLength * EffectiveLargeChange / total);
            length = Math.Max(length, Math.Min(Pixels(MinThumbLength), m.TrackLength));
            m.ThumbLength = Math.Min(length, m.TrackLength);

            // 4、滑块起点按当前值在可滚动步数里的位置，落在轨道内。
            double fraction = ((long)_value - _minimum) / (double)steps;
            m.ThumbStart = m.Button + (int)Math.Round(fraction * (m.TrackLength - m.ThumbLength));
            return m;
        }

        /// <summary>
        /// 鼠标坐标在滚动方向上的分量。
        /// </summary>
        private int AlongOf(Point point)
        {
            return IsVertical ? point.Y : point.X;
        }

        private Part HitTest(Point point)
        {
            Metrics m = Measure();
            int along = AlongOf(point);
            // 禁用或无范围时不进入任何按下状态，横向越界同样不命中。
            if (!m.CanScroll || !ClientRectangle.Contains(point) || along < 0 || along >= m.Along)
            {
                return Part.None;
            }

            if (along < m.Button)
            {
                return Part.StartButton;
            }

            if (along >= m.Along - m.Button)
            {
                return Part.EndButton;
            }

            if (!m.CanScroll)
            {
                return Part.None;
            }

            if (along < m.ThumbStart)
            {
                return Part.PageBefore;
            }

            if (along >= m.ThumbStart + m.ThumbLength)
            {
                return Part.PageAfter;
            }

            return Part.Thumb;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Metrics m = Measure();
            if (m.Along <= 0 || m.Cross <= 0)
            {
                return;
            }

            // 滑块和圆点的粗细不超过控件厚度，在厚度方向居中。
            float thickness = Math.Min(Pixels(_thumbThickness), m.Cross);
            float offset = (m.Cross - thickness) / 2f;

            // 1、两端的小圆点。控件被禁用或没有可滚动范围时变暗，仍然看得见。
            float dot = Math.Min(thickness, m.Button);
            if (dot >= 1f)
            {
                DrawDot(g, m, offset, thickness, dot, m.Button / 2f, Part.StartButton);
                DrawDot(g, m, offset, thickness, dot, m.Along - m.Button / 2f, Part.EndButton);
            }

            // 2、滑块。
            if (m.CanScroll)
            {
                RectangleF rect = IsVertical
                    ? new RectangleF(offset, m.ThumbStart, thickness, m.ThumbLength)
                    : new RectangleF(m.ThumbStart, offset, m.ThumbLength, thickness);
                float radius = Math.Min(Pixels(CornerRadius), thickness / 2f);
                using (GraphicsPath path = RoundedRectangle(rect, radius))
                using (SolidBrush brush = new SolidBrush(ColorOf(Part.Thumb)))
                {
                    g.FillPath(brush, path);
                }
            }
        }

        private void DrawDot(Graphics g, Metrics m, float offset, float thickness, float dot, float center, Part part)
        {
            float cross = offset + thickness / 2f;
            RectangleF rect = IsVertical
                ? new RectangleF(cross - dot / 2f, center - dot / 2f, dot, dot)
                : new RectangleF(center - dot / 2f, cross - dot / 2f, dot, dot);
            using (SolidBrush brush = new SolidBrush(ColorOf(part)))
            {
                g.FillEllipse(brush, rect);
            }
        }

        /// <summary>
        /// 某个部位当前的颜色：被指向或按住时用悬停色；控件不可用或没有可滚动范围时变暗。
        /// </summary>
        private Color ColorOf(Part part)
        {
            Color color = (_hotPart == part || _pressedPart == part) ? _thumbHoverColor : _thumbColor;
            if (!Enabled || MaximumValue <= _minimum)
            {
                return Color.FromArgb(Math.Max(1, color.A * 90 / 255), color);
            }

            return color;
        }

        private static GraphicsPath RoundedRectangle(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            if (diameter < 1f)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// 用户滚动：先让外面看一眼并有机会改结果，再写入。
        /// </summary>
        /// <param name="target">想滚到的值。</param>
        /// <param name="type">滚动类型。</param>
        private void ScrollTo(long target, ScrollEventType type)
        {
            if (!Enabled && type != ScrollEventType.EndScroll) return;
            int clamped = Clamp(target);
            if (clamped == _value && type != ScrollEventType.EndScroll)
            {
                return;
            }

            ScrollEventArgs args = new ScrollEventArgs(type, _value, clamped, _orientation);
            OnScroll(args);
            Value = args.NewValue;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }

            _lastMouse = e.Location;
            Part part = HitTest(e.Location);
            if (part == Part.None)
            {
                return;
            }

            // 按下期间抓住鼠标，松开时即使鼠标移出控件也能收到。
            _pressedPart = part;
            Capture = true;
            Invalidate();

            if (part == Part.Thumb)
            {
                _dragOffset = AlongOf(e.Location) - Measure().ThumbStart;
                return;
            }

            // 圆点和翻页区：先走一步，再按住不放时延迟后连续重复。
            RepeatStep();
            StartRepeat();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _lastMouse = e.Location;

            // 1、正在拖动滑块：按鼠标位置换算成值。
            if (_pressedPart == Part.Thumb)
            {
                DragThumb(e.Location);
                return;
            }

            // 2、其余时候只更新指向的部位。按住圆点或翻页区时保持按下状态，不跟着鼠标换。
            if (_pressedPart != Part.None)
            {
                return;
            }

            SetHotPart(HitTest(e.Location));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || _pressedPart == Part.None)
            {
                return;
            }

            EndPress();
            SetHotPart(HitTest(e.Location));
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            // 鼠标被系统收走（比如弹出窗口）时，按下状态不能卡住。
            if (!Capture && _pressedPart != Part.None)
            {
                EndPress();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_pressedPart == Part.None)
            {
                SetHotPart(Part.None);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled || MaximumValue <= _minimum || e.Delta == 0) return;

            // 系统设为 0 行时不滚动；-1 表示整页。精细滚轮累计到一格才滚动。
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines == 0) { _wheelRemainder = 0; return; }
            long total = (long)_wheelRemainder + e.Delta;
            long notches = total / 120L;
            _wheelRemainder = (int)(total % 120L);
            if (notches == 0) return;

            long step = lines < 0 ? EffectiveLargeChange : (long)_smallChange * lines;
            // 分两步限制位移，避免极端系统步长和滚轮量相乘时 long 溢出。
            long magnitude = Math.Min((long)int.MaxValue * 2L + 1L, step);
            long delta = -magnitude * notches;
            ScrollTo((long)_value + delta, delta < 0 ? ScrollEventType.SmallDecrement : ScrollEventType.SmallIncrement);
            ScrollTo(_value, ScrollEventType.EndScroll);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                EndPress();
                _hotPart = Part.None;
                _wheelRemainder = 0;
            }

            Invalidate();
        }

        private void SetHotPart(Part part)
        {
            if (_hotPart == part)
            {
                return;
            }

            _hotPart = part;
            Invalidate();
        }

        /// <summary>
        /// 拖动滑块：滑块起点 = 鼠标位置 - 按下时的偏移，再换算成值。
        /// </summary>
        private void DragThumb(Point point)
        {
            Metrics m = Measure();
            int movable = m.TrackLength - m.ThumbLength;
            if (!m.CanScroll || movable <= 0)
            {
                return;
            }

            double fraction = ((long)AlongOf(point) - _dragOffset - m.Button) / (double)movable;
            fraction = Math.Max(0, Math.Min(1, fraction));
            long steps = (long)MaximumValue - _minimum;
            ScrollTo((long)_minimum + (long)Math.Round(fraction * steps), ScrollEventType.ThumbTrack);
        }

        /// <summary>
        /// 按下圆点或翻页区时执行一步。翻页区在滑块追上鼠标后不再翻。
        /// </summary>
        private void RepeatStep()
        {
            Metrics m = Measure();
            if (!m.CanScroll) return;
            int along = AlongOf(_lastMouse);
            switch (_pressedPart)
            {
                case Part.StartButton:
                    ScrollTo((long)_value - _smallChange, ScrollEventType.SmallDecrement);
                    break;
                case Part.EndButton:
                    ScrollTo((long)_value + _smallChange, ScrollEventType.SmallIncrement);
                    break;
                case Part.PageBefore:
                    if (along < m.ThumbStart)
                    {
                        ScrollTo((long)_value - EffectiveLargeChange, ScrollEventType.LargeDecrement);
                    }

                    break;
                case Part.PageAfter:
                    if (along >= m.ThumbStart + m.ThumbLength)
                    {
                        ScrollTo((long)_value + EffectiveLargeChange, ScrollEventType.LargeIncrement);
                    }

                    break;
            }
        }

        private void StartRepeat()
        {
            if (_repeatTimer == null)
            {
                _repeatTimer = new Timer();
                _repeatTimer.Tick += OnRepeatTick;
            }

            _repeatTimer.Interval = RepeatDelay;
            _repeatTimer.Start();
        }

        private void OnRepeatTick(object sender, EventArgs e)
        {
            _repeatTimer.Interval = RepeatInterval;
            RepeatStep();
        }

        /// <summary>
        /// 松开鼠标或被打断：停止重复，放开鼠标，并通知这一轮滚动结束。
        /// </summary>
        private void EndPress()
        {
            bool scrolled = _pressedPart != Part.None;
            _pressedPart = Part.None;
            if (_repeatTimer != null)
            {
                _repeatTimer.Stop();
            }

            if (Capture)
            {
                Capture = false;
            }

            Invalidate();
            if (scrolled)
            {
                ScrollTo(_value, ScrollEventType.EndScroll);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _repeatTimer != null)
            {
                _repeatTimer.Dispose();
                _repeatTimer = null;
            }

            base.Dispose(disposing);
        }
    }
}
