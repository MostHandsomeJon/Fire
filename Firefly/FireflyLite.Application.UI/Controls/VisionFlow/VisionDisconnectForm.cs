using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>执行线选择窗，只负责选择，实际断开操作由调用方提交。</summary>
    internal sealed partial class VisionDisconnectForm : Form
    {
        #region 字段与属性

        /// <summary>选中执行线的索引；-1 表示尚未选择。</summary>
        public int SelectedIndex { get { return list.SelectedIndex; } }

        #endregion

        #region 构造函数

        /// <summary>创建可由设计器维护的执行线选择窗。</summary>
        public VisionDisconnectForm()
        {
            InitializeComponent();
            Font = FireflyTheme.UiFont;
            list.SelectedIndexChanged += delegate { confirm.Enabled = list.SelectedIndex >= 0; };
        }

        #endregion

        #region 公共方法

        /// <summary>添加一个显示选项，首项默认选中；不保存或修改流程数据。</summary>
        /// <param name="caption">执行线的可读名称。</param>
        public void AddChoice(string caption)
        {
            // 1、列表顺序与调用方的执行线集合一致，以索引返回选择结果。
            list.Items.Add(caption);
            // 2、首项默认选中，后续追加不覆盖用户选择。
            if (list.SelectedIndex < 0)
            {
                list.SelectedIndex = 0;
            }
        }

        #endregion
    }
}
