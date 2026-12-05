using System.ComponentModel;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 水平滚动条。深色界面专用，样式取自 WPF 的细滚动条：圆角滑块左右移动，左右两端各一个小圆点。
    /// 继承 UserControl，所以在 VS 里有设计页面，也能从工具箱拖到窗体上。
    /// 数值、事件和外观属性见 <see cref="FlatScrollBar"/>；默认高 8 像素，滑块粗 5 像素，居中。
    /// </summary>
    [ToolboxItem(true)]
    [DesignerCategory("UserControl")]
    public partial class HorizontalScrollBar : FlatScrollBar
    {
        public HorizontalScrollBar()
        {
            // 外观（大小、底色、滚动方向）都在设计器文件里，设计页面才能看到。
            InitializeComponent();
            AttachSurface();
        }

        protected override ScrollBarSurface Surface
        {
            get
            {
                return surface;
            }
        }
    }
}
