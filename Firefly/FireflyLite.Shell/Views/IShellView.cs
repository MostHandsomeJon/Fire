using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Mvp;

namespace FireflyLite.Shell.Views
{
    /// <summary>
    /// 主窗口视图契约。
    /// <see cref="Presenters.ShellPresenter"/> 只依赖本接口，不直接操作具体窗体控件。
    /// 继承 <see cref="IView"/> 后已具备切线程、忙碌遮罩和释放回调。
    /// </summary>
    public interface IShellView : IView
    {
        /// <summary>
        /// 设置窗口标题栏文字。运行时由 Presenter 传入已翻译的 App.Title。
        /// </summary>
        /// <param name="title">要显示的标题。</param>
        void SetTitle(string title);

        /// <summary>
        /// 设置标题栏软件运行状态。传入已翻译好的文字和颜色（动态状态，不走 Apply）。
        /// </summary>
        /// <param name="text">当前状态下的显示文案。</param>
        /// <param name="foreColor">状态颜色，例如待机绿、故障红。</param>
        void SetRunStatus(string text, Color foreColor);

        /// <summary>
        /// 把业务页根控件嵌进内容区。旧内容由实现方负责释放。
        /// </summary>
        /// <param name="content">页面根控件。通常来自 <see cref="IAppPage.CreateView"/>。</param>
        void SetContent(Control content);
    }
}
