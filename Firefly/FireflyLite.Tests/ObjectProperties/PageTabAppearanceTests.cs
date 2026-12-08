using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>真实公共页签的主题、状态和原生选择契约；不启动正式应用。</summary>
    [TestClass]
    public sealed class PageTabAppearanceTests
    {
        /// <summary>动态加入系统默认页时去除默认白底，明确指定的业务背景不改变。</summary>
        [TestMethod]
        public void Tabs_DefaultPagesUseThemeAndCustomColorIsPreserved()
        {
            using (var tabs = new PageTabControl())
            {
                var ordinary = new TabPage("默认") { BackColor = SystemColors.Control };
                var custom = new TabPage("自定义") { BackColor = Color.DarkSlateGray };
                tabs.TabPages.Add(ordinary);
                tabs.TabPages.Add(custom);
                Assert.AreEqual(FireflyTheme.ContentBack, ordinary.BackColor);
                Assert.IsFalse(ordinary.UseVisualStyleBackColor);
                Assert.AreEqual(Color.DarkSlateGray, custom.BackColor);
            }
        }

        /// <summary>空页签外壳覆盖原生白底，验证实际绘制像素而非模拟控件。</summary>
        [TestMethod]
        public void Tabs_EmptyChromePaintsDarkBackground()
        {
            using (var tabs = new TabProbe { Size = new Size(240, 100) })
            using (var bitmap = new Bitmap(240, 100))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                tabs.RenderChrome(graphics);
                Assert.AreEqual(FireflyTheme.ContentBack.ToArgb(), bitmap.GetPixel(120, 50).ToArgb());
            }
        }

        /// <summary>选择仍由原生页签负责，禁用外观不会改变选中身份。</summary>
        [TestMethod]
        public void Tabs_NativeSelectionAndDisabledPalette()
        {
            using (var tabs = new TabProbe())
            {
                var first = new TabPage("第一项");
                var second = new TabPage("第二项");
                tabs.TabPages.Add(first);
                tabs.TabPages.Add(second);
                // 创建真实原生句柄后再订阅选择事件，避免无句柄状态只保存索引。
                IntPtr handle = tabs.Handle;
                Assert.AreNotEqual(IntPtr.Zero, handle);
                tabs.SelectedIndex = 0;
                int changes = 0;
                tabs.SelectedIndexChanged += (sender, args) => changes++;
                tabs.SelectedIndex = 1;
                Assert.AreSame(second, tabs.SelectedTab);
                Assert.AreEqual(1, changes);
                Assert.AreEqual(FireflyTheme.TabSelectedBack, tabs.BackgroundFor(1));
                Assert.AreEqual(FireflyTheme.ContentBack, tabs.BackgroundFor(0));
                tabs.Enabled = false;
                Assert.AreEqual(FireflyTheme.TabDisabledBack, tabs.BackgroundFor(1));
                Assert.AreSame(second, tabs.SelectedTab);
            }
        }

        /// <summary>Designer 保留原生页面集合；主题默认页开关可在属性窗口修改。</summary>
        [TestMethod]
        public void Tabs_DesignerContractAndOptOut()
        {
            using (var tabs = new PageTabControl())
            {
                Assert.IsInstanceOfType(tabs, typeof(TabControl));
                var property = TypeDescriptor.GetProperties(tabs)["ThemeDefaultPages"];
                Assert.IsNotNull(property);
                Assert.IsTrue(property.IsBrowsable);
                property.SetValue(tabs, false);
                var page = new TabPage("保留系统背景") { BackColor = SystemColors.Control };
                tabs.TabPages.Add(page);
                Assert.AreEqual(SystemColors.Control, page.BackColor);
                property.ResetValue(tabs);
                Assert.IsTrue(tabs.ThemeDefaultPages);
                Assert.AreEqual(FireflyTheme.ContentBack, page.BackColor);
            }
        }

        /// <summary>普通双页签补绘完整原生头矩形，清除系统亮边并保留页面内容。</summary>
        [TestMethod]
        public void Tabs_FullHeaderPaintKeepsPageContent()
        {
            using (var tabs = new TabProbe { Size = new Size(340, 150) })
            using (var bitmap = new Bitmap(340, 150))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                tabs.TabPages.Add(new TabPage("工程信息"));
                tabs.TabPages.Add(new TabPage("工件信息"));
                var handle = tabs.Handle;
                tabs.SelectedIndex = 0;
                // 1、模拟原生亮色底，执行真实公共补绘入口。
                graphics.Clear(Color.White);
                tabs.RenderChrome(graphics);
                var unselected = tabs.GetTabRect(1);
                var selected = tabs.GetTabRect(0);
                Assert.AreEqual(FireflyTheme.ContentBack.ToArgb(),
                    bitmap.GetPixel(unselected.Right - 2, unselected.Top + 1).ToArgb());
                Assert.AreEqual(FireflyTheme.TabSelectedBack.ToArgb(),
                    bitmap.GetPixel(selected.Left + 3, selected.Top + 1).ToArgb());

                // 2、实际页面区域不属于头部补绘，保留原有子控件绘制权。
                var page = tabs.DisplayRectangle;
                Assert.AreEqual(Color.White.ToArgb(), bitmap.GetPixel(page.Left + page.Width / 2,
                    page.Top + page.Height / 2).ToArgb());
                Assert.AreEqual(0, tabs.SelectedIndex);
            }
        }

        /// <summary>只开放离线绘制与状态检查入口，不替换原生页签行为。</summary>
        private sealed class TabProbe : PageTabControl
        {
            public void RenderChrome(Graphics graphics) { PaintChrome(graphics); }
            public Color BackgroundFor(int index) { return ResolveTabBackground(index); }
        }
    }
}
