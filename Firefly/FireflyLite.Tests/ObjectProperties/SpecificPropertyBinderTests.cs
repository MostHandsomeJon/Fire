using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线专属属性绑定与公共属性草稿隔离测试。</summary>
    [TestClass]
    public sealed class SpecificPropertyBinderTests
    {
        #region 测试方法

        /// <summary>左右下角顺序正确，未改动角保留原始精度。</summary>
        [TestMethod]
        public void Rectangle_CornerOrderAndPrecision()
        {
            var item = new RectangleObject();
            item.SetRoundness(1.23456, 2, 3, 4);
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                panel.ObjectName = "未提交";
                Invoke(binder, "OnCornersApply", new RectangleCornersEventArgs(1.23m, 20, 40, 30));
                var saved = (RectangleObject)items.GetSnapshot()[0];
                Assert.AreEqual(1.23456, saved.TopLeftRoundness);
                Assert.AreEqual(20.0, saved.TopRightRoundness);
                Assert.AreEqual(40.0, saved.BottomLeftRoundness);
                Assert.AreEqual(30.0, saved.BottomRightRoundness);
                Assert.AreEqual(item.Name, saved.Name);
                Assert.AreEqual("未提交", panel.ObjectName);
            }
        }

        /// <summary>同一角度的等价输入不增加对象版本。</summary>
        [TestMethod]
        public void Circle_NormalizedNoOpAndCommit()
        {
            var items = new ObjectCollection();
            var item = new CircleObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(0, 360, 360));
                Assert.AreEqual(1L, items.Revision);
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(0, -45, 360));
                Assert.AreEqual(315.0, ((CircleObject)items.GetSnapshot()[0]).StartAngle);
                Assert.AreEqual(2L, items.Revision);
            }
        }

        /// <summary>椭圆从完整未旋转变为开放弧后，公共尺寸不再虚构边界。</summary>
        [TestMethod]
        public void Ellipse_RefreshesPlacementCapability()
        {
            var items = new ObjectCollection();
            var item = new EllipseObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(15, 10, 90));
                Assert.AreEqual(90.0, ((EllipseObject)items.GetSnapshot()[0]).SweepAngle);
                Assert.AreEqual(AnchorPoint.BottomLeft, panel.PositionPanel.SelectedAnchor);
                Assert.AreEqual(0.0, panel.PositionPanel.X);
                Assert.IsFalse(panel.PositionPanel.KeepAspectRatio);
            }
        }

        /// <summary>非法扫掠角及外部版本变化均不能修改正式对象。</summary>
        [TestMethod]
        public void Arc_RejectsInvalidAndStale()
        {
            var items = new ObjectCollection();
            var item = new EllipseObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(0, 0, 0));
                Assert.IsNotNull(binder.LastError);
                Assert.AreEqual(1L, items.Revision);
                Assert.IsTrue(items.TryApply(items.BeginEdit(item.Id)));
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(0, 0, 180));
                Assert.AreEqual(360.0, ((EllipseObject)items.GetSnapshot()[0]).SweepAngle);
                Assert.AreEqual(2L, items.Revision);
            }
        }

        /// <summary>取消专属输入恢复原稿且不增加版本。</summary>
        [TestMethod]
        public void Arc_CancelRestoresOriginal()
        {
            var items = new ObjectCollection();
            var item = new CircleObject();
            item.SetStartAngle(45.123456);
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                panel.ArcPanel.LoadAngles(false, 0, 70, 360);
                Invoke(binder, "OnSpecificCancel", EventArgs.Empty);
                Assert.IsTrue(panel.ArcPanel.TryRead(out var value));
                Assert.AreEqual(45.123456, value.Start);
                Assert.AreEqual(1L, items.Revision);
            }
        }

        /// <summary>存在位置数值草稿时，不允许专属属性切换边界语义。</summary>
        [TestMethod]
        public void Ellipse_PendingPositionBlocksBoundaryChange()
        {
            var items = new ObjectCollection();
            var item = new EllipseObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                // 模拟数值框接受一次用户输入，不能使用会更新基线的外部赋值属性。
                var position = panel.PositionPanel;
                var x = position.GetType().GetField("_x", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(position);
                x.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(x, new object[] { 12m, true });
                Assert.IsTrue(position.HasPending);
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(0, 0, 180));
                Assert.IsNotNull(binder.LastError);
                Assert.AreEqual(1L, items.Revision);
                Assert.AreEqual(360.0, ((EllipseObject)items.GetSnapshot()[0]).SweepAngle);
                Assert.AreEqual(12.0, position.X);
                Invoke(binder, "OnPositionCancel", EventArgs.Empty);
                Invoke(binder, "OnArcApply", new ArcPropertiesEventArgs(0, 0, 180));
                Assert.AreEqual(2L, items.Revision);
            }
        }

        /// <summary>控件不向绑定器提供非法扫掠角，圆模式忽略不适用字段。</summary>
        [TestMethod]
        public void ArcControl_ValidatesApplicableInputs()
        {
            using (var control = new ArcPropertiesControl())
            {
                control.LoadAngles(true, 0, 0, 0);
                Assert.IsFalse(control.TryRead(out var invalid));
                Assert.IsNull(invalid);
                control.LoadAngles(false, double.NaN, 30, double.NaN);
                Assert.IsTrue(control.TryRead(out var valid));
                Assert.AreEqual(0.0, valid.Rotation);
                Assert.AreEqual(30.0, valid.Start);
                Assert.AreEqual(360.0, valid.Sweep);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>直接调用事件处理器，独立核对编辑契约。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method, EventArgs args)
        {
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, args });
        }

        #endregion
    }
}
