using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>普通按钮视觉状态与设计器属性契约，独立于设备和业务。</summary>
    [TestClass]
    public sealed class ActionButtonAppearanceTests
    {
        /// <summary>主按钮常态、悬停和禁用使用对应主题，禁用清除瞬时状态。</summary>
        [TestMethod]
        public void Primary_ThemeAndDisabledReset()
        {
            using (var button = new PrimaryProbe())
            {
                Assert.AreEqual(FireflyTheme.PrimaryButton, button.Background());
                button.EnterMouse();
                Assert.AreEqual(FireflyTheme.PrimaryButtonHover, button.Background());
                button.Enabled = false;
                Assert.AreEqual(FireflyTheme.ActionButtonDisabledBack, button.Background());
                button.Enabled = true;
                Assert.AreEqual(FireflyTheme.PrimaryButton, button.Background());
            }
        }

        /// <summary>次按钮保持自身主题，并正确响应悬停、离开及禁用。</summary>
        [TestMethod]
        public void Secondary_ThemeAndDisabledReset()
        {
            using (var button = new SecondaryProbe())
            {
                Assert.AreEqual(FireflyTheme.SecondaryButtonBack, button.Background());
                button.EnterMouse();
                Assert.AreEqual(FireflyTheme.SecondaryButtonHover, button.Background());
                button.LeaveMouse();
                Assert.AreEqual(FireflyTheme.SecondaryButtonBack, button.Background());
                button.Enabled = false;
                Assert.AreEqual(FireflyTheme.ActionButtonDisabledBack, button.Background());
            }
        }

        /// <summary>两个既有类型仍为原生 Button，并开放设计器可编辑圆角。</summary>
        [TestMethod]
        public void Buttons_PreserveNativeContractAndDesignerProperty()
        {
            using (var primary = new PrimaryButton())
            using (var secondary = new SecondaryButton())
            {
                foreach (FireflyTextButton button in new FireflyTextButton[] { primary, secondary })
                {
                    Assert.IsInstanceOfType(button, typeof(Button));
                    Assert.AreEqual(new Size(72, 28), button.Size);
                    // 通过属性描述器核对设计时元数据，而非伪造 VS 设计器截图。
                    PropertyDescriptor property = TypeDescriptor.GetProperties(button)["CornerRadius"];
                    Assert.IsNotNull(property);
                    Assert.IsTrue(property.IsBrowsable);
                    Assert.IsFalse(property.IsReadOnly);
                    Assert.AreEqual(4, button.CornerRadius);
                    property.SetValue(button, -1);
                    Assert.AreEqual(0, button.CornerRadius);
                    property.ResetValue(button);
                    Assert.AreEqual(4, button.CornerRadius);
                }
            }
        }

        /// <summary>主按钮测试入口：只暴露受保护的视觉逻辑，不改变生产事件。</summary>
        private sealed class PrimaryProbe : PrimaryButton
        {
            public Color Background() { return ResolveBackground(); }
            public void EnterMouse() { OnMouseEnter(EventArgs.Empty); }
        }

        /// <summary>次按钮测试入口：只暴露受保护的视觉逻辑。</summary>
        private sealed class SecondaryProbe : SecondaryButton
        {
            public Color Background() { return ResolveBackground(); }
            public void EnterMouse() { OnMouseEnter(EventArgs.Empty); }
            public void LeaveMouse() { OnMouseLeave(EventArgs.Empty); }
        }
    }
}
