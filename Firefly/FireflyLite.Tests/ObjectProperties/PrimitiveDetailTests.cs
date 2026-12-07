using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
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

        /// <summary>核对基础图形与圆弧属性面板公共显示主题，不执行几何计算或属性提交。</summary>
        [TestMethod]
        public void Presentation_UsesSharedThemeForPrimitivePanels()
        {
            using (var details = new PrimitiveDetailsControl())
            using (var arc = new ArcPropertiesControl())
            {
                // 1、仅检查已创建的显示控件，确认两个面板共用应用主题。
                foreach (Control panel in new Control[] { details, arc })
                {
                    Assert.AreEqual(FireflyTheme.ContentBack, panel.BackColor);
                    Assert.AreEqual(FireflyTheme.Text, panel.ForeColor);
                    Assert.AreEqual(FireflyTheme.UiFont.Name, panel.Font.Name);
                    Assert.AreEqual(FireflyTheme.ContentBack, Field<TableLayoutPanel>(panel, "_layout").BackColor);
                    var apply = Field<Button>(panel, "_apply");
                    Assert.IsInstanceOfType(apply, typeof(PrimaryButton));
                    Assert.AreEqual(apply.Text, apply.AccessibleName);
                }

                // 2、核对普通表格及下拉框的显示色，保留原有控件类型和行操作限制。
                var mode = Field<ComboBox>(details, "_mode");
                Assert.AreEqual(FireflyTheme.PrimaryButton, mode.BackColor);
                Assert.AreEqual(FireflyTheme.Text, mode.ForeColor);
                Assert.AreEqual(ComboBoxStyle.DropDownList, mode.DropDownStyle);
                Assert.AreEqual(FireflyTheme.MutedText, Field<Label>(details, "_hint").ForeColor);
                var grid = Field<DataGridView>(details, "_grid");
                Assert.IsFalse(grid.EnableHeadersVisualStyles);
                Assert.AreEqual(FireflyTheme.ContentBack, grid.BackgroundColor);
                Assert.AreEqual(FireflyTheme.GridLine, grid.GridColor);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderText, grid.ColumnHeadersDefaultCellStyle.ForeColor);
                Assert.AreEqual(FireflyTheme.SelectionBack, grid.DefaultCellStyle.SelectionBackColor);
                Assert.AreEqual(FireflyTheme.SelectionText, grid.DefaultCellStyle.SelectionForeColor);
                Assert.AreEqual(FireflyTheme.GridRowAlt, grid.AlternatingRowsDefaultCellStyle.BackColor);

                // 3、核对三个原生文本框的公共颜色与边框，不填入几何参数。
                foreach (string name in new[] { "_rotation", "_start", "_sweep" })
                {
                    var box = Field<TextBox>(arc, name);
                    Assert.AreEqual(FireflyTheme.PrimaryButton, box.BackColor, name);
                    Assert.AreEqual(FireflyTheme.Text, box.ForeColor, name);
                    Assert.AreEqual(BorderStyle.FixedSingle, box.BorderStyle, name);
                    Assert.AreEqual(Field<Label>(arc, name + "Label").Text, box.AccessibleName, name);
                }
                Assert.AreEqual("圆弧属性反馈", Field<Label>(arc, "_status").AccessibleName);

                // 4、当前仅检查控件属性，实际桌面绘制及缩放效果仍需单独验收。
            }
        }

        /// <summary>验证普通属性面板固定说明与动态文字提示的显示契约。</summary>
        [TestMethod]
        public void Presentation_CaptionsAndHintKeepCompleteText()
        {
            using (var arc = new ArcPropertiesControl())
            using (var details = new PrimitiveDetailsControl())
            {
                // 1、只核对固定标签的完整原文、公共文字色及布局属性。
                //    不构建对象，不填入参数，不触发任何属性提交。
                var captionTip = Field<ToolTip>(arc, "_captionTip");
                Assert.IsNotNull(captionTip);
                foreach (string name in new[] { "_rotationLabel", "_startLabel", "_sweepLabel" })
                {
                    var caption = Field<Label>(arc, name);
                    Assert.IsFalse(caption.AutoSize, name);
                    Assert.IsTrue(caption.AutoEllipsis, name);
                    Assert.AreEqual(DockStyle.Fill, caption.Dock, name);
                    Assert.AreEqual(FireflyTheme.MutedText, caption.ForeColor, name);
                    Assert.AreEqual(caption.Text, caption.AccessibleName, name);
                    Assert.AreEqual(caption.Text, captionTip.GetToolTip(caption), name);
                }

                // 2、使用普通人工文字验证说明提示同步、更新和清空。
                //    人工文字不代表实际属性状态或计算结果。
                var hint = Field<Label>(details, "_hint");
                var hintTip = Field<ToolTip>(details, "_hintTip");
                Assert.IsNotNull(hintTip);
                Assert.AreNotSame(captionTip, hintTip);
                Assert.IsTrue(hint.AutoEllipsis);
                string message = "显示说明：" + new string('字', 120);
                hint.Text = message;
                Assert.AreEqual(message, hintTip.GetToolTip(hint));
                Assert.AreEqual(message, hint.AccessibleDescription);

                // 3、调整面板宽度时保留完整提示及组件身份。
                //    此处仅核对配置，不代替实际 Windows 绘制及 DPI 验收。
                foreach (int width in new[] { 320, 460 })
                {
                    arc.Width = width;
                    details.Width = width;
                    arc.PerformLayout();
                    details.PerformLayout();
                    Assert.AreEqual(message, hintTip.GetToolTip(hint));
                    Assert.AreSame(captionTip, Field<ToolTip>(arc, "_captionTip"));
                }

                // 4、关闭固定说明面板不影响另一面板的提示；清空后不残留旧文本。
                arc.Dispose();
                arc.Dispose();
                Assert.IsNull(Field<ToolTip>(arc, "_captionTip"));
                Assert.IsNull(Field<System.ComponentModel.IContainer>(arc, "components"));
                Assert.IsFalse(details.IsDisposed);
                hint.Text = "新的显示说明";
                Assert.AreEqual(hint.Text, hintTip.GetToolTip(hint));
                hint.Text = string.Empty;
                Assert.AreEqual(string.Empty, hintTip.GetToolTip(hint));
                Assert.AreEqual(string.Empty, hint.AccessibleDescription);

                // 5、重复释放独占资源后，应用共享字体仍可使用。
                details.Dispose();
                details.Dispose();
                Assert.IsNull(Field<ToolTip>(details, "_hintTip"));
                Assert.IsNull(Field<System.ComponentModel.IContainer>(details, "components"));
                Assert.IsTrue(TextRenderer.MeasureText("属性说明", FireflyTheme.UiFont).Width > 0);
            }
        }

        /// <summary>验证已有状态及只读说明的显示、完整提示和清理边界。</summary>
        [TestMethod]
        public void Presentation_StatusAndReadOnlyHintStayIndependent()
        {
            using (var arc = new ArcPropertiesControl())
            using (var details = new PrimitiveDetailsControl())
            {
                // 1、只检查现有说明控件的显示属性，不装入对象或触发提交。
                var hint = Field<Label>(details, "_hint");
                var status = Field<Label>(arc, "_status");
                var caption = Field<Label>(arc, "_rotationLabel");
                var arcTip = Field<ToolTip>(arc, "_captionTip");
                var hintTip = Field<ToolTip>(details, "_hintTip");
                Assert.IsFalse(hint.AutoSize);
                Assert.IsFalse(hint.TabStop);
                Assert.AreEqual(FireflyTheme.ContentBack, hint.BackColor);
                Assert.AreEqual(FireflyTheme.MutedText, hint.ForeColor);
                Assert.AreEqual(System.Drawing.ContentAlignment.MiddleLeft, hint.TextAlign);
                Assert.IsTrue(status.AutoEllipsis);
                Assert.AreEqual("圆弧属性反馈", status.AccessibleName);
                Assert.AreNotSame(arcTip, hintTip);

                // 2、使用人工文字验证状态提示完整性，不将显示样本解释为实际结果。
                string fixedText = caption.Text;
                string message = "人工状态：" + new string('字', 120);
                hint.Text = "独立说明样本";
                status.Text = message;
                Assert.AreEqual(message, arcTip.GetToolTip(status));
                Assert.AreEqual(message, status.AccessibleDescription);
                Assert.AreEqual(fixedText, arcTip.GetToolTip(caption));
                Assert.AreEqual(hint.Text, hintTip.GetToolTip(hint));

                // 3、状态替换与清空只影响对应标签，保留其他说明原文。
                status.Text = "新的显示状态";
                Assert.AreEqual(status.Text, arcTip.GetToolTip(status));
                status.Text = string.Empty;
                Assert.AreEqual(string.Empty, arcTip.GetToolTip(status));
                Assert.AreEqual(string.Empty, status.AccessibleDescription);
                Assert.AreEqual(fixedText, arcTip.GetToolTip(caption));
                Assert.AreEqual(hint.Text, hintTip.GetToolTip(hint));

                // 4、重复释放后清除独占引用；另一面板继续显示普通说明。
                arc.Dispose();
                arc.Dispose();
                Assert.IsTrue(arc.IsDisposed);
                Assert.IsNull(Field<ToolTip>(arc, "_captionTip"));
                Assert.IsNull(Field<System.ComponentModel.IContainer>(arc, "components"));
                Assert.IsFalse(details.IsDisposed);
                hint.Text = "释放后独立说明";
                Assert.AreEqual(hint.Text, hintTip.GetToolTip(hint));
                details.Dispose();
                Assert.IsNull(Field<ToolTip>(details, "_hintTip"));
                Assert.IsTrue(TextRenderer.MeasureText("属性说明", FireflyTheme.UiFont).Width > 0);
                // 以上为显示契约断言，不代替实际桌面绘制和长期内存验收。
            }
        }

        /// <summary>验证普通属性显示布局及重复创建释放时的独占资源隔离。</summary>
        [TestMethod]
        public void Presentation_LayoutAndRepeatedLifetime()
        {
            // 1、重复创建两个面板，仅核对显示控件，不装入对象或执行属性提交。
            for (int i = 0; i < 3; i++)
            {
                using (var arc = new ArcPropertiesControl())
                using (var details = new PrimitiveDetailsControl())
                {
                    var arcTip = Field<ToolTip>(arc, "_captionTip");
                    var hintTip = Field<ToolTip>(details, "_hintTip");
                    Assert.IsNotNull(arcTip);
                    Assert.IsNotNull(hintTip);
                    Assert.AreNotSame(arcTip, hintTip);
                    var status = Field<Label>(arc, "_status");
                    var hint = Field<Label>(details, "_hint");
                    var grid = Field<DataGridView>(details, "_grid");

                    // 2、检查只读说明布局及公共表头显示色，不改变表格原始数据。
                    Assert.IsFalse(status.AutoSize);
                    Assert.IsFalse(status.TabStop);
                    Assert.AreEqual(FireflyTheme.ContentBack, status.BackColor);
                    Assert.AreEqual(System.Drawing.ContentAlignment.MiddleLeft, status.TextAlign);
                    foreach (string name in new[] { "_rotationLabel", "_startLabel", "_sweepLabel" })
                    {
                        var caption = Field<Label>(arc, name);
                        Assert.IsFalse(caption.TabStop);
                        Assert.AreEqual(DockStyle.Fill, caption.Dock);
                        Assert.AreEqual(caption.Text, arcTip.GetToolTip(caption));
                    }
                    Assert.AreEqual(ScrollBars.Both, grid.ScrollBars);
                    Assert.AreEqual(DataGridViewAutoSizeColumnsMode.None, grid.AutoSizeColumnsMode);
                    foreach (var header in new[] { grid.ColumnHeadersDefaultCellStyle, grid.RowHeadersDefaultCellStyle })
                    {
                        Assert.AreEqual(FireflyTheme.SelectionBack, header.SelectionBackColor);
                        Assert.AreEqual(FireflyTheme.SelectionText, header.SelectionForeColor);
                    }

                    // 3、宽度变化仅检查布局配置和提示身份；不宣称实际绘制或 DPI 通过。
                    foreach (int width in new[] { 320, 460 })
                    {
                        arc.Width = width;
                        details.Width = width;
                        arc.PerformLayout();
                        details.PerformLayout();
                        Assert.AreSame(arcTip, Field<ToolTip>(arc, "_captionTip"));
                        Assert.AreSame(hintTip, Field<ToolTip>(details, "_hintTip"));
                        Assert.AreEqual(5, Field<TableLayoutPanel>(arc, "_layout").RowCount);
                        Assert.AreEqual(4, Field<TableLayoutPanel>(details, "_layout").RowCount);
                    }

                    // 4、交替关闭面板，验证另一面板的普通文字提示仍独立有效。
                    if (i % 2 == 0)
                    {
                        arc.Dispose();
                        arc.Dispose();
                        Assert.IsFalse(details.IsDisposed);
                        hint.Text = "独立说明样本";
                        Assert.AreEqual(hint.Text, hintTip.GetToolTip(hint));
                    }
                    else
                    {
                        details.Dispose();
                        details.Dispose();
                        Assert.IsFalse(arc.IsDisposed);
                        status.Text = "独立状态样本";
                        Assert.AreEqual(status.Text, arcTip.GetToolTip(status));
                    }

                    // 5、显式重复释放并核对引用清理，共享字体始终由应用拥有。
                    arc.Dispose();
                    details.Dispose();
                    Assert.IsTrue(arc.IsDisposed);
                    Assert.IsTrue(details.IsDisposed);
                    Assert.IsNull(Field<ToolTip>(arc, "_captionTip"));
                    Assert.IsNull(Field<ToolTip>(details, "_hintTip"));
                    Assert.IsNull(Field<System.ComponentModel.IContainer>(arc, "components"));
                    Assert.IsNull(Field<System.ComponentModel.IContainer>(details, "components"));
                    Assert.IsTrue(TextRenderer.MeasureText("属性说明", FireflyTheme.UiFont).Width > 0);
                }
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
