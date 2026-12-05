using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 圆形勾选框（只有圆圈，不带文字）。继承 UserControl，所以在 VS 里有设计页面，也能从工具箱拖到窗体上。
    /// 需要带文字时用 <see cref="CircleCheckBox"/>，它在右侧放了一个文字标签，内部就是用本控件画圆圈。
    /// 勾选语义与 <see cref="CheckBox"/> 一致：点击或按空格在 未选 → 选中 → （开启三态时）半选 → 未选 之间切换，
    /// 状态属性是 <see cref="Checked"/>、<see cref="CheckState"/> 和 <see cref="ThreeState"/>，
    /// 变化时先触发 <see cref="CheckedChanged"/>（仅在勾与不勾发生变化时），再触发 <see cref="CheckStateChanged"/>。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("CheckedChanged")]
    [DefaultProperty("Checked")]
    public partial class CircleCheckGlyph : UserControl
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

        /// <summary>
        /// 初始化控件的绘制方式。外观属性（底色、前景色、尺寸）在设计器文件里设置。
        /// </summary>
        public CircleCheckGlyph()
        {
            InitializeComponent();
            symbolView.Click += (sender, args) => ActivateFromCaption();

            // 自己绘制内容（UserPaint），双缓冲减少闪烁，尺寸变化时重绘；
            // 可获得焦点（Selectable）以便键盘操作；允许透明底色，透明时画出父控件的背景。
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw |
                ControlStyles.Selectable | ControlStyles.StandardClick |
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

                // 3、顺序与系统复选框一致：先 CheckedChanged，再 CheckStateChanged。
                if (checkedChanged)
                {
                    OnCheckedChanged(EventArgs.Empty);
                }

                OnCheckStateChanged(EventArgs.Empty);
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
        /// 由外部文字标签的点击调用：先获取焦点，再触发一次点击，效果等同于直接点击圆圈。
        /// </summary>
        internal void ActivateFromCaption()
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
        /// 点击时先切换勾选状态，再触发 Click 事件，顺序与系统复选框一致。
        /// </summary>
        protected override void OnClick(EventArgs e)
        {
            // 1、按当前状态切到下一个。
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

        /// <summary>
        /// 将逻辑像素换算为当前 DPI 下的设备像素，最小为 1。
        /// 例如 96 DPI 下 21 逻辑像素就是 21 设备像素，144 DPI 下约为 32。
        /// </summary>
        /// <param name="logical">按 96 DPI 设计的逻辑像素值。</param>
        /// <returns>当前 DPI 下对应的设备像素值。</returns>
        private int Pixels(int logical)
        {
            return Math.Max(1, (int)Math.Round(logical * DeviceDpi / 96.0));
        }

        /// <summary>
        /// 返回控件的推荐尺寸：正方形，边长为 28 逻辑像素，再加上 Padding。
        /// 圆本身 21 逻辑像素，四周各留约 3.5 像素空隙，不会贴着控件边界。
        /// </summary>
        /// <param name="proposedSize">父容器建议的尺寸（此处未使用）。</param>
        /// <returns>推荐的控件尺寸。</returns>
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(Padding.Horizontal + Pixels(28), Padding.Vertical + Pixels(28));
        }

        internal bool DisplayFocusCue => Focused && ShowFocusCues;
    }
}