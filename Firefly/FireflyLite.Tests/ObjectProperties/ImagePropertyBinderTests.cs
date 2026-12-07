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
