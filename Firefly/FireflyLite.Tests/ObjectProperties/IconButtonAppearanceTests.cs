using System;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>公共图标按钮布局、资源缓存及设计器控件接入的离线契约。</summary>
    [TestClass]
    public sealed class IconButtonAppearanceTests
    {
        /// <summary>紧凑纯图标按钮在高 DPI 下仍将图标限制于客户区。</summary>
        [TestMethod]
        public void Icon_CompactHighDpiBounds()
        {
            using (var button = new IconProbe())
            using (var bitmap = new Bitmap(32, 24))
            {
                bitmap.SetResolution(144, 144);
                button.MinimumSize = Size.Empty;
                button.Size = bitmap.Size;
                button.HorizontalContentPadding = 2;
                button.VerticalContentPadding = 2;
                var recorder = new RecordingIcon();
                button.Icon = recorder;
                button.Text = "";
                using (Graphics graphics = Graphics.FromImage(bitmap))
                    button.Render(graphics);
                Assert.IsTrue(recorder.Bounds.Width > 0);
                Assert.IsTrue(button.ClientRectangle.Contains(recorder.Bounds));
                Assert.AreEqual(1.5f, recorder.DpiScale, 0.01f);
            }
        }

        /// <summary>极小的横排和竖排不向绘制器传入越界矩形。</summary>
        [TestMethod]
        public void Icon_SmallMixedLayoutsRemainBounded()
        {
            using (var button = new IconProbe())
            using (var bitmap = new Bitmap(12, 10))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                button.MinimumSize = Size.Empty;
                button.Size = bitmap.Size;
                button.HorizontalContentPadding = 1;
                button.VerticalContentPadding = 1;
                button.Text = "长文字";
                foreach (IconButtonLayout layout in new[] { IconButtonLayout.Horizontal, IconButtonLayout.Vertical })
                {
                    var recorder = new RecordingIcon();
                    button.Icon = recorder;
                    button.IconLayout = layout;
                    button.ContentAlignment = ContentAlignment.BottomRight;
                    button.Render(graphics);
                    Assert.IsTrue(recorder.Bounds.Width > 0);
                    Assert.IsTrue(button.ClientRectangle.Contains(recorder.Bounds));
                }
            }
        }

        /// <summary>新增外观属性可由设计器编辑且选中不触发 Click。</summary>
        [TestMethod]
        public void Icon_DesignerPropertiesAndSelectionAreVisualOnly()
        {
            using (var button = new IconButton())
            {
                int clicks = 0;
                button.Click += (s, e) => clicks++;
                var properties = TypeDescriptor.GetProperties(button);
                Assert.IsFalse(button.Selected);
                Assert.IsTrue(properties["Selected"].IsBrowsable);
                properties["Selected"].SetValue(button, true);
                Assert.IsTrue(button.Selected);
                Assert.AreEqual(0, clicks);
                properties["Selected"].ResetValue(button);
                Assert.IsFalse(button.Selected);
                properties["HorizontalContentPadding"].SetValue(button, -1);
                Assert.AreEqual(0, button.HorizontalContentPadding);
                properties["HorizontalContentPadding"].ResetValue(button);
                Assert.AreEqual(12, button.HorizontalContentPadding);
            }
        }

        /// <summary>并发与不同大小写请求返回同一共享缓存实例，不释放共享图标。</summary>
        [TestMethod]
        public void Icons_ConcurrentCaseInsensitiveCache()
        {
            var results = new Image[8];
            Parallel.For(0, results.Length, i =>
                results[i] = UiIcons.Get(i % 2 == 0 ? "PROJECTION-SPHERE.PNG" : "projection-sphere.png"));
            Assert.IsNotNull(results[0]);
            Assert.IsTrue(results[0].Width > 0);
            foreach (Image image in results)
                Assert.AreSame(results[0], image);
        }

        /// <summary>画布编辑按钮使用正式公共控件且初始状态、辅助访问名称不变。</summary>
        [TestMethod]
        public void Canvas_UsesSharedEditButtons()
        {
            using (var canvas = new DrawingCanvasControl())
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                foreach (string name in new[] { "_applyGesture", "_cancelGesture", "_undoButton", "_redoButton" })
                {
                    var button = (Button)typeof(DrawingCanvasControl).GetField(name, flags).GetValue(canvas);
                    Assert.IsInstanceOfType(button, name == "_applyGesture" ? typeof(PrimaryButton) : typeof(SecondaryButton));
                    Assert.IsFalse(button.Enabled);
                    Assert.AreEqual(button.Text, button.AccessibleName);
                }
            }
        }

        /// <summary>直接绘制到离线位图，只用于检查图标布局契约。</summary>
        private sealed class IconProbe : IconButton
        {
            public void Render(Graphics graphics) { OnPaint(new PaintEventArgs(graphics, ClientRectangle)); }
        }

        /// <summary>记录传入的图标边界，不执行实际图案绘制。</summary>
        private sealed class RecordingIcon : IButtonIcon
        {
            public Rectangle Bounds { get; private set; }
            public float DpiScale { get; private set; }
            public void Draw(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
            {
                Bounds = bounds;
                DpiScale = context.DpiScale;
            }
        }
    }
}
