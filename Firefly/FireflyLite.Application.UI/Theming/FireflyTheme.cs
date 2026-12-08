using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Theming
{
    /// <summary>
    /// 界面共用的字体和颜色。
    /// 标题栏、内容区和忙碌遮罩都从这里取色，避免各窗体各写一套。
    /// </summary>
    public static class FireflyTheme
    {
        #region 字体

        // 启动时创建一次。微软雅黑不可用时回退到系统无衬线字体。
        private static readonly Font SharedFont = CreateFont();
        // 与正文使用同一字体族，分区标题单独共享；任何页面均不负责释放。
        private static readonly Font SharedSectionTitleFont = new Font(SharedFont.FontFamily, 11F, FontStyle.Bold, GraphicsUnit.Point);

        #endregion

        #region 窗口与标题栏

        /// <summary>
        /// 窗体客户区底色。与标题栏一致：RGB(42,44,70)。
        /// </summary>
        public static Color WindowBack
        {
            get
            {
                return Color.FromArgb(42, 44, 70);
            }
        }

        /// <summary>
        /// 自绘标题栏底色。与火星人主窗 panelHeader 一致：RGB(42,44,70)。
        /// </summary>
        public static Color TitleBack
        {
            get
            {
                return Color.FromArgb(42, 44, 70);
            }
        }

        /// <summary>
        /// 标题文字和标题栏按钮上的文字颜色。
        /// </summary>
        public static Color TitleText
        {
            get
            {
                return Color.White;
            }
        }

        /// <summary>
        /// 标题栏按钮的常态底色。与标题栏同色，看起来像嵌入标题栏。
        /// </summary>
        public static Color TitleButton
        {
            get
            {
                return Color.FromArgb(42, 44, 70);
            }
        }

        /// <summary>
        /// 标题栏普通按钮悬停时的底色。比标题栏略亮。
        /// </summary>
        public static Color TitleButtonHover
        {
            get
            {
                return Color.FromArgb(54, 68, 92);
            }
        }

        /// <summary>
        /// 关闭按钮悬停时的底色。红色，提醒这是关闭。
        /// </summary>
        public static Color CloseHover
        {
            get
            {
                return Color.FromArgb(192, 57, 43);
            }
        }

        #endregion

        #region 内容区

        /// <summary>
        /// 内容区底色。与标题栏一致：RGB(42,44,70)。
        /// </summary>
        public static Color ContentBack
        {
            get
            {
                return Color.FromArgb(42, 44, 70);
            }
        }

        /// <summary>
        /// 正文颜色。深色底上用浅色字。
        /// </summary>
        public static Color Text
        {
            get
            {
                return Color.FromArgb(238, 238, 238);
            }
        }

        /// <summary>
        /// 次要说明文字颜色。比正文略暗。
        /// </summary>
        public static Color MutedText
        {
            get
            {
                return Color.FromArgb(160, 165, 180);
            }
        }

        /// <summary>
        /// 忙碌遮罩底色。浅灰蓝，盖住内容但不刺眼。
        /// </summary>
        public static Color BusyBack
        {
            get
            {
                return Color.FromArgb(236, 239, 244);
            }
        }

        /// <summary>
        /// 内容区主按钮底色。与标题栏同系的深蓝灰。
        /// </summary>
        public static Color PrimaryButton
        {
            get
            {
                return Color.FromArgb(32, 43, 62);
            }
        }

        /// <summary>
        /// 内容区主按钮悬停底色。
        /// </summary>
        public static Color PrimaryButtonHover
        {
            get
            {
                return Color.FromArgb(54, 68, 92);
            }
        }

        /// <summary>普通主按钮按下背景，保持原有深蓝灰色系。</summary>
        public static Color PrimaryButtonPressed { get { return Color.FromArgb(26, 34, 51); } }

        /// <summary>普通主按钮强调边框。</summary>
        public static Color PrimaryButtonBorder { get { return Color.FromArgb(130, 216, 234); } }

        /// <summary>普通次按钮常态背景。</summary>
        public static Color SecondaryButtonBack { get { return Color.FromArgb(54, 58, 90); } }

        /// <summary>普通次按钮悬停背景。</summary>
        public static Color SecondaryButtonHover { get { return Color.FromArgb(70, 74, 100); } }

        /// <summary>普通次按钮按下背景。</summary>
        public static Color SecondaryButtonPressed { get { return Color.FromArgb(42, 46, 73); } }

        /// <summary>普通次按钮边框。</summary>
        public static Color SecondaryButtonBorder { get { return Color.FromArgb(102, 105, 129); } }

        /// <summary>深色普通按钮文字。</summary>
        public static Color ActionButtonText { get { return Color.FromArgb(220, 227, 241); } }

        /// <summary>深色普通按钮悬停文字。</summary>
        public static Color ActionButtonHoverText { get { return Color.FromArgb(232, 239, 250); } }

        /// <summary>深色普通按钮禁用背景，区别于原有浅色 DisabledBack。</summary>
        public static Color ActionButtonDisabledBack { get { return Color.FromArgb(43, 46, 66); } }

        /// <summary>深色普通按钮禁用文字。</summary>
        public static Color ActionButtonDisabledText { get { return Color.FromArgb(112, 121, 145); } }

        /// <summary>深色普通按钮禁用边框。</summary>
        public static Color ActionButtonDisabledBorder { get { return Color.FromArgb(64, 67, 88); } }

        /// <summary>键盘导航焦点边框。</summary>
        public static Color ActionButtonFocusBorder { get { return Color.FromArgb(91, 181, 218); } }

        /// <summary>
        /// 内容区次要按钮边框色。
        /// </summary>
        public static Color ButtonBorder
        {
            get
            {
                return Color.FromArgb(200, 205, 214);
            }
        }

        /// <summary>
        /// 内容区次要按钮悬停底色。
        /// </summary>
        public static Color ButtonHover
        {
            get
            {
                return Color.FromArgb(236, 239, 244);
            }
        }

        /// <summary>
        /// 通用边框色。深色底上的分隔线、外框用。
        /// </summary>
        public static Color Border
        {
            get
            {
                return Color.FromArgb(70, 74, 100);
            }
        }

        /// <summary>
        /// 区域分界线颜色。标题栏底边、左右分割条、底栏顶边共用这一色。
        /// </summary>
        public static Color Divider
        {
            get
            {
                return Color.FromArgb(70, 74, 100);
            }
        }

        /// <summary>
        /// 列表、下拉、表格里选中行的底色。
        /// </summary>
        public static Color SelectionBack
        {
            get
            {
                return Color.FromArgb(64, 120, 192);
            }
        }

        /// <summary>
        /// 选中行上的文字颜色。
        /// </summary>
        public static Color SelectionText
        {
            get
            {
                return Color.White;
            }
        }

        /// <summary>
        /// 表格网格线颜色。
        /// </summary>
        public static Color GridLine
        {
            get
            {
                return Color.FromArgb(70, 74, 100);
            }
        }

        /// <summary>
        /// 表格列头底色。
        /// </summary>
        public static Color GridHeaderBack
        {
            get
            {
                return Color.FromArgb(54, 58, 90);
            }
        }

        /// <summary>
        /// 表格列头文字颜色。
        /// </summary>
        public static Color GridHeaderText
        {
            get
            {
                return Color.FromArgb(220, 227, 241);
            }
        }

        /// <summary>
        /// 表格隔行底色。
        /// </summary>
        public static Color GridRowAlt
        {
            get
            {
                return Color.FromArgb(48, 50, 78);
            }
        }

        /// <summary>
        /// 进度条已完成部分的颜色。
        /// </summary>
        public static Color ProgressFill
        {
            get
            {
                return Color.FromArgb(64, 120, 192);
            }
        }

        /// <summary>
        /// 进度条轨道底色。
        /// </summary>
        public static Color ProgressTrack
        {
            get
            {
                return Color.FromArgb(236, 239, 244);
            }
        }

        /// <summary>
        /// 禁用控件底色。
        /// </summary>
        public static Color DisabledBack
        {
            get
            {
                return Color.FromArgb(240, 241, 243);
            }
        }

        #endregion

        #region 输入控件

        /// <summary>圆角输入区域的默认深色底。</summary>
        public static Color InputFill { get { return Color.FromArgb(22, 26, 46); } }

        /// <summary>输入单位及次要内容的默认颜色。</summary>
        public static Color InputSuffix { get { return Color.FromArgb(160, 168, 190); } }

        /// <summary>输入框常态边框。</summary>
        public static Color InputBorder { get { return Color.FromArgb(118, 128, 162); } }

        /// <summary>输入框焦点边框。</summary>
        public static Color InputFocusBorder { get { return Color.FromArgb(120, 150, 220); } }

        /// <summary>深色背景上非法输入的提示文字。</summary>
        public static Color InputInvalidText { get { return Color.FromArgb(248, 155, 155); } }

        /// <summary>输入框禁止编辑时的边框。</summary>
        public static Color InputDisabledBorder { get { return Color.FromArgb(75, 78, 99); } }

        #endregion

        #region 公共标签页

        /// <summary>选中标签页背景。</summary>
        public static Color TabSelectedBack { get { return Color.FromArgb(54, 58, 90); } }

        /// <summary>普通标签页悬停背景。</summary>
        public static Color TabHoverBack { get { return Color.FromArgb(48, 50, 78); } }

        /// <summary>禁止操作时的标签页背景。</summary>
        public static Color TabDisabledBack { get { return Color.FromArgb(43, 46, 66); } }

        /// <summary>选中标签页的文字与强调线。</summary>
        public static Color TabAccent { get { return Color.FromArgb(130, 216, 234); } }

        #endregion

        #region 公共滚动条

        /// <summary>公共滚动滑块默认色，保留原有深色设计。</summary>
        public static Color ScrollThumb { get { return Color.FromArgb(96, 100, 130); } }

        /// <summary>公共滚动滑块悬停及按下色。</summary>
        public static Color ScrollThumbHover { get { return Color.FromArgb(160, 165, 180); } }

        #endregion

        #region 公共列表状态

        /// <summary>未选中列表行悬停背景。</summary>
        public static Color ListHoverBack { get { return Color.FromArgb(57, 62, 91); } }

        /// <summary>禁用列表行背景。</summary>
        public static Color ListDisabledBack { get { return Color.FromArgb(43, 46, 66); } }

        #endregion

        #region 离线参考视图

        /// <summary>二维参考显示区域背景，沿用已有配色。</summary>
        public static Color ReferenceCanvasBack { get { return Color.FromArgb(32, 43, 62); } }

        /// <summary>二维主网格线，沿用现有显示色，不复用属性表格边框色。</summary>
        public static Color ReferenceGridMajor { get { return Color.FromArgb(53,68,87); } }

        /// <summary>二维辅助网格线，保持比主网格更低的视觉对比度。</summary>
        public static Color ReferenceGridMinor { get { return Color.FromArgb(42,54,70); } }

        /// <summary>二维 X 轴及其文字颜色。</summary>
        public static Color ReferenceAxisX { get { return Color.FromArgb(190,115,115); } }

        /// <summary>二维 Y 轴及其文字颜色。</summary>
        public static Color ReferenceAxisY { get { return Color.FromArgb(109,174,142); } }

        /// <summary>二维数字刻度和原点标识颜色。</summary>
        public static Color ReferenceGridLabel { get { return Color.FromArgb(146,167,188); } }

        /// <summary>参考编辑提示文字，沿用已有提示色。</summary>
        public static Color ReferenceHintText { get { return Color.FromArgb(215, 190, 144); } }

        #endregion

        #region 字体与套用

        /// <summary>
        /// 界面共用字体。优先微软雅黑 UI 9 磅。
        /// </summary>
        public static Font UiFont
        {
            get
            {
                return SharedFont;
            }
        }

        /// <summary>公共分区标题字体（11 磅粗体），仅供标题使用；调用方不得释放。</summary>
        public static Font SectionTitleFont { get { return SharedSectionTitleFont; } }

        /// <summary>
        /// 给控件套上共用字体和正文颜色。控件为 null 时直接返回。
        /// </summary>
        /// <param name="control">要套用主题的控件。</param>
        public static void Apply(Control control)
        {
            // 1、没有控件就不用处理。
            if (control == null)
            {
                return;
            }

            // 2、字体和正文颜色统一成主题值。
            control.Font = SharedFont;
            control.ForeColor = Text;
        }

        /// <summary>
        /// 创建界面字体。微软雅黑不可用时回退到系统无衬线字体。
        /// </summary>
        private static Font CreateFont()
        {
            try
            {
                // 1、优先使用微软雅黑 UI，中英文显示都比较整齐。
                return new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            }
            catch
            {
                // 2、机器上没有这套字体时，用系统默认无衬线字体，避免启动失败。
                return new Font(FontFamily.GenericSansSerif, 9F, FontStyle.Regular, GraphicsUnit.Point);
            }
        }

        #endregion
    }
}
