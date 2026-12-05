using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 单方向 / 双方向。只选择换行方向，不排列对象。
    /// 左段是单方向，右段是双方向。序号怎么走由阵列计划计算，本控件不改坐标。
    /// </summary>
    [DefaultEvent("DirectionChanged")]
    [DefaultProperty("Direction")]
    [ToolboxItem(true)]
    public partial class ArrayDirectionSelector : UserControl
    {
        /// <summary>
        /// 创建选择器。左右文字和默认左段由设计器写好，打开时是单方向。
        /// </summary>
        public ArrayDirectionSelector()
        {
            // 1、设计器已经放好两段选择，并写上「单方向阵列」「双方向阵列」。
            InitializeComponent();
        }

        /// <summary>
        /// 当前遍历方向。左段为单方向，右段为双方向。
        /// </summary>
        [Category("数据")]
        [DefaultValue(ArrayDirection.OneWay)]
        public ArrayDirection Direction
        {
            get
            {
                // 1、右段下标是 1，对应双方向。其余都当作单方向。
                if (_choice.SelectedIndex == 1)
                {
                    return ArrayDirection.TwoWay;
                }

                return ArrayDirection.OneWay;
            }
            set
            {
                // 1、双方向选右段，单方向选左段。
                if (value == ArrayDirection.TwoWay)
                {
                    _choice.SelectedIndex = 1;
                    return;
                }

                _choice.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// 用户改了遍历方向。代码把选中段设成相同值时，两段选择不会再发事件。
        /// </summary>
        [Category("行为")]
        public event EventHandler DirectionChanged;

        /// <summary>
        /// 两段选择变了。把变化转成遍历方向事件，外面不用认识两段选择。
        /// </summary>
        private void OnChoiceChanged(object sender, EventArgs e)
        {
            // 1、没有订阅者时不发出空调用。
            if (DirectionChanged == null)
            {
                return;
            }

            // 2、通知当前方向已换。副本坐标仍由阵列计划计算。
            DirectionChanged(this, EventArgs.Empty);
        }
    }
}
