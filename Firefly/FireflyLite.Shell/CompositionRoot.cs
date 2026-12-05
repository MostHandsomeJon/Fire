using DryIoc;
using FireflyLite.Application.Main.Presenters;
using FireflyLite.Application.Main.Services;
using FireflyLite.Application.Main.Views;
using FireflyLite.Application.UI;
using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Logging;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Business.Devices;
using FireflyLite.Business.Services;
using FireflyLite.Hardware.Services;
using FireflyLite.Shell.Presenters;
using FireflyLite.Shell.Services;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace FireflyLite.Shell
{
    /// <summary>
    /// 组合根。程序启动时把服务、页面和 Presenter 注册进 DryIoc。
    /// 这里只做装配，不写界面逻辑；壳层和页面之后都从容器解析，不自己 new 业务对象。
    /// </summary>
    public static class CompositionRoot
    {
        /// <summary>
        /// 向容器登记全部依赖，并给窗体基类用的 <see cref="UiServices"/> 赋值。
        /// </summary>
        /// <param name="container">程序入口里创建的 DryIoc 容器。</param>
        public static void Register(IContainer container)
        {
            // 0、设备装配。只加载 Config\DeviceConfig.json 和它指向的资源，不连接真实设备。
            container.Register<IDeviceAssemblyService, DeviceAssemblyService>(
                Reuse.Singleton,
                made: Made.Of(() => new DeviceAssemblyService()));
            // 1、基础设施：语言、日志。全程序共用一份。
            //    LanguageService 有无参和带目录两个公开构造，DryIoc 无法自动挑选，这里固定用无参（读程序旁 Languages）。
            container.Register<ILanguageService, LanguageService>(
                Reuse.Singleton,
                made: Made.Of(() => new LanguageService()));
            container.Register<IAppLog, NLogAppLog>(Reuse.Singleton);

            // 2、硬件与业务服务。设备管理、事件总线、振镜标刻、振镜设备适配。
            container.Register<IDeviceManagerService, DeviceManagerService>(Reuse.Singleton);
            container.Register<IHardwareEventService, HardwareEventService>(Reuse.Singleton);
            container.Register<IGalvoMarkingService, GalvoMarkingService>(Reuse.Singleton);

          
            // 4、壳层 Presenter。主窗口生命周期内只保留一份，负责导航和标题。
            container.Register<ShellPresenter>(Reuse.Singleton);

            // 子窗口服务。整个程序一份，宿主取自已登记的主窗口（IShellView）。
            container.Register<IWindowService, WindowService>(Reuse.Singleton);

            // 主界面页
            container.Register<IMainView, MainView>(Reuse.Transient,setup: Setup.With(allowDisposableTransient: true));
            container.Register<MainPresenter>(Reuse.Transient);

            container.RegisterDelegate<IAppPage>( _ => new DelegateAppPage(
                                                                            "main",
                                                                            TextKey.MainPage,
                                                                            () => CreatePage<MainPresenter, IMainView>(container)),
                                                       Reuse.Singleton,
                                                       serviceKey: "main");

            container.RegisterDelegate<IReadOnlyList<IAppPage>>(
                resolver => new IAppPage[]
                {
                    resolver.Resolve<IAppPage>("main")
                },
                Reuse.Singleton);



            // 5、把振镜登记成一页。Name 是导航用的固定标识，Title 是文案键，显示前再翻译。
            //    CreateView 真正被调用时才解析 Presenter 和视图，避免启动时过早创建控件。


            // 6、壳层需要的全部页面列表。现在只有振镜；以后加页面时在数组里多 Resolve 几项。
            //container.RegisterDelegate<IReadOnlyList<IAppPage>>(
            //    resolver => new IAppPage[]
            //    {
            //        resolver.Resolve<IAppPage>("galvo")
            //    },
            //    Reuse.Singleton);

            // 7、窗体构造时还拿不到容器，把语言和日志挂到静态入口，基类窗体和页面好用。
            UiServices.Language = container.Resolve<ILanguageService>();
            UiServices.Log = container.Resolve<IAppLog>();
        }

        /// <summary>
        /// 解析 Presenter，启动绑定，再把视图控件交给壳层嵌入。
        /// </summary>
        /// <typeparam name="TPresenter">该页的 Presenter 类型。</typeparam>
        /// <typeparam name="TView">该页的视图接口，必须同时是 WinForms 控件。</typeparam>
        /// <param name="container">当前容器。</param>
        /// <returns>可以放进内容区的根控件。</returns>
        private static Control CreatePage<TPresenter, TView>(IContainer container)
            where TPresenter : Presenter<TView>
            where TView : IView
        {
            // 1、解析 Presenter。容器会同时注入它依赖的视图和服务。
            var presenter = container.Resolve<TPresenter>();

            // 2、绑定事件、刷出初始状态。必须在控件交给壳层之前完成。
            presenter.Start();

            // 3、MVP 里的 View 在 WinForms 下必须是 Control，否则无法嵌入内容区。
            var control = presenter.View as Control;
            if (control == null)
            {
                throw new InvalidOperationException("页面视图必须是 WinForms 控件。");
            }

            return control;
        }

        /// <summary>
        /// 把「页面标识 + 标题键 + 如何创建视图」包成一个 <see cref="IAppPage"/>。
        /// 真正创建视图的动作延迟到 <see cref="CreateView"/>，避免注册阶段就 new 控件。
        /// </summary>
        private sealed class DelegateAppPage : IAppPage
        {
            // 真正创建视图的工厂。通常指向 CreatePage。
            private readonly Func<Control> _createView;

            /// <summary>
            /// 创建一页的描述信息。
            /// </summary>
            /// <param name="name">页面标识。导航选中时用这个名字匹配，不要本地化。</param>
            /// <param name="title">标题文案键。壳层显示前再用语言服务翻译。</param>
            /// <param name="createView">被调用时创建并返回页面根控件。</param>
            public DelegateAppPage(string name, string title, Func<Control> createView)
            {
                // 1、导航和切换内容时靠 Name 找回这一页。
                Name = name;

                // 2、Title 存的是 TextKey，不是已经翻译好的文字。
                Title = title;

                // 3、创建动作先存起来，等壳层真正要显示时再执行。
                _createView = createView;
            }

            /// <summary>
            /// 页面标识。与导航项上的 Name 一致。
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// 导航和标题栏用的文案键。
            /// </summary>
            public string Title { get; }

            /// <summary>
            /// 创建这一页的视图控件。壳层每次切换到该页时调用。
            /// </summary>
            public Control CreateView()
            {
                // 1、执行注册时传入的工厂，得到已经 Start 过的页面控件。
                return _createView();
            }
        }
    }
}
