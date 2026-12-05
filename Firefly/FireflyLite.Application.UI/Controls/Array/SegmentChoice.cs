using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 两段互斥选择。阵列优先级和遍历方向共用这一块，左右各是一颗按钮。
    /// 同一时间只能选中一段。点已选中的那段不会再次发事件。
    /// </summary>
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    [ToolboxItem(true)]
    public partial class SegmentChoice : UserControl
    {
        /// <summary>
        /// 选中段的底色，与定位点选中格的高亮蓝相同。
        /// </summary>
        private static readonly Color SelectedFill = Color.FromArgb(36, 110, 150);

        /// <summary>
        /// 未选中段的底色。
        /// </summary>
        private static readonly Color IdleFill = Color.FromArgb(34, 35, 55);

        /// <summary>
        /// 鼠标停在未选中段上时的底色，比常态略亮。
        /// </summary>
        private static readonly Color HoverFill = Color.FromArgb(48, 52, 78);

        /// <summary>
        /// 创建两段选择。按钮由设计器生成，默认选中左侧。
        /// </summary>
        public SegmentChoice()
        {
            // 1、设计器已经放好左右两颗按钮，并写上默认文字。
            InitializeComponent();

            // 2、按默认左段刷一次底色，设计页和运行时的选中态一致。
            ApplySelection();
        }

        /// <summary>
        /// 当前选中段。0 是左段，1 是右段。
        /// </summary>
        private int _selectedIndex;

        /// <summary>
        /// 当前选中段。0 为左，1 为右。其它值都收成左段。
        /// </summary>
        [Category("数据")]
        [DefaultValue(0)]
        public int SelectedIndex
        {
            get
            {
                // 1、返回当前选中段。0 是左段，1 是右段。
                return _selectedIndex;
            }
            set
            {
                // 1、只接受 0 和 1。传入其它值时当成左段。
                int next = 0;
                if (value == 1)
                {
                    next = 1;
                }

                // 2、段没变就不再刷新，也不重复发事件。
                if (_selectedIndex == next)
                {
                    return;
                }

                // 3、记下新选中段，再改两颗按钮的底色。
                _selectedIndex = next;
                ApplySelection();

                // 4、通知外面选中段已换。
                if (SelectedIndexChanged != null)
                {
                    SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// 左段文字。传入 null 时显示成空字符串。
        /// </summary>
        [Category("外观")]
        [DefaultValue("左段")]
        public string LeftCaption
        {
            get
            {
                // 1、读左段按钮上的文字。
                return _leftButton.Text;
            }
            set
            {
                // 1、传入 null 时显示成空字符串，避免按钮文字变成 null。
                if (value == null)
                {
                    _leftButton.Text = string.Empty;
                    return;
                }

                // 2、写入左段文字。
                _leftButton.Text = value;
            }
        }

        /// <summary>
        /// 右段文字。传入 null 时显示成空字符串。
        /// </summary>
        [Category("外观")]
        [DefaultValue("右段")]
        public string RightCaption
        {
            get
            {
                // 1、读右段按钮上的文字。
                return _rightButton.Text;
            }
            set
            {
                // 1、传入 null 时显示成空字符串，避免按钮文字变成 null。
                if (value == null)
                {
                    _rightButton.Text = string.Empty;
                    return;
                }

                // 2、写入右段文字。
                _rightButton.Text = value;
            }
        }

        /// <summary>
        /// 选中段变化。点已选中的那段时不触发。
        /// </summary>
        [Category("行为")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>
        /// 一次写入左右两段文字。
        /// </summary>
        public void SetCaptions(string left, string right)
        {
            // 1、先写左段，再写右段。空文字由各自的属性收成空字符串。
            LeftCaption = left;
            RightCaption = right;
        }

        /// <summary>
        /// 点左段。
        /// </summary>
        private void OnLeftClick(object sender, EventArgs e)
        {
            // 1、选中左段。已经是左段时 SelectedIndex 会自己忽略。
            SelectedIndex = 0;
        }

        /// <summary>
        /// 点右段。
        /// </summary>
        private void OnRightClick(object sender, EventArgs e)
        {
            // 1、选中右段。已经是右段时 SelectedIndex 会自己忽略。
            SelectedIndex = 1;
        }

        /// <summary>
        /// 方向键留在控件内，用来切换左右段。
        /// </summary>
        private void OnSegmentPreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            // 1、左右键标成输入键，按钮才把它们交给 KeyDown，而不是挪到别的控件。
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                e.IsInputKey = true;
            }
        }

        /// <summary>
        /// 左键选左段，右键选右段。
        /// </summary>
        private void OnSegmentKeyDown(object sender, KeyEventArgs e)
        {
            // 1、左方向键固定选左段。
            if (e.KeyCode == Keys.Left)
            {
                SelectedIndex = 0;
                e.Handled = true;
                return;
            }

            // 2、右方向键固定选右段。
            if (e.KeyCode == Keys.Right)
            {
                SelectedIndex = 1;
                e.Handled = true;
            }
        }

        /// <summary>
        /// 选中段用定位点同色的高亮，另一段保持底色。
        /// </summary>
        private void ApplySelection()
        {
            // 1、左段是否选中只看当前下标是不是 0。
            bool leftSelected = _selectedIndex == 0;
            PaintSegment(_leftButton, leftSelected);

            // 2、右段与左段互斥，左段没选中时右段就是选中段。
            PaintSegment(_rightButton, !leftSelected);
        }

        /// <summary>
        /// 按是否选中刷新一颗按钮的底色和鼠标悬停色。
        /// </summary>
        private static void PaintSegment(Button button, bool selected)
        {
            // 1、选中段用高亮蓝，未选中段用深色底。
            if (selected)
            {
                button.BackColor = SelectedFill;
                button.FlatAppearance.MouseOverBackColor = SelectedFill;
            }
            else
            {
                button.BackColor = IdleFill;
                button.FlatAppearance.MouseOverBackColor = HoverFill;
            }

            // 2、按下时两段都收到选中色，松手后再按当前选中段恢复。
            button.FlatAppearance.MouseDownBackColor = SelectedFill;
        }
    }
}
