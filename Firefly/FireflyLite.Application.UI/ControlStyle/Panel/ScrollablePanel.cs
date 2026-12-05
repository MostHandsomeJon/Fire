namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 带自动滚动的面板。内容超出时出现滚动条。
    /// </summary>
    public class ScrollablePanel : ContentPanel
    {
        public ScrollablePanel()
        {
            AutoScroll = true;
        }
    }
}
