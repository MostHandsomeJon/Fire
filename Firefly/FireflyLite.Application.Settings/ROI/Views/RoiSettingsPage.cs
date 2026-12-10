using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings.ROI.Views
{
    /// <summary>
    /// 单相机、单 ROI 的正式设置页。仅负责显示及布局，不连接设备或工件处理。
    /// </summary>
    internal sealed partial class RoiSettingsPage : UserControl
    {
        #region 字段

        /// <summary>独立显示开关；仅控制界面属性分组是否可见。</summary>
        private CheckBox _showProperties;

        /// <summary>独立显示开关；仅控制界面调整分组是否可见。</summary>
        private CheckBox _showAdjustments;

        #endregion

        #region 构造方法

        /// <summary>初始化独立页面，并明确标识尚未接入的三维显示及操作状态。</summary>
        public RoiSettingsPage()
        {
            // 1、在 Designer 中集中维护静态控件，避免布局与业务混杂。
            InitializeComponent();

            // 2、只显示真实可用状态；不构造模拟点云、参数或成功结果。
            viewportNotice.SetMessage("三维视口尚未接入", "暂无点云；此页仅展示界面布局。");
            InitializeModelViewport();

            // 3、仅初始化界面显示控制，不改变区域数据或任何设备状态。
            InitializeDisplayOptions();
            viewOnly.CheckedChanged += OnViewOnlyChanged;
        }

        #endregion

        #region 普通显示逻辑

        /// <summary>挂载独立离线浏览视口，保留未接入时的静态布局。</summary>
        private void InitializeModelViewport()
        {
            // 1、浏览器独立持有本地显示模型，不读取区域或设备数据。
            var view = SettingsModelViewport.Create("ordinaryVtkRoi");
            if (view == null)
            {
                return;
            }

            // 2、只替换中间显示单元，右侧属性及禁用状态保持不变。
            viewportLayout.SuspendLayout();
            try
            {
                viewportLayout.Controls.Remove(viewportNotice);
                viewportNotice.Dispose();
                viewportLayout.Controls.Add(view, 0, 1);
                viewportTitle.Text = "独立离线模型浏览";
                modelInfo.Text = "普通模型浏览不参与区域处理。";
            }
            finally
            {
                viewportLayout.ResumeLayout(true);
            }
        }

        /// <summary>切换普通视口独占布局，恢复时保留原来的属性分组和滚动宿主。</summary>
        /// <param name="sender">工具栏显示开关。</param>
        /// <param name="e">显示状态变化事件。</param>
        private void OnViewOnlyChanged(object sender, EventArgs e)
        {
            roiLayout.SuspendLayout();
            try
            {
                // 1、只修改界面列宽与可见性，不重新创建视口或清空任何显示资料。
                bool expand = viewOnly.Checked;
                roiPropertyScroll.Visible = !expand;
                roiLayout.ColumnStyles[1].Width = expand ? 0F : 340F;
                roiViewport.Margin = expand ? new Padding(0, 4, 0, 4) : new Padding(0, 4, 8, 4);
                // 2、原有两个分组显示开关保持各自状态；不改变设备及区域命令的可用性。
            }
            finally
            {
                roiLayout.ResumeLayout(true);
            }
        }

        /// <summary>在属性区顶部加入两个独立的分组显示开关。</summary>
        private void InitializeDisplayOptions()
        {
            var header = new TableLayoutPanel
            {
                Name = "roiDisplayOptions", Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _showProperties = CreateDisplayOption("showProperties", "展开属性信息");
            _showAdjustments = CreateDisplayOption("showAdjustments", "展开调整区域");

            // 保留原有提示，将开关放入同一布局单元，不增加右栏固定宽度。
            propertyStack.SuspendLayout();
            try
            {
                propertyStack.Controls.Remove(propertyHint);
                header.Controls.Add(propertyHint, 0, 0);
                header.Controls.Add(_showProperties, 0, 1);
                header.Controls.Add(_showAdjustments, 0, 2);
                propertyStack.Controls.Add(header, 0, 0);
            }
            finally { propertyStack.ResumeLayout(true); }
            _showProperties.CheckedChanged += OnDisplayOptionsChanged;
            _showAdjustments.CheckedChanged += OnDisplayOptionsChanged;
        }

        /// <summary>建立原生键盘可访问的普通界面显示开关。</summary>
        /// <param name="name">控件唯一名称。</param>
        /// <param name="caption">显示文字。</param>
        /// <returns>默认展开的普通复选框。</returns>
        private static CheckBox CreateDisplayOption(string name, string caption)
        {
            return new CheckBox
            {
                Name = name, Text = caption, AccessibleName = caption, Checked = true,
                AutoSize = true, Dock = DockStyle.Fill, Font = FireflyTheme.UiFont,
                ForeColor = FireflyTheme.Text, Margin = new Padding(4)
            };
        }

        /// <summary>根据两个显示开关更新右栏可见性，保留其他区域和数据原状。</summary>
        /// <param name="sender">发生变化的显示开关。</param>
        /// <param name="e">显示变化事件。</param>
        private void OnDisplayOptionsChanged(object sender, EventArgs e)
        {
            propertyStack.SuspendLayout();
            try
            {
                // 属性与调整区域独立，隐藏只影响布局，不清空显示值。
                dimensionsGroup.Visible = positionGroup.Visible = orientationGroup.Visible = _showProperties.Checked;
                stepsGroup.Visible = translationGroup.Visible = rotationGroup.Visible =
                    positiveStretchGroup.Visible = negativeStretchGroup.Visible = _showAdjustments.Checked;
            }
            finally { propertyStack.ResumeLayout(true); }
        }

        #endregion
    }
}
