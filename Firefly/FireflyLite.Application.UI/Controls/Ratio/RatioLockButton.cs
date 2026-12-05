using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Resources;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 宽高比例锁。锁定后由使用方按当前宽高比联动另一边。
    /// 圆形、方形二维码等对象把 <see cref="Forced"/> 设为 true，操作者不能解开。
    /// 本按钮只切换锁定状态和图标，不改宽高数值。
    /// </summary>
    [DefaultEvent("LockedChanged")]
    [DefaultProperty("Locked")]
    [ToolboxItem(true)]
    public partial class RatioLockButton : UserControl
    {
        /// <summary>
        /// 未锁定时的按钮底色。
        /// </summary>
        private static readonly Color IdleFill = Color.FromArgb(34, 35, 55);

        /// <summary>
        /// 未锁定时的按钮边框。
        /// </summary>
        private static readonly Color IdleBorder = Color.FromArgb(102, 105, 129);

        /// <summary>
        /// 锁定时的按钮底色，比未锁定更偏蓝。
        /// </summary>
        private static readonly Color LockedFill = Color.FromArgb(36, 92, 120);

        /// <summary>
        /// 锁定时的按钮边框，用来标出当前已锁住。
        /// </summary>
        private static readonly Color LockedBorder = Color.FromArgb(80, 180, 222);

        /// <summary>
        /// 创建未锁定的比例锁按钮。图标用 UiIcons 里的锁和开锁。
        /// </summary>
        public RatioLockButton()
        {
            // 1、设计器已经放好图标按钮。
            InitializeComponent();

            // 2、按未锁定刷一次开锁图标和底色。
            ApplyAppearance();
        }

        /// <summary>
        /// 用户自己锁上的状态。只由用户点击和外部赋值改变，对象强制等宽高时不改它。
        /// 取消强制后，按钮回到这个状态，不会把上一个对象的强制约束带到下一个对象。
        /// </summary>
        private bool _locked;

        /// <summary>
        /// 当前是否锁定宽高比。对象强制等宽高时始终为 true。
        /// 设计器不序列化这个属性。Locked 与设计器的“锁定控件”重名，写进 InitializeComponent 后设计页无法打开。
        /// </summary>
        [Category("数据")]
        [DefaultValue(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Locked
        {
            get
            {
                // 1、强制等宽高时对外始终是锁定，即使用户字段还是 false。
                if (_forced)
                {
                    return true;
                }

                return _locked;
            }
            set
            {
                // 1、对象强制等宽高时，外面的写入一律忽略，用户锁定状态原样保留。
                if (_forced)
                {
                    return;
                }

                // 2、状态没变就不再换图标，也不重复发事件。
                if (_locked == value)
                {
                    return;
                }

                // 3、记下新状态，再换锁图标和边框颜色。
                _locked = value;
                ApplyAppearance();

                // 4、通知外面锁定状态已换。宽高联动由使用方处理。
                if (LockedChanged != null)
                {
                    LockedChanged(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// 对象强制等宽高。为 true 时点击和空格都不能解开。
        /// </summary>
        private bool _forced;

        /// <summary>
        /// 为 true 时锁死，点击和空格都不会解开。用于圆和方形二维码。
        /// </summary>
        [Category("数据")]
        [DefaultValue(false)]
        public bool Forced
        {
            get
            {
                // 1、返回对象是否强制等宽高。为 true 时锁按钮不能解开。
                return _forced;
            }
            set
            {
                // 1、记下对象是否强制等宽高。用户锁定状态 _locked 不动。
                _forced = value;

                // 2、刷新图标。强制时按锁定来画，取消强制后回到用户自己的状态。
                // 设置强制不发 LockedChanged，这不是用户点击。
                ApplyAppearance();
            }
        }

        /// <summary>
        /// 锁定状态被用户改变。代码设置 <see cref="Forced"/> 不触发。
        /// </summary>
        [Category("行为")]
        public event EventHandler LockedChanged;

        /// <summary>
        /// 点击图标按钮切换锁定。对象强制约束时不切换。
        /// </summary>
        private void OnButtonClick(object sender, EventArgs e)
        {
            // 1、圆和方形二维码锁死，点击无效果。
            if (_forced)
            {
                return;
            }

            // 2、在锁定和未锁定之间切换。当前锁着就解开，当前开着就锁上。
            bool next = false;
            if (!_locked)
            {
                next = true;
            }

            Locked = next;
        }

        /// <summary>
        /// 锁定用闭合锁和蓝色边，解开用打开的锁。
        /// </summary>
        private void ApplyAppearance()
        {
            // 1、强制等宽高也按锁定来画。读 Locked 时，强制状态下始终是锁定。
            bool active = false;
            if (Locked)
            {
                active = true;
            }

            // 2、锁定用闭合锁，解开用打开的锁。
            if (active)
            {
                _button.IconImage = UiIcons.Lock;
                _button.NormalBackColor = LockedFill;
                _button.NormalBorderColor = LockedBorder;
                _button.AccessibleName = "已锁定宽高比";
                return;
            }

            // 3、未锁定用开锁图标和常态底色。
            _button.IconImage = UiIcons.LockOpen;
            _button.NormalBackColor = IdleFill;
            _button.NormalBorderColor = IdleBorder;
            _button.AccessibleName = "未锁定宽高比";
        }
    }
}
