using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Forms
{
    /// <summary>
    /// 页面基类。嵌在主窗口内容区里用，和窗体共用语言、日志与忙碌遮罩，不带标题栏。
    /// 派生页（如振镜页）继承本类后，Presenter 可直接调用 IView 能力。
    /// </summary>
    public class FireflyPage : UserControl, IView
    {
        #region 字段

        /// <summary>
        /// 忙碌遮罩面板。盖住整页，防止操作期间误点。
        /// </summary>
        private Panel _busyMask;

        /// <summary>
        /// 忙碌遮罩上的提示文字。
        /// </summary>
        private Label _busyLabel;

        /// <summary>当前句柄实际订阅的语言服务；解绑时不重新读取全局实例。</summary>
        private ILanguageService _subscribedLanguage;

        #endregion

        #region 构造

        /// <summary>
        /// 创建页面。套上主题底色、正文色和共用字体。
        /// </summary>
        public FireflyPage()
        {
            // 1、双缓冲，减少页面重绘闪烁。
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;

            // 2、与内容区主题一致。
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;
        }

        #endregion

        #region 视图能力

        /// <summary>
        /// 把操作切回 UI 线程执行。后台线程更新界面时调用。
        /// </summary>
        /// <param name="action">要在 UI 线程跑的委托。</param>
        public void RunOnUi(Action action)
        {
            UiThread.Run(this, action);
        }

        /// <summary>
        /// 订阅页面释放。Presenter 用它在关闭后清理自身。
        /// </summary>
        /// <param name="handler">释放时回调。</param>
        public void BindDisposed(EventHandler handler)
        {
            if (handler != null)
            {
                Disposed += handler;
            }
        }

        /// <summary>
        /// 显示忙碌遮罩，挡住整页操作。
        /// </summary>
        /// <param name="message">遮罩上的提示文字。</param>
        public void ShowBusy(string message)
        {
            EnsureBusyMask();
            _busyLabel.Text = message ?? string.Empty;
            _busyMask.Bounds = ClientRectangle;
            _busyMask.Visible = true;
            _busyMask.BringToFront();
        }

        /// <summary>
        /// 隐藏忙碌遮罩。
        /// </summary>
        public void HideBusy()
        {
            if (_busyMask != null)
            {
                _busyMask.Visible = false;
            }
        }

        /// <summary>
        /// 弹出信息提示框。宿主取所属窗体，没有则居中屏幕。
        /// </summary>
        public void ShowInfo(string message)
        {
            FireflyMessageForm.ShowInfo(FindForm(), message);
        }

        /// <summary>
        /// 弹出警告提示框。
        /// </summary>
        public void ShowWarning(string message)
        {
            FireflyMessageForm.ShowWarning(FindForm(), message);
        }

        /// <summary>
        /// 弹出错误提示框。
        /// </summary>
        public void ShowError(string message)
        {
            FireflyMessageForm.ShowError(FindForm(), message);
        }

        /// <summary>
        /// 弹出确认框。用户点确定返回 true。
        /// </summary>
        public bool Confirm(string message)
        {
            return FireflyMessageForm.Confirm(FindForm(), message);
        }

        #endregion

        #region 生命周期与语言

        /// <summary>
        /// 句柄创建后订阅语言变化，并立刻刷一遍本页文字。
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // 先解除可能残留的旧订阅，再记录本次实际订阅对象。
            DetachLanguageSubscription();
            _subscribedLanguage = UiServices.Language;
            if (_subscribedLanguage != null)
            {
                _subscribedLanguage.LanguageChanged += OnLanguageChanged;
            }

            ApplyLanguage();
        }

        /// <summary>
        /// 句柄销毁前取消语言订阅，避免泄漏。
        /// </summary>
        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { DetachLanguageSubscription(); }
            finally { base.OnHandleDestroyed(e); }
        }

        /// <summary>
        /// 语言包切换后切回 UI 线程刷新本页文字。
        /// </summary>
        private void OnLanguageChanged(object sender, EventArgs e)
        {
            var subscribed = _subscribedLanguage;
            if (subscribed == null || !ReferenceEquals(sender, subscribed)) return;
            // 迟到的语言通知仅在同一订阅仍有效、窗口句柄仍可用时刷新普通文案。
            RunOnUi(() =>
            {
                if (ReferenceEquals(subscribed, _subscribedLanguage) &&
                    IsHandleCreated && !IsDisposed && !Disposing)
                    ApplyLanguage();
            });
        }

        /// <summary>解除句柄创建时实际登记的语言服务，允许重复调用。</summary>
        private void DetachLanguageSubscription()
        {
            // 先撤销本地记录，避免解除事件时的迟到回调再次进入窗口。
            var previous = _subscribedLanguage;
            _subscribedLanguage = null;
            if (previous != null) previous.LanguageChanged -= OnLanguageChanged;
        }

        /// <summary>
        /// 按当前语言刷新本页及子控件上带 Name 的文字。
        /// </summary>
        private void ApplyLanguage()
        {
            var language = UiServices.Language;
            if (language != null)
            {
                language.Apply(this);
            }
        }

        #endregion

        #region 忙碌遮罩

        /// <summary>
        /// 懒创建忙碌遮罩，挂到本页 Controls 上。
        /// </summary>
        private void EnsureBusyMask()
        {
            if (_busyMask != null)
            {
                return;
            }

            // 1、半透明感的浅底色面板，铺满客户区。
            _busyMask = new Panel();
            _busyMask.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            _busyMask.BackColor = FireflyTheme.BusyBack;

            // 2、居中提示文字。
            _busyLabel = new Label();
            _busyLabel.Dock = DockStyle.Fill;
            _busyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _busyMask.Controls.Add(_busyLabel);
            Controls.Add(_busyMask);
        }

        #endregion
    }
}
