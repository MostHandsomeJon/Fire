using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using FireflyLite.Application.UI.Language;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ControlStyle
{
    /// <summary>
    /// 公共语言服务的普通文案回归。只使用临时合成语言包和普通标签，
    /// 不读取真实业务文案，不创建主窗口，不调用其他业务模块。
    /// </summary>
    [TestClass]
    public class LanguageServiceTests
    {
        /// <summary>检查清单顺序、重复代码、未登记语言及默认语言选择。</summary>
        [TestMethod]
        public void OrderAndDefault_UseCanonicalLanguageCodes()
        {
            WithDirectory(directory =>
            {
                Write(directory, "zh-CN.lang", "@name=中文\n@default=true\nTitle=阅读");
                Write(directory, "en-US.lang", "@name=English\nTitle=Read");
                Write(directory, "vi-VN.lang", "@name=Tiếng Việt\nTitle=Đọc");
                Write(directory, "languages.txt", "# order\nVI-vn\nmissing\nen-US\nvi-VN");
                var service = new LanguageService(directory);
                CollectionAssert.AreEqual(new[] { "vi-VN", "en-US", "zh-CN" },
                    new List<string>(service.Languages));
                Assert.AreEqual("zh-CN", service.CurrentLanguage);
                Assert.AreEqual("Tiếng Việt", service.GetDisplayName("VI-VN"));
                Assert.AreEqual("vi-VN", service.NextLanguage());
                Assert.AreEqual("missing", service.GetDisplayName("missing"));
            });
        }

        /// <summary>验证缺词回退、大小写契约、格式化与值内等号。</summary>
        [TestMethod]
        public void LookupAndFormat_PreserveOrdinaryTextContract()
        {
            WithDirectory(directory =>
            {
                Write(directory, "zh-CN.lang", "@default=1\nTitle=阅读\nCount=共 {0} 页\nEquation=a=b\nEmpty=");
                Write(directory, "en-US.lang", "Title=Read");
                var service = new LanguageService(directory);
                service.SetLanguage("EN-us");
                Assert.AreEqual("en-US", service.CurrentLanguage);
                Assert.AreEqual("Read", service.Get("Title"));
                Assert.AreEqual("共 3 页", service.Format("Count", 3));
                Assert.AreEqual("共 {0} 页", service.Format("Count"));
                Assert.AreEqual("a=b", service.Get("Equation"));
                Assert.AreEqual(string.Empty, service.Get("Empty"));
                Assert.AreEqual("title", service.Get("title"));
                Assert.AreEqual("Unknown", service.Get("Unknown"));
                Assert.AreEqual(string.Empty, service.Get(null));
            });
        }

        /// <summary>热加载保留仍存在的语言，删除当前语言后按默认语言回退。</summary>
        [TestMethod]
        public void Reload_UpdatesTextAndNotifiesExactlyOnce()
        {
            WithDirectory(directory =>
            {
                Write(directory, "zh-CN.lang", "@default=true\nTitle=阅读");
                Write(directory, "en-US.lang", "Title=Read");
                var service = new LanguageService(directory);
                int changes = 0;
                service.LanguageChanged += (sender, args) =>
                {
                    Assert.AreSame(service, sender);
                    changes++;
                };
                service.SetLanguage("EN-us");
                service.SetLanguage("en-US");
                service.SetLanguage("unknown");
                Assert.AreEqual(1, changes);
                Write(directory, "en-US.lang", "Title=Browse");
                service.Reload();
                Assert.AreEqual(2, changes);
                Assert.AreEqual("en-US", service.CurrentLanguage);
                Assert.AreEqual("Browse", service.Get("Title"));
                File.Delete(Path.Combine(directory, "en-US.lang"));
                service.Reload();
                Assert.AreEqual(3, changes);
                Assert.AreEqual("zh-CN", service.CurrentLanguage);
                Assert.AreEqual("阅读", service.Get("Title"));
                Assert.IsNull(service.NextLanguage());
            });
        }

        /// <summary>验证普通嵌套标签更新，未登记的文本及无名称控件保持不变。</summary>
        [TestMethod]
        public void Apply_UpdatesOnlyRegisteredOrdinaryLabels()
        {
            WithDirectory(directory =>
            {
                Write(directory, "en-US.lang", "@default=true\nRoot=Reading\nTitle=Read");
                var service = new LanguageService(directory);
                RunSta(() =>
                {
                    using (var root = new Panel { Name = "Root", Text = "原文" })
                    {
                        var nested = new Panel();
                        var title = new Label { Name = "Title", Text = "原标题" };
                        var dynamic = new Label { Text = "保留动态文字" };
                        var unknown = new Label { Name = "Unregistered", Text = "保留未登记文字" };
                        nested.Controls.AddRange(new Control[] { title, dynamic, unknown });
                        root.Controls.Add(nested);
                        service.Apply(root);
                        Assert.AreEqual("Reading", root.Text);
                        Assert.AreEqual("Read", title.Text);
                        Assert.AreEqual("保留动态文字", dynamic.Text);
                        Assert.AreEqual("保留未登记文字", unknown.Text);
                        service.Apply(null);
                    }
                });
            });
        }

        /// <summary>语言目录不存在时保留空语言状态和普通键名。</summary>
        [TestMethod]
        public void MissingDirectory_LeavesEmptyLanguageState()
        {
            WithDirectory(directory =>
            {
                var service = new LanguageService(Path.Combine(directory, "not-created"));
                Assert.AreEqual(0, service.Languages.Count);
                Assert.AreEqual(string.Empty, service.CurrentLanguage);
                Assert.AreEqual("Title", service.Get("Title"));
                Assert.IsNull(service.NextLanguage());
                int changes = 0;
                service.LanguageChanged += (sender, args) => changes++;
                service.SetLanguage("en-US");
                Assert.AreEqual(0, changes);
                service.Reload();
                Assert.AreEqual(1, changes);
                Assert.AreEqual(0, service.Languages.Count);
            });
        }

        /// <summary>每项检查使用独立临时目录，结束后清理本次生成的普通语言包。</summary>
        private static void WithDirectory(Action<string> action)
        {
            string directory = Path.Combine(Path.GetTempPath(), "firefly-language-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try { action(directory); }
            finally { Directory.Delete(directory, true); }
        }

        /// <summary>生成 UTF-8 普通文案，不访问正式应用语言目录。</summary>
        private static void Write(string directory, string file, string text)
        {
            File.WriteAllText(Path.Combine(directory, file), text, new UTF8Encoding(false));
        }

        /// <summary>在独立 STA 线程创建普通 WinForms 控件并保留断言异常。</summary>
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
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(10)), "普通控件检查超时。");
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
