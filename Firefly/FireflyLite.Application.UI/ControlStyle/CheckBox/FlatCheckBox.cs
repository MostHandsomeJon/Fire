using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 扁平复选框。深色界面专用。继承 UserControl，所以在 VS 里有设计页面，也能从工具箱拖到窗体上。
    /// 系统 Flat 样式的对勾用前景色画在白色方框上，勾选后浅色对勾落在白底上几乎看不见，
    /// 而 FlatAppearance 里的颜色对普通复选框不生效，没法只靠样式属性修正。
    /// 所以这里自己画方框和对勾（由内部的 <see cref="FlatCheckSurface"/> 子控件绘制）：
    /// 未勾选是深色方框加亮边框，勾选是强调色方框加白色对勾，禁用时整体变暗但仍能分清勾选与否。
    /// 方框占位（96 DPI 下 11 像素）、文字起点、自动尺寸、焦点虚线框、点击与空格键的行为都与原来一致，只是外观不同。
    /// 勾选语义与 <see cref="CheckBox"/> 一致：点击、空格键或助记符在 未选 → 选中 → （开启三态时）半选 → 未选 之间切换。
    /// 只支持方框在左侧的默认排列，不支持从右到左；没有 CheckAlign、Appearance、图片，也没有 FlatStyle。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("CheckedChanged")]
    [DefaultProperty("Checked")]
    public partial class FlatCheckBox : UserControl
    {
        /// <summary>
        /// 当前勾选状态。
        /// </summary>
        private CheckState _checkState = CheckState.Unchecked;

        /// <summary>
        /// 是否允许切到半选状态。
        /// </summary>
        private bool _threeState;

        /// <summary>
        /// 点击时是否自动切换勾选状态。
        /// </summary>
        private bool _autoCheck = true;

        /// <summary>
        /// 是否把 &amp; 当作助记符前缀。
        /// </summary>
        private bool _useMnemonic = true;

        /// <summary>
        /// 空格键是否正按着。松开时才算一次点击，与系统复选框一致。
        /// </summary>
        private bool _spacePressed;

        /// <summary>
        /// 勾选与否发生变化（未选 与 选中/半选 之间切换）时触发。
        /// </summary>
        [Category("Property Changed")]
        [Description("勾选状态在 未选 与 选中/半选 之间变化时触发。")]
        public event EventHandler CheckedChanged;

        /// <summary>
        /// 三态状态（未选/选中/半选）发生任何变化时触发。
        /// </summary>
        [Category("Property Changed")]
        [Description("勾选状态（未选/选中/半选）变化时触发。")]
        public event EventHandler CheckStateChanged;

        public FlatCheckBox()
        {
            // 外观（大小、底色、默认文字、自动尺寸方式）都在设计器文件里，设计页面才能看到；
            // 需要随文字自动变大变小的地方，在各自的设计器里把 AutoSize 设为 true。
            InitializeComponent();

            // 点击绘制子控件等同于点击本控件。
            surface.Click += (sender, args) => ActivateFromSurface();

            // 本控件自己不画任何东西，内容都在子控件上；可获得焦点以便键盘操作；允许透明底色。
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick |
                ControlStyles.SupportsTransparentBackColor, true);
        }

        /// <summary>
        /// 是否勾选。选中和半选都算勾选。
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(false)]
        [Bindable(true)]
        [Description("是否勾选。")]
        public bool Checked
        {
            get
            {
                return _checkState != CheckState.Unchecked;
            }
            set
            {
                if (value != Checked)
                {
                    CheckState = value ? CheckState.Checked : CheckState.Unchecked;
                }
            }
        }

        /// <summary>
        /// 勾选状态（未选 / 选中 / 半选）。
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(CheckState.Unchecked)]
        [Bindable(true)]
        [Description("勾选状态：未选、选中或半选。")]
        public CheckState CheckState
        {
            get
            {
                return _checkState;
            }
            set
            {
                // 1、只接受枚举里的值。
                if (!Enum.IsDefined(typeof(CheckState), value))
                {
                    throw new InvalidEnumArgumentException("value", (int)value, typeof(CheckState));
                }

                if (_checkState == value)
                {
                    return;
                }

                // 2、先记下勾与不勾是否变化，再改状态并重画。
                bool checkedChanged = (_checkState != CheckState.Unchecked) != (value != CheckState.Unchecked);
                _checkState = value;
                Invalidate(true);

                // 3、顺序与系统复选框一致：先 CheckedChanged，再 CheckStateChanged；并通知读屏软件状态变了。
                if (checkedChanged)
                {
                    OnCheckedChanged(EventArgs.Empty);
                }

                OnCheckStateChanged(EventArgs.Empty);
                AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
            }
        }

        /// <summary>
        /// 是否允许半选。开启后点击顺序是 未选 → 选中 → 半选 → 未选。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("是否允许半选状态。")]
        public bool ThreeState
        {
            get
            {
                return _threeState;
            }
            set
            {
                _threeState = value;
            }
        }

        /// <summary>
        /// 点击、空格键或助记符是否自动切换勾选状态。关闭后只触发 Click，状态由代码设置。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("点击时是否自动切换勾选状态。")]
        public bool AutoCheck
        {
            get
            {
                return _autoCheck;
            }
            set
            {
                _autoCheck = value;
            }
        }

        /// <summary>
        /// 是否把文字里的 &amp; 当作助记符前缀（&amp;A 显示为带下划线的 A，并支持 Alt+A 切换）。
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("文字里的 & 是否作为助记符前缀。")]
        public bool UseMnemonic
        {
            get
            {
                return _useMnemonic;
            }
            set
            {
                if (_useMnemonic != value)
                {
                    _useMnemonic = value;
                    UpdateAutoSize();
                }
            }
        }

        /// <summary>
        /// 显示文字。UserControl 默认把 Text 藏在属性窗口之外，这里重新公开。
        /// </summary>
        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Bindable(true)]
        public override string Text
        {
            get
            {
                return base.Text;
            }
            set
            {
                base.Text = value;
            }
        }

        /// <summary>
        /// 默认内边距：左右各 4 像素，方框和文字不会直接贴在控件边界上。
        /// 绘制子控件是 Dock 填满的，会自动让出这部分；推荐尺寸里也会加上内边距。
        /// 需要紧贴边界的地方（例如放进表格单元格）把 Padding 设为 0。
        /// </summary>
        protected override Padding DefaultPadding
        {
            get { return new Padding(4, 0, 4, 0); }
        }

        /// <summary>
        /// 是否应显示焦点虚线框：本控件有焦点，且系统要求显示焦点提示。供子控件绘制时使用。
        /// </summary>
        internal bool DisplayFocusCue
        {
            get { return Focused && ShowFocusCues; }
        }

        /// <summary>
        /// 以代码方式点击一次，效果与用户点击相同。控件不可用或无法获得焦点时不处理。
        /// </summary>
        public void PerformClick()
        {
            if (CanSelect)
            {
                OnClick(EventArgs.Empty);
            }
        }

        /// <summary>
        /// 由内部子控件的点击调用：先获取焦点，再触发一次点击，效果等同于直接点击本控件。
        /// </summary>
        internal void ActivateFromSurface()
        {
            Focus();
            OnClick(EventArgs.Empty);
        }

        protected virtual void OnCheckedChanged(EventArgs e)
        {
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        protected virtual void OnCheckStateChanged(EventArgs e)
        {
            EventHandler handler = CheckStateChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>
        /// 点击时先切换勾选状态（AutoCheck 为 true 时），再触发 Click 事件，顺序与系统复选框一致。
        /// </summary>
        protected override void OnClick(EventArgs e)
        {
            // 1、按当前状态切到下一个。
            if (_autoCheck)
            {
                switch (_checkState)
                {
                    case CheckState.Unchecked:
                        CheckState = CheckState.Checked;
                        break;
                    case CheckState.Checked:
                        CheckState = _threeState ? CheckState.Indeterminate : CheckState.Unchecked;
                        break;
                    default:
                        CheckState = CheckState.Unchecked;
                        break;
                }
            }

            // 2、再交给基类触发 Click。
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // 1、空格按下只记录，松开时才算一次点击。
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space && !e.Alt && !e.Control)
            {
                _spacePressed = true;
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            // 1、按下过空格再松开，才触发点击。
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Space && _spacePressed)
            {
                _spacePressed = false;
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }

        /// <summary>
        /// 助记符（文字里 &amp; 后面的字母，按 Alt+该字母）：获得焦点并切换一次。
        /// </summary>
        protected override bool ProcessMnemonic(char charCode)
        {
            if (_useMnemonic && IsMnemonic(charCode, Text) && CanSelect)
            {
                if (Focus())
                {
                    OnClick(EventArgs.Empty);
                }

                return true;
            }

            return false;
        }

        protected override void OnGotFocus(EventArgs e)
        {
            // 1、获得焦点后重画，显示焦点框。
            base.OnGotFocus(e);
            Invalidate(true);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            // 1、失去焦点时丢弃未完成的空格按下，并去掉焦点框。
            _spacePressed = false;
            base.OnLostFocus(e);
            Invalidate(true);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            // 1、文字变了：重算自动尺寸并重画；读屏软件的名称也变了。
            base.OnTextChanged(e);
            UpdateAutoSize();
            AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateAutoSize();
        }

        protected override void OnPaddingChanged(EventArgs e)
        {
            base.OnPaddingChanged(e);
            UpdateAutoSize();
        }

        protected override void OnAutoSizeChanged(EventArgs e)
        {
            base.OnAutoSizeChanged(e);
            UpdateAutoSize();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            // 1、创建窗口句柄后 DPI 可能与构造时不同，重新算一次尺寸。
            base.OnHandleCreated(e);
            UpdateAutoSize();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateAutoSize();
        }

        /// <summary>
        /// 自动尺寸开启时，把控件大小调整为推荐尺寸，并重画。
        /// </summary>
        private void UpdateAutoSize()
        {
            if (AutoSize && !IsDisposed)
            {
                Size preferred = GetPreferredSize(Size.Empty);
                if (Size != preferred)
                {
                    Size = preferred;
                }
            }

            Invalidate(true);
        }

        /// <summary>
        /// 推荐尺寸：文字宽加 16、文字高加 4（96 DPI 下）；没有文字时只留下方框的位置。
        /// 这套数与原来继承 CheckBox 时的自动尺寸逐项对过，所以现有窗体里的复选框大小不变。
        /// </summary>
        /// <param name="proposedSize">父容器建议的尺寸（此处未使用）。</param>
        /// <returns>推荐的控件尺寸。</returns>
        public override Size GetPreferredSize(Size proposedSize)
        {
            float scale = DeviceDpi / 96f;
            int boxSize = FlatCheckSurface.ScaleSize(FlatCheckSurface.BoxSize96, scale);

            // 1、没有文字：只有方框。
            string text = Text;
            Padding padding = Padding;
            if (string.IsNullOrEmpty(text))
            {
                return new Size(
                    FlatCheckSurface.ScaleSize(12, scale) + padding.Horizontal,
                    boxSize + padding.Vertical);
            }

            // 2、有文字：量文字，再加上方框占位和上下留白。
            TextFormatFlags flags = FlatCheckSurface.GetTextFlags(_useMnemonic, false, false);
            Size textSize = TextRenderer.MeasureText(text, Font, new Size(int.MaxValue, int.MaxValue), flags);
            int width = textSize.Width + FlatCheckSurface.ScaleSize(16, scale) + padding.Horizontal;
            int height = Math.Max(boxSize, textSize.Height + FlatCheckSurface.ScaleSize(4, scale)) + padding.Vertical;
            return new Size(width, height);
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FlatCheckBoxAccessibleObject(this);
        }

        /// <summary>
        /// 读屏软件看到的复选框：角色是复选框，状态反映勾选，默认动作是切换。
        /// 继承 CheckBox 时这些是系统自带的，改成 UserControl 后需要自己提供。
        /// </summary>
        private sealed class FlatCheckBoxAccessibleObject : ControlAccessibleObject
        {
            private readonly FlatCheckBox _owner;

            public FlatCheckBoxAccessibleObject(FlatCheckBox owner)
                : base(owner)
            {
                _owner = owner;
            }

            public override AccessibleRole Role
            {
                get
                {
                    AccessibleRole role = _owner.AccessibleRole;
                    return role != AccessibleRole.Default ? role : AccessibleRole.CheckButton;
                }
            }

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = base.State;
                    switch (_owner.CheckState)
                    {
                        case CheckState.Checked:
                            state |= AccessibleStates.Checked;
                            break;
                        case CheckState.Indeterminate:
                            state |= AccessibleStates.Indeterminate;
                            break;
                    }

                    return state;
                }
            }

            public override string DefaultAction
            {
                get
                {
                    string action = _owner.AccessibleDefaultActionDescription;
                    if (action != null)
                    {
                        return action;
                    }

                    return _owner.Checked ? "取消勾选" : "勾选";
                }
            }

            public override void DoDefaultAction()
            {
                _owner.PerformClick();
            }
        }
    }
}
