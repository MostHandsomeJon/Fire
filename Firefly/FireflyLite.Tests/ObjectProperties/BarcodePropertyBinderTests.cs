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
    /// <summary>离线条码属性、码制切换与统一编辑会话回归测试。</summary>
    [TestClass]
    public sealed class BarcodePropertyBinderTests
    {
        #region 测试方法

        /// <summary>全部已登记码制的配置均可往返，不改变原稿身份。</summary>
        [TestMethod]
        public void Control_AllSymbologiesRoundTrip()
        {
            using (var control = new BarcodePropertiesControl())
            {
                foreach (BarcodeSymbology kind in Enum.GetValues(typeof(BarcodeSymbology)))
                {
                    var item = new BarcodeObject();
                    item.ChangeSymbology(kind);
                    control.LoadObject(item);
                    Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                    Assert.AreEqual(item.Id, copy.Id);
                    Assert.IsTrue(BarcodePropertyData.Equivalent(item, copy));
                }
            }
        }

        /// <summary>保留高精度请求、空串附属内容、变量片段及原始换行。</summary>
        [TestMethod]
        public void Control_FullConfigurationRoundTrip()
        {
            var item = new BarcodeObject();
            item.SetBarcodeProperties(" A\nB ",
                BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(QrErrorCorrection.H, 5, 0, QrEncodingMode.Byte)),
                new BarcodeAppearanceSettings(new BarcodeSizeSettings(0.123456789, 12, 30, 30),
                    new BarcodeQuietZone(1, 2, 3, 4), true),
                new HumanReadableTextSettings(false, new FontSettings(TextFontKind.Shx, "Test", true, true),
                    new TextLayoutSettings(2, 1, 0, 12, TextSpacingMode.ExtraGap, 1, 2,
                        TextAlignment.Right, TextArrangement.Vertical), 3, -4, 10, 2, ""),
                new VariableTextSettings(true, new[] { new VariableTextPart(TextSourceKind.Date, "sample", "A"),
                    new VariableTextPart(TextSourceKind.Literal, "", "B") }));
            using (var control = new BarcodePropertiesControl())
            {
                control.LoadObject(item);
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.IsTrue(BarcodePropertyData.Equivalent(item, copy));
                Assert.AreEqual("", copy.HumanReadableText.CustomText);
                Assert.AreEqual("AB", copy.GetPreviewContent());
            }
        }

        /// <summary>切换码制重建目标参数，保留其他输入及原对象。</summary>
        [TestMethod]
        public void Control_SwitchSymbologyIsolated()
        {
            var item = new BarcodeObject();
            item.SetBarcodeProperties(item.Content,
                BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(QrErrorCorrection.H, 5, 4)),
                item.Appearance, item.HumanReadableText, item.Variables);
            using (var control = new BarcodePropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_content").Text = "sample";
                var combo = Field<ComboBox>(control, "_symbology");
                combo.SelectedItem = BarcodeSymbology.Code39;
                Field<CheckBox>(control, "_code39Check").Checked = true;
                combo.SelectedItem = BarcodeSymbology.QrCode;
                Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
                Assert.AreEqual(QrErrorCorrection.M, copy.Encoding.Qr.ErrorCorrection);
                Assert.IsNull(copy.Encoding.Qr.Version);
                Assert.IsNull(copy.Encoding.Linear);
                Assert.AreEqual("sample", copy.Content);
                Assert.AreEqual(QrErrorCorrection.H, item.Encoding.Qr.ErrorCorrection);
            }
        }

        /// <summary>固定尺寸必须成对设置，非法整数请求不得提交。</summary>
        [TestMethod]
        public void Control_RejectsInvalidPairsAndInteger()
        {
            var item = new BarcodeObject();
            item.ChangeSymbology(BarcodeSymbology.QrCode);
            using (var control = new BarcodePropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_fixedWidth").Text = "30";
                Assert.IsFalse(control.TryBuild(item, out var invalid, out var error));
                Assert.IsNull(invalid);
                control.LoadObject(item);
                Field<TextBox>(control, "_qrMask").Text = "8";
                Assert.IsFalse(control.TryBuild(item, out invalid, out error));
                control.LoadObject(item);
                Field<TextBox>(control, "_qrVersion").Text = "1.5";
                Assert.IsFalse(control.TryBuild(item, out invalid, out error));
                Assert.IsNull(item.Encoding.Qr.Version);
            }
        }

        /// <summary>默认静区不同于显式零留白，自定义空串不同于原始内容。</summary>
        [TestMethod]
        public void Control_OptionalSemantics()
        {
            var item = new BarcodeObject();
            using (var control = new BarcodePropertiesControl())
            {
                control.LoadObject(item);
                Assert.IsTrue(control.TryBuild(item, out var original, out var error), error);
                Assert.IsNull(original.Appearance.QuietZone);
                Assert.IsNull(original.HumanReadableText.CustomText);
                Field<CheckBox>(control, "_quietEnabled").Checked = true;
                Field<CheckBox>(control, "_customEnabled").Checked = true;
                Assert.IsTrue(control.TryBuild(item, out var copy, out error), error);
                Assert.AreEqual(0.0, copy.Appearance.QuietZone.Left);
                Assert.AreEqual("", copy.HumanReadableText.CustomText);
                Assert.IsFalse(BarcodePropertyData.Equivalent(item, copy));
            }
        }

        /// <summary>未修改直接应用不更新版本，专属提交不覆盖其他页面草稿。</summary>
        [TestMethod]
        public void Binder_NoOpAndIndependentCommit()
        {
            var item = new BarcodeObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Invoke(binder, "OnBarcodeApply");
                Assert.AreEqual(1L, items.Revision);
                panel.ObjectName = "未提交名称";
                Field<TextBox>(panel.BarcodePanel, "_content").Text = "new sample";
                Invoke(binder, "OnBarcodeApply");
                Assert.AreEqual(2L, items.Revision);
                Assert.AreEqual("new sample", ((BarcodeObject)items.GetSnapshot()[0]).Content);
                Assert.AreEqual(item.Name, items.GetSnapshot()[0].Name);
                Assert.AreEqual("未提交名称", panel.ObjectName);
            }
        }

        /// <summary>位置提交后仍可应用原有条码内容草稿，位置不会回退。</summary>
        [TestMethod]
        public void Binder_PositionPreservesBarcodeDraft()
        {
            var item = new BarcodeObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.BarcodePanel, "_content").Text = "draft";
                var x = Field<object>(panel.PositionPanel, "_x");
                x.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(x, new object[] { 12m, true });
                Invoke(binder, "OnPositionApply");
                Assert.AreEqual(12.0, ((BarcodeObject)items.GetSnapshot()[0]).Position.X);
                Invoke(binder, "OnBarcodeApply");
                var saved = (BarcodeObject)items.GetSnapshot()[0];
                Assert.AreEqual(12.0, saved.Position.X);
                Assert.AreEqual("draft", saved.Content);
            }
        }

        /// <summary>过期会话拒绝提交，取消恢复最新对象及码制。</summary>
        [TestMethod]
        public void Binder_RejectStaleAndCancel()
        {
            var item = new BarcodeObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.BarcodePanel, "_content").Text = "stale";
                var edit = items.BeginEdit(item.Id);
                ((BarcodeObject)edit.Draft).ChangeSymbology(BarcodeSymbology.DataMatrix);
                Assert.IsTrue(items.TryApply(edit));
                Invoke(binder, "OnBarcodeApply");
                Assert.IsNotNull(binder.LastError);
                Assert.AreEqual(2L, items.Revision);
                Invoke(binder, "OnSpecificCancel");
                Assert.AreEqual(BarcodeSymbology.DataMatrix,
                    Field<ComboBox>(panel.BarcodePanel, "_symbology").SelectedItem);
                Assert.AreEqual(item.Content, Field<TextBox>(panel.BarcodePanel, "_content").Text);
            }
        }

        /// <summary>核对条码属性界面的公共显示主题及只读示例配置，不执行编码或业务操作。</summary>
        [TestMethod]
        public void Presentation_UsesSharedThemeForBarcodePanel()
        {
            using (var control = new BarcodePropertiesControl())
            {
                // 1、检查实际控件的外壳背景与共享字体，避免独立配色或局部字体资源。
                Assert.AreEqual(FireflyTheme.ContentBack, control.BackColor);
                Assert.AreEqual(FireflyTheme.Text, control.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, control.Font.Name);
                Assert.AreEqual(FireflyTheme.ContentBack, Field<TableLayoutPanel>(control, "_root").BackColor);

                // 2、按设计器字段核对既有页签顺序、换行配置和内容背景。
                //    不通过显示文字推断对象类型，也不触发任何属性提交。
                var tabs = Field<TabControl>(control, "_tabs");
                Assert.IsInstanceOfType(tabs, typeof(PageTabControl));
                Assert.IsTrue(tabs.Multiline);
                Assert.AreEqual(5, tabs.TabPages.Count);
                var names = new[] { "content", "encoding", "appearance", "human", "variable" };
                for (int i = 0; i < names.Length; i++)
                {
                    var page = Field<TabPage>(control, "_" + names[i] + "Tab");
                    Assert.AreSame(page, tabs.TabPages[i]);
                    Assert.AreEqual(FireflyTheme.ContentBack, page.BackColor);
                    Assert.IsTrue(page.AutoScroll);
                    Assert.AreEqual(FireflyTheme.ContentBack,
                        Field<TableLayoutPanel>(control, "_" + names[i] + "Layout").BackColor);
                }

                // 3、主、次操作按钮沿用公共控件及辅助访问名称。
                var apply = Field<Button>(control, "_apply");
                var preview = Field<Button>(control, "_previewButton");
                var fontCheck = Field<Button>(control, "_fontCheck");
                Assert.IsInstanceOfType(apply, typeof(PrimaryButton));
                Assert.IsInstanceOfType(preview, typeof(SecondaryButton));
                Assert.IsInstanceOfType(fontCheck, typeof(SecondaryButton));
                foreach (var button in new[] { apply, preview, fontCheck })
                {
                    Assert.AreEqual(button.Text, button.AccessibleName);
                    Assert.AreEqual(FireflyTheme.UiFont.Name, button.Font.Name);
                }

                // 4、验证普通人工示例表格的显示色及原有只读文本配置。
                //    此处仅检查控件属性，不执行编码计算，不代替实际 Windows 绘制验收。
                var grid = Field<DataGridView>(control, "_variables");
                Assert.IsFalse(grid.EnableHeadersVisualStyles);
                Assert.AreEqual(FireflyTheme.ContentBack, grid.BackgroundColor);
                Assert.AreEqual(FireflyTheme.GridLine, grid.GridColor);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderText, grid.ColumnHeadersDefaultCellStyle.ForeColor);
                Assert.AreEqual(FireflyTheme.SelectionBack, grid.DefaultCellStyle.SelectionBackColor);
                Assert.AreEqual(FireflyTheme.SelectionText, grid.DefaultCellStyle.SelectionForeColor);
                Assert.AreEqual(FireflyTheme.GridRowAlt, grid.AlternatingRowsDefaultCellStyle.BackColor);
                Assert.AreEqual(3, grid.Columns.Count);
                Assert.IsTrue(Field<TextBox>(control, "_sample").ReadOnly);
            }
        }

        /// <summary>验证固定属性说明的公共文字色、完整提示及组件释放；仅检查界面显示。</summary>
        [TestMethod]
        public void Presentation_FixedCaptionsKeepFullDescription()
        {
            // 1、重复创建属性面板，验证每个面板独立拥有提示组件。
            //    不构造对象、不更改属性值，也不执行编码或提交。
            for (int i = 0; i < 3; i++)
            {
                using (var control = new BarcodePropertiesControl())
                {
                    var tip = Field<ToolTip>(control, "_captionTip");
                    Assert.IsNotNull(tip);
                    var names = new[]
                    {
                        "_label_symbology",
                        "_label_code39Gap",
                        "_label_qrCorrection",
                        "_label_qrMode",
                        "_label_qrVersion",
                        "_label_qrMask",
                        "_label_rows",
                        "_label_columns",
                        "_label_pdfCorrection",
                        "_label_module",
                        "_label_barHeight",
                        "_label_fixedWidth",
                        "_label_fixedHeight",
                        "_label_left",
                        "_label_right",
                        "_label_top",
                        "_label_bottom",
                        "_label_fontKind",
                        "_label_family",
                        "_label_height",
                        "_label_width",
                        "_label_space",
                        "_label_slant",
                        "_label_spacingMode",
                        "_label_spacing",
                        "_label_lineSpacing",
                        "_label_alignment",
                        "_label_arrangement",
                        "_label_offsetX",
                        "_label_offsetY",
                        "_label_humanWidth",
                        "_label_humanHeight",
                        "_label_custom"
                    };

                    // 2、检查完整原文、辅助访问名称及公共说明文字颜色。
                    foreach (string name in names)
                    {
                        var caption = Field<Label>(control, name);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(caption.Text), name);
                        Assert.IsTrue(caption.AutoEllipsis, name);
                        Assert.AreEqual(FireflyTheme.MutedText, caption.ForeColor, name);
                        Assert.AreEqual(caption.Text, caption.AccessibleName, name);
                        Assert.AreEqual(caption.Text, tip.GetToolTip(caption), name);
                    }

                    // 3、宽度变化只检查提示配置及组件身份，不将其当作实际绘制验收。
                    foreach (int width in new[] { 320, 460 })
                    {
                        control.Width = width;
                        control.PerformLayout();
                        Assert.AreSame(tip, Field<ToolTip>(control, "_captionTip"));
                    }

                    // 4、重复释放后清除独占提示及容器引用，应用共享字体仍可使用。
                    control.Dispose();
                    control.Dispose();
                    Assert.IsTrue(control.IsDisposed);
                    Assert.IsNull(Field<ToolTip>(control, "_captionTip"));
                    Assert.IsNull(Field<System.ComponentModel.IContainer>(control, "components"));
                }

                Assert.IsTrue(TextRenderer.MeasureText("属性说明", FireflyTheme.UiFont).Width > 0);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>读取设计器字段以核对实际输入控件。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>直接调用绑定事件处理器，非完整窗体交互测试。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method) =>
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });

        #endregion
    }
}
