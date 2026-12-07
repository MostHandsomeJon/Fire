using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ControlStyle
{
    /// <summary>
    /// 扁平滚动条：数值语义与系统滚动条一致、设计器批量赋值、鼠标交互（圆点、翻页、拖动、滚轮）和绘制。
    /// 鼠标通过反射调用内部子控件的 OnMouse* 方法来模拟，坐标以控件长度为准，不依赖具体 DPI。
    /// </summary>
    [TestClass]
    public class ScrollBarTests
    {
        /// <summary>
        /// 取内部负责绘制和交互的子控件。
        /// </summary>
        private static ScrollBarSurface SurfaceOf(Control bar)
        {
            FieldInfo field = bar.GetType().GetField("surface", BindingFlags.NonPublic | BindingFlags.Instance);
            return (ScrollBarSurface)field.GetValue(bar);
        }

        private static void Raise(Control control, string method, EventArgs args)
        {
            MethodInfo info = typeof(Control).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance);
            info.Invoke(control, new object[] { args });
        }

        private static void Press(ScrollBarSurface surface, int x, int y)
        {
            Raise(surface, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
        }

        private static void Move(ScrollBarSurface surface, int x, int y)
        {
            Raise(surface, "OnMouseMove", new MouseEventArgs(MouseButtons.None, 0, x, y, 0));
        }

        private static void Release(ScrollBarSurface surface, int x, int y)
        {
            Raise(surface, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
        }

        private static VerticalScrollBar NewVertical()
        {
            VerticalScrollBar bar = new VerticalScrollBar();
            bar.Size = new Size(8, 200);
            return bar;
        }

        [TestMethod]
        public void Defaults_MatchSystemScrollBar()
        {
            VerticalScrollBar bar = NewVertical();

            Assert.AreEqual(0, bar.Minimum);
            Assert.AreEqual(100, bar.Maximum);
            Assert.AreEqual(1, bar.SmallChange);
            Assert.AreEqual(10, bar.LargeChange);
            Assert.AreEqual(0, bar.Value);
            Assert.AreEqual(91, bar.MaximumValue);
        }

        [TestMethod]
        public void Orientation_IsFixedByControl()
        {
            Assert.AreEqual(ScrollOrientation.VerticalScroll, new VerticalScrollBar().Orientation);
            Assert.AreEqual(ScrollOrientation.HorizontalScroll, new HorizontalScrollBar().Orientation);
        }

        [TestMethod]
        public void Value_OutOfRange_IsClampedNotThrown()
        {
            VerticalScrollBar bar = NewVertical();

            bar.Value = 500;
            Assert.AreEqual(91, bar.Value);

            bar.Value = -5;
            Assert.AreEqual(0, bar.Value);
        }

        [TestMethod]
        public void ValueChanged_OnlyWhenValueActuallyChanges()
        {
            VerticalScrollBar bar = NewVertical();
            int count = 0;
            bar.ValueChanged += (sender, args) => count++;

            bar.Value = 10;
            bar.Value = 10;
            bar.Value = 500;
            bar.Value = 500;

            Assert.AreEqual(2, count);
        }

        [TestMethod]
        public void LoweringMaximum_ClampsValueAndNotifies()
        {
            VerticalScrollBar bar = NewVertical();
            bar.Value = 80;
            int count = 0;
            bar.ValueChanged += (sender, args) => count++;

            bar.Maximum = 50;

            Assert.AreEqual(41, bar.Value);
            Assert.AreEqual(1, count);
        }

        [TestMethod]
        public void LargeChange_BiggerThanRange_LeavesNothingToScroll()
        {
            VerticalScrollBar bar = NewVertical();
            bar.Maximum = 5;
            bar.LargeChange = 10;

            Assert.AreEqual(0, bar.MaximumValue);
            bar.Value = 3;
            Assert.AreEqual(0, bar.Value);
        }

        [TestMethod]
        public void BatchAssignment_ValueBeforeMaximum_KeepsTheValue()
        {
            // 设计器生成的代码按属性名字母序赋值，Value 排在 Maximum 之后；
            // 这里故意反过来赋值，验证 BeginInit / EndInit 之间不会提前收紧。
            VerticalScrollBar bar = NewVertical();
            ((System.ComponentModel.ISupportInitialize)bar).BeginInit();
            bar.Value = 150;
            bar.Maximum = 200;
            ((System.ComponentModel.ISupportInitialize)bar).EndInit();

            Assert.AreEqual(150, bar.Value);
        }

        [TestMethod]
        public void BatchAssignment_ValueBeyondFinalRange_IsClampedAtEnd()
        {
            VerticalScrollBar bar = NewVertical();
            ((System.ComponentModel.ISupportInitialize)bar).BeginInit();
            bar.Value = 500;
            bar.Maximum = 200;
            ((System.ComponentModel.ISupportInitialize)bar).EndInit();

            Assert.AreEqual(191, bar.Value);
        }

        [TestMethod]
        public void EndButtons_StepBySmallChange_AndRaiseScrollThenEndScroll()
        {
            VerticalScrollBar bar = NewVertical();
            bar.SmallChange = 3;
            bar.Value = 20;
            ScrollBarSurface surface = SurfaceOf(bar);
            List<ScrollEventType> types = new List<ScrollEventType>();
            bar.Scroll += (sender, args) => types.Add(args.Type);

            // 下端圆点：加 SmallChange。
            Press(surface, 4, surface.Height - 1);
            Release(surface, 4, surface.Height - 1);
            Assert.AreEqual(23, bar.Value);
            CollectionAssert.AreEqual(new[] { ScrollEventType.SmallIncrement, ScrollEventType.EndScroll }, types);

            // 上端圆点：减 SmallChange。
            types.Clear();
            Press(surface, 4, 1);
            Release(surface, 4, 1);
            Assert.AreEqual(20, bar.Value);
            CollectionAssert.AreEqual(new[] { ScrollEventType.SmallDecrement, ScrollEventType.EndScroll }, types);
        }

        [TestMethod]
        public void PressingBlankTrackAfterThumb_PagesByLargeChange()
        {
            VerticalScrollBar bar = NewVertical();
            ScrollBarSurface surface = SurfaceOf(bar);

            Press(surface, 4, 100);
            Release(surface, 4, 100);

            Assert.AreEqual(10, bar.Value);
        }

        [TestMethod]
        public void DraggingThumb_FollowsMouseAndClampsAtBothEnds()
        {
            VerticalScrollBar bar = NewVertical();
            ScrollBarSurface surface = SurfaceOf(bar);
            List<ScrollEventType> types = new List<ScrollEventType>();
            bar.Scroll += (sender, args) => types.Add(args.Type);

            // 滑块在最上面，起点在上端圆点区域之后；按在滑块里偏下一点的位置。
            int grab = (int)Math.Round(20 * surface.DeviceDpi / 96.0);
            Press(surface, 4, grab);

            Move(surface, 4, 100);
            int middle = bar.Value;
            Assert.IsTrue(middle > 0 && middle < bar.MaximumValue, "拖到中间应在范围内，实际 " + middle);

            Move(surface, 4, 5000);
            Assert.AreEqual(bar.MaximumValue, bar.Value);

            Move(surface, 4, -5000);
            Assert.AreEqual(0, bar.Value);

            Release(surface, 4, -5000);
            Assert.IsTrue(types.Contains(ScrollEventType.ThumbTrack));
            Assert.AreEqual(ScrollEventType.EndScroll, types[types.Count - 1]);
        }

        [TestMethod]
        public void ScrollHandler_CanVetoTheChange()
        {
            VerticalScrollBar bar = NewVertical();
            bar.Value = 20;
            ScrollBarSurface surface = SurfaceOf(bar);
            bar.Scroll += (sender, args) => args.NewValue = args.OldValue;

            Press(surface, 4, surface.Height - 1);
            Release(surface, 4, surface.Height - 1);

            Assert.AreEqual(20, bar.Value);
        }

        [TestMethod]
        public void MouseWheel_DownScrollsTowardsEnd_UpScrollsBack()
        {
            VerticalScrollBar bar = NewVertical();
            ScrollBarSurface surface = SurfaceOf(bar);

            Raise(surface, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, 4, 50, -120));
            int afterDown = bar.Value;
            Assert.IsTrue(afterDown > 0);

            Raise(surface, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, 4, 50, 120));
            Assert.AreEqual(0, bar.Value);
        }

        [TestMethod]
        public void HorizontalBar_UsesXAxis()
        {
            HorizontalScrollBar bar = new HorizontalScrollBar();
            bar.Size = new Size(200, 8);
            ScrollBarSurface surface = SurfaceOf(bar);

            // 右端圆点：加 SmallChange；沿 Y 方向的坐标不影响结果。
            Press(surface, surface.Width - 1, 4);
            Release(surface, surface.Width - 1, 4);

            Assert.AreEqual(1, bar.Value);
        }

        /// <summary>
        /// 建一个显示出来的窗体并接上滚动容器。不显示时停靠布局不会分配尺寸，滚动范围算不出来。
        /// </summary>
        private static FlatScrollHost ShownHost(int height, int contentHeight, out ScrollableControl content)
        {
            Form form = new Form();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-3000, 0);
            form.ClientSize = new Size(150, height);

            // 用表格而不是空面板：空面板的推荐高度是 0，表格会按行高算出真实内容高度，和填充面板一致。
            TableLayoutPanel table = new TableLayoutPanel();
            table.RowCount = 1;
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, contentHeight));
            table.Size = new Size(100, contentHeight);
            content = table;
            form.Controls.Add(content);
            FlatScrollHost host = FlatScrollHost.Adopt(form, content);
            form.Show();
            for (int i = 0; i < 5; i++)
            {
                System.Windows.Forms.Application.DoEvents();
            }

            host.UpdateScroll();
            host.Tag = form;
            return host;
        }

        private static void CloseHost(FlatScrollHost host)
        {
            Form form = (Form)host.Tag;
            form.Dispose();
        }

        [TestMethod]
        public void Host_ContentTallerThanView_ShowsBarAndScrolls()
        {
            ScrollableControl content;
            FlatScrollHost host = ShownHost(200, 600, out content);
            try
            {
                VerticalScrollBar bar = BarOf(host);
                Assert.IsTrue(bar.Visible, "内容超出可视高度时应显示滚动条");
                Assert.AreEqual(0, content.Top);

                bar.Value = bar.MaximumValue;
                Assert.AreEqual(-bar.MaximumValue, content.Top, "滚动到底时内容应上移同样的距离");
                Assert.IsTrue(content.Top < 0);
            }
            finally
            {
                CloseHost(host);
            }
        }

        [TestMethod]
        public void Host_ContentFits_HidesBarAndStaysAtTop()
        {
            ScrollableControl content;
            FlatScrollHost host = ShownHost(300, 100, out content);
            try
            {
                Assert.IsFalse(BarOf(host).Visible, "内容没有超出时不显示滚动条");
                Assert.AreEqual(0, content.Top);
            }
            finally
            {
                CloseHost(host);
            }
        }

        [TestMethod]
        public void WheelDelta_ReadsSignedHighWord_On64BitWParam()
        {
            MethodInfo method = typeof(FlatScrollHost).GetMethod(
                "WheelDelta", BindingFlags.NonPublic | BindingFlags.Static);

            // 向下滚一格：Delta = -120，低位是按键状态；WParam 是 64 位，高 32 位可能不为 0（正是之前溢出的情形）。
            long down = unchecked((long)0xFFFFFFFF_FF88_0008UL);
            long up = 120L << 16;
            long wide = 0x0000_0001_0078_0000L;

            Assert.AreEqual(-120, (int)method.Invoke(null, new object[] { new IntPtr(down) }));
            Assert.AreEqual(120, (int)method.Invoke(null, new object[] { new IntPtr(up) }));
            Assert.AreEqual(120, (int)method.Invoke(null, new object[] { new IntPtr(wide) }));
        }

        /// <summary>
        /// 取滚动容器里的纵向滚动条。
        /// </summary>
        private static VerticalScrollBar BarOf(Control host)
        {
            foreach (Control child in host.Controls)
            {
                VerticalScrollBar bar = child as VerticalScrollBar;
                if (bar != null)
                {
                    return bar;
                }
            }

            Assert.Fail("滚动容器里没有纵向滚动条");
            return null;
        }

        [TestMethod]
        public void Paint_DrawsThumbAtValueAndDotsAtBothEnds()
        {
            VerticalScrollBar bar = NewVertical();
            bar.BackColor = Color.Black;
            bar.ThumbColor = Color.White;
            bar.ThumbHoverColor = Color.White;
            double scale = bar.DeviceDpi / 96.0;
            int center = bar.Width / 2;

            // 滑块在最上面：上端圆点、紧挨着的滑块有亮色，中段是空的。
            Bitmap top = Render(bar);
            Assert.IsTrue(IsBright(top.GetPixel(center, (int)(5 * scale))), "上端圆点");
            Assert.IsTrue(IsBright(top.GetPixel(center, (int)(14 * scale))), "滑块在最上面");
            Assert.IsFalse(IsBright(top.GetPixel(center, bar.Height / 2)), "中段没有滑块");
            Assert.IsTrue(IsBright(top.GetPixel(center, bar.Height - (int)(5 * scale))), "下端圆点");
            top.Dispose();

            // 滚到底：滑块移到下面，上面的滑块位置变空。
            bar.Value = bar.MaximumValue;
            Bitmap bottom = Render(bar);
            Assert.IsTrue(IsBright(bottom.GetPixel(center, bar.Height - (int)(14 * scale))), "滑块在最下面");
            Assert.IsFalse(IsBright(bottom.GetPixel(center, (int)(14 * scale))), "原位置已空");
            bottom.Dispose();
        }

        [TestMethod]
        public void Paint_NothingToScroll_DrawsNoThumb()
        {
            VerticalScrollBar bar = NewVertical();
            bar.BackColor = Color.Black;
            bar.ThumbColor = Color.White;
            bar.Maximum = 5;
            bar.LargeChange = 10;
            int center = bar.Width / 2;

            Bitmap image = Render(bar);
            Assert.IsFalse(IsBright(image.GetPixel(center, bar.Height / 2)));
            image.Dispose();
        }

        /// <summary>完整 int 范围下，最大值与翻页量不发生有符号溢出。</summary>
        [TestMethod]
        public void ExtremeRange_ClampsAndRendersWithoutOverflow()
        {
            using (var bar = NewVertical())
            {
                bar.BeginInit();
                bar.Minimum = int.MinValue;
                bar.Maximum = int.MaxValue;
                bar.LargeChange = 1;
                bar.Value = int.MaxValue;
                bar.EndInit();
                Assert.AreEqual(int.MaxValue, bar.MaximumValue);
                Assert.AreEqual(int.MaxValue, bar.Value);
                using (var image = Render(bar))
                    Assert.AreEqual(bar.Height, image.Height);
                bar.LargeChange = int.MaxValue;
                Assert.AreEqual(1, bar.MaximumValue);
                Assert.AreEqual(1, bar.Value);
            }
        }

        /// <summary>大步长在两个 int 边界均饱和，不折返到另一端。</summary>
        [TestMethod]
        public void ExtremeStep_SaturatesAtBothEnds()
        {
            using (var bar = NewVertical())
            {
                bar.BeginInit();
                bar.Minimum = int.MinValue;
                bar.Maximum = int.MaxValue;
                bar.LargeChange = 1;
                bar.SmallChange = int.MaxValue;
                bar.Value = int.MaxValue - 1;
                bar.EndInit();
                var surface = SurfaceOf(bar);
                Press(surface, 4, surface.Height - 1);
                Release(surface, 4, surface.Height - 1);
                Assert.AreEqual(int.MaxValue, bar.Value);
                bar.Value = int.MinValue + 1;
                Press(surface, 4, 1);
                Release(surface, 4, 1);
                Assert.AreEqual(int.MinValue, bar.Value);
            }
        }

        /// <summary>禁用时不能通过鼠标或滚轮移动值。</summary>
        [TestMethod]
        public void DisabledBar_IgnoresUserInput()
        {
            using (var bar = NewVertical())
            {
                bar.Value = 20;
                bar.Enabled = false;
                var surface = SurfaceOf(bar);
                Press(surface, 4, surface.Height - 1);
                Release(surface, 4, surface.Height - 1);
                Raise(surface, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, 4, 50, -120));
                Assert.AreEqual(20, bar.Value);
            }
        }

        /// <summary>固定编辑器双向溢出时，两轴位置同步；扩大视口后清空范围。</summary>
        [TestMethod]
        public void FixedHost_TwoAxesAndResizeReset()
        {
            using (var form = new Form { ClientSize = new Size(160, 120), ShowInTaskbar = false })
            using (var content = new Panel { Size = new Size(320, 300), MinimumSize = new Size(320, 0) })
            {
                form.Controls.Add(content);
                var host = FlatScrollHost.AdoptFixed(form, content);
                form.Show();
                host.UpdateScroll();
                var vertical = BarOf(host);
                var horizontal = (HorizontalScrollBar)typeof(FlatScrollHost).GetField("_horizontal",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                Assert.IsTrue(vertical.Visible);
                Assert.IsTrue(horizontal.Visible);
                vertical.Value = vertical.MaximumValue;
                horizontal.Value = horizontal.MaximumValue;
                Assert.AreEqual(-vertical.Value, content.Top);
                Assert.AreEqual(-horizontal.Value, content.Left);
                Assert.AreEqual(content.Height - vertical.Height, vertical.MaximumValue);
                Assert.AreEqual(content.Width - horizontal.Width, horizontal.MaximumValue);

                form.ClientSize = new Size(480, 420);
                host.UpdateScroll();
                Assert.IsFalse(vertical.Visible);
                Assert.IsFalse(horizontal.Visible);
                Assert.AreEqual(0, vertical.MaximumValue);
                Assert.AreEqual(0, horizontal.MaximumValue);
                Assert.AreEqual(Point.Empty, content.Location);
            }
        }

        /// <summary>隐藏宿主期间尺寸变化，重新显示时恢复正确范围。</summary>
        [TestMethod]
        public void FixedHost_HiddenResizeResynchronizes()
        {
            using (var form = new Form { ClientSize = new Size(180, 120), ShowInTaskbar = false })
            using (var content = new Panel { Size = new Size(140, 300) })
            {
                form.Controls.Add(content);
                var host = FlatScrollHost.AdoptFixed(form, content, false);
                form.Show();
                host.UpdateScroll();
                var bar = BarOf(host);
                Assert.IsTrue(bar.Visible);
                bar.Value = bar.MaximumValue;
                host.Visible = false;
                content.Height = 60;
                host.Visible = true;
                host.UpdateScroll();
                Assert.IsFalse(bar.Visible);
                Assert.AreEqual(0, bar.Value);
                Assert.AreEqual(0, content.Top);
            }
        }

        private static Bitmap Render(Control control)
        {
            Bitmap bitmap = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(bitmap, new Rectangle(0, 0, control.Width, control.Height));
            return bitmap;
        }

        private static bool IsBright(Color color)
        {
            return color.R > 140 && color.G > 140 && color.B > 140;
        }
    }
}
