using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ControlStyle
{
    /// <summary>公共提示窗的普通文字展示回归，不启动主应用、不显示业务确认。</summary>
    [TestClass]
    public class MessagePresentationTests
    {
        /// <summary>多行普通文案保持完整，支持只读滚动、选择及公共主题。</summary>
        [TestMethod]
        public void LongMessage_IsReadableAndSelectable()
        {
            RunSta(() =>
            {
                string message = string.Join("\r\n", new string[40]).Replace("\r\n", "普通阅读记录。\r\n") + "最后一行";
                using (var form = Create(message, false))
                {
                    var body = FindBody(form);
                    Assert.IsNotNull(body);
                    Assert.AreEqual(message, body.Text);
                    Assert.IsTrue(body.ReadOnly && body.Multiline && body.WordWrap);
                    Assert.AreEqual(ScrollBars.Vertical, body.ScrollBars);
                    Assert.AreEqual(FireflyTheme.ContentBack, body.BackColor);
                    Assert.AreEqual(FireflyTheme.Text, body.ForeColor);
                    Assert.IsTrue(string.IsNullOrEmpty(body.Name));
                    // 选择末尾内容，确认完整文字仍在同一个只读控件中。
                    Assert.AreNotEqual(IntPtr.Zero, body.Handle);
                    body.Select(message.Length - 4, 4);
                    Assert.AreEqual("最后一行", body.SelectedText);
                    Assert.IsNotNull(form.AcceptButton);
                    Assert.IsNull(form.CancelButton);
                }
            });
        }

        /// <summary>空正文与普通短文案不丢失，保留现有按钮属性。</summary>
        [TestMethod]
        public void EmptyMessage_PreservesExistingDialogProperties()
        {
            RunSta(() =>
            {
                using (var form = Create(null, true))
                {
                    var body = FindBody(form);
                    Assert.IsNotNull(body);
                    Assert.AreEqual(string.Empty, body.Text);
                    Assert.IsTrue(body.ReadOnly);
                    Assert.IsNotNull(form.AcceptButton);
                    Assert.IsNotNull(form.CancelButton);
                    Assert.AreEqual(DialogResult.OK, form.AcceptButton.DialogResult);
                    Assert.AreEqual(DialogResult.Cancel, form.CancelButton.DialogResult);
                }
            });
        }

        /// <summary>复用实际普通提示窗构造，不进入模态消息循环或模拟用户确认。</summary>
        private static FireflyMessageForm Create(string message, bool showCancel)
        {
            var constructor = typeof(FireflyMessageForm).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(string), typeof(string), typeof(bool) }, null);
            Assert.IsNotNull(constructor);
            return (FireflyMessageForm)constructor.Invoke(new object[] { "普通阅读提示", message, showCancel });
        }

        /// <summary>从实际控件树寻找只读多行正文，不依赖私有字段名称。</summary>
        private static TextBox FindBody(Control root)
        {
            var text = root as TextBox;
            if (text != null && text.Multiline && text.ReadOnly) return text;
            foreach (Control child in root.Controls)
            {
                var found = FindBody(child);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>在独立 STA 线程构建并释放普通 WinForms 控件，保留原始断言异常。</summary>
        private static void RunSta(Action action)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception ex) { failure = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(10)), "普通文案检查超时。");
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
