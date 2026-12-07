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
    /// <summary>文字离线属性往返、校验及会话隔离测试。</summary>
    [TestClass]
    public sealed class TextPropertyBinderTests
    {
        #region 测试方法

        /// <summary>所有属性以原始值往返，换行及可选值不丢失。</summary>
        [TestMethod]
        public void Control_RoundTripAllGroups()
        {
            var item = new TextObject();
            item.SetTextProperties(" A\nB ", new FontSettings(TextFontKind.Shx, "Test", true, true),
                new TextLayoutSettings(5.123456789, 2, 0, 12, TextSpacingMode.FixedAdvance, 3, 2,
                    TextAlignment.Right, TextArrangement.Vertical, 40),
                TextShapeSettings.ForArc(new ArcTextSettings(30, -30, 90, true, true)),
                new VariableTextSettings(false, new[] { new VariableTextPart(TextSourceKind.Date, "date", "示例") }));
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.IsTrue(TextPropertyData.Equivalent(item, copy));
                Assert.AreEqual(item.Id, copy.Id);
            }
        }

        /// <summary>非法排版不会修改原稿。</summary>
        [TestMethod]
        public void Control_InvalidInput()
        {
            var item = new TextObject();
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_height").Text = "0";
                Assert.IsFalse(control.TryBuild(item, out var copy, out var error));
                Assert.IsNull(copy);
                Assert.IsFalse(string.IsNullOrEmpty(error));
                Assert.AreEqual(5.0, item.Layout.CharacterHeight);
            }
        }

        /// <summary>变量片段按顺序保存，示例来自输入而非外部读取。</summary>
        [TestMethod]
        public void Control_VariableSamples()
        {
            var item = new TextObject();
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Field<CheckBox>(control, "_variableEnabled").Checked = true;
                var grid = Field<DataGridView>(control, "_variables");
                grid.Rows.Add("固定文本", "", "A");
                grid.Rows.Add("日期", "sample", "B");
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.AreEqual("AB", copy.GetPreviewText());
                Assert.AreEqual("Firefly", copy.Content);
                Assert.IsFalse(item.Variables.Enabled);
            }
        }

        /// <summary>已有参考曲线配置可无损保留，不虚构引用解析。</summary>
        [TestMethod]
        public void Control_ReservedCurvePreserved()
        {
            var item = new TextObject();
            item.SetTextProperties(item.Content, item.Font, item.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(Guid.NewGuid(), true)), item.Variables);
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.IsTrue(TextPropertyData.Equivalent(item, copy));
            }
        }

        /// <summary>文字应用与基本信息草稿分离，无变化时不增加版本。</summary>
        [TestMethod]
        public void Binder_IndependentCommit()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnTextApply");
                Assert.AreEqual(1L, items.Revision);
                panel.ObjectName = "未应用名称";
                Field<TextBox>(panel.TextPanel, "_content").Text = "新文字";
                Invoke(binder, "OnTextApply");
                Assert.AreEqual(2L, items.Revision);
                Assert.AreEqual("新文字", ((TextObject)items.GetSnapshot()[0]).Content);
                Assert.AreEqual(item.Name, items.GetSnapshot()[0].Name);
                Assert.AreEqual("未应用名称", panel.ObjectName);
            }
        }

        /// <summary>位置独立提交不覆盖文字输入，之后仍能提交文字。</summary>
        [TestMethod]
        public void Binder_PositionDoesNotDiscardText()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.TextPanel, "_content").Text = "草稿";
                var x = Field<object>(panel.PositionPanel, "_x");
                x.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(x, new object[] { 12m, true });
                Invoke(binder, "OnPositionApply");
                Assert.AreEqual(12.0, ((TextObject)items.GetSnapshot()[0]).Position.X);
                Invoke(binder, "OnTextApply");
                var saved = (TextObject)items.GetSnapshot()[0];
                Assert.AreEqual("草稿", saved.Content);
                Assert.AreEqual(12.0, saved.Position.X);
            }
        }

        /// <summary>外部编辑冲突拒绝提交，取消时恢复新原稿。</summary>
        [TestMethod]
        public void Binder_StaleCancel()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.TextPanel, "_content").Text = "旧草稿";
                var session = items.BeginEdit(item.Id);
                var draft = (TextObject)session.Draft;
                draft.SetTextProperties("外部文字", draft.Font, draft.Layout, draft.Shape, draft.Variables);
                Assert.IsTrue(items.TryApply(session));
                Invoke(binder, "OnTextApply");
                Assert.IsNotNull(binder.LastError);
                Assert.AreEqual(2L, items.Revision);
                Invoke(binder, "OnSpecificCancel");
                Assert.AreEqual("外部文字", Field<TextBox>(panel.TextPanel, "_content").Text);
            }
        }

        /// <summary>人工示例反馈与静态显示兼容性一致；不阻止保留特殊字体配置。</summary>
        [TestMethod]
        public void Control_SampleReportsUnsupportedWithoutCommit()
        {
            var item = new TextObject();
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                int applies = 0;
                control.ApplyRequested += (sender, args) => applies++;
                Field<ComboBox>(control, "_fontKind").SelectedItem = TextFontKind.Shx;
                control.GetType().GetMethod("ShowSample", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(control, null);
                StringAssert.Contains(Field<Label>(control, "_status").Text,
                    FontResourceManager.Describe(FontResourceStatus.AdapterUnavailable));
                Assert.AreEqual(0, applies);
                Assert.AreEqual(TextFontKind.TrueType, item.Font.Kind);
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.AreEqual(TextFontKind.Shx, copy.Font.Kind);
            }
        }

        /// <summary>不同换行形式的超限行数在属性页提前提示，不改变原稿。</summary>
        [TestMethod]
        public void Control_SampleReportsLineLimit()
        {
            var item = new TextObject();
            using (var control = new TextPropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_content").Text = string.Join("\r\n", new string[129]) + "A";
                control.GetType().GetMethod("ShowSample", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(control, null);
                StringAssert.Contains(Field<Label>(control, "_status").Text, "超出文字预览行数上限");
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.AreNotEqual(item.Content, copy.Content);
            }
        }

        /// <summary>字体检查按钮仅改变提示，不产生待提交属性或集合修订。</summary>
        [TestMethod]
        public void Binder_FontCheckDoesNotDirty()
        {
            var item = new TextObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Assert.IsFalse(binder.HasPendingEdits);
                var button = Field<Button>(panel.TextPanel, "_fontCheck");
                typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(button, new object[] { EventArgs.Empty });
                Assert.IsFalse(binder.HasPendingEdits);
                Assert.AreEqual(1L, items.Revision);
            }
        }

        /// <summary>验证文字属性区域的公共界面主题与人工示例只读显示配置。</summary>
        [TestMethod]
        public void Presentation_UsesSharedThemeForTextPanel()
        {
            using (var control = new TextPropertiesControl())
            {
                // 1、检查真实控件及页签的背景、字体和顺序，不创建业务对象或触发提交操作。
                Assert.AreEqual(FireflyTheme.ContentBack, control.BackColor);
                Assert.AreEqual(FireflyTheme.Text, control.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, control.Font.Name);
                Assert.AreEqual(FireflyTheme.ContentBack, Field<TableLayoutPanel>(control, "_root").BackColor);
                var tabs = Field<TabControl>(control, "_tabs");
                Assert.IsInstanceOfType(tabs, typeof(PageTabControl));
                Assert.AreEqual(4, tabs.TabPages.Count);
                // 页签顺序采用设计器字段核对，不将翻译文字作为业务键。
                var names = new[] { "_contentTab", "_layoutTab", "_shapeTab", "_variableTab" };
                for (int i = 0; i < names.Length; i++)
                {
                    Assert.AreSame(Field<TabPage>(control, names[i]), tabs.TabPages[i]);
                    Assert.AreEqual(FireflyTheme.ContentBack, tabs.TabPages[i].BackColor);
                }

                // 2、主、次操作控件统一使用共享样式，检查辅助访问文字及字体。
                var apply = Field<Button>(control, "_apply");
                var preview = Field<Button>(control, "_previewButton");
                var check = Field<Button>(control, "_fontCheck");
                Assert.IsInstanceOfType(apply, typeof(PrimaryButton));
                Assert.IsInstanceOfType(preview, typeof(SecondaryButton));
                Assert.IsInstanceOfType(check, typeof(SecondaryButton));
                foreach (var button in new[] { apply, preview, check })
                {
                    Assert.AreEqual(button.Text, button.AccessibleName);
                    Assert.AreEqual(FireflyTheme.UiFont.Name, button.Font.Name);
                }

                // 3、表格仅修改显示色，人工示例保持只读文本和原有列数。
                var grid = Field<DataGridView>(control, "_variables");
                Assert.IsFalse(grid.EnableHeadersVisualStyles);
                Assert.AreEqual(FireflyTheme.ContentBack, grid.BackgroundColor);
                Assert.AreEqual(FireflyTheme.GridLine, grid.GridColor);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderText, grid.ColumnHeadersDefaultCellStyle.ForeColor);
                Assert.AreEqual(FireflyTheme.GridRowAlt, grid.AlternatingRowsDefaultCellStyle.BackColor);
                Assert.AreEqual(FireflyTheme.SelectionBack, grid.DefaultCellStyle.SelectionBackColor);
                Assert.AreEqual(FireflyTheme.SelectionText, grid.DefaultCellStyle.SelectionForeColor);
                Assert.AreEqual(3, grid.Columns.Count);
                Assert.IsTrue(Field<TextBox>(control, "_sample").ReadOnly);
                // 本测试只核对控件属性，实际绘制及 DPI 效果需要 Windows 桌面验收。
            }
        }

        /// <summary>验证字体反馈的完整显示、状态更新及提示组件释放，不执行字体渲染或属性提交。</summary>
        [TestMethod]
        public void Presentation_FontFeedbackKeepsFullTextAndClearsStaleHint()
        {
            using (var control = new TextPropertiesControl())
            {
                // 1、核对实际生产控件的初始提示、辅助访问名称和公共次要文字色。
                var status = Field<Label>(control, "_fontStatus");
                var family = Field<TextBox>(control, "_family");
                var tip = Field<ToolTip>(control, "_fontFeedbackTip");
                Assert.IsNotNull(tip);
                Assert.AreEqual("字体检查状态", status.AccessibleName);
                Assert.AreEqual("字体名称", family.AccessibleName);
                Assert.AreEqual(FireflyTheme.MutedText, status.ForeColor);
                Assert.IsTrue(status.AutoEllipsis);
                Assert.AreEqual(status.Text, tip.GetToolTip(status));

                // 2、用明确的人工显示样本模拟较长检查结果，不依赖机器安装的字体。
                //    标签省略显示时，悬停提示和辅助访问说明仍保留完整内容。
                string message = "字体检查显示样本：" + new string('字', 120);
                status.Text = message;
                Assert.AreEqual(message, tip.GetToolTip(status));
                Assert.AreEqual(message, status.AccessibleDescription);

                // 3、修改名称触发已有状态重置，验证旧检查结果不残留。
                //    同步显示不得截断或改写实际输入名称。
                string name = "示例字体名称_" + new string('A', 80);
                family.Text = name;
                Assert.AreEqual(name, family.Text);
                Assert.AreEqual(name, tip.GetToolTip(family));
                Assert.AreEqual("待检查", status.Text);
                Assert.AreEqual(status.Text, tip.GetToolTip(status));
                Assert.AreEqual(status.Text, status.AccessibleDescription);

                // 4、显式重复释放，确认提示引用清理且宿主控件正常结束生命周期。
                control.Dispose();
                control.Dispose();
                Assert.IsTrue(control.IsDisposed);
                Assert.IsNull(Field<ToolTip>(control, "_fontFeedbackTip"));
            }
        }

        /// <summary>核对多行文字输入、只读示例和完整反馈的显示契约。</summary>
        [TestMethod]
        public void Presentation_DistinguishesMultilineInputAndReadOnlySample()
        {
            using (var control = new TextPropertiesControl())
            {
                // 1、检查实际界面控件的排列关系和可见说明，不依赖窗口截图。
                var layout = Field<TableLayoutPanel>(control, "_contentLayout");
                var contentCaption = Field<Label>(control, "_contentCaption");
                var sampleCaption = Field<Label>(control, "_sampleCaption");
                var content = Field<TextBox>(control, "_content");
                var sample = Field<TextBox>(control, "_sample");
                Assert.AreEqual(5, layout.RowCount);
                Assert.AreEqual(0, layout.GetRow(contentCaption));
                Assert.AreEqual(1, layout.GetRow(content));
                Assert.AreEqual(2, layout.GetRow(sampleCaption));
                Assert.AreEqual(3, layout.GetRow(sample));
                Assert.AreEqual(contentCaption.Text, content.AccessibleName);
                Assert.AreEqual(sampleCaption.Text, sample.AccessibleName);
                Assert.IsInstanceOfType(contentCaption, typeof(MutedLabel));
                Assert.IsInstanceOfType(sampleCaption, typeof(MutedLabel));

                // 2、仅在控件内放入普通多行显示样本，检查主题及只读边界。
                //    不构造业务对象、不执行示例计算或属性提交。
                const string displayText = " 第一行\r\n\r\n第二行 ";
                content.Text = displayText;
                sample.Text = displayText;
                Assert.AreEqual(displayText, content.Text);
                Assert.AreEqual(displayText, sample.Text);
                Assert.IsTrue(content.Multiline);
                Assert.IsTrue(content.AcceptsReturn);
                Assert.IsFalse(content.ReadOnly);
                Assert.IsTrue(sample.Multiline);
                Assert.IsTrue(sample.ReadOnly);
                foreach (var box in new[] { content, sample })
                {
                    Assert.AreEqual(ScrollBars.Vertical, box.ScrollBars);
                    Assert.AreEqual(FireflyTheme.PrimaryButton, box.BackColor);
                    Assert.AreEqual(FireflyTheme.Text, box.ForeColor);
                    Assert.AreEqual(BorderStyle.FixedSingle, box.BorderStyle);
                }

                // 3、底部反馈保留完整人工状态文本，清空时不得留下过期提示。
                var status = Field<Label>(control, "_status");
                var tip = Field<ToolTip>(control, "_fontFeedbackTip");
                string feedback = "显示检查：" + new string('字', 120);
                status.Text = feedback;
                Assert.IsTrue(status.AutoEllipsis);
                Assert.AreEqual(feedback, tip.GetToolTip(status));
                Assert.AreEqual(feedback, status.AccessibleDescription);
                status.Text = string.Empty;
                Assert.AreEqual(string.Empty, tip.GetToolTip(status));
                Assert.AreEqual(string.Empty, status.AccessibleDescription);
                Assert.AreEqual(displayText, content.Text);
                Assert.AreEqual(displayText, sample.Text);
            }
        }

        /// <summary>验证文字属性窄面板的显示配置、固定说明完整提示及重复释放。</summary>
        [TestMethod]
        public void Presentation_NarrowPanelKeepsCaptionFeedback()
        {
            // 1、重复创建普通文字界面，核对同一提示组件负责固定说明及动态反馈。
            //    只验证显示配置，不触发对象计算或提交。
            for (int i = 0; i < 3; i++)
            {
                using (var control = new TextPropertiesControl())
                {
                    var tabs = Field<TabControl>(control, "_tabs");
                    var tip = Field<ToolTip>(control, "_fontFeedbackTip");
                    Assert.IsTrue(tabs.Multiline);
                    Assert.AreEqual(4, tabs.TabPages.Count);
                    foreach (TabPage page in tabs.TabPages)
                    {
                        Assert.IsTrue(page.AutoScroll);
                        Assert.AreEqual(FireflyTheme.ContentBack, page.BackColor);
                    }

                    // 2、核对四个内容布局的公共背景及固定说明的完整文字。
                    foreach (string name in new[] { "_contentLayout", "_fontLayout", "_shapeLayout", "_variableLayout" })
                        Assert.AreEqual(FireflyTheme.ContentBack, Field<TableLayoutPanel>(control, name).BackColor, name);
                    foreach (string name in new[] { "_contentCaption", "_sampleCaption", "_label_fontKind",
                        "_label_family", "_label_height", "_label_width", "_label_space", "_label_slant",
                        "_label_spacingMode", "_label_spacing", "_label_lineSpacing", "_label_alignment",
                        "_label_arrangement", "_label_fixedLength", "_label_shapeKind", "_label_diameter",
                        "_label_referenceAngle", "_label_angleLimit" })
                    {
                        var caption = Field<Label>(control, name);
                        Assert.IsTrue(caption.AutoEllipsis, name);
                        Assert.AreEqual(caption.Text, caption.AccessibleName, name);
                        Assert.AreEqual(caption.Text, tip.GetToolTip(caption), name);
                    }

                    // 3、程序化调整宽度后，保留页签和提示配置；不将属性断言当成 DPI 绘制验收。
                    foreach (int width in new[] { 320, 460 })
                    {
                        control.Width = width;
                        control.PerformLayout();
                        Assert.AreEqual(4, tabs.TabPages.Count);
                        Assert.IsTrue(tabs.Multiline);
                        Assert.AreSame(tip, Field<ToolTip>(control, "_fontFeedbackTip"));
                    }

                    // 4、同一组件随宿主释放，重复调用不保留提示字段。
                    control.Dispose();
                    control.Dispose();
                    Assert.IsTrue(control.IsDisposed);
                    Assert.IsNull(Field<ToolTip>(control, "_fontFeedbackTip"));
                }
            }
        }

        #endregion

        #region 私有方法

        /// <summary>读取设计器字段用于离线回归测试。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>直接调用绑定事件处理器。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method) =>
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });

        #endregion
    }
}
