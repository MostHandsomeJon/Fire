using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Shell.Presenters;
using FireflyLite.Shell.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Integration
{
    /// <summary>仅测试真实 Shell Presenter 的普通离线生命周期，不实例化主程序或设备服务。</summary>
    [TestClass]
    public sealed class IntegrationShellLifecycleTests
    {
        /// <summary>重复启动只订阅一次；关闭后拒绝迟到及已排队语言通知。</summary>
        [TestMethod]
        public void ShellPresenterReleasesLanguageSubscriptionAndRejectsQueuedRefresh()
        {
            var view = new TestShellView();
            var language = new TestLanguage();
            var presenter = new ShellPresenter(view, new IAppPage[0], language);

            // 1、正常启动及语言更新只产生一次派发。
            presenter.Start();
            presenter.Start();
            Assert.AreEqual(1, language.SubscriberCount);
            language.Reload();
            Assert.AreEqual(1, view.Pending.Count);
            view.Pending.Dequeue()();
            Assert.AreEqual(2, view.TitleUpdates);
            Assert.AreEqual(2, view.StatusUpdates);

            // 2、先保存一个待执行的 UI 回调和语言通知，再释放视图。
            language.Reload();
            var stale = language.Snapshot();
            view.DisposeView();
            view.DisposeView();
            Assert.AreEqual(0, language.SubscriberCount);
            int titles = view.TitleUpdates;
            int statuses = view.StatusUpdates;

            // 3、重复启动、直接状态通知和旧回调均不能再访问已释放视图。
            presenter.Start();
            presenter.SetRunStatusKey(TextKey.RunStatusIdle);
            stale?.Invoke(language, EventArgs.Empty);
            language.Reload();
            Assert.AreEqual(1, view.Pending.Count);
            view.Pending.Dequeue()();
            Assert.AreEqual(titles, view.TitleUpdates);
            Assert.AreEqual(statuses, view.StatusUpdates);
        }

        /// <summary>视图在 Presenter 启动前释放时不得建立语言订阅。</summary>
        [TestMethod]
        public void ShellPresenterDisposedBeforeStartDoesNotSubscribe()
        {
            var view = new TestShellView();
            var language = new TestLanguage();
            var presenter = new ShellPresenter(view, new IAppPage[0], language);

            // 构造后的释放通知必须阻止首次启动访问视图。
            view.DisposeView();
            presenter.Start();
            language.Reload();
            Assert.AreEqual(0, language.SubscriberCount);
            Assert.AreEqual(0, view.TitleUpdates);
            Assert.AreEqual(0, view.StatusUpdates);
            Assert.AreEqual(0, view.Pending.Count);
        }

        /// <summary>被动视图保留队列，使测试可以模拟 UI 派发后的迟到执行。</summary>
        private sealed class TestShellView : IShellView
        {
            private EventHandler _disposed;
            private bool _released;
            public readonly Queue<Action> Pending = new Queue<Action>();
            public int TitleUpdates;
            public int StatusUpdates;
            public void BindDisposed(EventHandler handler) => _disposed += handler;
            public void DisposeView()
            {
                _released = true;
                _disposed?.Invoke(this, EventArgs.Empty);
            }
            public void RunOnUi(Action action)
            {
                Assert.IsFalse(_released);
                Pending.Enqueue(action);
            }
            public void SetTitle(string title)
            {
                Assert.IsFalse(_released);
                TitleUpdates++;
            }
            public void SetRunStatus(string text, Color foreColor)
            {
                Assert.IsFalse(_released);
                StatusUpdates++;
            }
            public void SetContent(Control content) => Assert.Fail("本测试不创建业务页。");
            public void ShowBusy(string message) { }
            public void HideBusy() { }
        }

        /// <summary>可统计订阅和重放旧委托的内存语言服务。</summary>
        private sealed class TestLanguage : ILanguageService
        {
            public event EventHandler LanguageChanged;
            public int SubscriberCount => LanguageChanged?.GetInvocationList().Length ?? 0;
            public EventHandler Snapshot() => LanguageChanged;
            public IReadOnlyList<string> Languages => new[] { "zh-CN" };
            public string CurrentLanguage => "zh-CN";
            public string GetDisplayName(string language) => language;
            public string NextLanguage() => null;
            public void SetLanguage(string language) { }
            public void Reload() => LanguageChanged?.Invoke(this, EventArgs.Empty);
            public string Get(string key) => key;
            public string Format(string key, params object[] args) => string.Format(key, args);
            public void Apply(Control root) { }
        }
    }
}
