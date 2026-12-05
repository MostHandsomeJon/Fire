using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 横排优先 / 竖排优先。只选择遍历优先级，不排列对象。
    /// </summary>
    [DefaultEvent("PriorityChanged")]
    [DefaultProperty("Priority")]
    [ToolboxItem(true)]
    public partial class ArrayPrioritySelector : UserControl
    {
        /// <summary>
        /// 创建选择器，默认横排优先。
        /// </summary>
        public ArrayPrioritySelector()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 当前排列优先级。
        /// </summary>
        [Category("数据")]
        [DefaultValue(ArrayPriority.RowFirst)]
        public ArrayPriority Priority
        {
            get 
            { 
                return _choice.SelectedIndex == 1 ? ArrayPriority.ColumnFirst : ArrayPriority.RowFirst; 
            }
            set 
            { 
                _choice.SelectedIndex = value == ArrayPriority.ColumnFirst ? 1 : 0;
            }
        }

        /// <summary>
        /// 用户改了优先级。
        /// </summary>
        [Category("行为")]
        public event EventHandler PriorityChanged;

        private void OnChoiceChanged(object sender, EventArgs e)
        {
            if (PriorityChanged != null)
            {
                PriorityChanged(this, EventArgs.Empty);
            }
        }
    }
}
