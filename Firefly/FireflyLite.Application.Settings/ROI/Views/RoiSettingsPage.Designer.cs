using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings.ROI.Views
{
    partial class RoiSettingsPage
    {
        #region 控件字段

        /// <summary>页面主布局。</summary>
        private TableLayoutPanel roiLayout;

        /// <summary>顶部工具栏。</summary>
        private FlowLayoutPanel roiToolbar;

        /// <summary>拍照按钮（未接入）。</summary>
        private PrimaryButton captureButton;

        /// <summary>导入点云按钮（未接入）。</summary>
        private SecondaryButton importButton;

        /// <summary>视图复位按钮（未接入）。</summary>
        private SecondaryButton viewResetButton;
        /// <summary>仅切换普通显示区宽度，不改变区域数据。</summary>
        private CheckBox viewOnly;

        /// <summary>重置 ROI按钮（未接入）。</summary>
        private SecondaryButton roiResetButton;

        /// <summary>保存 ROI按钮（未接入）。</summary>
        private SecondaryButton saveButton;

        /// <summary>三维显示预留宿主。</summary>
        private Panel roiViewport;

        /// <summary>视口信息布局。</summary>
        private TableLayoutPanel viewportLayout;

        /// <summary>视口标题。</summary>
        private BodyLabel viewportTitle;

        /// <summary>真实未接入提示。</summary>
        private EmptyStateControl viewportNotice;

        /// <summary>数据状态说明。</summary>
        private MutedLabel modelInfo;

        /// <summary>右侧滚动宿主。</summary>
        private Panel roiPropertyScroll;

        /// <summary>属性及调整区域纵向布局。</summary>
        private TableLayoutPanel propertyStack;

        /// <summary>属性区域状态说明。</summary>
        private MutedLabel propertyHint;

        /// <summary>尺寸信息（mm）分组。</summary>
        private TableLayoutPanel dimensionsGroup;

        /// <summary>尺寸信息（mm）标题。</summary>
        private BodyLabel dimensionsTitle;

        /// <summary>长度 L字段名称。</summary>
        private MutedLabel lengthLabel;

        /// <summary>长度 L只读值。</summary>
        private BodyLabel lengthValue;

        /// <summary>宽度 W字段名称。</summary>
        private MutedLabel widthLabel;

        /// <summary>宽度 W只读值。</summary>
        private BodyLabel widthValue;

        /// <summary>高度 H字段名称。</summary>
        private MutedLabel heightLabel;

        /// <summary>高度 H只读值。</summary>
        private BodyLabel heightValue;

        /// <summary>中心位置（mm）分组。</summary>
        private TableLayoutPanel positionGroup;

        /// <summary>中心位置（mm）标题。</summary>
        private BodyLabel positionTitle;

        /// <summary>X字段名称。</summary>
        private MutedLabel centerXLabel;

        /// <summary>X只读值。</summary>
        private BodyLabel centerXValue;

        /// <summary>Y字段名称。</summary>
        private MutedLabel centerYLabel;

        /// <summary>Y只读值。</summary>
        private BodyLabel centerYValue;

        /// <summary>Z字段名称。</summary>
        private MutedLabel centerZLabel;

        /// <summary>Z只读值。</summary>
        private BodyLabel centerZValue;

        /// <summary>旋转姿态（°）分组。</summary>
        private TableLayoutPanel orientationGroup;

        /// <summary>旋转姿态（°）标题。</summary>
        private BodyLabel orientationTitle;

        /// <summary>RX字段名称。</summary>
        private MutedLabel rotationXLabel;

        /// <summary>RX只读值。</summary>
        private BodyLabel rotationXValue;

        /// <summary>RY字段名称。</summary>
        private MutedLabel rotationYLabel;

        /// <summary>RY只读值。</summary>
        private BodyLabel rotationYValue;

        /// <summary>RZ字段名称。</summary>
        private MutedLabel rotationZLabel;

        /// <summary>RZ只读值。</summary>
        private BodyLabel rotationZValue;

        /// <summary>调整步长分组。</summary>
        private TableLayoutPanel stepsGroup;

        /// <summary>调整步长标题。</summary>
        private BodyLabel stepsTitle;

        /// <summary>平移（mm）字段名称。</summary>
        private MutedLabel translationStepLabel;

        /// <summary>平移（mm）只读值。</summary>
        private BodyLabel translationStepValue;

        /// <summary>旋转（°）字段名称。</summary>
        private MutedLabel rotationStepLabel;

        /// <summary>旋转（°）只读值。</summary>
        private BodyLabel rotationStepValue;

        /// <summary>拉伸（mm）字段名称。</summary>
        private MutedLabel stretchStepLabel;

        /// <summary>拉伸（mm）只读值。</summary>
        private BodyLabel stretchStepValue;

        /// <summary>位移调整分组。</summary>
        private TableLayoutPanel translationGroup;

        /// <summary>位移调整标题。</summary>
        private BodyLabel translationTitle;

        /// <summary>位移调整静态轴向标签。</summary>
        private MutedLabel translationAxis0;

        /// <summary>位移调整静态轴向标签。</summary>
        private MutedLabel translationAxis1;

        /// <summary>位移调整静态轴向标签。</summary>
        private MutedLabel translationAxis2;

        /// <summary>旋转调整分组。</summary>
        private TableLayoutPanel rotationGroup;

        /// <summary>旋转调整标题。</summary>
        private BodyLabel rotationTitle;

        /// <summary>旋转调整静态轴向标签。</summary>
        private MutedLabel rotationAxis0;

        /// <summary>旋转调整静态轴向标签。</summary>
        private MutedLabel rotationAxis1;

        /// <summary>旋转调整静态轴向标签。</summary>
        private MutedLabel rotationAxis2;

        /// <summary>正方向拉伸分组。</summary>
        private TableLayoutPanel positiveStretchGroup;

        /// <summary>正方向拉伸标题。</summary>
        private BodyLabel positiveStretchTitle;

        /// <summary>正方向拉伸静态轴向标签。</summary>
        private MutedLabel positiveStretchAxis0;

        /// <summary>正方向拉伸静态轴向标签。</summary>
        private MutedLabel positiveStretchAxis1;

        /// <summary>正方向拉伸静态轴向标签。</summary>
        private MutedLabel positiveStretchAxis2;

        /// <summary>负方向拉伸分组。</summary>
        private TableLayoutPanel negativeStretchGroup;

        /// <summary>负方向拉伸标题。</summary>
        private BodyLabel negativeStretchTitle;

        /// <summary>负方向拉伸静态轴向标签。</summary>
        private MutedLabel negativeStretchAxis0;

        /// <summary>负方向拉伸静态轴向标签。</summary>
        private MutedLabel negativeStretchAxis1;

        /// <summary>负方向拉伸静态轴向标签。</summary>
        private MutedLabel negativeStretchAxis2;

        /// <summary>底部真实状态。</summary>
        private MutedLabel roiStatus;

        #endregion

        #region Windows 窗体设计器布局

        /// <summary>初始化静态控件与布局；不连接相机、视觉服务或配置写入。</summary>
        private void InitializeComponent()
        {
            this.roiLayout = new TableLayoutPanel();
            this.roiToolbar = new FlowLayoutPanel();
            this.captureButton = new PrimaryButton();
            this.importButton = new SecondaryButton();
            this.viewResetButton = new SecondaryButton();
            this.viewOnly = new CheckBox();
            this.roiResetButton = new SecondaryButton();
            this.saveButton = new SecondaryButton();
            this.roiViewport = new Panel();
            this.viewportLayout = new TableLayoutPanel();
            this.viewportTitle = new BodyLabel();
            this.viewportNotice = new EmptyStateControl();
            this.modelInfo = new MutedLabel();
            this.roiPropertyScroll = new Panel();
            this.propertyStack = new TableLayoutPanel();
            this.propertyHint = new MutedLabel();
            this.dimensionsGroup = new TableLayoutPanel();
            this.dimensionsTitle = new BodyLabel();
            this.lengthLabel = new MutedLabel();
            this.lengthValue = new BodyLabel();
            this.widthLabel = new MutedLabel();
            this.widthValue = new BodyLabel();
            this.heightLabel = new MutedLabel();
            this.heightValue = new BodyLabel();
            this.positionGroup = new TableLayoutPanel();
            this.positionTitle = new BodyLabel();
            this.centerXLabel = new MutedLabel();
            this.centerXValue = new BodyLabel();
            this.centerYLabel = new MutedLabel();
            this.centerYValue = new BodyLabel();
            this.centerZLabel = new MutedLabel();
            this.centerZValue = new BodyLabel();
            this.orientationGroup = new TableLayoutPanel();
            this.orientationTitle = new BodyLabel();
            this.rotationXLabel = new MutedLabel();
            this.rotationXValue = new BodyLabel();
            this.rotationYLabel = new MutedLabel();
            this.rotationYValue = new BodyLabel();
            this.rotationZLabel = new MutedLabel();
            this.rotationZValue = new BodyLabel();
            this.stepsGroup = new TableLayoutPanel();
            this.stepsTitle = new BodyLabel();
            this.translationStepLabel = new MutedLabel();
            this.translationStepValue = new BodyLabel();
            this.rotationStepLabel = new MutedLabel();
            this.rotationStepValue = new BodyLabel();
            this.stretchStepLabel = new MutedLabel();
            this.stretchStepValue = new BodyLabel();
            this.translationGroup = new TableLayoutPanel();
            this.translationTitle = new BodyLabel();
            this.translationAxis0 = new MutedLabel();
            this.translationAxis1 = new MutedLabel();
            this.translationAxis2 = new MutedLabel();
            this.rotationGroup = new TableLayoutPanel();
            this.rotationTitle = new BodyLabel();
            this.rotationAxis0 = new MutedLabel();
            this.rotationAxis1 = new MutedLabel();
            this.rotationAxis2 = new MutedLabel();
            this.positiveStretchGroup = new TableLayoutPanel();
            this.positiveStretchTitle = new BodyLabel();
            this.positiveStretchAxis0 = new MutedLabel();
            this.positiveStretchAxis1 = new MutedLabel();
            this.positiveStretchAxis2 = new MutedLabel();
            this.negativeStretchGroup = new TableLayoutPanel();
            this.negativeStretchTitle = new BodyLabel();
            this.negativeStretchAxis0 = new MutedLabel();
            this.negativeStretchAxis1 = new MutedLabel();
            this.negativeStretchAxis2 = new MutedLabel();
            this.roiStatus = new MutedLabel();
            this.SuspendLayout();
            // 1、设置各控件的主题、布局和可见内容，未接入入口始终禁用。
            this.roiLayout.Name = "roiLayout";
            this.roiLayout.Dock = DockStyle.Fill;
            this.roiLayout.AutoSize = false;
            this.roiLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.roiLayout.ColumnCount = 2;
            this.roiLayout.RowCount = 3;
            this.roiLayout.BackColor = FireflyTheme.ContentBack;
            this.roiLayout.Padding = new Padding(8);
            this.roiLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.roiLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340F));
            this.roiLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.roiLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.roiLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.roiToolbar.Name = "roiToolbar";
            this.roiToolbar.Dock = DockStyle.Fill;
            this.roiToolbar.AutoSize = true;
            this.roiToolbar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.roiToolbar.WrapContents = true;
            this.roiToolbar.Padding = new Padding(0, 2, 0, 2);
            this.captureButton.Name = "captureButton";
            this.captureButton.Text = "拍照";
            this.captureButton.AccessibleName = "拍照（未接入）";
            this.captureButton.Enabled = false;
            this.captureButton.AutoSize = true;
            this.captureButton.Margin = new Padding(3);
            this.importButton.Name = "importButton";
            this.importButton.Text = "导入点云";
            this.importButton.AccessibleName = "导入点云（未接入）";
            this.importButton.Enabled = false;
            this.importButton.AutoSize = true;
            this.importButton.Margin = new Padding(3);
            this.viewResetButton.Name = "viewResetButton";
            this.viewResetButton.Text = "视图复位";
            this.viewResetButton.AccessibleName = "视图复位（未接入）";
            this.viewResetButton.Enabled = false;
            this.viewResetButton.AutoSize = true;
            this.viewResetButton.Margin = new Padding(3);
            this.roiResetButton.Name = "roiResetButton";
            this.roiResetButton.Text = "重置 ROI";
            this.roiResetButton.AccessibleName = "重置 ROI（未接入）";
            this.roiResetButton.Enabled = false;
            this.roiResetButton.AutoSize = true;
            this.roiResetButton.Margin = new Padding(3);
            this.saveButton.Name = "saveButton";
            this.saveButton.Text = "保存 ROI";
            this.saveButton.AccessibleName = "保存 ROI（未接入）";
            this.saveButton.Enabled = false;
            this.saveButton.AutoSize = true;
            this.saveButton.Margin = new Padding(3);
            this.roiViewport.Name = "roiViewport";
            this.roiViewport.Dock = DockStyle.Fill;
            this.roiViewport.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.roiViewport.Margin = new Padding(0, 4, 8, 4);
            this.viewportLayout.Name = "viewportLayout";
            this.viewportLayout.Dock = DockStyle.Fill;
            this.viewportLayout.AutoSize = false;
            this.viewportLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.viewportLayout.ColumnCount = 1;
            this.viewportLayout.RowCount = 3;
            this.viewportLayout.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.viewportLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.viewportLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.viewportLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.viewportLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.viewportTitle.Name = "viewportTitle";
            this.viewportTitle.Text = "三维视口";
            this.viewportTitle.AutoSize = true;
            this.viewportTitle.UseMnemonic = false;
            this.viewportTitle.Dock = DockStyle.Fill;
            this.viewportTitle.Margin = new Padding(4);
            this.viewportNotice.Name = "viewportNotice";
            this.viewportNotice.Dock = DockStyle.Fill;
            this.modelInfo.Name = "modelInfo";
            this.modelInfo.Text = "当前数据：未加载  |  点数：—  |  单位：—";
            this.modelInfo.AutoSize = true;
            this.modelInfo.UseMnemonic = false;
            this.modelInfo.Dock = DockStyle.Fill;
            this.modelInfo.Margin = new Padding(4);
            this.roiPropertyScroll.Name = "roiPropertyScroll";
            this.roiPropertyScroll.Dock = DockStyle.Fill;
            this.roiPropertyScroll.AutoScroll = true;
            this.roiPropertyScroll.BackColor = FireflyTheme.ContentBack;
            this.roiPropertyScroll.Margin = new Padding(0, 4, 0, 4);
            this.propertyStack.Name = "propertyStack";
            this.propertyStack.Dock = DockStyle.Top;
            this.propertyStack.AutoSize = true;
            this.propertyStack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.propertyStack.ColumnCount = 1;
            this.propertyStack.RowCount = 9;
            this.propertyStack.BackColor = FireflyTheme.ContentBack;
            this.propertyStack.Padding = new Padding(4);
            this.propertyStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.propertyHint.Name = "propertyHint";
            this.propertyHint.Text = "单相机 / 单 ROI · 当前只读，服务未接入";
            this.propertyHint.AutoSize = true;
            this.propertyHint.UseMnemonic = false;
            this.propertyHint.Dock = DockStyle.Fill;
            this.propertyHint.Margin = new Padding(4, 2, 4, 8);
            this.dimensionsGroup.Name = "dimensionsGroup";
            this.dimensionsGroup.Dock = DockStyle.Top;
            this.dimensionsGroup.AutoSize = true;
            this.dimensionsGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.dimensionsGroup.ColumnCount = 2;
            this.dimensionsGroup.RowCount = 4;
            this.dimensionsGroup.BackColor = FireflyTheme.ContentBack;
            this.dimensionsGroup.Margin = new Padding(0, 0, 0, 8);
            this.dimensionsGroup.Padding = new Padding(6);
            this.dimensionsGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.dimensionsGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.dimensionsGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.dimensionsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.dimensionsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.dimensionsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.dimensionsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.dimensionsTitle.Name = "dimensionsTitle";
            this.dimensionsTitle.Text = "尺寸信息（mm）";
            this.dimensionsTitle.AutoSize = true;
            this.dimensionsTitle.UseMnemonic = false;
            this.dimensionsTitle.Dock = DockStyle.Fill;
            this.dimensionsTitle.Margin = new Padding(4, 6, 4, 6);
            this.dimensionsTitle.Font = FireflyTheme.SectionTitleFont;
            this.lengthLabel.Name = "lengthLabel";
            this.lengthLabel.Text = "长度 L";
            this.lengthLabel.AutoSize = true;
            this.lengthLabel.UseMnemonic = false;
            this.lengthLabel.Dock = DockStyle.Fill;
            this.lengthLabel.Margin = new Padding(4);
            this.lengthValue.Name = "lengthValue";
            this.lengthValue.Text = "—";
            this.lengthValue.AutoSize = false;
            this.lengthValue.UseMnemonic = false;
            this.lengthValue.Dock = DockStyle.Fill;
            this.lengthValue.Margin = new Padding(4);
            this.lengthValue.AccessibleName = "长度 L：未加载";
            this.lengthValue.TextAlign = ContentAlignment.MiddleRight;
            this.lengthValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.lengthValue.Height = 28;
            this.widthLabel.Name = "widthLabel";
            this.widthLabel.Text = "宽度 W";
            this.widthLabel.AutoSize = true;
            this.widthLabel.UseMnemonic = false;
            this.widthLabel.Dock = DockStyle.Fill;
            this.widthLabel.Margin = new Padding(4);
            this.widthValue.Name = "widthValue";
            this.widthValue.Text = "—";
            this.widthValue.AutoSize = false;
            this.widthValue.UseMnemonic = false;
            this.widthValue.Dock = DockStyle.Fill;
            this.widthValue.Margin = new Padding(4);
            this.widthValue.AccessibleName = "宽度 W：未加载";
            this.widthValue.TextAlign = ContentAlignment.MiddleRight;
            this.widthValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.widthValue.Height = 28;
            this.heightLabel.Name = "heightLabel";
            this.heightLabel.Text = "高度 H";
            this.heightLabel.AutoSize = true;
            this.heightLabel.UseMnemonic = false;
            this.heightLabel.Dock = DockStyle.Fill;
            this.heightLabel.Margin = new Padding(4);
            this.heightValue.Name = "heightValue";
            this.heightValue.Text = "—";
            this.heightValue.AutoSize = false;
            this.heightValue.UseMnemonic = false;
            this.heightValue.Dock = DockStyle.Fill;
            this.heightValue.Margin = new Padding(4);
            this.heightValue.AccessibleName = "高度 H：未加载";
            this.heightValue.TextAlign = ContentAlignment.MiddleRight;
            this.heightValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.heightValue.Height = 28;
            this.positionGroup.Name = "positionGroup";
            this.positionGroup.Dock = DockStyle.Top;
            this.positionGroup.AutoSize = true;
            this.positionGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.positionGroup.ColumnCount = 2;
            this.positionGroup.RowCount = 4;
            this.positionGroup.BackColor = FireflyTheme.ContentBack;
            this.positionGroup.Margin = new Padding(0, 0, 0, 8);
            this.positionGroup.Padding = new Padding(6);
            this.positionGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.positionGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.positionGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.positionGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.positionGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.positionGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.positionGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.positionTitle.Name = "positionTitle";
            this.positionTitle.Text = "中心位置（mm）";
            this.positionTitle.AutoSize = true;
            this.positionTitle.UseMnemonic = false;
            this.positionTitle.Dock = DockStyle.Fill;
            this.positionTitle.Margin = new Padding(4, 6, 4, 6);
            this.positionTitle.Font = FireflyTheme.SectionTitleFont;
            this.centerXLabel.Name = "centerXLabel";
            this.centerXLabel.Text = "X";
            this.centerXLabel.AutoSize = true;
            this.centerXLabel.UseMnemonic = false;
            this.centerXLabel.Dock = DockStyle.Fill;
            this.centerXLabel.Margin = new Padding(4);
            this.centerXValue.Name = "centerXValue";
            this.centerXValue.Text = "—";
            this.centerXValue.AutoSize = false;
            this.centerXValue.UseMnemonic = false;
            this.centerXValue.Dock = DockStyle.Fill;
            this.centerXValue.Margin = new Padding(4);
            this.centerXValue.AccessibleName = "X：未加载";
            this.centerXValue.TextAlign = ContentAlignment.MiddleRight;
            this.centerXValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.centerXValue.Height = 28;
            this.centerYLabel.Name = "centerYLabel";
            this.centerYLabel.Text = "Y";
            this.centerYLabel.AutoSize = true;
            this.centerYLabel.UseMnemonic = false;
            this.centerYLabel.Dock = DockStyle.Fill;
            this.centerYLabel.Margin = new Padding(4);
            this.centerYValue.Name = "centerYValue";
            this.centerYValue.Text = "—";
            this.centerYValue.AutoSize = false;
            this.centerYValue.UseMnemonic = false;
            this.centerYValue.Dock = DockStyle.Fill;
            this.centerYValue.Margin = new Padding(4);
            this.centerYValue.AccessibleName = "Y：未加载";
            this.centerYValue.TextAlign = ContentAlignment.MiddleRight;
            this.centerYValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.centerYValue.Height = 28;
            this.centerZLabel.Name = "centerZLabel";
            this.centerZLabel.Text = "Z";
            this.centerZLabel.AutoSize = true;
            this.centerZLabel.UseMnemonic = false;
            this.centerZLabel.Dock = DockStyle.Fill;
            this.centerZLabel.Margin = new Padding(4);
            this.centerZValue.Name = "centerZValue";
            this.centerZValue.Text = "—";
            this.centerZValue.AutoSize = false;
            this.centerZValue.UseMnemonic = false;
            this.centerZValue.Dock = DockStyle.Fill;
            this.centerZValue.Margin = new Padding(4);
            this.centerZValue.AccessibleName = "Z：未加载";
            this.centerZValue.TextAlign = ContentAlignment.MiddleRight;
            this.centerZValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.centerZValue.Height = 28;
            this.orientationGroup.Name = "orientationGroup";
            this.orientationGroup.Dock = DockStyle.Top;
            this.orientationGroup.AutoSize = true;
            this.orientationGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.orientationGroup.ColumnCount = 2;
            this.orientationGroup.RowCount = 4;
            this.orientationGroup.BackColor = FireflyTheme.ContentBack;
            this.orientationGroup.Margin = new Padding(0, 0, 0, 8);
            this.orientationGroup.Padding = new Padding(6);
            this.orientationGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.orientationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.orientationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.orientationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.orientationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.orientationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.orientationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.orientationTitle.Name = "orientationTitle";
            this.orientationTitle.Text = "旋转姿态（°）";
            this.orientationTitle.AutoSize = true;
            this.orientationTitle.UseMnemonic = false;
            this.orientationTitle.Dock = DockStyle.Fill;
            this.orientationTitle.Margin = new Padding(4, 6, 4, 6);
            this.orientationTitle.Font = FireflyTheme.SectionTitleFont;
            this.rotationXLabel.Name = "rotationXLabel";
            this.rotationXLabel.Text = "RX";
            this.rotationXLabel.AutoSize = true;
            this.rotationXLabel.UseMnemonic = false;
            this.rotationXLabel.Dock = DockStyle.Fill;
            this.rotationXLabel.Margin = new Padding(4);
            this.rotationXValue.Name = "rotationXValue";
            this.rotationXValue.Text = "—";
            this.rotationXValue.AutoSize = false;
            this.rotationXValue.UseMnemonic = false;
            this.rotationXValue.Dock = DockStyle.Fill;
            this.rotationXValue.Margin = new Padding(4);
            this.rotationXValue.AccessibleName = "RX：未加载";
            this.rotationXValue.TextAlign = ContentAlignment.MiddleRight;
            this.rotationXValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationXValue.Height = 28;
            this.rotationYLabel.Name = "rotationYLabel";
            this.rotationYLabel.Text = "RY";
            this.rotationYLabel.AutoSize = true;
            this.rotationYLabel.UseMnemonic = false;
            this.rotationYLabel.Dock = DockStyle.Fill;
            this.rotationYLabel.Margin = new Padding(4);
            this.rotationYValue.Name = "rotationYValue";
            this.rotationYValue.Text = "—";
            this.rotationYValue.AutoSize = false;
            this.rotationYValue.UseMnemonic = false;
            this.rotationYValue.Dock = DockStyle.Fill;
            this.rotationYValue.Margin = new Padding(4);
            this.rotationYValue.AccessibleName = "RY：未加载";
            this.rotationYValue.TextAlign = ContentAlignment.MiddleRight;
            this.rotationYValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationYValue.Height = 28;
            this.rotationZLabel.Name = "rotationZLabel";
            this.rotationZLabel.Text = "RZ";
            this.rotationZLabel.AutoSize = true;
            this.rotationZLabel.UseMnemonic = false;
            this.rotationZLabel.Dock = DockStyle.Fill;
            this.rotationZLabel.Margin = new Padding(4);
            this.rotationZValue.Name = "rotationZValue";
            this.rotationZValue.Text = "—";
            this.rotationZValue.AutoSize = false;
            this.rotationZValue.UseMnemonic = false;
            this.rotationZValue.Dock = DockStyle.Fill;
            this.rotationZValue.Margin = new Padding(4);
            this.rotationZValue.AccessibleName = "RZ：未加载";
            this.rotationZValue.TextAlign = ContentAlignment.MiddleRight;
            this.rotationZValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationZValue.Height = 28;
            this.stepsGroup.Name = "stepsGroup";
            this.stepsGroup.Dock = DockStyle.Top;
            this.stepsGroup.AutoSize = true;
            this.stepsGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.stepsGroup.ColumnCount = 2;
            this.stepsGroup.RowCount = 4;
            this.stepsGroup.BackColor = FireflyTheme.ContentBack;
            this.stepsGroup.Margin = new Padding(0, 0, 0, 8);
            this.stepsGroup.Padding = new Padding(6);
            this.stepsGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.stepsGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.stepsGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.stepsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.stepsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.stepsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.stepsGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.stepsTitle.Name = "stepsTitle";
            this.stepsTitle.Text = "调整步长";
            this.stepsTitle.AutoSize = true;
            this.stepsTitle.UseMnemonic = false;
            this.stepsTitle.Dock = DockStyle.Fill;
            this.stepsTitle.Margin = new Padding(4, 6, 4, 6);
            this.stepsTitle.Font = FireflyTheme.SectionTitleFont;
            this.translationStepLabel.Name = "translationStepLabel";
            this.translationStepLabel.Text = "平移（mm）";
            this.translationStepLabel.AutoSize = true;
            this.translationStepLabel.UseMnemonic = false;
            this.translationStepLabel.Dock = DockStyle.Fill;
            this.translationStepLabel.Margin = new Padding(4);
            this.translationStepValue.Name = "translationStepValue";
            this.translationStepValue.Text = "—";
            this.translationStepValue.AutoSize = false;
            this.translationStepValue.UseMnemonic = false;
            this.translationStepValue.Dock = DockStyle.Fill;
            this.translationStepValue.Margin = new Padding(4);
            this.translationStepValue.AccessibleName = "平移（mm）：未加载";
            this.translationStepValue.TextAlign = ContentAlignment.MiddleRight;
            this.translationStepValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.translationStepValue.Height = 28;
            this.rotationStepLabel.Name = "rotationStepLabel";
            this.rotationStepLabel.Text = "旋转（°）";
            this.rotationStepLabel.AutoSize = true;
            this.rotationStepLabel.UseMnemonic = false;
            this.rotationStepLabel.Dock = DockStyle.Fill;
            this.rotationStepLabel.Margin = new Padding(4);
            this.rotationStepValue.Name = "rotationStepValue";
            this.rotationStepValue.Text = "—";
            this.rotationStepValue.AutoSize = false;
            this.rotationStepValue.UseMnemonic = false;
            this.rotationStepValue.Dock = DockStyle.Fill;
            this.rotationStepValue.Margin = new Padding(4);
            this.rotationStepValue.AccessibleName = "旋转（°）：未加载";
            this.rotationStepValue.TextAlign = ContentAlignment.MiddleRight;
            this.rotationStepValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationStepValue.Height = 28;
            this.stretchStepLabel.Name = "stretchStepLabel";
            this.stretchStepLabel.Text = "拉伸（mm）";
            this.stretchStepLabel.AutoSize = true;
            this.stretchStepLabel.UseMnemonic = false;
            this.stretchStepLabel.Dock = DockStyle.Fill;
            this.stretchStepLabel.Margin = new Padding(4);
            this.stretchStepValue.Name = "stretchStepValue";
            this.stretchStepValue.Text = "—";
            this.stretchStepValue.AutoSize = false;
            this.stretchStepValue.UseMnemonic = false;
            this.stretchStepValue.Dock = DockStyle.Fill;
            this.stretchStepValue.Margin = new Padding(4);
            this.stretchStepValue.AccessibleName = "拉伸（mm）：未加载";
            this.stretchStepValue.TextAlign = ContentAlignment.MiddleRight;
            this.stretchStepValue.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.stretchStepValue.Height = 28;
            this.translationGroup.Name = "translationGroup";
            this.translationGroup.Dock = DockStyle.Top;
            this.translationGroup.AutoSize = true;
            this.translationGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.translationGroup.ColumnCount = 3;
            this.translationGroup.RowCount = 2;
            this.translationGroup.BackColor = FireflyTheme.ContentBack;
            this.translationGroup.Margin = new Padding(0, 0, 0, 8);
            this.translationGroup.Padding = new Padding(6);
            this.translationGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.translationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.translationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.translationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.translationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.translationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.translationTitle.Name = "translationTitle";
            this.translationTitle.Text = "位移调整";
            this.translationTitle.AutoSize = true;
            this.translationTitle.UseMnemonic = false;
            this.translationTitle.Dock = DockStyle.Fill;
            this.translationTitle.Margin = new Padding(4, 6, 4, 6);
            this.translationTitle.Font = FireflyTheme.SectionTitleFont;
            this.translationAxis0.Name = "translationAxis0";
            this.translationAxis0.Text = "X · 未接入";
            this.translationAxis0.AutoSize = false;
            this.translationAxis0.UseMnemonic = false;
            this.translationAxis0.Dock = DockStyle.Fill;
            this.translationAxis0.Margin = new Padding(4);
            this.translationAxis0.TextAlign = ContentAlignment.MiddleCenter;
            this.translationAxis0.Height = 30;
            this.translationAxis0.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.translationAxis1.Name = "translationAxis1";
            this.translationAxis1.Text = "Y · 未接入";
            this.translationAxis1.AutoSize = false;
            this.translationAxis1.UseMnemonic = false;
            this.translationAxis1.Dock = DockStyle.Fill;
            this.translationAxis1.Margin = new Padding(4);
            this.translationAxis1.TextAlign = ContentAlignment.MiddleCenter;
            this.translationAxis1.Height = 30;
            this.translationAxis1.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.translationAxis2.Name = "translationAxis2";
            this.translationAxis2.Text = "Z · 未接入";
            this.translationAxis2.AutoSize = false;
            this.translationAxis2.UseMnemonic = false;
            this.translationAxis2.Dock = DockStyle.Fill;
            this.translationAxis2.Margin = new Padding(4);
            this.translationAxis2.TextAlign = ContentAlignment.MiddleCenter;
            this.translationAxis2.Height = 30;
            this.translationAxis2.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationGroup.Name = "rotationGroup";
            this.rotationGroup.Dock = DockStyle.Top;
            this.rotationGroup.AutoSize = true;
            this.rotationGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.rotationGroup.ColumnCount = 3;
            this.rotationGroup.RowCount = 2;
            this.rotationGroup.BackColor = FireflyTheme.ContentBack;
            this.rotationGroup.Margin = new Padding(0, 0, 0, 8);
            this.rotationGroup.Padding = new Padding(6);
            this.rotationGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.rotationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.rotationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.rotationGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.rotationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.rotationGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.rotationTitle.Name = "rotationTitle";
            this.rotationTitle.Text = "旋转调整";
            this.rotationTitle.AutoSize = true;
            this.rotationTitle.UseMnemonic = false;
            this.rotationTitle.Dock = DockStyle.Fill;
            this.rotationTitle.Margin = new Padding(4, 6, 4, 6);
            this.rotationTitle.Font = FireflyTheme.SectionTitleFont;
            this.rotationAxis0.Name = "rotationAxis0";
            this.rotationAxis0.Text = "RX · 未接入";
            this.rotationAxis0.AutoSize = false;
            this.rotationAxis0.UseMnemonic = false;
            this.rotationAxis0.Dock = DockStyle.Fill;
            this.rotationAxis0.Margin = new Padding(4);
            this.rotationAxis0.TextAlign = ContentAlignment.MiddleCenter;
            this.rotationAxis0.Height = 30;
            this.rotationAxis0.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationAxis1.Name = "rotationAxis1";
            this.rotationAxis1.Text = "RY · 未接入";
            this.rotationAxis1.AutoSize = false;
            this.rotationAxis1.UseMnemonic = false;
            this.rotationAxis1.Dock = DockStyle.Fill;
            this.rotationAxis1.Margin = new Padding(4);
            this.rotationAxis1.TextAlign = ContentAlignment.MiddleCenter;
            this.rotationAxis1.Height = 30;
            this.rotationAxis1.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.rotationAxis2.Name = "rotationAxis2";
            this.rotationAxis2.Text = "RZ · 未接入";
            this.rotationAxis2.AutoSize = false;
            this.rotationAxis2.UseMnemonic = false;
            this.rotationAxis2.Dock = DockStyle.Fill;
            this.rotationAxis2.Margin = new Padding(4);
            this.rotationAxis2.TextAlign = ContentAlignment.MiddleCenter;
            this.rotationAxis2.Height = 30;
            this.rotationAxis2.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.positiveStretchGroup.Name = "positiveStretchGroup";
            this.positiveStretchGroup.Dock = DockStyle.Top;
            this.positiveStretchGroup.AutoSize = true;
            this.positiveStretchGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.positiveStretchGroup.ColumnCount = 3;
            this.positiveStretchGroup.RowCount = 2;
            this.positiveStretchGroup.BackColor = FireflyTheme.ContentBack;
            this.positiveStretchGroup.Margin = new Padding(0, 0, 0, 8);
            this.positiveStretchGroup.Padding = new Padding(6);
            this.positiveStretchGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.positiveStretchGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.positiveStretchGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.positiveStretchGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.positiveStretchGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.positiveStretchGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.positiveStretchTitle.Name = "positiveStretchTitle";
            this.positiveStretchTitle.Text = "正方向拉伸";
            this.positiveStretchTitle.AutoSize = true;
            this.positiveStretchTitle.UseMnemonic = false;
            this.positiveStretchTitle.Dock = DockStyle.Fill;
            this.positiveStretchTitle.Margin = new Padding(4, 6, 4, 6);
            this.positiveStretchTitle.Font = FireflyTheme.SectionTitleFont;
            this.positiveStretchAxis0.Name = "positiveStretchAxis0";
            this.positiveStretchAxis0.Text = "X · 未接入";
            this.positiveStretchAxis0.AutoSize = false;
            this.positiveStretchAxis0.UseMnemonic = false;
            this.positiveStretchAxis0.Dock = DockStyle.Fill;
            this.positiveStretchAxis0.Margin = new Padding(4);
            this.positiveStretchAxis0.TextAlign = ContentAlignment.MiddleCenter;
            this.positiveStretchAxis0.Height = 30;
            this.positiveStretchAxis0.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.positiveStretchAxis1.Name = "positiveStretchAxis1";
            this.positiveStretchAxis1.Text = "Y · 未接入";
            this.positiveStretchAxis1.AutoSize = false;
            this.positiveStretchAxis1.UseMnemonic = false;
            this.positiveStretchAxis1.Dock = DockStyle.Fill;
            this.positiveStretchAxis1.Margin = new Padding(4);
            this.positiveStretchAxis1.TextAlign = ContentAlignment.MiddleCenter;
            this.positiveStretchAxis1.Height = 30;
            this.positiveStretchAxis1.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.positiveStretchAxis2.Name = "positiveStretchAxis2";
            this.positiveStretchAxis2.Text = "Z · 未接入";
            this.positiveStretchAxis2.AutoSize = false;
            this.positiveStretchAxis2.UseMnemonic = false;
            this.positiveStretchAxis2.Dock = DockStyle.Fill;
            this.positiveStretchAxis2.Margin = new Padding(4);
            this.positiveStretchAxis2.TextAlign = ContentAlignment.MiddleCenter;
            this.positiveStretchAxis2.Height = 30;
            this.positiveStretchAxis2.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.negativeStretchGroup.Name = "negativeStretchGroup";
            this.negativeStretchGroup.Dock = DockStyle.Top;
            this.negativeStretchGroup.AutoSize = true;
            this.negativeStretchGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.negativeStretchGroup.ColumnCount = 3;
            this.negativeStretchGroup.RowCount = 2;
            this.negativeStretchGroup.BackColor = FireflyTheme.ContentBack;
            this.negativeStretchGroup.Margin = new Padding(0, 0, 0, 8);
            this.negativeStretchGroup.Padding = new Padding(6);
            this.negativeStretchGroup.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            this.negativeStretchGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.negativeStretchGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.negativeStretchGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33333F));
            this.negativeStretchGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.negativeStretchGroup.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.negativeStretchTitle.Name = "negativeStretchTitle";
            this.negativeStretchTitle.Text = "负方向拉伸";
            this.negativeStretchTitle.AutoSize = true;
            this.negativeStretchTitle.UseMnemonic = false;
            this.negativeStretchTitle.Dock = DockStyle.Fill;
            this.negativeStretchTitle.Margin = new Padding(4, 6, 4, 6);
            this.negativeStretchTitle.Font = FireflyTheme.SectionTitleFont;
            this.negativeStretchAxis0.Name = "negativeStretchAxis0";
            this.negativeStretchAxis0.Text = "X · 未接入";
            this.negativeStretchAxis0.AutoSize = false;
            this.negativeStretchAxis0.UseMnemonic = false;
            this.negativeStretchAxis0.Dock = DockStyle.Fill;
            this.negativeStretchAxis0.Margin = new Padding(4);
            this.negativeStretchAxis0.TextAlign = ContentAlignment.MiddleCenter;
            this.negativeStretchAxis0.Height = 30;
            this.negativeStretchAxis0.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.negativeStretchAxis1.Name = "negativeStretchAxis1";
            this.negativeStretchAxis1.Text = "Y · 未接入";
            this.negativeStretchAxis1.AutoSize = false;
            this.negativeStretchAxis1.UseMnemonic = false;
            this.negativeStretchAxis1.Dock = DockStyle.Fill;
            this.negativeStretchAxis1.Margin = new Padding(4);
            this.negativeStretchAxis1.TextAlign = ContentAlignment.MiddleCenter;
            this.negativeStretchAxis1.Height = 30;
            this.negativeStretchAxis1.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.negativeStretchAxis2.Name = "negativeStretchAxis2";
            this.negativeStretchAxis2.Text = "Z · 未接入";
            this.negativeStretchAxis2.AutoSize = false;
            this.negativeStretchAxis2.UseMnemonic = false;
            this.negativeStretchAxis2.Dock = DockStyle.Fill;
            this.negativeStretchAxis2.Margin = new Padding(4);
            this.negativeStretchAxis2.TextAlign = ContentAlignment.MiddleCenter;
            this.negativeStretchAxis2.Height = 30;
            this.negativeStretchAxis2.BackColor = FireflyTheme.ReferenceCanvasBack;
            this.roiStatus.Name = "roiStatus";
            this.roiStatus.Text = "相机：未接入  |  点云数量：—  |  ROI：未加载  |  操作不可用";
            this.roiStatus.AutoSize = true;
            this.roiStatus.UseMnemonic = false;
            this.roiStatus.Dock = DockStyle.Fill;
            this.roiStatus.Margin = new Padding(0, 6, 0, 2);
            // 2、按容器层级挂载各个独立分组，右侧整体滚动。
            this.viewOnly.Name = "viewOnly";
            this.viewOnly.Text = "仅显示视口";
            this.viewOnly.AccessibleName = "仅显示普通三维视口";
            this.viewOnly.AutoSize = true;
            this.viewOnly.Font = FireflyTheme.UiFont;
            this.viewOnly.ForeColor = FireflyTheme.Text;
            this.viewOnly.Margin = new Padding(8, 8, 4, 4);
            this.roiToolbar.Controls.Add(this.captureButton);
            this.roiToolbar.Controls.Add(this.importButton);
            this.roiToolbar.Controls.Add(this.viewResetButton);
            this.roiToolbar.Controls.Add(this.roiResetButton);
            this.roiToolbar.Controls.Add(this.saveButton);
            this.roiToolbar.Controls.Add(this.viewOnly);
            this.roiLayout.Controls.Add(this.roiToolbar, 0, 0);
            this.roiLayout.SetColumnSpan(this.roiToolbar, 2);
            this.viewportLayout.Controls.Add(this.viewportTitle, 0, 0);
            this.viewportLayout.Controls.Add(this.viewportNotice, 0, 1);
            this.viewportLayout.Controls.Add(this.modelInfo, 0, 2);
            this.roiViewport.Controls.Add(this.viewportLayout);
            this.roiLayout.Controls.Add(this.roiViewport, 0, 1);
            this.propertyStack.Controls.Add(this.propertyHint, 0, 0);
            this.dimensionsGroup.Controls.Add(this.dimensionsTitle, 0, 0);
            this.dimensionsGroup.SetColumnSpan(this.dimensionsTitle, 2);
            this.dimensionsGroup.Controls.Add(this.lengthLabel, 0, 1);
            this.dimensionsGroup.Controls.Add(this.lengthValue, 1, 1);
            this.dimensionsGroup.Controls.Add(this.widthLabel, 0, 2);
            this.dimensionsGroup.Controls.Add(this.widthValue, 1, 2);
            this.dimensionsGroup.Controls.Add(this.heightLabel, 0, 3);
            this.dimensionsGroup.Controls.Add(this.heightValue, 1, 3);
            this.propertyStack.Controls.Add(this.dimensionsGroup, 0, 1);
            this.positionGroup.Controls.Add(this.positionTitle, 0, 0);
            this.positionGroup.SetColumnSpan(this.positionTitle, 2);
            this.positionGroup.Controls.Add(this.centerXLabel, 0, 1);
            this.positionGroup.Controls.Add(this.centerXValue, 1, 1);
            this.positionGroup.Controls.Add(this.centerYLabel, 0, 2);
            this.positionGroup.Controls.Add(this.centerYValue, 1, 2);
            this.positionGroup.Controls.Add(this.centerZLabel, 0, 3);
            this.positionGroup.Controls.Add(this.centerZValue, 1, 3);
            this.propertyStack.Controls.Add(this.positionGroup, 0, 2);
            this.orientationGroup.Controls.Add(this.orientationTitle, 0, 0);
            this.orientationGroup.SetColumnSpan(this.orientationTitle, 2);
            this.orientationGroup.Controls.Add(this.rotationXLabel, 0, 1);
            this.orientationGroup.Controls.Add(this.rotationXValue, 1, 1);
            this.orientationGroup.Controls.Add(this.rotationYLabel, 0, 2);
            this.orientationGroup.Controls.Add(this.rotationYValue, 1, 2);
            this.orientationGroup.Controls.Add(this.rotationZLabel, 0, 3);
            this.orientationGroup.Controls.Add(this.rotationZValue, 1, 3);
            this.propertyStack.Controls.Add(this.orientationGroup, 0, 3);
            this.stepsGroup.Controls.Add(this.stepsTitle, 0, 0);
            this.stepsGroup.SetColumnSpan(this.stepsTitle, 2);
            this.stepsGroup.Controls.Add(this.translationStepLabel, 0, 1);
            this.stepsGroup.Controls.Add(this.translationStepValue, 1, 1);
            this.stepsGroup.Controls.Add(this.rotationStepLabel, 0, 2);
            this.stepsGroup.Controls.Add(this.rotationStepValue, 1, 2);
            this.stepsGroup.Controls.Add(this.stretchStepLabel, 0, 3);
            this.stepsGroup.Controls.Add(this.stretchStepValue, 1, 3);
            this.propertyStack.Controls.Add(this.stepsGroup, 0, 4);
            this.translationGroup.Controls.Add(this.translationTitle, 0, 0);
            this.translationGroup.SetColumnSpan(this.translationTitle, 3);
            this.translationGroup.Controls.Add(this.translationAxis0, 0, 1);
            this.translationGroup.Controls.Add(this.translationAxis1, 1, 1);
            this.translationGroup.Controls.Add(this.translationAxis2, 2, 1);
            this.propertyStack.Controls.Add(this.translationGroup, 0, 5);
            this.rotationGroup.Controls.Add(this.rotationTitle, 0, 0);
            this.rotationGroup.SetColumnSpan(this.rotationTitle, 3);
            this.rotationGroup.Controls.Add(this.rotationAxis0, 0, 1);
            this.rotationGroup.Controls.Add(this.rotationAxis1, 1, 1);
            this.rotationGroup.Controls.Add(this.rotationAxis2, 2, 1);
            this.propertyStack.Controls.Add(this.rotationGroup, 0, 6);
            this.positiveStretchGroup.Controls.Add(this.positiveStretchTitle, 0, 0);
            this.positiveStretchGroup.SetColumnSpan(this.positiveStretchTitle, 3);
            this.positiveStretchGroup.Controls.Add(this.positiveStretchAxis0, 0, 1);
            this.positiveStretchGroup.Controls.Add(this.positiveStretchAxis1, 1, 1);
            this.positiveStretchGroup.Controls.Add(this.positiveStretchAxis2, 2, 1);
            this.propertyStack.Controls.Add(this.positiveStretchGroup, 0, 7);
            this.negativeStretchGroup.Controls.Add(this.negativeStretchTitle, 0, 0);
            this.negativeStretchGroup.SetColumnSpan(this.negativeStretchTitle, 3);
            this.negativeStretchGroup.Controls.Add(this.negativeStretchAxis0, 0, 1);
            this.negativeStretchGroup.Controls.Add(this.negativeStretchAxis1, 1, 1);
            this.negativeStretchGroup.Controls.Add(this.negativeStretchAxis2, 2, 1);
            this.propertyStack.Controls.Add(this.negativeStretchGroup, 0, 8);
            this.roiPropertyScroll.Controls.Add(this.propertyStack);
            this.roiLayout.Controls.Add(this.roiPropertyScroll, 1, 1);
            this.roiLayout.Controls.Add(this.roiStatus, 0, 2);
            this.roiLayout.SetColumnSpan(this.roiStatus, 2);
            // 3、主页面只包含显示控件；不注册任何设备事件。
            this.Name = "roiSettingsPage";
            this.Dock = DockStyle.Fill;
            this.Font = FireflyTheme.UiFont;
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Size = new Size(1000, 650);
            this.Controls.Add(this.roiLayout);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion
    }
}
