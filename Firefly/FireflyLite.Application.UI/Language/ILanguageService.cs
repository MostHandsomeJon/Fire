using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Language
{
    /// <summary>
    /// 界面语言。文案放在程序目录的 Languages 文件夹里，一种语言一个文件。
    /// 默认语言由文件中的 @default 决定，不在代码里写死语言种类。
    /// 运行中改了 .lang 后可调用 <see cref="Reload"/> 热加载，不必重启程序。
    /// </summary>
    public interface ILanguageService
    {
        /// <summary>
        /// 已加载的语言代码，顺序与 Languages\languages.txt 一致。
        /// </summary>
        IReadOnlyList<string> Languages { get; }

        /// <summary>
        /// 当前语言代码。初始为配置里标记 @default 的语言。
        /// </summary>
        string CurrentLanguage { get; }

        /// <summary>
        /// 标题栏上显示的名字。来自语言包里的 @name，没有配置时返回语言代码。
        /// </summary>
        /// <param name="language">语言代码。</param>
        string GetDisplayName(string language);

        /// <summary>
        /// 按已加载顺序返回下一种语言。不足两种时返回 null。
        /// </summary>
        string NextLanguage();

        /// <summary>
        /// 切换语言或热加载成功后触发。
        /// 仅调用 SetLanguage 且语言未变时不触发。Reload 总会触发，方便刷新刚改过的文案。
        /// 窗体和页面订阅后重新套用文字；回调不一定在界面线程。
        /// </summary>
        event EventHandler LanguageChanged;

        /// <summary>
        /// 切换到指定语言代码。该代码必须已有文案包，大小写不限。
        /// 没有对应文案包，或传入空值时保持当前语言。
        /// 与当前语言相同时不做任何事。
        /// </summary>
        /// <param name="language">目标语言代码。</param>
        void SetLanguage(string language);

        /// <summary>
        /// 重新读取 Languages 目录。可用来热加载刚改过的 .lang，或新放入的语言包。
        /// 当前语言仍在新列表里时保持不变；否则回退到默认语言。
        /// 加载完成后触发 <see cref="LanguageChanged"/>，界面会重新套用文字。
        /// </summary>
        void Reload();

        /// <summary>
        /// 按键取当前语言的文案。当前语言没有该键时回退到默认语言；仍没有则原样返回键名。
        /// 空键返回空字符串。
        /// </summary>
        /// <param name="key"><see cref="TextKey"/> 中的键。</param>
        /// <returns>已翻译的文字，或无法翻译时的键名。</returns>
        string Get(string key);

        /// <summary>
        /// 先取文案，再用 <see cref="string.Format(string, object[])"/> 填入参数。
        /// 文案里的占位符写成 {0}、{1}。没有参数时与 <see cref="Get"/> 相同。
        /// </summary>
        /// <param name="key"><see cref="TextKey"/> 中的键。</param>
        /// <param name="args">填入占位符的参数。</param>
        /// <returns>格式化后的文字。</returns>
        string Format(string key, params object[] args);

        /// <summary>
        /// 从根控件开始递归，把 Name 与文案键相同的控件 Text 换成当前语言。
        /// 没有对应键的控件保持原文字。状态、路径等动态文字不要占用这些 Name。
        /// </summary>
        /// <param name="root">要刷新的窗体、页面或任意父控件。为 null 时直接返回。</param>
        void Apply(Control root);
    }
}
