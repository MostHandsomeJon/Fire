using System;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 几何变换各参数页的公共基类。负责「高度不足时能滚动」这一件事，五个页签共用，不必各写一遍。
    /// 各页的表格最后一行是吃剩余高度的比例行，本身撑不出滚动条；
    /// 基类按前面各行的实际高度告诉表格「内容至少多高」，宿主变矮时用户就能滚到下面的输入框。
    /// 左右排或上下排这类宽度相关的排布，由 <see cref="FireflyLite.Application.UI.ControlStyle.AdaptivePairPanel"/> 自己处理。
    /// 派生页在 InitializeComponent 之后调用一次 <see cref="UseScrollLayout"/> 即可。
    /// </summary>
    public class TransformPageBase : UserControl
    {
        /// <summary>
        /// 承载全部参数行的表格，必须开启 AutoScroll，最后一行是比例行。
        /// </summary>
        private TableLayoutPanel _scrollLayout;

        /// <summary>
        /// 已经排队等待收尾布局。
        /// </summary>
        private bool _settlePending;

        /// <summary>
        /// 登记承载参数行的表格，并在它的内容区尺寸变化时更新滚动区高度。
        /// </summary>
        /// <param name="layout">页面里的主表格。</param>
        protected void UseScrollLayout(TableLayoutPanel layout)
        {
            // 1、没有表格就无从计算，直接报错，避免静默失效。
            if (layout == null)
            {
                throw new ArgumentNullException("layout");
            }

            // 2、记下表格，之后任何尺寸变化都重算一次。
            _scrollLayout = layout;
            _scrollLayout.ClientSizeChanged += OnScrollLayoutClientSizeChanged;
        }

        /// <summary>
        /// 内容区尺寸变化（拖宽、拖窄、出现或消失滚动条、换字体）后重算滚动区高度。
        /// </summary>
        private void OnScrollLayoutClientSizeChanged(object sender, EventArgs e)
        {
            UpdateScrollExtent();

            // 滚动条出现或消失会再改一次可用宽度，表格这一轮拿到的行高可能还是旧的。
            // 等当前布局结束后再收一次尾，只排队一次。
            if (IsHandleCreated && !_settlePending)
            {
                _settlePending = true;
                BeginInvoke(new Action(SettleLayout));
            }
        }

        /// <summary>
        /// 布局收尾：重排表格，并按最终的行高更新滚动区高度。
        /// </summary>
        private void SettleLayout()
        {
            _settlePending = false;
            if (IsDisposed || _scrollLayout == null)
            {
                return;
            }

            _scrollLayout.PerformLayout();
            UpdateScrollExtent();
        }

        /// <summary>
        /// 告诉表格「内容至少多高」：内边距加上除最后一个比例行以外所有行的高度。
        /// </summary>
        private void UpdateScrollExtent()
        {
            // 1、没登记表格或还没有行时不处理。
            if (_scrollLayout == null)
            {
                return;
            }

            int rowCount = _scrollLayout.RowStyles.Count;
            int[] heights = _scrollLayout.GetRowHeights();
            if (rowCount == 0 || heights.Length == 0)
            {
                return;
            }

            // 2、最后一行是吃剩余高度的比例行，不算内容；其余行的高度之和才是内容的实际高度。
            int contentRows = rowCount;
            if (_scrollLayout.RowStyles[rowCount - 1].SizeType == SizeType.Percent)
            {
                contentRows = rowCount - 1;
            }

            int content = _scrollLayout.Padding.Vertical;
            for (int i = 0; i < contentRows && i < heights.Length; i++)
            {
                content += heights[i];
            }

            // 3、值没变就不再设置，避免反复触发布局。
            System.Drawing.Size wanted = new System.Drawing.Size(0, content);
            if (_scrollLayout.AutoScrollMinSize != wanted)
            {
                _scrollLayout.AutoScrollMinSize = wanted;
            }
        }
    }
}
