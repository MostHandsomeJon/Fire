using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Language
{
    /// <summary>
    /// 从程序目录的 Languages 文件夹读取界面文案。每种语言一个「代码.lang」文件，不在代码里登记语言。
    /// 增加越南语时，放入 vi-VN.lang 即可；需要指定顺序时再在 languages.txt 加一行。
    /// <see cref="Apply"/> 按控件 Name 替换 Text。状态、路径等动态文字不要占用这些 Name。
    /// </summary>
    public sealed class LanguageService : ILanguageService
    {
        #region 配置约定

        // 与可执行文件同级的目录。发布后直接改这里的文件，不用重新编译。
        private const string FolderName = "Languages";

        // 可选的切换顺序。没有这个文件时，按文件名排序。
        private const string OrderFileName = "languages.txt";

        // 语言包里的显示名，供标题栏按钮使用。
        private const string NameKey = "@name";

        // 标记启动语言。多份文件都标记时，以加载顺序中的第一份为准。
        private const string DefaultKey = "@default";

        #endregion

        #region 字段

        // 外层语言代码忽略大小写；内层 TextKey 保留现有区分大小写的匹配规则。
        private readonly Dictionary<string, Dictionary<string, string>> _packs =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        // 标题栏上的短名称。没有 @name 时用语言代码。
        private readonly Dictionary<string, string> _names =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // 切换顺序。与字典分开保存，因为字典不保证顺序。
        private readonly List<string> _order = new List<string>();

        // 缺词时回退到这一份。来自 @default，没有标记时用加载顺序的第一种。
        private string _default;

        // 当前语言代码。没有读到任何语言包时为空。
        private string _current = string.Empty;

        // 语言包目录。热加载时再读这一份。
        private readonly string _directory;

        #endregion

        /// <summary>
        /// 读取可执行文件旁边的 Languages 目录。
        /// </summary>
        public LanguageService()
            : this(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FolderName))
        {
        }

        /// <summary>
        /// 从指定目录读取语言包。目录不存在时不加载任何语言，界面保留设计器里的文字。
        /// </summary>
        /// <param name="directory">存放 .lang 和 languages.txt 的目录。</param>
        public LanguageService(string directory)
        {
            // 1、记住目录，热加载时还从这里读。
            _directory = directory;

            // 2、启动时先装入现有语言包。
            Load(directory);
        }

        #region 当前语言

        /// <summary>
        /// 切换语言或热加载成功后触发。
        /// SetLanguage 在目标语言无效或未变化时不触发。Reload 总会触发。
        /// 回调不一定在界面线程，窗体和页面要用 RunOnUi 再刷新文字。
        /// </summary>
        public event EventHandler LanguageChanged;

        /// <summary>
        /// 已加载的语言代码，顺序与 languages.txt 一致。文件里没写到的语言包排在后面。
        /// </summary>
        public IReadOnlyList<string> Languages
        {
            get
            {
                // 1、返回只读包装，调用方不能改掉切换顺序。
                return _order.AsReadOnly();
            }
        }

        /// <summary>
        /// 当前语言代码。初始是标记了 @default 的语言；没有标记时用第一种已加载语言。
        /// </summary>
        public string CurrentLanguage
        {
            get
            {
                // 1、直接返回当前代码。没有语言包时是空字符串。
                return _current;
            }
        }

        /// <summary>
        /// 标题栏上显示的名字，来自语言包的 @name。没有配置时返回语言代码。
        /// </summary>
        /// <param name="language">语言代码。</param>
        public string GetDisplayName(string language)
        {
            // 1、没有语言代码，按钮上也不显示文字。
            if (string.IsNullOrEmpty(language))
            {
                return string.Empty;
            }

            // 2、语言包写了 @name 就用这个短名称，例如「中文」「EN」。
            string name;
            if (_names.TryGetValue(language, out name) && !string.IsNullOrEmpty(name))
            {
                return name;
            }

            // 3、没写 @name 时，按钮上直接显示语言代码。
            return language;
        }

        /// <summary>
        /// 按加载顺序返回下一种语言。不足两种时返回 null。
        /// </summary>
        public string NextLanguage()
        {
            // 1、只有一种或一种都没有时，标题栏不提供切换。
            if (_order.Count < 2)
            {
                return null;
            }

            // 2、当前语言不在列表里时，从第一种开始。
            var index = IndexOf(_current);
            if (index < 0)
            {
                return _order[0];
            }

            // 3、取下一种。已经是最后一种时回到第一种。
            return _order[(index + 1) % _order.Count];
        }

        /// <summary>
        /// 切换到指定语言代码。代码必须已有 .lang 文件，大小写不限。
        /// 没有对应文案包，或传入空值时保持当前语言，不触发事件。
        /// </summary>
        /// <param name="language">目标语言代码。</param>
        public void SetLanguage(string language)
        {
            // 1、没有对应文案包，或和当前语言相同，则什么都不做。
            var next = FindCode(language);
            if (next == null || string.Equals(next, _current, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // 2、先记下新语言，再通知订阅者刷新界面。
            _current = next;

            // 3、通知订阅者刷新界面。
            RaiseLanguageChanged();
        }

        /// <summary>
        /// 重新读取 Languages 目录。可用来热加载刚改过的 .lang，或新放入的语言包。
        /// 当前语言仍在新列表里时保持不变；否则回退到默认语言。
        /// 加载完成后触发 LanguageChanged，界面会重新套用文字。
        /// </summary>
        public void Reload()
        {
            // 1、记下当前语言。重新装入后尽量切回同一种。
            var previous = _current;

            // 2、清空旧文案，再从目录重新读一遍。
            Clear();
            Load(_directory);

            // 3、旧语言还在就继续用；文件被删掉了才落到默认语言。
            var kept = FindCode(previous);
            if (kept != null)
            {
                _current = kept;
            }

            // 4、即使语言代码没变，文案内容也可能刚改过，所以总要通知界面刷新。
            RaiseLanguageChanged();
        }

        #endregion

        #region 取词与套用

        /// <summary>
        /// 按键取当前语言的文案。当前语言没有该键时回退到默认语言；仍没有则原样返回键名，便于发现漏译。
        /// 空键返回空字符串。
        /// </summary>
        /// <param name="key"><see cref="TextKey"/> 中的键。</param>
        /// <returns>已翻译的文字，或无法翻译时的键名。</returns>
        public string Get(string key)
        {
            // 1、空键没有文案。
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            // 2、当前语言有这个键就直接用。
            string value;
            if (TryGet(_current, key, out value))
            {
                return value;
            }

            // 3、当前语言没译完时，回退到默认语言，避免把键名显示到界面上。
            if (!string.IsNullOrEmpty(_default) && TryGet(_default, key, out value))
            {
                return value;
            }

            // 4、默认语言也没有，返回键名，方便发现漏译。
            return key;
        }

        /// <summary>
        /// 先取文案，再用 <see cref="string.Format(string, object[])"/> 填入参数。
        /// 文案里的占位符写成 {0}、{1}。没有参数时与 <see cref="Get"/> 相同。
        /// </summary>
        /// <param name="key"><see cref="TextKey"/> 中的键。</param>
        /// <param name="args">填入占位符的参数。</param>
        /// <returns>格式化后的文字。</returns>
        public string Format(string key, params object[] args)
        {
            // 1、先按当前语言取出带占位符的文案。
            var text = Get(key);

            // 2、没有参数时不做格式化，避免文案里的花括号被当成格式错误。
            if (args == null || args.Length == 0)
            {
                return text;
            }

            // 3、用参数替换 {0}、{1}。
            return string.Format(text, args);
        }

        /// <summary>
        /// 从根控件开始递归，把 Name 与文案键相同的控件 Text 换成当前语言。
        /// 没有对应键的控件保持原文字。
        /// </summary>
        /// <param name="root">要刷新的窗体、页面或任意父控件。为 null 时直接返回。</param>
        public void Apply(Control root)
        {
            // 1、没有根控件就不用遍历。
            if (root == null)
            {
                return;
            }

            // 2、先替换这一层自己的 Text。
            ApplyOne(root);

            // 3、再对每个子控件做同样的事，嵌套页面也会走到。
            foreach (Control child in root.Controls)
            {
                Apply(child);
            }
        }

        /// <summary>
        /// 只处理当前这一层。Name 为空，或当前语言和默认语言都没有这个键时，保持控件原有 Text。
        /// </summary>
        private void ApplyOne(Control control)
        {
            // 1、没有 Name 的控件不参与语言替换，动态状态文字因此不会被盖掉。
            if (string.IsNullOrEmpty(control.Name))
            {
                return;
            }

            // 2、当前语言和默认语言都没有这个键时，保持控件原来的文字。
            string value;
            if (!TryGet(_current, control.Name, out value)
                && (string.IsNullOrEmpty(_default) || !TryGet(_default, control.Name, out value)))
            {
                return;
            }

            // 3、找到文案后写回 Text。
            control.Text = value;
        }

        /// <summary>
        /// 在指定语言包里查找一个键。语言或键不存在时返回 false。
        /// </summary>
        private bool TryGet(string language, string key, out string value)
        {
            // 1、先假定没找到。
            value = null;

            // 2、语言代码为空，或这种语言没有文案包，都视为没有。
            if (string.IsNullOrEmpty(language))
            {
                return false;
            }

            Dictionary<string, string> pack;
            if (!_packs.TryGetValue(language, out pack))
            {
                return false;
            }

            // 3、在这一份文案包里查键。
            return pack.TryGetValue(key, out value);
        }

        #endregion

        #region 加载配置

        /// <summary>
        /// 读取目录中的全部 .lang。languages.txt 决定顺序，其余文件按文件名接在后面。
        /// </summary>
        private void Load(string directory)
        {
            // 1、目录没传或不存在时不加载，界面保留设计器里的文字。
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                return;
            }

            // 2、按切换顺序逐个读入语言包。
            var files = IndexPackFiles(directory);
            foreach (var code in OrderCodes(directory, files))
            {
                LoadPack(code, files[code]);
            }

            // 3、没有任何一份写 @default 时，用顺序中的第一种作为默认语言。
            if (_default == null && _order.Count > 0)
            {
                _default = _order[0];
            }

            // 4、启动语言就是默认语言。一份都没读到则为空。
            if (_default == null)
            {
                _current = string.Empty;
            }
            else
            {
                _current = _default;
            }
        }

        /// <summary>
        /// 清空已加载的语言包，准备热加载。
        /// </summary>
        private void Clear()
        {
            // 1、去掉全部文案、显示名和切换顺序。
            _packs.Clear();
            _names.Clear();
            _order.Clear();

            // 2、默认语言和当前语言也清掉，随后由 Load 重新设定。
            _default = null;
            _current = string.Empty;
        }

        /// <summary>
        /// 触发语言变更。先拷贝委托再调用，避免触发过程中有人退订导致空引用。
        /// </summary>
        private void RaiseLanguageChanged()
        {
            // 1、先拷贝委托，再在拷贝上调用。
            var handler = LanguageChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 文件名（不含扩展名）就是语言代码。同名文件只保留一份。
        /// </summary>
        private static Dictionary<string, string> IndexPackFiles(string directory)
        {
            // 1、收集目录下全部 .lang，键是语言代码，值是文件路径。
            var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in Directory.GetFiles(directory, "*.lang"))
            {
                // 2、文件名去掉扩展名就是语言代码。空名或大小写重复的跳过。
                var code = Path.GetFileNameWithoutExtension(path);
                if (string.IsNullOrEmpty(code) || files.ContainsKey(code))
                {
                    continue;
                }

                // 3、记下这一份，后面按代码取路径。
                files.Add(code, path);
            }

            return files;
        }

        /// <summary>
        /// 先按 languages.txt，再把清单里没有的语言包按文件名排序补上。
        /// </summary>
        private static List<string> OrderCodes(string directory, Dictionary<string, string> files)
        {
            // 1、先按 languages.txt 的行序收录已经存在的语言包。
            var ordered = new List<string>();
            var listPath = Path.Combine(directory, OrderFileName);
            if (File.Exists(listPath))
            {
                var lines = ReadLines(listPath);
                if (lines != null)
                {
                    foreach (var raw in lines)
                    {
                        // 2、空行和 # 注释不参与排序。
                        var code = raw.Trim();
                        if (code.Length == 0 || code[0] == '#')
                        {
                            continue;
                        }

                        // 3、没有对应 .lang，或这一行已经出现过，就跳过。
                        if (!files.ContainsKey(code) || FindInList(ordered, code) != null)
                        {
                            continue;
                        }

                        // 4、用文件名里的大小写作为正式代码。
                        ordered.Add(Canonical(files, code));
                    }
                }
            }

            // 5、清单没写到的语言包按文件名接在后面，这样只丢进一个新文件也会出现在切换列表里。
            var remaining = new List<string>(files.Keys);
            remaining.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (var code in remaining)
            {
                if (FindInList(ordered, code) == null)
                {
                    ordered.Add(code);
                }
            }

            return ordered;
        }

        /// <summary>
        /// 解析一个语言包。@name 和 @default 是配置项，不会进入文案字典。
        /// 读不到文件时跳过这一份，避免一种语言损坏导致整个程序起不来。
        /// </summary>
        private void LoadPack(string code, string path)
        {
            // 1、文件读不到就跳过这一份语言，不影响其它语言包。
            var lines = ReadLines(path);
            if (lines == null)
            {
                return;
            }

            // 2、显示名默认用语言代码，是否默认语言先按否处理。
            var texts = new Dictionary<string, string>();
            var name = code;
            var isDefault = false;
            foreach (var raw in lines)
            {
                // 3、空行和 # 注释跳过。
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                // 4、没有等号的行不是文案，跳过。等号只切第一次，值里可以再包含等号。
                var split = line.IndexOf('=');
                if (split <= 0)
                {
                    continue;
                }

                var key = line.Substring(0, split).Trim();
                var value = line.Substring(split + 1).Trim();

                // 5、@name 只更新按钮上的短名称，不进入文案字典。
                if (key == NameKey)
                {
                    if (value.Length > 0)
                    {
                        name = value;
                    }

                    continue;
                }

                // 6、@default 只标记启动语言，不进入文案字典。
                if (key == DefaultKey)
                {
                    isDefault = IsTrue(value);
                    continue;
                }

                // 7、其余行才是界面文案，键与 TextKey 对应。
                texts[key] = value;
            }

            // 8、登记文案和显示名。多份都写了 @default 时，只保留先加载的那一份。
            _packs[code] = texts;
            _names[code] = name;
            _order.Add(code);
            if (isDefault && _default == null)
            {
                _default = code;
            }
        }

        /// <summary>
        /// 按 UTF-8 读取。失败时返回 null，调用方跳过该文件。
        /// </summary>
        private static string[] ReadLines(string path)
        {
            try
            {
                // 1、语言包约定为 UTF-8，中文和越南语都能读到。
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (IOException)
            {
                // 2、文件被占用或路径失效时跳过，不让一种语言阻止程序启动。
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                // 3、没有读取权限时同样跳过。
                return null;
            }
        }

        /// <summary>
        /// 把传入的语言代码换成已加载列表里的正式写法。没有对应语言包时返回 null。
        /// </summary>
        private string FindCode(string language)
        {
            // 1、空代码不可能对应某个语言包。
            if (string.IsNullOrEmpty(language))
            {
                return null;
            }

            // 2、在已加载顺序里忽略大小写查找，返回文件名上的正式代码。
            return FindInList(_order, language);
        }

        /// <summary>
        /// 返回语言在切换顺序中的位置。不在列表里时返回 -1。
        /// </summary>
        private int IndexOf(string language)
        {
            // 1、按加载顺序逐个比对，大小写不同也算同一种语言。
            for (var i = 0; i < _order.Count; i++)
            {
                if (string.Equals(_order[i], language, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            // 2、列表里没有这种语言。
            return -1;
        }

        /// <summary>
        /// 在代码列表中忽略大小写查找。找到时返回列表里的正式代码，否则返回 null。
        /// </summary>
        private static string FindInList(List<string> codes, string language)
        {
            // 1、逐个比对。命中后返回列表中的原字符串，而不是调用方传入的写法。
            foreach (var code in codes)
            {
                if (string.Equals(code, language, StringComparison.OrdinalIgnoreCase))
                {
                    return code;
                }
            }

            // 2、没有命中。
            return null;
        }

        /// <summary>
        /// 用文件名里的大小写作为正式代码，避免清单写成 vi-vn、文件名叫 vi-VN 时出现两份。
        /// </summary>
        private static string Canonical(Dictionary<string, string> files, string language)
        {
            // 1、在已扫描的文件名里找同一种语言，返回文件名上的大小写。
            foreach (var code in files.Keys)
            {
                if (string.Equals(code, language, StringComparison.OrdinalIgnoreCase))
                {
                    return code;
                }
            }

            // 2、文件索引里也没有时，保留传入的写法。
            return language;
        }

        /// <summary>
        /// @default 的值是否表示“这是启动语言”。接受 true 和 1，忽略大小写。
        /// </summary>
        private static bool IsTrue(string value)
        {
            // 1、true、TRUE 都算启动语言。
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // 2、写成 1 同样算启动语言。
            if (value == "1")
            {
                return true;
            }

            // 3、其它值，包括 false 和空字符串，都不算。
            return false;
        }

        #endregion
    }
}
