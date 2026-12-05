namespace FireflyLite.Application.UI.Mvp
{
    /// <summary>
    /// 壳层导航项。Presenter 把页面翻译成显示文字后交给视图，视图只拿这份数据画按钮。
    /// </summary>
    public sealed class PageLink
    {
        /// <summary>
        /// 创建一条导航项。
        /// </summary>
        /// <param name="name">页面标识。与 <see cref="IAppPage.Name"/> 一致，不要本地化。</param>
        /// <param name="title">已经翻译好的显示文字。</param>
        public PageLink(string name, string title)
        {
            // 1、导航点击后用 Name 找回真正的页面。
            Name = name;

            // 2、Title 在传入前已经翻译，视图直接显示。
            Title = title;
        }

        /// <summary>
        /// 页面标识。与 <see cref="IAppPage.Name"/> 一致。
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 导航按钮上已经翻译好的文字。
        /// </summary>
        public string Title { get; }
    }
}
