using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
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
