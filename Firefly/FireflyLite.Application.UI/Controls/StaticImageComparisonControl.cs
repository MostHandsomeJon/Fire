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
        #region 布局常量

        /// <summary>左右并排布局的最小逻辑宽度，单位为 96 DPI 逻辑像素。</summary>
        private const int SideBySideMinimumLogicalWidth = 720;

        /// <summary>WinForms 逻辑坐标的设计基准 DPI。</summary>
        private const int LogicalDpi = 96;

        #endregion

        #region 构造与显示属性

        /// <summary>初始化独立的两份浏览控件及显示布局切换事件。</summary>
        public StaticImageComparisonControl()
        {
            InitializeComponent();
            _compare.CheckedChanged += OnDisplayChanged;
            _views.SizeChanged += OnDisplayChanged;
            _views.DpiChangedAfterParent += OnDisplayChanged;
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

        /// <summary>根据当前监视器 DPI 换算逻辑宽度，再排列两个视图。</summary>
        private void UpdateDisplayLayout()
        {
            // 1、宽窗口采用左右布局；窄窗口改为上下布局，避免双栏命令严重拥挤。
            bool compare = ShowComparison;
            bool sideBySide = compare &&
                ShouldUseSideBySide(_views.ClientSize.Width, _views.DeviceDpi);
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

        /// <summary>
        /// 判断当前窗口是否满足双图左右并排显示的逻辑宽度。
        /// 先将设备像素换算为 96 DPI 逻辑像素，避免高 DPI 下断点随缩放比例漂移。
        /// </summary>
        /// <param name="clientWidth">当前浏览容器客户区宽度，单位为设备像素。</param>
        /// <param name="deviceDpi">当前浏览容器所在显示器的 DPI。</param>
        /// <returns>达到最小逻辑宽度时返回 true。</returns>
        private static bool ShouldUseSideBySide(int clientWidth, int deviceDpi)
        {
            // 1、无可用宽度时必须采用窄屏布局。
            if (clientWidth <= 0)
            {
                return false;
            }

            // 2、异常 DPI 值退回 WinForms 设计基准，避免除零或无效换算。
            if (deviceDpi <= 0)
            {
                deviceDpi = LogicalDpi;
            }

            // 3、将设备像素换算为 96 DPI 逻辑像素后再比较布局断点。
            double logicalWidth = clientWidth * (double)LogicalDpi / deviceDpi;

            return logicalWidth >= SideBySideMinimumLogicalWidth;
        }

        #endregion
    }
}
