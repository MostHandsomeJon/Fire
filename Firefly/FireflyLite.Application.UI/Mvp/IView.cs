using System;

namespace FireflyLite.Application.UI.Mvp
{
    /// <summary>
    /// 被动视图。Presenter 通过它刷新界面，视图只上报用户操作。
    /// </summary>
    public interface IView
    {
        /// <summary>
        /// 把动作派发到创建该视图的 UI 线程。
        /// </summary>
        void RunOnUi(Action action);

        /// <summary>
        /// 视图释放时回调，用于退订设备事件。
        /// </summary>
        void BindDisposed(EventHandler handler);

        /// <summary>
        /// 盖住内容区，阻止重复操作。
        /// </summary>
        void ShowBusy(string message);

        /// <summary>
        /// 去掉忙碌遮罩。
        /// </summary>
        void HideBusy();
    }
}
