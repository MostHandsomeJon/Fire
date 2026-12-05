using System;

namespace FireflyLite.Application.UI.Mvp
{
    /// <summary>
    /// Presenter 基类。持有视图契约，不引用具体控件。
    /// 子类在 <see cref="Start"/> 里绑定事件并刷出初始状态。
    /// </summary>
    /// <typeparam name="TView">该 Presenter 操作的视图接口，必须实现 <see cref="IView"/>。</typeparam>
    public abstract class Presenter<TView>
        where TView : IView
    {
        /// <summary>
        /// 保存视图契约。视图不能为空。
        /// </summary>
        /// <param name="view">已经创建好的视图。</param>
        protected Presenter(TView view)
        {
            // 1、没有视图就无法刷新界面，直接拒绝。
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            // 2、之后所有操作都通过这个契约，不依赖具体窗体类型。
            View = view;
        }

        /// <summary>
        /// 当前视图。子类通过它刷新界面、挂忙碌遮罩和退订事件。
        /// </summary>
        public TView View { get; }

        /// <summary>
        /// 视图创建完成后绑定事件并显示初始状态。
        /// 基类什么都不做。子类按需重写。
        /// </summary>
        public virtual void Start()
        {
        }
    }
}
