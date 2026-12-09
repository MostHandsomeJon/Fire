using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ControlStyle
{
    /// <summary>正式公共普通文字控件的主题、辅助访问和事件回归。</summary>
    [TestClass]
    public class CommonTextPresentationTests
    {
        #region 普通文字显示检查

        /// <summary>搜索标题保留字面字符和默认辅助访问名称，不影响查询值及事件。</summary>
        [TestMethod]
        public void SearchCaption_PreservesLiteralTextAndQuery()
        {
            RunSta(() =>
            {
                using (var box = new SearchBox())
                {
                    // 1、使用正式控件树检查，不修改控件内部字段。
                    var caption = Find<MutedLabel>(box);
                    var input = Find<InputTextBox>(box);
                    Assert.AreEqual("搜索", input.AccessibleName);
                    Assert.AreEqual(FireflyTheme.MutedText, caption.ForeColor);
                    Assert.AreEqual(FireflyTheme.UiFont, caption.Font);
                    Assert.IsFalse(caption.UseMnemonic);

                    // 2、修改标题不会触发查询事件，也不会清空实际搜索值。
                    int changes = 0;
                    box.QueryChanged += (sender, args) => changes++;
                    box.Query = "普通文字";
                    Assert.AreEqual(1, changes);
                    box.Caption = "A & B";
                    Assert.AreEqual("A & B", caption.Text);
                    Assert.AreEqual("A & B", input.AccessibleName);
                    box.Caption = "  ";
                    Assert.AreEqual("  ", caption.Text);
                    Assert.AreEqual("搜索", input.AccessibleName);
                    box.Caption = null;
                    Assert.AreEqual(string.Empty, caption.Text);
                    Assert.AreEqual("搜索", input.AccessibleName);
                    Assert.AreEqual("普通文字", box.Query);
                    Assert.AreEqual(1, changes);
                }
            });
        }

        /// <summary>空状态复用公共主题标签，保留固定布局、完整辅助说明及字面文字。</summary>
        [TestMethod]
        public void EmptyState_UsesSharedLabelsAndPreservesDescription()
        {
            RunSta(() =>
            {
                using (var panel = new EmptyStateControl())
                {
                    // 1、复用的次要标签继承正文标签，按控件名称区分实际两个显示区域。
                    var heading = Find<BodyLabel>(panel, "_heading");
                    var detail = Find<MutedLabel>(panel, "_detail");
                    Assert.AreEqual(typeof(BodyLabel), heading.GetType());
                    Assert.AreEqual(FireflyTheme.Text, heading.ForeColor);
                    Assert.AreEqual(FireflyTheme.MutedText, detail.ForeColor);
                    Assert.AreEqual(FireflyTheme.UiFont, heading.Font);
                    Assert.AreEqual(FireflyTheme.UiFont, detail.Font);
                    Assert.IsFalse(heading.AutoSize || detail.AutoSize);
                    Assert.IsTrue(heading.AutoEllipsis && detail.AutoEllipsis);
                    Assert.IsFalse(heading.UseMnemonic || detail.UseMnemonic);

                    // 2、即使窄尺寸使视觉文字省略，完整文字仍由辅助访问属性提供。
                    panel.Width = 150;
                    panel.SetMessage("A & B", "第一行\r\n第二行");
                    Assert.AreEqual("A & B", heading.Text);
                    Assert.AreEqual("第一行\r\n第二行", detail.Text);
                    Assert.AreEqual(heading.Text, panel.AccessibleName);
                    Assert.AreEqual(detail.Text, panel.AccessibleDescription);
                    panel.SetMessage(null, null);
                    Assert.AreEqual(string.Empty, heading.Text);
                    Assert.AreEqual(string.Empty, detail.Text);
                }
            });
        }

        #endregion

        #region 检查辅助

        /// <summary>从真实控件树递归寻找指定类型和可选名称。</summary>
        /// <typeparam name="T">控件类型。</typeparam>
        /// <param name="root">当前控件树根。</param>
        /// <param name="name">可选控件名称。</param>
        /// <returns>匹配控件。</returns>
        private static T Find<T>(Control root, string name = null) where T : Control
        {
            var found = FindOrNull<T>(root, name);
            Assert.IsNotNull(found, "Missing ordinary text control: " + typeof(T).Name);
            return found;
        }

        /// <summary>递归检查子控件，缺失时返回空。</summary>
        /// <typeparam name="T">控件类型。</typeparam>
        /// <param name="root">当前控件。</param>
        /// <param name="name">可选名称。</param>
        /// <returns>匹配控件或 null。</returns>
        private static T FindOrNull<T>(Control root, string name) where T : Control
        {
            if (root is T typed && (name == null || root.Name == name)) return typed;
            foreach (Control child in root.Controls)
            {
                var result = FindOrNull<T>(child, name);
                if (result != null) return result;
            }
            return null;
        }

        /// <summary>在 STA 线程创建及释放 WinForms 控件，保留测试异常。</summary>
        /// <param name="action">普通文字控件检查。</param>
        private static void RunSta(Action action)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception error) { failure = error; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(10)), "普通文字控件检查超时。");
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }

        #endregion
    }
}
