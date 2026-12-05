using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Logging;

namespace FireflyLite.Application.UI
{
    /// <summary>
    /// 窗体在构造时还没有注入容器，语言和日志从这里读取。
    /// 组合根在注册完成后赋值。设计器预览时可能仍是 null，调用前要判断。
    /// </summary>
    public static class UiServices
    {
        /// <summary>
        /// 当前界面语言服务。组合根赋值。启动前或设计器里可能为 null。
        /// </summary>
        public static ILanguageService Language { get; set; }

        /// <summary>
        /// 当前界面日志。组合根赋值。启动前或设计器里可能为 null。
        /// </summary>
        public static IAppLog Log { get; set; }
    }
}
