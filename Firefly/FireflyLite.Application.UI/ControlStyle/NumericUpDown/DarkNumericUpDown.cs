using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 深色数值输入。属性栏里的毫米、角度、阵列数量都用它。
    /// 输入过程只更新 <see cref="Value"/>；按 Enter 或由外部调用 <see cref="TryAccept"/> 才算这个框的数字有效。
    /// 不写业务，不产生撤销记录。
    /// </summary>
    [DefaultEvent("ValueChanged")]
    [DefaultProperty("Value")]
    [ToolboxItem(true)]
    public partial class DarkNumericUpDown : UserControl
    {
        private decimal _value;
        private decimal _minimum = -100000m;
        private decimal _maximum = 100000m;
        private decimal _increment = 0.1m;
        private int _decimalPlaces = 3;
        private bool _readOnly;
        private bool _blank;
        private bool _invalid;
        private bool _suppress;
        private bool _hover;
        private int _pressedSpin;

        /// <summary>设计器或宿主提供的最小尺寸；字体变化不能使文本区被裁切。</summary>
        private Size _baseMinimumSize;

        /// <summary>
        /// 创建深色数值框。外壳自绘边框和加减按钮，中间用无边框文本框输入。
        /// </summary>
        public DarkNumericUpDown()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            InitializeComponent();
            _baseMinimumSize = MinimumSize;
            UpdateFontMinimumHeight();
            _text.Text = Format(_value);
        }

        /// <summary>
        /// 当前接受的数值。代码赋值不触发 <see cref="ValueChanged"/>。
        /// </summary>
        [Category("数据")]
        [Description("当前数值。代码赋值不触发 ValueChanged。")]
        public decimal Value
        {
            get { return _value; }
            set
            {
                // 1、外部写入真实尺寸时，先去掉破折号，再显示这个数。
                if (_blank)
                {
                    _blank = false;
                    UpdateTextAccess();
                }

                Assign(value, false);
            }
        }

        /// <summary>
        /// 允许的最小值。
        /// </summary>
        [Category("数据")]
        [DefaultValue(typeof(decimal), "-100000")]
        public decimal Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }

                Assign(_value, false);
            }
        }

        /// <summary>
        /// 允许的最大值。
        /// </summary>
        [Category("数据")]
        [DefaultValue(typeof(decimal), "100000")]
        public decimal Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_minimum > _maximum)
                {
                    _minimum = _maximum;
                }

                Assign(_value, false);
            }
        }

        /// <summary>
        /// 加减按钮和方向键每次改变的量。
        /// </summary>
        [Category("数据")]
        [DefaultValue(typeof(decimal), "0.1")]
        public decimal Increment
        {
            get { return _increment; }
            set { _increment = value == 0m ? 1m : Math.Abs(value); }
        }

        /// <summary>
        /// 小数位数。0 表示整数。
        /// </summary>
        [Category("数据")]
        [DefaultValue(3)]
        public int DecimalPlaces
        {
            get { return _decimalPlaces; }
            set
            {
                int next = value;
                if (next < 0)
                {
                    next = 0;
                }

                if (next > 6)
                {
                    next = 6;
                }

                _decimalPlaces = next;
                Assign(_value, false);
            }
        }

        /// <summary>
        /// 为 true 时显示破折号，表示这一轴没有值。代码再写入 <see cref="Value"/> 后恢复数字。
        /// </summary>
        [Category("行为")]
        [DefaultValue(false)]
        public bool Blank
        {
            get { return _blank; }
            set
            {
                // 1、状态没变就不用重画。
                if (_blank == value)
                {
                    return;
                }

                _blank = value;
                if (_blank)
                {
                    SetInvalid(false);
                }

                // 2、访问权限取决于两个状态，显示内容仍由 Blank 单独决定。
                //    恢复数字时不能解除宿主设置的只读限制。
                UpdateTextAccess();
                _suppress = true;
                try
                {
                    _text.Text = _blank ? "—" : Format(_value);
                }
                finally
                {
                    _suppress = false;
                }
                Invalidate();
            }
        }

        /// <summary>
        /// 为 true 时显示当前值，但不能改。用于对象不具备的 Z 尺寸。
        /// </summary>
        [Category("行为")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get { return _readOnly; }
            set
            {
                _readOnly = value;
                // 不能因宿主取消只读而解除未选中/不适用状态的输入保护。
                UpdateTextAccess();
                Invalidate();
            }
        }

        /// <summary>
        /// 当前文字不是合法数字。空白和破折号不算无效。
        /// </summary>
        [Browsable(false)]
        public bool HasInvalidText
        {
            get { return _invalid; }
        }

        /// <summary>
        /// 用户把数字改成另一个有效值时触发。代码设置 <see cref="Value"/> 不触发。
        /// </summary>
        [Category("行为")]
        public event EventHandler ValueChanged;

        /// <summary>
        /// 文字从合法变成非法，或从非法恢复时触发。
        /// </summary>
        [Category("行为")]
        public event EventHandler ValidityChanged;

        /// <summary>
        /// 用户在本框按下 Enter，且当前文字能解析成数值时触发。
        /// 属性组用它把整组待提交修改一次提交。
        /// </summary>
        [Category("行为")]
        public event EventHandler CommitRequested;

        /// <summary>
        /// 解析当前文字。成功则写回 <see cref="Value"/> 并格式化显示。
        /// </summary>
        /// <returns>文字是有效数字时返回 true。只读框直接返回 true。</returns>
        public bool TryAccept()
        {
            if (_blank || _readOnly)
            {
                return true;
            }

            decimal parsed;
            if (!TryParse(_text.Text, out parsed))
            {
                return false;
            }

            Assign(parsed, true);
            WriteText(_value);
            return true;
        }

        /// <summary>
        /// 丢弃未合法的文字，恢复为当前 <see cref="Value"/>。文字合法时不做任何事。
        /// 控件被隐藏或变为只读、用户已不能修改它时调用，避免残留的非法文字阻止提交。
        /// </summary>
        public void DiscardInvalidText()
        {
            if (!_invalid)
            {
                return;
            }

            WriteText(_value);
        }

        /// <summary>
        /// 按字体把文本框放在边框内，右侧留给加减按钮。
        /// </summary>
        /// <param name="e">布局事件参数。</param>
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_text == null)
            {
                return;
            }

            // 文本框随实际字体高度垂直居中；最小高度由字体变化逻辑保证。
            // 文本与步进区使用同一套缩放尺寸，避免高 DPI 下发生重叠。
            int left = Math.Min(ScaleLogical(6), Math.Max(0, ClientSize.Width - 1));
            int top = Math.Max(0, (ClientSize.Height - _text.PreferredHeight) / 2);
            int width = Math.Max(0, SpinDividerX() - left - ScaleLogical(2));
            _text.SetBounds(left, top, width, _text.PreferredHeight);
        }

        /// <summary>
        /// 画边框和右侧加减按钮。焦点、悬停沿用深色下拉框的边框色。
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width < 2 || ClientSize.Height < 2)
            {
                return;
            }

            Color border;
            if (_invalid && !IsInputBlocked)
            {
                border = Color.FromArgb(196, 92, 92);
            }
            else if (IsInputBlocked)
            {
                border = Color.FromArgb(75, 78, 99);
            }
            else if (_text.Focused && ShowFocusCues)
            {
                border = Color.FromArgb(80, 180, 222);
            }
            else if (_hover)
            {
                border = Color.FromArgb(136, 153, 184);
            }
            else
            {
                border = Color.FromArgb(102, 105, 129);
            }

            using (var pen = new Pen(border))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
                int divider = SpinDividerX();
                e.Graphics.DrawLine(pen, divider, 1, divider, ClientSize.Height - 2);
            }

            DrawSpinGlyph(e.Graphics, UpBounds(), true, _pressedSpin == 1);
            DrawSpinGlyph(e.Graphics, DownBounds(), false, _pressedSpin == -1);
        }

        /// <summary>
        /// 点到外壳或加减按钮时处理步进；点文本区则把焦点交给文本框。
        /// </summary>
        /// <param name="e">鼠标按下事件参数。</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            // 空值、只读及禁用时不出现可操作的步进按下反馈，也不抢占文本焦点。
            if (e.Button != MouseButtons.Left || IsInputBlocked)
            {
                return;
            }

            if (UpBounds().Contains(e.Location))
            {
                _pressedSpin = 1;
                Step(_increment);
                Invalidate();
                return;
            }

            if (DownBounds().Contains(e.Location))
            {
                _pressedSpin = -1;
                Step(-_increment);
                Invalidate();
                return;
            }

            if (!_readOnly)
            {
                _text.Focus();
            }
        }

        /// <summary>
        /// 松开鼠标时取消加减按钮的按下状态。
        /// </summary>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_pressedSpin == 0)
            {
                return;
            }

            _pressedSpin = 0;
            Invalidate();
        }

        /// <summary>捕获被系统取消时清除步进按下视觉状态。</summary>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && _pressedSpin != 0)
            {
                _pressedSpin = 0;
                Invalidate();
            }
        }

        /// <summary>
        /// 鼠标进入外壳时显示悬停边框。
        /// </summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            SetHover(true);
        }

        /// <summary>
        /// 鼠标离开外壳时，若仍在客户区内则保持悬停。
        /// </summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }

        /// <summary>
        /// 字体变化时同步内部文本框，避免外壳和文字两套字号。
        /// </summary>
        /// <param name="e">字体变化事件参数。</param>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_text != null)
            {
                _text.Font = Font;
                // 宿主放大字体或系统缩放时，先留出实际文字所需高度，再重新布局。
                UpdateFontMinimumHeight();
                PerformLayout();
            }
        }

        /// <summary>根据真实文字高度调整最小高度，不改动业务值和横向布局。</summary>
        private void UpdateFontMinimumHeight()
        {
            // 初始化设计器尚未登记原始最小尺寸时不干预布局。
            if (_text == null || _baseMinimumSize.IsEmpty) return;
            int required = Math.Max(_baseMinimumSize.Height, _text.PreferredHeight + 8);
            // 保留宿主已有的更大最小尺寸；缩小字体时不强制缩小宿主控件。
            if (MinimumSize.Height < required)
                MinimumSize = new Size(Math.Max(MinimumSize.Width, _baseMinimumSize.Width), required);
        }

        /// <summary>步进及文本输入统一使用的有效阻止状态。</summary>
        private bool IsInputBlocked => _blank || _readOnly || !Enabled;

        /// <summary>启用状态变化时清除残留按下效果，保持绘制和操作一致。</summary>
        /// <param name="e">启用状态事件参数。</param>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (IsInputBlocked) _pressedSpin = 0;
            Invalidate();
        }

        /// <summary>将 96 DPI 逻辑像素转换为当前控件像素。</summary>
        private int ScaleLogical(int value)
        {
            return Math.Max(1, (int)Math.Round(value * Math.Max(1, DeviceDpi) / 96d));
        }

        /// <summary>步进区分隔线，窄尺寸下保留有效的客户区范围。</summary>
        private int SpinDividerX()
        {
            return Math.Max(0, ClientSize.Width - ScaleLogical(18));
        }

        /// <summary>上步进按钮的实际命中范围，与绘制区域共用。</summary>
        private Rectangle UpBounds()
        {
            int x = Math.Min(ClientSize.Width, SpinDividerX() + 1);
            int y = Math.Min(1, ClientSize.Height);
            return new Rectangle(x, y, Math.Max(0, ClientSize.Width - x - 1),
                Math.Max(0, ClientSize.Height / 2 - y));
        }

        /// <summary>下步进按钮的实际命中范围，与绘制区域共用。</summary>
        private Rectangle DownBounds()
        {
            int x = Math.Min(ClientSize.Width, SpinDividerX() + 1);
            int y = ClientSize.Height / 2;
            return new Rectangle(x, y, Math.Max(0, ClientSize.Width - x - 1),
                Math.Max(0, ClientSize.Height - y - 1));
        }

        /// <summary>按有效输入状态绘制步进箭头，禁止状态不显示按下高亮。</summary>
        /// <param name="graphics">当前绘制上下文。</param>
        /// <param name="bounds">箭头绘制区域。</param>
        /// <param name="up">是否为上箭头。</param>
        /// <param name="pressed">是否为当前按下箭头。</param>
        private void DrawSpinGlyph(Graphics graphics, Rectangle bounds, bool up, bool pressed)
        {
            if (bounds.Width < 3 || bounds.Height < 3) return;
            // 保留深色主题原有配色；空值、只读、禁用使用相同的弱化反馈。
            if (pressed && !IsInputBlocked)
            {
                using (var brush = new SolidBrush(FireflyTheme.PrimaryButtonHover))
                {
                    graphics.FillRectangle(brush, bounds);
                }
            }

            int cx = bounds.Left + bounds.Width / 2;
            int cy = bounds.Top + bounds.Height / 2;
            int dx = Math.Min(ScaleLogical(4), (bounds.Width - 1) / 2);
            int dy = Math.Min(ScaleLogical(3), (bounds.Height - 1) / 2);
            Point[] triangle = up
                ? new[] { new Point(cx - dx, cy + dy), new Point(cx + dx, cy + dy), new Point(cx, cy - dy) }
                : new[] { new Point(cx - dx, cy - dy), new Point(cx + dx, cy - dy), new Point(cx, cy + dy) };
            Color color = IsInputBlocked ? Color.FromArgb(120, 126, 146) : Color.FromArgb(210, 216, 230);
            using (var brush = new SolidBrush(color))
            {
                graphics.FillPolygon(brush, triangle);
            }
        }

        /// <summary>统一同步内部文本框的可编辑状态、Tab 焦点及现有主题颜色。</summary>
        private void UpdateTextAccess()
        {
            // 空值及只读各自独立限制编辑；两者都解除时才恢复普通输入。
            bool blocked = _blank || _readOnly;
            if (IsInputBlocked) _pressedSpin = 0;
            _text.ReadOnly = blocked;
            _text.TabStop = !blocked;
            _text.ForeColor = blocked ? Color.FromArgb(150, 156, 176) : ForeColor;
        }

        /// <summary>处理可编辑数字文本的变化，保留非法输入反馈。</summary>
        /// <param name="sender">内部文本框。</param>
        /// <param name="e">文本变化事件参数。</param>
        private void OnTextChanged(object sender, EventArgs e)
        {
            // 空值状态的占位符不是数字输入，不允许改变保存的数值。
            if (_suppress || _readOnly || _blank)
            {
                return;
            }

            decimal parsed;
            if (!TryParse(_text.Text, out parsed))
            {
                // 1、正在输入的文字还不是数字时标出错误边，不改已接受的值。空着也算无效。
                SetInvalid(true);
                return;
            }

            SetInvalid(false);
            Assign(parsed, true);
        }

        /// <summary>处理数字输入的接受、恢复及步进按键。</summary>
        /// <param name="sender">内部文本框。</param>
        /// <param name="e">键盘事件参数。</param>
        private void OnTextKeyDown(object sender, KeyEventArgs e)
        {
            // 即使空值框仍保有鼠标焦点，按键也不能将占位符恢复为数字或触发应用。
            if (IsInputBlocked) return;

            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (TryAccept() && CommitRequested != null)
                {
                    CommitRequested(this, EventArgs.Empty);
                }

                return;
            }

            if (e.KeyCode == Keys.Escape)
            {
                if (_text.Text != Format(_value))
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    WriteText(_value);
                }

                return;
            }

            if (e.KeyCode == Keys.Up)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                Step(_increment);
                return;
            }

            if (e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                Step(-_increment);
            }
        }

        private void OnTextKeyPress(object sender, KeyPressEventArgs e)
        {
            if (_readOnly || char.IsControl(e.KeyChar))
            {
                return;
            }

            if (char.IsDigit(e.KeyChar))
            {
                return;
            }

            char separator = '.';
            string cultureSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
            if (!string.IsNullOrEmpty(cultureSeparator))
            {
                separator = cultureSeparator[0];
            }

            if (_decimalPlaces > 0 && (e.KeyChar == '.' || e.KeyChar == separator))
            {
                string current = _text.Text;
                if (current.IndexOf('.') < 0 && current.IndexOf(separator) < 0)
                {
                    return;
                }
            }

            if (e.KeyChar == '-' && _minimum < 0m && _text.SelectionStart == 0 && _text.Text.IndexOf('-') < 0)
            {
                return;
            }

            e.Handled = true;
        }

        private void OnTextMouseWheel(object sender, MouseEventArgs e)
        {
            if (IsInputBlocked || e.Delta == 0)
            {
                return;
            }

            var handled = e as HandledMouseEventArgs;
            if (handled != null)
            {
                handled.Handled = true;
            }

            Step(e.Delta > 0 ? _increment : -_increment);
        }

        private void OnTextFocusChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        private void OnTextMouseEnter(object sender, EventArgs e)
        {
            SetHover(true);
        }

        private void OnTextMouseLeave(object sender, EventArgs e)
        {
            SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }

        private void SetHover(bool value)
        {
            if (_hover == value)
            {
                return;
            }

            _hover = value;
            Invalidate();
        }

        private void Step(decimal delta)
        {
            if (IsInputBlocked)
            {
                return;
            }

            // decimal 的极值步进可能溢出；饱和到相应边界，不抛出 UI 事件异常。
            decimal next;
            try { next = _value + delta; }
            catch (OverflowException) { next = delta > 0m ? _maximum : _minimum; }
            Assign(next, true);
            WriteText(_value);
        }

        private void Assign(decimal value, bool raise)
        {
            // 先限制输入范围，再舍入并二次限制，避免舍入越过非整步边界。
            value = Clamp(Round(Clamp(value)));
            bool changed = value != _value;
            _value = value;

            // 1、破折号状态只记住数值，不把 0.001 这类下限画出来。
            if (_blank)
            {
                if (raise && changed && ValueChanged != null)
                {
                    ValueChanged(this, EventArgs.Empty);
                }

                return;
            }

            if (!raise || !_text.Focused)
            {
                WriteText(value);
            }

            if (raise && changed && ValueChanged != null)
            {
                ValueChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 更新非法文字标记，有变化才通知外面。
        /// </summary>
        private void SetInvalid(bool value)
        {
            if (_invalid == value)
            {
                return;
            }

            _invalid = value;
            Invalidate();
            if (ValidityChanged != null)
            {
                ValidityChanged(this, EventArgs.Empty);
            }
        }

        private void WriteText(decimal value)
        {
            SetInvalid(false);
            string text = Format(value);
            if (_text.Text == text)
            {
                return;
            }

            _suppress = true;
            try { _text.Text = text; }
            finally { _suppress = false; }
        }

        private decimal Clamp(decimal value)
        {
            if (value < _minimum)
            {
                return _minimum;
            }

            if (value > _maximum)
            {
                return _maximum;
            }

            return value;
        }

        private decimal Round(decimal value)
        {
            return Math.Round(value, _decimalPlaces, MidpointRounding.AwayFromZero);
        }

        /// <summary>正常按设定精度显示；非整步边界使用足够的额外小数位确保往返一致。</summary>
        private string Format(decimal value)
        {
            // 若范围边界本身比显示精度更精细，不显示一个超出范围或不同于真实值的数字。
            int digits = _decimalPlaces;
            while (digits < 28 && Math.Round(value, digits, MidpointRounding.AwayFromZero) != value)
                digits++;
            return value.ToString("F" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture);
        }

        private static bool TryParse(string text, out decimal value)
        {
            if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            {
                return true;
            }

            return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
