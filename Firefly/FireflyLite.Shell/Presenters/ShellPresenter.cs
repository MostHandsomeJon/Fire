using System;
using System.Collections.Generic;
using System.Drawing;
using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Shell.Views;

namespace FireflyLite.Shell.Presenters
{
    /// <summary>
    /// 主窗口 Presenter。负责打开业务页和标题栏运行状态。
    /// 产品标题走 <see cref="TextKey.AppTitle"/>；运行状态记当前键，切语言时重取文案。
    /// </summary>
    public sealed class ShellPresenter : Presenter<IShellView>
    {
        /// <summary>
        /// 已注册的业务页。首页取第一项。
        /// </summary>
        private readonly IReadOnlyList<IAppPage> _pages;

        /// <summary>
        /// 语言包。标题和运行状态都从这里取，不写死中文。
        /// </summary>
        private readonly ILanguageService _language;

        /// <summary>
        /// 当前正在显示的页面名。为空表示还没打开过页面。
        /// </summary>
        private string _currentPage;

        /// <summary>
        /// 当前软件运行状态对应的语言键。默认待机。
        /// 只记键，不记译文；切换语言时用同一个键重新取值。
        /// </summary>
        private string _runStatusKey = TextKey.RunStatusIdle;

        /// <summary>防止重复启动及重复订阅语言服务。</summary>
        private bool _started;

        /// <summary>视图释放后拒绝迟到通知，包括已经排入 UI 队列的刷新。</summary>
        private volatile bool _viewDisposed;

        /// <summary>
        /// 页面列表和语言服务由容器注入。语言切换后重刷标题与状态。
        /// </summary>
        public ShellPresenter(IShellView view, IReadOnlyList<IAppPage> pages, ILanguageService language)
            : base(view)
        {
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }

            if (language == null)
            {
                throw new ArgumentNullException(nameof(language));
            }

            _pages = pages;
            _language = language;
            // 先登记视图生命周期；实际语言订阅由 Start 统一建立。
            View.BindDisposed(OnViewDisposed);
        }

        /// <summary>
        /// 启动：刷运行状态和标题，打开首页。没有页面时只显示产品标题。
        /// </summary>
        public override void Start()
        {
            // 1、已释放视图不得重新启动；重复启动不得建立第二份事件订阅。
            if (_viewDisposed || _started) return;
            _started = true;
            _language.LanguageChanged += OnLanguageChanged;

            // 2、保持现有首次启动标题及首页装载顺序。
            ApplyRunStatus();
            if (_pages.Count > 0)
            {
                Show(_pages[0].Name);
            }
            else
            {
                View.SetTitle(ProductTitle());
            }
        }

        /// <summary>
        /// 业务侧切换软件运行状态。传入 TextKey.RunStatusIdle / Running / Error。
        /// 不要把语言键写到 Label.Name 上，否则语言包会覆盖运行中改过的文字。
        /// </summary>
        /// <param name="statusKey">语言包键。</param>
        public void SetRunStatusKey(string statusKey)
        {
            if (_viewDisposed || string.IsNullOrEmpty(statusKey))
            {
                return;
            }

            _runStatusKey = statusKey;
            ApplyRunStatus();
        }

        /// <summary>
        /// 语言包切换可能不在 UI 线程，转回界面线程再刷标题和状态。
        /// </summary>
        private void OnLanguageChanged(object sender, EventArgs e)
        {
            // 第一层保护：已结束的视图不再接收新的 UI 派发。
            if (_viewDisposed) return;
            View.RunOnUi(RefreshChrome);
        }

        /// <summary>主窗口释放时解除语言服务订阅，禁止后续状态发布。</summary>
        /// <param name="sender">已释放的主窗口视图。</param>
        /// <param name="e">释放通知。</param>
        private void OnViewDisposed(object sender, EventArgs e)
        {
            // 先使迟到通知失效，再对称解除订阅；重复释放不重复执行。
            if (_viewDisposed) return;
            _viewDisposed = true;
            if (_started) _language.LanguageChanged -= OnLanguageChanged;
        }

        /// <summary>
        /// 语言切换后重取标题和运行状态。当前页不重建。
        /// </summary>
        private void RefreshChrome()
        {
            // 第二层保护：派发时有效但执行时窗口已释放的回调也必须失效。
            if (_viewDisposed) return;
            ApplyRunStatus();
            View.SetTitle(string.IsNullOrEmpty(_currentPage) ? ProductTitle() : TitleOf(_currentPage));
        }

        /// <summary>
        /// 按页面名创建并嵌入视图。同一页重复进入时不重建。
        /// </summary>
        private void Show(string pageName)
        {
            if (pageName == _currentPage)
            {
                return;
            }

            IAppPage selected = null;
            foreach (var page in _pages)
            {
                if (page.Name == pageName)
                {
                    selected = page;
                    break;
                }
            }

            if (selected == null)
            {
                return;
            }

            _currentPage = selected.Name;
            View.SetTitle(TitleOf(selected.Name));
            View.SetContent(selected.CreateView());
        }

        /// <summary>
        /// 产品名。设计器里的 Form.Text 只是预览，运行时以语言包 App.Title 为准。
        /// </summary>
        private string ProductTitle()
        {
            return _language.Get(TextKey.AppTitle);
        }

        /// <summary>
        /// 窗口标题。只有一页时只用产品名；多页时追加当前页标题。
        /// </summary>
        private string TitleOf(string pageName)
        {
            var product = ProductTitle();
            if (_pages.Count < 2)
            {
                return product;
            }

            foreach (var page in _pages)
            {
                if (page.Name == pageName)
                {
                    return product + " - " + _language.Get(page.Title);
                }
            }

            return product;
        }

        /// <summary>
        /// 用当前 _runStatusKey 取译文和颜色，推到视图。
        /// </summary>
        private void ApplyRunStatus()
        {
            View.SetRunStatus(_language.Get(_runStatusKey), ColorOf(_runStatusKey));
        }

        /// <summary>
        /// 待机绿、运行青、故障红（对齐火星人状态色习惯）。
        /// </summary>
        private static Color ColorOf(string statusKey)
        {
            if (statusKey == TextKey.RunStatusRunning)
            {
                return Color.FromArgb(0, 212, 255);
            }

            if (statusKey == TextKey.RunStatusError)
            {
                return Color.FromArgb(231, 76, 60);
            }

            return Color.FromArgb(46, 204, 113);
        }
    }
}
