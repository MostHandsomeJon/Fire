using System.Windows.Forms;

namespace FireflyLite.Application.UI.Mvp
{
    /// <summary>
    /// 可嵌入主窗口的一页。
    /// 壳层用 Name 识别页面，用 Title 取导航文字。Title 通常是 <see cref="Language.TextKey"/>，
    /// 显示前再翻译。CreateView 每次切换到该页时创建视图控件。
    /// </summary>
    public interface IAppPage
    {
        /// <summary>
        /// 页面标识。导航选中、切换内容时用这个名字匹配，不要本地化。
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 导航和标题栏上的文案键。壳层用语言服务翻译后再显示。
        /// </summary>
        string Title { get; }

        /// <summary>
        /// 创建这一页的视图控件。返回的控件会放进壳层的内容区，由窗体负责释放。
        /// </summary>
        /// <returns>页面根控件。</returns>
        Control CreateView();
    }
}
