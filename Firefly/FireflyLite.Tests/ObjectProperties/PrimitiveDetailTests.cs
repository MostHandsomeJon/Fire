using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线表格转换与模型隔离测试。</summary>
    [TestClass]
    public sealed class PrimitiveDetailTests
    {
        #region 测试方法

        /// <summary>四类图元原稿往返不改变数据或身份。</summary>
        [TestMethod]
        public void RoundTrip_DefaultModels()
        {
            foreach (var item in new IGeometryObject[] { new LineObject(), new CurveObject(),
                new PolygonObject(), new SpiralObject() })
            {
                var copy = PrimitiveDetailData.Build(item, PrimitiveDetailData.ModeOf(item), PrimitiveDetailData.Read(item));
                Assert.AreEqual(item.Id, copy.Id);
                Assert.AreNotSame(item, copy);
                Assert.IsTrue(PrimitiveDetailData.Equivalent(item, copy));
            }
        }

        /// <summary>直线端点更新及重复端点拒绝。</summary>
        [TestMethod]
        public void Line_AtomicValidation()
        {
            var line = new LineObject();
            var copy = (LineObject)PrimitiveDetailData.Build(line, PrimitiveDetailMode.Line,
                new[] { new[] { "1", "2", "3", "4" } });
            Assert.AreEqual(new PlanarPoint(3, 4), copy.End);
            Assert.AreEqual(new PlanarPoint(10, 0), line.End);
            Assert.ThrowsException<ArgumentException>(() => PrimitiveDetailData.Build(line, PrimitiveDetailMode.Line,
                new[] { new[] { "1", "2", "1", "2" } }));
        }

        /// <summary>多段曲线保留全部段并拒绝不连续输入。</summary>
        [TestMethod]
        public void Curve_ContinuousSegments()
        {
            var item = new CurveObject();
            var rows = new[] { new[] { "0","0","0","1","1","1","1","0" },
                new[] { "1","0","2","1","3","1","3","0" } };
            var copy = (CurveObject)PrimitiveDetailData.Build(item, PrimitiveDetailMode.Curve, rows);
            Assert.AreEqual(2, copy.Segments.Count);
            Assert.AreEqual(1, item.Segments.Count);
            rows[1][0] = "2";
            Assert.ThrowsException<ArgumentException>(() => PrimitiveDetailData.Build(item, PrimitiveDetailMode.Curve, rows));
        }

        /// <summary>规则模式与自定义顶点互斥，非法边数被拒绝。</summary>
        [TestMethod]
        public void Polygon_ModeSwitch()
        {
            var item = new PolygonObject();
            var rows = new[] { new[] { "0","0","6","10","1","90" } };
            var copy = (PolygonObject)PrimitiveDetailData.Build(item, PrimitiveDetailMode.Regular, rows);
            Assert.IsTrue(copy.IsRegular);
            Assert.AreEqual(PolygonReferenceCircle.Incircle, copy.RegularSettings.ReferenceCircle);
            Assert.AreEqual(0, copy.Vertices.Count);
            Assert.IsFalse(item.IsRegular);
            rows[0][2] = "2";
            Assert.ThrowsException<ArgumentException>(() => PrimitiveDetailData.Build(item, PrimitiveDetailMode.Regular, rows));
        }

        /// <summary>矩形螺旋切换圆形不隐式修改不等宽高。</summary>
        [TestMethod]
        public void Spiral_PreservesFrame()
        {
            var item = new SpiralObject();
            item.SetAppearance(default(PlanarPoint), 0, 10, 20, 3, SpiralShape.Rectangular);
            var copy = (SpiralObject)PrimitiveDetailData.Build(item, PrimitiveDetailMode.Rectangular, new[] { new[] { "5" } });
            Assert.AreEqual(5.0, copy.Turns);
            Assert.AreEqual(20.0, copy.Height);
            Assert.ThrowsException<ArgumentException>(() => PrimitiveDetailData.Build(item, PrimitiveDetailMode.Circular, new[] { new[] { "5" } }));
        }

        /// <summary>空白及模式不匹配不可提交。</summary>
        [TestMethod]
        public void InvalidInput_Rejects()
        {
            var item = new LineObject();
            Assert.ThrowsException<ArgumentException>(() => PrimitiveDetailData.Build(item, PrimitiveDetailMode.Line,
                new[] { new[] { "", "2", "3", "4" } }));
            Assert.ThrowsException<ArgumentException>(() => PrimitiveDetailData.Build(item, PrimitiveDetailMode.Vertices,
                new[] { new[] { "1","2" } }));
        }

        /// <summary>两个页面均有草稿时拒绝覆盖，取消一页后才允许提交。</summary>
        [TestMethod]
        public void Binder_RejectsConflictingDrafts()
        {
            var items = new ObjectCollection();
            var item = new LineObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                var grid = Field<DataGridView>(panel.PrimitiveDetailsPanel, "_grid");
                grid.Rows[0].Cells[2].Value = "20";
                var x = Field<object>(panel.PositionPanel, "_x");
                x.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(x, new object[] { 12m, true });
                Assert.IsTrue(panel.PositionPanel.HasPendingValues);
                Assert.IsTrue(panel.PrimitiveDetailsPanel.HasPending);
                Invoke(binder, "OnPositionApply");
                Assert.IsNotNull(binder.LastError);
                Invoke(binder, "OnPrimitiveApply");
                Assert.IsNotNull(binder.LastError);
                Assert.AreEqual(1L, items.Revision);
                Invoke(binder, "OnPositionCancel");
                Invoke(binder, "OnPrimitiveApply");
                Assert.AreEqual(2L, items.Revision);
                Assert.AreEqual(new PlanarPoint(20, 0), ((LineObject)items.GetSnapshot()[0]).End);
            }
        }

        /// <summary>模式切换不生成替代原稿，取消后恢复顶点。</summary>
        [TestMethod]
        public void Control_ModeCancelRestoresSource()
        {
            var items = new ObjectCollection();
            var item = new PolygonObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                var mode = Field<ComboBox>(panel.PrimitiveDetailsPanel, "_mode");
                mode.SelectedItem = PrimitiveDetailMode.Regular;
                Assert.IsTrue(panel.PrimitiveDetailsPanel.HasPending);
                Invoke(binder, "OnSpecificCancel");
                Assert.IsFalse(panel.PrimitiveDetailsPanel.HasPending);
                Assert.AreEqual(PrimitiveDetailMode.Vertices, mode.SelectedItem);
                Assert.AreEqual(1L, items.Revision);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>读取设计器字段用于离线控件测试。</summary>
        private static T Field<T>(object owner, string name)
        {
            return (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        }

        /// <summary>直接调用提交事件处理器。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method)
        {
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });
        }

        #endregion
    }
}
