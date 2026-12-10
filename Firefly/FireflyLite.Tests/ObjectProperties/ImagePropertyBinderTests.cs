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
    /// <summary>统一图片原稿配置及离线绑定测试，不读取文件。</summary>
    [TestClass]
    public sealed class ImagePropertyBinderTests
    {
        #region 测试方法

        /// <summary>无资源和两类资源完整配置往返。</summary>
        [TestMethod]
        public void Control_RoundTrip()
        {
            var item = new ImageObject();
            using (var control = new ImagePropertiesControl())
            {
                AssertRoundTrip(control, item);
                item.ReplaceAsset(Asset(ImageAssetFormat.Png));
                item.SetDisplay(new ImageDisplaySettings(20, 15, false, 0.123456789));
                item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary, true, 0.123456789, -0.5, 123));
                AssertRoundTrip(control, item);
                item.ReplaceAsset(Asset(ImageAssetFormat.Svg));
                item.SetVector(new VectorImageSettings(false, false, new[] { " Layer 1 ", "Layer 2" }));
                AssertRoundTrip(control, item);
            }
        }

        /// <summary>资源暂存、跨类别切换及清除不直接修改原稿。</summary>
        [TestMethod]
        public void Control_StageAndClear()
        {
            var item = new ImageObject();
            item.ReplaceAsset(Asset(ImageAssetFormat.Png));
            using (var control = new ImagePropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_brightness").Text = "0.5";
                Assert.IsTrue(control.TryStageAsset(item, Asset(ImageAssetFormat.Jpeg), out var error), error);
                Assert.IsTrue(control.TryBuild(item, out var raster, out error), error);
                Assert.AreEqual(0.5, raster.Raster.Brightness);
                Assert.IsTrue(control.TryStageAsset(item, Asset(ImageAssetFormat.Svg), out error), error);
                Assert.IsTrue(control.TryBuild(item, out var vector, out error), error);
                Assert.IsNull(vector.Raster);
                Assert.IsNotNull(vector.Vector);
                Assert.IsTrue(control.TryStageAsset(item, null, out error), error);
                Assert.IsTrue(control.TryBuild(item, out var empty, out error), error);
                Assert.IsFalse(empty.HasAsset);
                Assert.AreEqual(ImageAssetFormat.Png, item.Asset.Format);
            }
        }

        /// <summary>替换矢量内容版本后不保留旧图层。</summary>
        [TestMethod]
        public void Control_VectorNewContentClearsLayers()
        {
            var item = new ImageObject();
            var asset = Asset(ImageAssetFormat.Svg);
            item.ReplaceAsset(asset);
            item.SetVector(new VectorImageSettings(false, false, new[] { "Layer" }));
            using (var control = new ImagePropertiesControl())
            {
                control.LoadObject(item);
                var next = new ImageAssetReference(asset.ResourceId, Guid.NewGuid(), asset.FileName, asset.Format);
                Assert.IsTrue(control.TryStageAsset(item, next, out var error), error);
                Assert.IsTrue(control.TryBuild(item, out var copy, out error), error);
                Assert.AreEqual(0, copy.Vector.SelectedLayers.Count);
                Assert.IsFalse(copy.Vector.PreserveSourceColors);
                Assert.AreEqual(1, item.Vector.SelectedLayers.Count);
            }
        }

        /// <summary>非法配置不生成候选，也不静默丢弃草稿。</summary>
        [TestMethod]
        public void Control_InvalidDraft()
        {
            var item = new ImageObject();
            item.ReplaceAsset(Asset(ImageAssetFormat.Png));
            using (var control = new ImagePropertiesControl())
            {
                control.LoadObject(item);
                Field<TextBox>(control, "_opacity").Text = "2";
                Assert.IsFalse(control.TryBuild(item, out var copy, out var error));
                Assert.IsNull(copy);
                Assert.IsFalse(control.TryStageAsset(item, Asset(ImageAssetFormat.Svg), out error));
                Assert.AreEqual("2", Field<TextBox>(control, "_opacity").Text);
                Assert.AreEqual(1.0, item.Display.Opacity);
            }
        }

        /// <summary>宿主回调只暂存资源，应用后才修改集合；取消恢复正式引用。</summary>
        [TestMethod]
        public void Binder_StageCommitCancel()
        {
            var item = new ImageObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                ImageAssetRequestEventArgs requested = null;
                binder.ImageAssetRequested += (sender, args) => requested = args;
                Invoke(binder, "OnImageAssetRequested");
                Assert.IsNotNull(requested);
                var asset = Asset(ImageAssetFormat.Png);
                Assert.IsTrue(binder.TryStageImageAsset(requested, asset));
                Assert.IsFalse(((ImageObject)items.GetSnapshot()[0]).HasAsset);
                Invoke(binder, "OnImageApply");
                Assert.AreEqual(asset.ResourceId, ((ImageObject)items.GetSnapshot()[0]).Asset.ResourceId);
                Assert.AreEqual(2L, items.Revision);
                Assert.IsFalse(binder.TryStageImageAsset(requested, null));
                Invoke(binder, "OnImageAssetRequested");
                Assert.IsTrue(binder.TryStageImageAsset(requested, null));
                Invoke(binder, "OnSpecificCancel");
                Invoke(binder, "OnImageApply");
                Assert.AreEqual(2L, items.Revision);
            }
        }

        /// <summary>跨对象及无宿主请求不能虚构资源。</summary>
        [TestMethod]
        public void Binder_RejectsWrongObjectAndMissingHost()
        {
            var a = new ImageObject();
            var b = new ImageObject();
            var items = new ObjectCollection();
            items.Add(a);
            items.Add(b);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                Invoke(binder, "OnImageAssetRequested");
                Assert.IsNotNull(binder.LastError);
                var stamp = new ImageAssetRequestEventArgs(items.BeginEdit(a.Id).BaseVersion);
                binder.Bind(b.Id);
                Assert.IsFalse(binder.TryStageImageAsset(stamp, Asset(ImageAssetFormat.Svg)));
                Assert.AreEqual(2L, items.Revision);
            }
        }

        /// <summary>公共比例锁可独立提交，图片不透明度草稿不被覆盖。</summary>
        [TestMethod]
        public void Binder_RatioAndOpacityIndependent()
        {
            var item = new ImageObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.ImagePanel, "_opacity").Text = "0.5";
                panel.PositionPanel.KeepAspectRatio = false;
                Invoke(binder, "OnPositionApply");
                Assert.IsFalse(((ImageObject)items.GetSnapshot()[0]).Display.LockAspectRatio);
                Assert.AreEqual(2L, items.Revision);
                Invoke(binder, "OnImageApply");
                var saved = (ImageObject)items.GetSnapshot()[0];
                Assert.AreEqual(0.5, saved.Display.Opacity);
                Assert.IsFalse(saved.Display.LockAspectRatio);
                Assert.AreEqual(3L, items.Revision);
                panel.PositionPanel.KeepAspectRatio = true;
                Invoke(binder, "OnPositionCancel");
                Assert.IsFalse(panel.PositionPanel.KeepAspectRatio);
            }
        }

        /// <summary>正式图片比例锁装载及重绑定不产生虚假草稿，实际切换仍受保护。</summary>
        [TestMethod]
        public void Binder_RatioBaselineTracksFormalImageOnRebind()
        {
            var item = new ImageObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                // 1、装入正式原稿后，所有属性页均应无待提交输入。
                binder.Bind(item.Id);
                Assert.IsTrue(panel.PositionPanel.KeepAspectRatio);
                Assert.IsFalse(panel.PositionPanel.HasPendingValues);
                Assert.IsFalse(binder.HasPendingEdits);

                // 2、实际改变比例锁必须被识别，取消后恢复正式状态。
                panel.PositionPanel.KeepAspectRatio = false;
                Assert.IsTrue(binder.HasPendingEdits);
                Invoke(binder, "OnPositionCancel");
                Assert.IsTrue(panel.PositionPanel.KeepAspectRatio);
                Assert.IsFalse(binder.HasPendingEdits);

                // 3、提交并重绑定后使用新的比例基线，不沿用旧对象显示状态。
                panel.PositionPanel.KeepAspectRatio = false;
                Invoke(binder, "OnPositionApply");
                binder.Bind(item.Id);
                Assert.IsFalse(panel.PositionPanel.KeepAspectRatio);
                Assert.IsFalse(panel.PositionPanel.HasPendingValues);
                Assert.IsFalse(binder.HasPendingEdits);
                Assert.IsTrue(items.TryUndo());
                binder.Bind(item.Id);
                Assert.IsTrue(panel.PositionPanel.KeepAspectRatio);
                Assert.IsFalse(binder.HasPendingEdits);
            }
        }

        /// <summary>公共尺寸提交后专属配置不回写旧宽高。</summary>
        [TestMethod]
        public void Binder_ResizeDoesNotLoseImageDraft()
        {
            var item = new ImageObject();
            var items = new ObjectCollection();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                Field<TextBox>(panel.ImagePanel, "_opacity").Text = "0.25";
                panel.PositionPanel.KeepAspectRatio = false;
                var width = Field<object>(panel.PositionPanel, "_width");
                width.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(width, new object[] { 20m, true });
                Invoke(binder, "OnPositionApply");
                Invoke(binder, "OnImageApply");
                var saved = (ImageObject)items.GetSnapshot()[0];
                Assert.AreEqual(20.0, saved.Display.Width);
                Assert.AreEqual(10.0, saved.Display.Height);
                Assert.AreEqual(0.25, saved.Display.Opacity);
            }
        }

        /// <summary>核对图片属性面板的公共显示样式及只读资源信息配置。</summary>
        [TestMethod]
        public void Presentation_UsesSharedThemeForImagePanel()
        {
            using (var control = new ImagePropertiesControl())
            {
                // 1、检查真实控件的外壳背景及共享字体，不装入业务对象或读取图片文件。
                Assert.AreEqual(FireflyTheme.ContentBack, control.BackColor);
                Assert.AreEqual(FireflyTheme.Text, control.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, control.Font.Name);
                Assert.AreEqual(FireflyTheme.ContentBack, Field<TableLayoutPanel>(control, "_root").BackColor);

                // 2、初始仅显示资源页；暂时移出的两个页签仍采用同一主题。
                //    直接核对设计器字段，不触发资源切换或图像处理。
                var tabs = Field<TabControl>(control, "_tabs");
                Assert.IsInstanceOfType(tabs, typeof(PageTabControl));
                Assert.IsTrue(tabs.Multiline);
                Assert.AreEqual("图片属性页签", tabs.AccessibleName);
                Assert.AreEqual(1, tabs.TabPages.Count);
                Assert.AreSame(Field<TabPage>(control, "_resourceTab"), tabs.TabPages[0]);
                foreach (string name in new[] { "resource", "raster", "vector" })
                {
                    var page = Field<TabPage>(control, "_" + name + "Tab");
                    Assert.AreEqual(FireflyTheme.ContentBack, page.BackColor);
                    Assert.AreEqual(page.Text, page.AccessibleName);
                    Assert.IsTrue(page.AutoScroll);
                    Assert.AreEqual(FireflyTheme.ContentBack,
                        Field<TableLayoutPanel>(control, "_" + name + "Layout").BackColor);
                }

                // 3、验证公共按钮的实际类型、辅助访问名称及字体，不触发点击操作。
                var apply = Field<Button>(control, "_apply");
                var select = Field<Button>(control, "_select");
                var clear = Field<Button>(control, "_clear");
                Assert.IsInstanceOfType(apply, typeof(PrimaryButton));
                Assert.IsInstanceOfType(select, typeof(SecondaryButton));
                Assert.IsInstanceOfType(clear, typeof(SecondaryButton));
                foreach (var button in new[] { apply, select, clear })
                {
                    Assert.AreEqual(button.Text, button.AccessibleName);
                    Assert.AreEqual(FireflyTheme.UiFont.Name, button.Font.Name);
                }

                // 4、资源文字只读且支持多行滚动；表格仅检查显示配置和原列数。
                var resource = Field<TextBox>(control, "_resource");
                Assert.IsTrue(resource.ReadOnly);
                Assert.IsTrue(resource.Multiline);
                Assert.AreEqual(ScrollBars.Vertical, resource.ScrollBars);
                Assert.AreEqual(FireflyTheme.PrimaryButton, resource.BackColor);
                Assert.AreEqual(FireflyTheme.Text, resource.ForeColor);
                Assert.AreEqual(BorderStyle.FixedSingle, resource.BorderStyle);
                var grid = Field<DataGridView>(control, "_layers");
                Assert.IsFalse(grid.EnableHeadersVisualStyles);
                Assert.AreEqual(FireflyTheme.ContentBack, grid.BackgroundColor);
                Assert.AreEqual(FireflyTheme.GridLine, grid.GridColor);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                Assert.AreEqual(FireflyTheme.GridHeaderText, grid.ColumnHeadersDefaultCellStyle.ForeColor);
                Assert.AreEqual(FireflyTheme.SelectionBack, grid.DefaultCellStyle.SelectionBackColor);
                Assert.AreEqual(FireflyTheme.SelectionText, grid.DefaultCellStyle.SelectionForeColor);
                Assert.AreEqual(FireflyTheme.GridRowAlt, grid.AlternatingRowsDefaultCellStyle.BackColor);
                Assert.AreEqual(1, grid.Columns.Count);
                // 本测试仅验证控件属性，实际 Windows 绘制和 DPI 效果仍需实测。
            }
        }

        /// <summary>验证图片只读资源说明的初始状态、布局及长文本显示配置。</summary>
        [TestMethod]
        public void Presentation_ResourceInformationKeepsReadableText()
        {
            using (var control = new ImagePropertiesControl())
            {
                // 1、核对资源信息标题及各控件的显示位置。
                //    不装入对象、不选择资源、不读取真实文件。
                var layout = Field<TableLayoutPanel>(control, "_resourceLayout");
                var caption = Field<Label>(control, "_resourceCaption");
                var resource = Field<TextBox>(control, "_resource");
                Assert.AreEqual(6, layout.RowCount);
                Assert.AreEqual(0, layout.GetRow(caption));
                Assert.AreEqual(1, layout.GetRow(resource));
                Assert.AreEqual(2, layout.GetRow(Field<Button>(control, "_select")));
                Assert.AreEqual(3, layout.GetRow(Field<Button>(control, "_clear")));
                Assert.AreEqual(4, layout.GetRow(Field<Label>(control, "_hint")));
                Assert.AreEqual(5, layout.GetRow(Field<TextBox>(control, "_opacity")));
                Assert.IsInstanceOfType(caption, typeof(MutedLabel));
                Assert.AreEqual(FireflyTheme.MutedText, caption.ForeColor);
                Assert.AreEqual(caption.Text, caption.AccessibleName);
                Assert.AreEqual(caption.Text, resource.AccessibleName);
                Assert.AreEqual("尚未选择资源", resource.Text);
                Assert.IsFalse(string.IsNullOrWhiteSpace(resource.AccessibleDescription));

                // 2、仅写入人工显示样本，模拟较长名称及多行资源说明。
                //    检查完整文字保留，不将文件后缀或显示文本当作真实格式验证结果。
                string description = new string('名', 120) + ".png" + Environment.NewLine +
                    "格式：PNG（人工样本）" + Environment.NewLine + "原始宽高比：未知";
                resource.Text = description;
                Assert.AreEqual(description, resource.Text);
                Assert.IsTrue(resource.ReadOnly);
                Assert.IsTrue(resource.Multiline);
                Assert.IsTrue(resource.WordWrap);
                Assert.AreEqual(ScrollBars.Vertical, resource.ScrollBars);
                Assert.AreEqual(FireflyTheme.PrimaryButton, resource.BackColor);
                Assert.AreEqual(FireflyTheme.Text, resource.ForeColor);

                // 3、固定说明采用共享次要文字颜色，缩窄面板时保留原始显示内容。
                //    此处仅核对显示属性，实际换行、滚动及 DPI 效果需桌面验收。
                foreach (string name in new[] { "_hint", "_layerHint" })
                {
                    var hint = Field<Label>(control, name);
                    Assert.AreEqual(FireflyTheme.MutedText, hint.ForeColor);
                    Assert.IsTrue(hint.AutoEllipsis);
                    Assert.AreEqual(hint.Text, hint.AccessibleName);
                }
                foreach (int width in new[] { 320, 460 })
                {
                    control.Width = width;
                    control.PerformLayout();
                    Assert.AreEqual(description, resource.Text);
                    Assert.IsTrue(resource.ReadOnly);
                }
            }
        }

        /// <summary>验证只读资源说明与完整文字提示同步，清空后不残留上一条说明。</summary>
        [TestMethod]
        public void Presentation_ResourceFeedbackKeepsFullText()
        {
            using (var control = new ImagePropertiesControl())
            {
                // 1、获取实际控件，检查初始只读状态。
                var resource = Field<TextBox>(control, "_resource");
                var tip = Field<ToolTip>(control, "_feedbackTip");

                Assert.IsNotNull(tip);
                Assert.IsTrue(resource.ReadOnly);
                Assert.AreEqual(resource.Text, tip.GetToolTip(resource));
                Assert.AreEqual(resource.Text, resource.AccessibleDescription);

                // 2、写入人工显示样本，不访问图片文件或业务对象。
                string description = new string('名', 120) + ".png" +
                    Environment.NewLine + "格式：PNG（测试样本）";

                resource.Text = description;

                Assert.AreEqual(description, resource.Text);
                Assert.AreEqual(description, tip.GetToolTip(resource));
                Assert.AreEqual(description, resource.AccessibleDescription);

                // 3、模拟在长文本末尾阅读后更换说明，检查已创建句柄时的阅读位置。
                Assert.AreNotEqual(IntPtr.Zero, resource.Handle);
                resource.Select(description.Length, 0);
                string replacement = "另一条人工资源说明" + Environment.NewLine + "仅供界面测试";
                resource.Text = replacement;

                Assert.AreEqual(0, resource.SelectionStart);
                Assert.AreEqual(0, resource.SelectionLength);
                Assert.AreEqual(replacement, tip.GetToolTip(resource));
                Assert.AreEqual(replacement, resource.AccessibleDescription);

                // 4、清空说明，验证不会保留上一条提示。
                resource.Text = string.Empty;

                Assert.AreEqual(string.Empty, tip.GetToolTip(resource));
                Assert.AreEqual(string.Empty, resource.AccessibleDescription);
                Assert.IsTrue(resource.ReadOnly);
            }
        }

        /// <summary>验证资源说明准确标注声明信息，且切换或清空时不保留旧资源文字。</summary>
        [TestMethod]
        public void Presentation_ResourceMetadataIsReferenceOnly()
        {
            using (var control = new ImagePropertiesControl())
            {
                // 1、仅构造人工资源引用，不读取文件，不生成预览。
                var firstAsset = new ImageAssetReference(
                    Guid.NewGuid(), Guid.NewGuid(), "metadata-first.png", ImageAssetFormat.Png);
                var secondAsset = new ImageAssetReference(
                    Guid.NewGuid(), Guid.NewGuid(), "metadata-second.png", ImageAssetFormat.Png, 2.0);
                var first = new ImageObject();
                first.ReplaceAsset(firstAsset);
                var second = new ImageObject();
                second.ReplaceAsset(secondAsset);

                var resource = Field<TextBox>(control, "_resource");
                var tip = Field<ToolTip>(control, "_feedbackTip");

                // 2、核对现有只读说明的身份、版本及未知宽高比。
                control.LoadObject(first);
                StringAssert.Contains(resource.Text, "文件名：" + firstAsset.FileName);
                StringAssert.Contains(resource.Text, "声明格式：" + firstAsset.Format);
                StringAssert.Contains(resource.Text, "资源 ID：" + firstAsset.ResourceId);
                StringAssert.Contains(resource.Text, "内容版本：" + firstAsset.ContentVersion);
                StringAssert.Contains(resource.Text, "原始宽高比（非显示尺寸）：未知");
                StringAssert.Contains(resource.Text, "不代表文件已读取或预览成功");
                Assert.AreEqual(resource.Text, tip.GetToolTip(resource));

                // 3、切换人工资源引用，检查旧内容及旧提示均被替换。
                control.LoadObject(second);
                StringAssert.Contains(resource.Text, secondAsset.ResourceId.ToString());
                StringAssert.Contains(resource.Text, secondAsset.ContentVersion.ToString());
                Assert.IsFalse(resource.Text.Contains(firstAsset.ResourceId.ToString()));
                Assert.IsFalse(resource.Text.Contains(firstAsset.ContentVersion.ToString()));
                Assert.IsFalse(resource.Text.Contains("：未知"));
                Assert.AreEqual(resource.Text, tip.GetToolTip(resource));

                // 4、无资源对象不应保留上一次显示内容。
                control.LoadObject(new ImageObject());
                Assert.AreEqual("尚未选择资源", resource.Text);
                Assert.AreEqual(resource.Text, tip.GetToolTip(resource));
                Assert.AreEqual(resource.Text, resource.AccessibleDescription);
                Assert.IsTrue(resource.ReadOnly);
            }
        }

        /// <summary>
        /// 验证普通只读资源区域在模拟缩放后的布局及文字完整性。
        /// 使用真实 WinForms 窗口，但不代表 Windows 实际显示器 DPI 或跨屏验收。
        /// </summary>
        [TestMethod]
        public void Presentation_ReadOnlyResourceSurvivesSimulatedScaling()
        {
            // 1、每个比例使用独立窗口，避免连续缩放误差累积。
            foreach (float factor in new[] { 1.0F, 1.25F, 1.5F, 2.0F })
            {
                using (var host = new Form())
                using (var control = new ImagePropertiesControl())
                {
                    // 2、明确采用程序化缩放，不冒充实际系统 DPI。
                    host.AutoScaleMode = AutoScaleMode.None;
                    host.StartPosition = FormStartPosition.Manual;
                    host.Location = new System.Drawing.Point(-5000, 0);
                    host.ShowInTaskbar = false;
                    host.ClientSize = new System.Drawing.Size(
                        (int)(320 * factor), (int)(460 * factor));
                    control.AutoScaleMode = AutoScaleMode.None;
                    control.Scale(new System.Drawing.SizeF(factor, factor));
                    control.Dock = DockStyle.Fill;
                    host.Controls.Add(control);

                    // 3、仅写入人工资源说明，不访问图片文件或触发处理。
                    var resource = Field<TextBox>(control, "_resource");
                    var caption = Field<Label>(control, "_resourceCaption");
                    var layout = Field<TableLayoutPanel>(control, "_resourceLayout");
                    var page = Field<TabPage>(control, "_resourceTab");
                    var tip = Field<ToolTip>(control, "_feedbackTip");
                    string sample = "人工资源说明：" + new string('名', 120) +
                        Environment.NewLine + "内容版本：测试样本";
                    resource.Text = sample;

                    // 4、创建实际窗口句柄并检查资源区域布局，不执行任何业务操作。
                    host.Show();
                    host.PerformLayout();
                    page.PerformLayout();
                    layout.PerformLayout();
                    string context = "模拟缩放：" + factor;
                    Assert.IsTrue(resource.IsHandleCreated, context);
                    Assert.IsTrue(resource.Width > 0 && resource.Height > 0, context);
                    Assert.IsTrue(caption.Bottom <= resource.Top, context);
                    Assert.AreSame(layout, resource.Parent, context);
                    Assert.IsTrue(page.AutoScroll, context);
                    Assert.IsTrue(resource.ReadOnly && resource.Multiline && resource.WordWrap, context);
                    Assert.AreEqual(ScrollBars.Vertical, resource.ScrollBars, context);
                    Assert.AreEqual(sample, resource.Text, context);
                    Assert.AreEqual(sample, tip.GetToolTip(resource), context);
                    Assert.AreEqual(sample, resource.AccessibleDescription, context);
                }
            }
        }

        /// <summary>验证双图浏览布局断点在不同显示器 DPI 下保持相同逻辑宽度。</summary>
        [TestMethod]
        public void StaticImageComparison_UsesStableLogicalWidthAcrossDpi()
        {
            // 1、96 DPI 下以 720 逻辑像素作为左右并排断点。
            Assert.IsFalse(InvokeSideBySideBreakpoint(719, 96));
            Assert.IsTrue(InvokeSideBySideBreakpoint(720, 96));

            // 2、120 DPI 下断点应按比例换算为 900 设备像素。
            Assert.IsFalse(InvokeSideBySideBreakpoint(899, 120));
            Assert.IsTrue(InvokeSideBySideBreakpoint(900, 120));

            // 3、144 DPI 下断点应按比例换算为 1080 设备像素。
            Assert.IsFalse(InvokeSideBySideBreakpoint(1079, 144));
            Assert.IsTrue(InvokeSideBySideBreakpoint(1080, 144));

            // 4、192 DPI 下断点应按比例换算为 1440 设备像素。
            Assert.IsFalse(InvokeSideBySideBreakpoint(1439, 192));
            Assert.IsTrue(InvokeSideBySideBreakpoint(1440, 192));

            // 5、无效 DPI 回退到 96 DPI；无可用宽度时采用窄屏布局。
            Assert.IsFalse(InvokeSideBySideBreakpoint(719, 0));
            Assert.IsFalse(InvokeSideBySideBreakpoint(0, 144));
        }

        /// <summary>验证双图浏览在窗口缩窄和放宽时切换布局且不重建预览控件。</summary>
        [TestMethod]
        public void StaticImageComparison_ResizeSwitchesLayoutAndKeepsPreviewInstances()
        {
            using (var host = new Form())
            using (var comparison = new StaticImageComparisonControl())
            {
                // 1、创建真实 WinForms 容器并记录两份预览控件身份。
                host.StartPosition = FormStartPosition.Manual;
                host.Location = new System.Drawing.Point(-5000, 0);
                host.ShowInTaskbar = false;
                host.ClientSize = new System.Drawing.Size(680, 480);
                comparison.Dock = DockStyle.Fill;
                host.Controls.Add(comparison);

                var primary = comparison.PrimaryPreview;
                var secondary = comparison.SecondaryPreview;
                var compare = Field<CheckBox>(comparison, "_compare");
                var views = Field<TableLayoutPanel>(comparison, "_views");

                // 2、打开双图显示，窄窗口应采用上下布局。
                host.Show();
                compare.Checked = true;
                host.PerformLayout();
                comparison.PerformLayout();
                views.PerformLayout();

                var narrowPosition = views.GetCellPosition(secondary);
                Assert.AreEqual(0, narrowPosition.Column);
                Assert.AreEqual(1, narrowPosition.Row);
                Assert.IsTrue(secondary.Visible);

                // 3、扩大窗口后应切换为左右布局。
                host.ClientSize = new System.Drawing.Size(1000, 480);
                host.PerformLayout();
                comparison.PerformLayout();
                views.PerformLayout();

                var widePosition = views.GetCellPosition(secondary);
                Assert.AreEqual(1, widePosition.Column);
                Assert.AreEqual(0, widePosition.Row);

                // 4、关闭双图显示只隐藏第二份预览，不替换控件实例。
                compare.Checked = false;
                Assert.IsFalse(secondary.Visible);
                Assert.AreSame(primary, comparison.PrimaryPreview);
                Assert.AreSame(secondary, comparison.SecondaryPreview);
            }
        }

        /// <summary>验证图片面板固定说明、完整状态反馈及独占提示的释放边界。</summary>
        [TestMethod]
        public void Presentation_DisplayFeedbackKeepsFullStatus()
        {
            using (var control = new ImagePropertiesControl())
            {
                // 1、核对固定说明完整提示；仅操作显示控件，不读取文件或触发预览。
                var tip = Field<ToolTip>(control, "_feedbackTip");
                Assert.IsNotNull(tip);
                foreach (string name in new[] { "_resourceCaption", "_hint", "_layerHint",
                    "_label_opacity", "_label_mode", "_label_brightness", "_label_contrast",
                    "_label_threshold" })
                {
                    var caption = Field<Label>(control, name);
                    Assert.IsTrue(caption.AutoEllipsis, name);
                    Assert.AreEqual(caption.Text, caption.AccessibleName, name);
                    Assert.AreEqual(caption.Text, tip.GetToolTip(caption), name);
                }

                // 2、使用人工状态样本验证原文同步、辅助访问及清空行为。
                //    不将这些文字当作真实图像预览结果或文件校验结果。
                var status = Field<Label>(control, "_status");
                var resource = Field<TextBox>(control, "_resource");
                string original = resource.Text;
                Assert.AreEqual("图片属性反馈", status.AccessibleName);
                Assert.IsTrue(status.AutoEllipsis);
                string message = "人工显示状态：" + new string('字', 120);
                status.Text = message;
                Assert.AreEqual(message, tip.GetToolTip(status));
                Assert.AreEqual(message, status.AccessibleDescription);
                status.Text = "第二条显示状态";
                Assert.AreEqual(status.Text, tip.GetToolTip(status));
                status.Text = string.Empty;
                Assert.AreEqual(string.Empty, tip.GetToolTip(status));
                Assert.AreEqual(string.Empty, status.AccessibleDescription);
                Assert.AreEqual(original, resource.Text);

                // 3、初始未附着的两个动态页也需要随宿主清理。
                //    重复释放仅验证引用及控件状态，不代替长期内存或实际绘制验收。
                var raster = Field<TabPage>(control, "_rasterTab");
                var vector = Field<TabPage>(control, "_vectorTab");
                Assert.IsNull(raster.Parent);
                Assert.IsNull(vector.Parent);
                control.Dispose();
                control.Dispose();
                Assert.IsTrue(control.IsDisposed);
                Assert.IsTrue(raster.IsDisposed);
                Assert.IsTrue(vector.IsDisposed);
                Assert.IsNull(Field<ToolTip>(control, "_feedbackTip"));
                Assert.IsNull(Field<System.ComponentModel.IContainer>(control, "components"));
                Assert.IsTrue(TextRenderer.MeasureText("图片属性", FireflyTheme.UiFont).Width > 0);
            }
        }

        /// <summary>验证图片显示布局的公共配色及独立面板资源所有权。</summary>
        [TestMethod]
        public void Presentation_LayoutAndFeedbackResourcesStayIndependent()
        {
            using (var first = new ImagePropertiesControl())
            using (var second = new ImagePropertiesControl())
            {
                // 1、仅检查现有输入控件的外观及原有控件类型。
                //    不装入图片对象，不读取文件，不执行图像处理或属性提交。
                foreach (string name in new[] { "_opacity", "_brightness", "_contrast", "_threshold" })
                {
                    var box = Field<TextBox>(second, name);
                    Assert.AreEqual(FireflyTheme.PrimaryButton, box.BackColor, name);
                    Assert.AreEqual(FireflyTheme.Text, box.ForeColor, name);
                    Assert.AreEqual(BorderStyle.FixedSingle, box.BorderStyle, name);
                }
                var mode = Field<ComboBox>(second, "_mode");
                Assert.AreEqual(FireflyTheme.PrimaryButton, mode.BackColor);
                Assert.AreEqual(FireflyTheme.Text, mode.ForeColor);
                Assert.AreEqual(ComboBoxStyle.DropDownList, mode.DropDownStyle);

                // 2、两个普通显示面板分别拥有独立提示；直接检查布局配置，
                //    不将程序化宽度调整等同于真实页签绘制或 DPI 验收。
                var firstTip = Field<ToolTip>(first, "_feedbackTip");
                var secondTip = Field<ToolTip>(second, "_feedbackTip");
                Assert.IsNotNull(firstTip);
                Assert.IsNotNull(secondTip);
                Assert.AreNotSame(firstTip, secondTip);

                // 仅修改人工只读显示样本，验证两套资源提示互不覆盖。
                var firstResource = Field<TextBox>(first, "_resource");
                var secondResource = Field<TextBox>(second, "_resource");
                firstResource.Text = "面板一资源说明（人工样本）";
                secondResource.Text = "面板二资源说明（人工样本）";
                Assert.AreEqual(firstResource.Text, firstTip.GetToolTip(firstResource));
                Assert.AreEqual(secondResource.Text, secondTip.GetToolTip(secondResource));
                Assert.AreNotEqual(firstResource.AccessibleDescription, secondResource.AccessibleDescription);

                var tabs = Field<TabControl>(second, "_tabs");
                var resourcePage = Field<TabPage>(second, "_resourceTab");
                foreach (int width in new[] { 320, 460 })
                {
                    second.Width = width;
                    second.PerformLayout();
                    Assert.AreEqual(1, tabs.TabPages.Count);
                    Assert.AreSame(resourcePage, tabs.TabPages[0]);
                    Assert.IsTrue(resourcePage.AutoScroll);
                    Assert.AreEqual(FireflyTheme.ContentBack, resourcePage.BackColor);
                    Assert.AreSame(secondTip, Field<ToolTip>(second, "_feedbackTip"));
                }

                // 3、首个面板释放时，第二个面板及其未附着的页签仍然有效。
                //    用普通人工状态文字核对独立提示，不触发资源选择或预览。
                var firstRaster = Field<TabPage>(first, "_rasterTab");
                var firstVector = Field<TabPage>(first, "_vectorTab");
                var secondRaster = Field<TabPage>(second, "_rasterTab");
                var secondVector = Field<TabPage>(second, "_vectorTab");
                first.Dispose();
                first.Dispose();
                Assert.IsTrue(firstRaster.IsDisposed);
                Assert.IsTrue(firstVector.IsDisposed);
                Assert.IsNull(Field<ToolTip>(first, "_feedbackTip"));
                Assert.IsFalse(second.IsDisposed);
                Assert.IsFalse(secondRaster.IsDisposed);
                Assert.IsFalse(secondVector.IsDisposed);

                // 首个面板释放后，第二个面板的资源反馈仍然有效。
                secondResource.Text = "面板二更新后的人工说明";
                Assert.AreEqual(secondResource.Text, secondTip.GetToolTip(secondResource));
                Assert.AreEqual(secondResource.Text, secondResource.AccessibleDescription);

                var status = Field<Label>(second, "_status");
                status.Text = "独立面板显示样本";
                Assert.AreEqual(status.Text, secondTip.GetToolTip(status));
                status.Text = string.Empty;
                Assert.AreEqual(string.Empty, secondTip.GetToolTip(status));

                // 4、最后关闭第二个面板，确认其独占资源清理且共享字体仍可使用。
                second.Dispose();
                second.Dispose();
                Assert.IsTrue(secondRaster.IsDisposed);
                Assert.IsTrue(secondVector.IsDisposed);
                Assert.IsNull(Field<ToolTip>(second, "_feedbackTip"));
                Assert.IsNull(Field<System.ComponentModel.IContainer>(second, "components"));
                Assert.IsTrue(TextRenderer.MeasureText("图片属性", FireflyTheme.UiFont).Width > 0);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>仅构建测试资源引用，不创建真实文件。</summary>
        private static ImageAssetReference Asset(ImageAssetFormat format) =>
            new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample." + format.ToString().ToLowerInvariant(), format);

        /// <summary>验证完整往返且不改变对象身份。</summary>
        private static void AssertRoundTrip(ImagePropertiesControl control, ImageObject item)
        {
            control.LoadObject(item);
            Assert.IsTrue(control.TryBuild(item, out var copy, out var error), error);
            Assert.IsTrue(ImagePropertyData.Equivalent(item, copy));
            Assert.AreEqual(item.Id, copy.Id);
        }

        /// <summary>调用双图布局的逻辑宽度断点，模拟不同显示器 DPI。</summary>
        private static bool InvokeSideBySideBreakpoint(int clientWidth, int deviceDpi)
        {
            // 1、通过反射调用生产代码中的纯布局判断，不修改控件或系统 DPI。
            var method = typeof(StaticImageComparisonControl).GetMethod(
                "ShouldUseSideBySide",
                BindingFlags.Static | BindingFlags.NonPublic);

            Assert.IsNotNull(method);

            // 2、传入设备像素宽度及 DPI，返回真实布局判断结果。
            return (bool)method.Invoke(
                null,
                new object[] { clientWidth, deviceDpi });
        }

        /// <summary>读取设计器字段以核对输入状态。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>直接调用事件处理器，非完整窗体消息循环测试。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string method) =>
            binder.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });

        #endregion
    }
}
