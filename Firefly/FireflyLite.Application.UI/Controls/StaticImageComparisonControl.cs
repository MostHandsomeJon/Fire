using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 普通静态图片的双窗口浏览控件。
    /// 两侧独立读取本地文件，只提供人工阅读的显示布局，不进行图片分析或自动匹配。
    /// </summary>
    [ToolboxItem(true)]
    public sealed partial class StaticImageComparisonControl : UserControl
    {
        #region 构造与显示属性

        /// <summary>初始化独立的两份浏览控件及显示布局切换事件。</summary>
        public StaticImageComparisonControl()
        {
            InitializeComponent();
            _compare.CheckedChanged += OnDisplayChanged;
            _views.SizeChanged += OnDisplayChanged;
            UpdateDisplayLayout();
        }

        /// <summary>普通主浏览控件，由当前容器拥有。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public StaticImagePreviewControl PrimaryPreview => _primary;

        /// <summary>独立的第二浏览控件，由当前容器拥有。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public StaticImagePreviewControl SecondaryPreview => _secondary;

        /// <summary>是否同时显示两个独立的普通图片浏览区域。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(false)]
        public bool ShowComparison
        {
            get => _compare.Checked;
            set => _compare.Checked = value;
        }

        #endregion

        #region 普通布局逻辑

        /// <summary>布局或显示模式变化时更新显示容器，不改变两份位图。</summary>
        /// <param name="sender">显示开关或布局容器。</param>
        /// <param name="e">界面变化事件。</param>
        private void OnDisplayChanged(object sender, EventArgs e)
        {
            UpdateDisplayLayout();
        }

        /// <summary>按可用宽度排列两个视图；单图模式只隐藏第二视图。</summary>
        private void UpdateDisplayLayout()
        {
            // 1、宽窗口采用左右布局；窄窗口改为上下布局，避免双栏命令严重拥挤。
            bool compare = ShowComparison;
            bool sideBySide = compare && _views.ClientSize.Width >= 720;
            _views.SuspendLayout();
            try
            {
                // 2、只修改容器的单元位置和百分比，不重建浏览控件或重新解码。
                _views.SetCellPosition(_secondary, new TableLayoutPanelCellPosition(sideBySide ? 1 : 0, sideBySide ? 0 : 1));
                _views.ColumnStyles[0].Width = sideBySide ? 50F : 100F;
                _views.ColumnStyles[1].Width = sideBySide ? 50F : 0F;
                _views.RowStyles[0].Height = compare && !sideBySide ? 50F : 100F;
                _views.RowStyles[1].Height = compare && !sideBySide ? 50F : 0F;
                _secondary.Visible = compare;
                // 3、隐藏第二份预览时保留其文件与显示倍率，重新展开时恢复。
            }
            finally
            {
                _views.ResumeLayout(true);
            }
        }

        #endregion
    }
}
