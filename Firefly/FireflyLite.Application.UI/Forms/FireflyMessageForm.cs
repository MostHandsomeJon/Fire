using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Language;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Forms
{
    /// <summary>
    /// 无边框提示窗。信息、警告、错误和确认都走这里。
    /// 继承 <see cref="FireflyForm"/>，关掉语言和最大最小化按钮，不写窗口生命周期日志。
    /// </summary>
    public class FireflyMessageForm : FireflyForm
    {
        #region 字段

        /// <summary>可滚动、可选择复制的只读提示正文，不参与语言键替换。</summary>
        private readonly TextBox _messageText;

        // 确定按钮。所有对话框都有。
        private readonly Button _acceptButton;

        // 取消按钮。只有确认框才创建。
        private readonly Button _cancelButton;

        #endregion

        #region 构造

        /// <summary>
        /// 按标题、正文和是否显示取消按钮搭好对话框。
        /// </summary>
        /// <param name="title">已经翻译好的窗口标题。</param>
        /// <param name="message">已经翻译好的提示正文。</param>
        /// <param name="showCancel">为 true 时显示取消按钮，用于确认框。</param>
        private FireflyMessageForm(string title, string message, bool showCancel)
        {
            // 1、对话框不需要语言切换、缩放和任务栏图标，也不记打开关闭日志。
            //    层级外框与淡入由 FireflyForm（Modal / UseLayeredFrame）统一处理。
            ShowLanguageButton = false;
            ShowMinimizeButton = false;
            ShowMaximizeButton = false;
            UseLayeredFrame = true;
            AllowResize = false;
            LogLifecycle = false;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;

            // 2、标题和尺寸。无边框由基类处理。
            Text = title ?? string.Empty;
            ClientSize = new Size(440, 180);
            MinimumSize = new Size(360, 160);
            FormBorderStyle = FormBorderStyle.None;

            // 3、正文保留原有边距及完整文字。长内容通过滚动阅读，不再依赖固定高度标签。
            //    原生只读文本框支持键盘选择和复制；不设置 Name，避免语言刷新覆盖动态正文。
            var messageHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                BackColor = FireflyTheme.ContentBack
            };
            _messageText = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                Font = FireflyTheme.UiFont,
                BackColor = FireflyTheme.ContentBack,
                ForeColor = FireflyTheme.Text,
                Text = message ?? string.Empty
            };
            _messageText.SelectionStart = 0;
            _messageText.SelectionLength = 0;
            messageHost.Controls.Add(_messageText);

            // 4、底部按钮行。从右往左排，确定在最右边。
            var buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Bottom;
            buttons.Height = 48;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Padding = new Padding(8);
            buttons.BackColor = FireflyTheme.ContentBack;

            // 5、确定按钮始终存在，并作为窗体的默认接受按钮。
            _acceptButton = CreateButton(TextKey.Ok, DialogResult.OK);
            buttons.Controls.Add(_acceptButton);
            AcceptButton = _acceptButton;

            // 6、确认框才加取消按钮，并挂到窗体的取消键上。
            if (showCancel)
            {
                _cancelButton = CreateButton(TextKey.Cancel, DialogResult.Cancel);
                buttons.Controls.Add(_cancelButton);
                CancelButton = _cancelButton;
            }

            // 7、先放正文再放按钮区。后加入的停靠控件先占位，按钮才能留在底部。
            ContentHost.Controls.Add(messageHost);
            ContentHost.Controls.Add(buttons);
        }

        #endregion

        #region 对外入口

        /// <summary>
        /// 弹出信息提示。只有确定按钮。
        /// </summary>
        /// <param name="owner">父窗口。可为 null。</param>
        /// <param name="message">提示正文。</param>
        public static void ShowInfo(IWin32Window owner, string message)
        {
            // 1、标题键用提示，日志记成信息。
            Show(owner, TextKey.Info, message, false, "信息");
        }

        /// <summary>
        /// 弹出警告提示。只有确定按钮。
        /// </summary>
        /// <param name="owner">父窗口。可为 null。</param>
        /// <param name="message">警告正文。</param>
        public static void ShowWarning(IWin32Window owner, string message)
        {
            // 1、标题键用警告，日志记成警告。
            Show(owner, TextKey.Warning, message, false, "警告");
        }

        /// <summary>
        /// 弹出错误提示。只有确定按钮。
        /// </summary>
        /// <param name="owner">父窗口。可为 null。</param>
        /// <param name="message">错误正文。</param>
        public static void ShowError(IWin32Window owner, string message)
        {
            // 1、标题键用错误，日志记成错误。
            Show(owner, TextKey.Error, message, false, "错误");
        }

        /// <summary>
        /// 弹出确认框。有确定和取消。返回是否点了确定。
        /// </summary>
        /// <param name="owner">父窗口。可为 null。</param>
        /// <param name="message">确认正文。</param>
        /// <returns>用户点确定时为 true，否则为 false。</returns>
        public static bool Confirm(IWin32Window owner, string message)
        {
            // 1、带取消按钮。只有 DialogResult.OK 才算确认。
            return Show(owner, TextKey.Confirm, message, true, "确认") == DialogResult.OK;
        }

        #endregion

        #region 内部逻辑

        /// <summary>
        /// 翻译标题、写日志，再模态显示对话框。
        /// </summary>
        /// <param name="owner">父窗口。可为 null。</param>
        /// <param name="titleKey">标题的文案键。</param>
        /// <param name="message">已经准备好的正文，不再翻译。</param>
        /// <param name="showCancel">是否显示取消按钮。</param>
        /// <param name="logLevel">日志级别标记：信息、警告、错误、确认。</param>
        /// <returns>用户关闭对话框时的结果。</returns>
        private static DialogResult Show(IWin32Window owner, string titleKey, string message, bool showCancel, string logLevel)
        {
            // 1、标题按当前语言取词。语言服务尚未就绪时先显示键名。
            var language = UiServices.Language;
            var title = language == null ? titleKey : language.Get(titleKey);

            // 2、弹出前先记一条日志，方便事后对照用户看到的提示。
            var log = UiServices.Log;
            if (log != null)
            {
                if (logLevel == "错误")
                {
                    log.Error("Dialog", message);
                }
                else if (logLevel == "警告")
                {
                    log.Warn("Dialog", message);
                }
                else
                {
                    log.Info("Dialog", message);
                }
            }

            // 3、模态显示。有父窗口时居中到父窗口，否则居中到屏幕。
            using (var dialog = new FireflyMessageForm(title, message, showCancel))
            {
                if (owner == null)
                {
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                }
                else
                {
                    dialog.StartPosition = FormStartPosition.CenterParent;
                }

                return dialog.ShowDialog(owner);
            }
        }

        /// <summary>
        /// 按文案键创建对话框按钮。确定用主按钮，取消用次要按钮。
        /// </summary>
        /// <param name="key"><see cref="TextKey"/> 中的键。</param>
        /// <param name="result">点击后返回的对话框结果。</param>
        private static Button CreateButton(string key, DialogResult result)
        {
            // 1、按语言取按钮文字。语言服务尚未就绪时先显示键名。
            var language = UiServices.Language;
            var text = language == null ? key : language.Get(key);

            // 2、确定用主按钮样式，取消用次要按钮样式。
            Button button;
            if (result == DialogResult.OK)
            {
                button = new PrimaryButton();
            }
            else
            {
                button = new SecondaryButton();
            }

            button.Text = text;

            // 3、Name 设成文案键，切换语言时按钮文字会跟着换。
            //    DialogResult 让 ShowDialog 在点击后自动关闭并返回结果。
            button.Name = key;
            button.DialogResult = result;
            button.Margin = new Padding(8, 4, 0, 0);
            return button;
        }

        #endregion
    }
}
