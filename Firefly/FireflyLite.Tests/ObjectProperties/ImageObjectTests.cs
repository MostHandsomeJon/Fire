using System;
using System.Collections.Generic;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线图片资源契约、显示配置及编辑隔离回归测试。</summary>
    [TestClass]
    public sealed class ImageObjectTests
    {
        #region 测试方法

        /// <summary>工厂创建无资源草稿，不伪造原始文件。</summary>
        [TestMethod]
        public void Factory_EmptyImage()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var item = (ImageObject)ObjectFactory.Create(GeometryObjectType.Image);
            Assert.IsFalse(item.HasAsset);
            Assert.AreEqual(ImageSourceKind.None, item.SourceKind);
            Assert.IsNull(item.Raster);
            Assert.IsNull(item.Vector);
            Assert.AreEqual(GeometryObjectType.Image, item.ObjectType);
        }

        /// <summary>资源身份、内容版本及格式各自独立。</summary>
        [TestMethod]
        public void Asset_IdentityAndFormat()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            Guid id = Guid.NewGuid();
            Guid version = Guid.NewGuid();
            var asset = new ImageAssetReference(id, version, "sample.svg", ImageAssetFormat.Svg, 2);
            Assert.AreEqual(id, asset.ResourceId);
            Assert.AreEqual(version, asset.ContentVersion);
            Assert.AreEqual(ImageSourceKind.Vector, asset.Kind);
            Assert.AreEqual(2.0, asset.NativeAspectRatio.Value);
        }

        /// <summary>非法身份、路径名称、未知格式和比例被拒绝。</summary>
        [TestMethod]
        public void Asset_RejectsInvalidMetadata()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            Assert.ThrowsException<ArgumentException>(() => new ImageAssetReference(Guid.Empty, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            Assert.ThrowsException<ArgumentException>(() => MakeAsset("folder/a.png", ImageAssetFormat.Png));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => MakeAsset("a", (ImageAssetFormat)99));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png, double.NaN));
        }

        /// <summary>跨类别替换保留对象身份、位置及公共配置。</summary>
        [TestMethod]
        public void Replace_CrossKindPreservesObject()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var item = new ImageObject();
            Guid id = item.Id;
            item.SetPosition(new PlanarPoint(2, 3), 4);
            item.SetDisplay(new ImageDisplaySettings(20, 10, true, 0.5));
            item.ReplaceAsset(MakeAsset("a.png", ImageAssetFormat.Png));
            item.SetRaster(new RasterImageSettings(RasterPreviewMode.Binary));
            item.ReplaceAsset(MakeAsset("b.svg", ImageAssetFormat.Svg));
            Assert.AreEqual(id, item.Id);
            Assert.AreEqual(new PlanarPoint(2, 3), item.Position);
            Assert.AreEqual(4.0, item.Z);
            Assert.AreEqual(20.0, item.Display.Width);
            Assert.IsNull(item.Raster);
            Assert.IsNotNull(item.Vector);
            Assert.ThrowsException<InvalidOperationException>(() => item.SetRaster(new RasterImageSettings()));
        }

        /// <summary>同类别像素资源替换保留显示调整。</summary>
        [TestMethod]
        public void Replace_SameRasterKind()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var item = new ImageObject();
            item.ReplaceAsset(MakeAsset("a.png", ImageAssetFormat.Png));
            var settings = new RasterImageSettings(RasterPreviewMode.Grayscale, true, 0.1, -0.2);
            item.SetRaster(settings);
            item.ReplaceAsset(MakeAsset("b.jpg", ImageAssetFormat.Jpeg));
            Assert.AreSame(settings, item.Raster);
            Assert.IsNull(item.Vector);
        }

        /// <summary>矢量内容版本改变后不能沿用旧图层选择。</summary>
        [TestMethod]
        public void Replace_VectorVersion()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var item = new ImageObject();
            var asset = MakeAsset("a.svg", ImageAssetFormat.Svg);
            item.ReplaceAsset(asset);
            var settings = new VectorImageSettings(false, false, new[] { "Layer A" });
            item.SetVector(settings);
            item.ReplaceAsset(asset);
            Assert.AreSame(settings, item.Vector);
            item.ReplaceAsset(new ImageAssetReference(asset.ResourceId, Guid.NewGuid(), asset.FileName, asset.Format));
            Assert.IsTrue(item.Vector.ShowAllLayers);
            Assert.IsFalse(item.Vector.PreserveSourceColors);
            Assert.AreEqual(0, item.Vector.SelectedLayers.Count);
        }

        /// <summary>单轴尺寸修改按照当前显示框比例联动。</summary>
        [TestMethod]
        public void Display_AspectLock()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var settings = new ImageDisplaySettings(20, 10);
            var resized = settings.WithWidth(40);
            Assert.AreEqual(20.0, resized.Height);
            Assert.AreEqual(10.0, settings.Height);
            Assert.AreEqual(10.0, resized.WithHeight(5).Width);
            Assert.AreEqual(10.0, new ImageDisplaySettings(20, 10, false).WithWidth(40).Height);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => settings.WithWidth(0));
        }

        /// <summary>非法像素外观及重复图层拒绝。</summary>
        [TestMethod]
        public void Appearance_RejectsInvalidSettings()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new RasterImageSettings(brightness: 1.1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new RasterImageSettings(threshold: 256));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ImageDisplaySettings(opacity: double.NaN));
            Assert.ThrowsException<ArgumentException>(() => new VectorImageSettings(selectedLayers: new[] { "A", "A" }));
        }

        /// <summary>图层列表复制且不允许外部直接修改。</summary>
        [TestMethod]
        public void Vector_LayersAreReadOnly()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var source = new[] { "A", "B" };
            var settings = new VectorImageSettings(true, false, source);
            source[0] = "C";
            Assert.AreEqual("A", settings.SelectedLayers[0]);
            Assert.ThrowsException<NotSupportedException>(() => ((IList<string>)settings.SelectedLayers)[0] = "C");
        }

        /// <summary>清除资源不删除对象或显示配置。</summary>
        [TestMethod]
        public void Clear_PreservesDisplay()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var item = new ImageObject();
            var display = new ImageDisplaySettings(20, 30);
            item.SetDisplay(display);
            item.ReplaceAsset(MakeAsset("a.svg", ImageAssetFormat.Svg));
            item.ClearAsset();
            Assert.AreEqual(ImageSourceKind.None, item.SourceKind);
            Assert.IsNull(item.Vector);
            Assert.AreSame(display, item.Display);
            Assert.ThrowsException<ArgumentNullException>(() => item.ReplaceAsset(null));
        }

        /// <summary>复制对象共享不可变资源，编辑草稿不污染正式数据。</summary>
        [TestMethod]
        public void Collection_ResourceAndEditIsolation()
        {
            // 使用内存资源引用验证模型边界，不读取真实图片。
            var item = new ImageObject();
            var asset = MakeAsset("a.png", ImageAssetFormat.Png);
            item.ReplaceAsset(asset);
            var duplicate = (ImageObject)item.Duplicate();
            Assert.AreNotEqual(item.Id, duplicate.Id);
            Assert.AreSame(asset, duplicate.Asset);
            var collection = new ObjectCollection();
            collection.Add(item);
            var session = collection.BeginEdit(item.Id);
            var draft = (ImageObject)session.Draft;
            draft.ReplaceAsset(MakeAsset("b.svg", ImageAssetFormat.Svg));
            Assert.AreEqual(ImageSourceKind.Raster, ((ImageObject)collection.GetSnapshot()[0]).SourceKind);
            Assert.IsTrue(collection.TryApply(session));
            draft.ClearAsset();
            Assert.AreEqual(ImageSourceKind.Vector, ((ImageObject)collection.GetSnapshot()[0]).SourceKind);
        }

        #endregion

        #region 私有方法

        /// <summary>创建独立的测试资源引用。</summary>
        /// <param name="name">显示文件名。</param>
        /// <param name="format">资源格式。</param>
        /// <returns>测试资源引用。</returns>
        private static ImageAssetReference MakeAsset(string name, ImageAssetFormat format)
        {
            return new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), name, format);
        }

        #endregion
    }
}
