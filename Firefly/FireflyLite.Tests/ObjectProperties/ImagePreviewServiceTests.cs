using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class ImagePreviewServiceTests
    {
        [TestMethod]
        public void Store_PrunesOnlyUnreferencedVersions()
        {
            var a=Asset();
            var b=new ImageAssetReference(a.ResourceId,Guid.NewGuid(),"b.png",a.Format);
            using(var store=new ImageAssetStore())
            {
                store.Register(a,new byte[]{1});
                store.Register(b,new byte[]{2,3});
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(a,out var opened));
                using(opened)
                {
                    Assert.AreEqual(1,store.PruneUnreferenced(new[]{b}));
                    Assert.AreEqual(2L,store.TotalBytes);
                    Assert.AreEqual(1,opened.ReadByte());
                    Assert.AreEqual(ImagePreviewStatus.AssetVersionMismatch,store.TryOpen(a,out var absent));
                    Assert.IsNull(absent);
                    Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(b,out var retained));
                    retained.Dispose();
                }
            }
        }

        [TestMethod]
        public void Store_IdentityVersionAndIndependentStreams()
        {
            var asset = Asset();
            var version2 = new ImageAssetReference(asset.ResourceId, Guid.NewGuid(), "renamed.png", asset.Format);
            using (var store = new ImageAssetStore())
            {
                var bytes = new byte[] { 1, 2, 3 };
                Assert.AreEqual(ImagePreviewStatus.Ready, store.Register(asset, bytes));
                bytes[0] = 99;
                Assert.AreEqual(ImagePreviewStatus.AssetVersionConflict, store.Register(asset, bytes));
                Assert.AreEqual(ImagePreviewStatus.AssetVersionMismatch, store.TryOpen(version2, out var missing));
                Assert.IsNull(missing);
                Assert.AreEqual(ImagePreviewStatus.Ready, store.Register(version2, new byte[] { 4 }));
                Assert.AreEqual(ImagePreviewStatus.Ready, store.TryOpen(asset, out var first));
                Assert.AreEqual(ImagePreviewStatus.Ready, store.TryOpen(asset, out var second));
                using (first)
                using (second)
                {
                    Assert.IsFalse(first.CanWrite);
                    Assert.AreEqual(1, first.ReadByte());
                    Assert.AreEqual(2, first.ReadByte());
                    Assert.AreEqual(1, second.ReadByte());
                    Assert.ThrowsException<NotSupportedException>(() => first.WriteByte(0));
                }
                Assert.AreEqual(4L, store.TotalBytes);
                Assert.IsTrue(store.Remove(version2));
                Assert.AreEqual(3L, store.TotalBytes);
                Assert.AreEqual(ImagePreviewStatus.AssetVersionMismatch, store.TryOpen(version2, out missing));
            }
        }

        [TestMethod]
        public void Store_FormatLimitsAndDisposal()
        {
            var asset = Asset();
            var store = new ImageAssetStore();
            Assert.AreEqual(ImagePreviewStatus.InvalidContent, store.Register(asset, new byte[0]));
            Assert.AreEqual(ImagePreviewStatus.ResourceLimitExceeded,
                store.Register(asset, new byte[ImageAssetStore.MaxAssetBytes + 1]));
            Assert.AreEqual(ImagePreviewStatus.Ready, store.Register(asset, new byte[] { 1 }));
            var wrong = new ImageAssetReference(asset.ResourceId, asset.ContentVersion, "a.svg", ImageAssetFormat.Svg);
            Assert.AreEqual(ImagePreviewStatus.FormatMismatch, store.TryOpen(wrong, out var stream));
            Assert.IsNull(stream);
            store.Dispose();
            Assert.AreEqual(0L, store.TotalBytes);
            Assert.ThrowsException<ObjectDisposedException>(() => store.TryOpen(asset, out stream));
        }

        [TestMethod]
        public void Request_FreezesReferenceAndSettings()
        {
            var item = new ImageObject();
            var asset = Asset();
            item.ReplaceAsset(asset);
            var raster = new RasterImageSettings(RasterPreviewMode.Binary);
            item.SetRaster(raster);
            var request = new ImagePreviewRequest(item);
            item.ClearAsset();
            Assert.AreSame(asset, request.Asset);
            Assert.AreSame(raster, request.Raster);
            Assert.AreEqual(ImageSourceKind.Raster, request.SourceKind);
        }

        [TestMethod]
        public void Service_ExplicitMissingAndUnsupportedStates()
        {
            var item = new ImageObject();
            using (var store = new ImageAssetStore())
            {
                var service = new ImagePreviewService(store);
                Assert.AreEqual(ImagePreviewStatus.NoAsset, service.Check(new ImagePreviewRequest(item)));
                item.ReplaceAsset(Asset());
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound, service.Check(new ImagePreviewRequest(item)));
                store.Register(item.Asset, new byte[] { 1 });
                Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable, service.Check(new ImagePreviewRequest(item)));
            }
        }

        [TestMethod]
        public void Service_DispatchesAndRewindsBorrowedStream()
        {
            var item = new ImageObject();
            item.ReplaceAsset(Asset());
            var collection = new ObjectCollection();
            collection.Add(item);
            var scene = CanvasScene.Capture(collection);
            var request = Request(scene);
            var decoder = new Decoder();
            using (var store = new ImageAssetStore())
            using (var bitmap = new Bitmap(200,200))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                store.Register(item.Asset, new byte[] { 7 });
                var service = new ImagePreviewService(store, new[] { Pair(decoder) });
                Assert.AreEqual(ImagePreviewStatus.Drawn, service.Draw(graphics, request,
                    new CanvasRenderFrame(scene, new CanvasViewport(), bitmap.Size, null)));
                Assert.AreEqual(1, decoder.Checks);
                Assert.AreEqual(1, decoder.Draws);
                Assert.IsFalse(decoder.LastStream.CanRead);
                Assert.AreEqual(ImagePreviewStatus.Failed, service.Draw(graphics, request,
                    new CanvasRenderFrame(CanvasScene.Capture(collection), new CanvasViewport(), bitmap.Size, null)));
                Assert.AreEqual(1, decoder.Draws);
                Assert.AreEqual(1L, collection.Revision);
            }
        }

        [TestMethod]
        public void Service_RejectsInvalidAdapterStatusAndDuplicateRegistration()
        {
            var item = new ImageObject();
            item.ReplaceAsset(Asset());
            var decoder = new Decoder { Status = ImagePreviewStatus.Drawn };
            using (var store = new ImageAssetStore())
            {
                store.Register(item.Asset, new byte[] { 7 });
                Assert.ThrowsException<ArgumentException>(() =>
                    new ImagePreviewService(store, new[] { Pair(decoder), Pair(decoder) }));
                var service = new ImagePreviewService(store, new[] { Pair(decoder) });
                Assert.AreEqual(ImagePreviewStatus.Failed, service.Check(new ImagePreviewRequest(item)));
                Assert.IsFalse(decoder.LastStream.CanRead);
            }
        }

        private static ImageAssetReference Asset() =>
            new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);

        private static ImagePreviewRequest Request(CanvasScene scene) =>
            (ImagePreviewRequest)typeof(CanvasReference).GetProperty("ImagePreview",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(scene.Items[0]);

        private static KeyValuePair<ImageAssetFormat, IImageScreenDecoder> Pair(Decoder decoder) =>
            new KeyValuePair<ImageAssetFormat, IImageScreenDecoder>(ImageAssetFormat.Png, decoder);

        // 仅验证服务分派，不模拟真实图片解码。
        private sealed class Decoder : IImageScreenDecoder
        {
            public int Checks, Draws;
            public Stream LastStream;
            public ImagePreviewStatus Status = ImagePreviewStatus.Ready;
            public ImagePreviewStatus Check(Stream source, ImagePreviewRequest request)
            {
                Checks++;
                LastStream = source;
                Assert.AreEqual(7, source.ReadByte());
                return Status;
            }
            public ImagePreviewStatus Draw(Stream source, ImagePreviewRequest request, Graphics graphics, RectangleF bounds)
            {
                Draws++;
                Assert.AreEqual(0L, source.Position);
                Assert.AreEqual(7, source.ReadByte());
                Assert.IsTrue(bounds.Width > 0);
                return ImagePreviewStatus.Drawn;
            }
        }
    }
}
