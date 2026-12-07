using System;
using System.IO;
using FireflyLite.Application.ProjectEditor;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Project;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Project
{
    /// <summary>真实旧图片接口与统一工程仓库的离线适配回归。</summary>
    [TestClass]
    public sealed class ProjectImageAssetAdapterTests
    {
        /// <summary>直接读取统一仓库，保留旧接口及独立只读流。</summary>
        [TestMethod]
        public void Adapter_ReadsUnifiedStoreWithoutSecondRegistration()
        {
            var asset = NewAsset();
            using (var store = new ProjectResourceStore())
            {
                // 只向统一仓库登记一次，两个适配读取保持独立游标。
                store.Register(new ProjectResourceDescriptor(asset), new byte[] { 1, 2 });
                IImageAssetResolver adapter = new ProjectImageAssetAdapter(store);
                Assert.AreEqual(ImagePreviewStatus.Ready, adapter.TryOpen(asset, out var a));
                Assert.AreEqual(ImagePreviewStatus.Ready, adapter.TryOpen(asset, out var b));
                using (a)
                using (b)
                {
                    Assert.IsFalse(a.CanWrite);
                    Assert.AreEqual(1, a.ReadByte());
                    Assert.AreEqual(0L, b.Position);
                    Assert.AreEqual(1, b.ReadByte());
                }
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>缺失身份、版本、元数据及类别均映射成原接口状态。</summary>
        [TestMethod]
        public void Adapter_PreservesLookupFailureSemantics()
        {
            var asset = NewAsset();
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            using (var store = new ProjectResourceStore())
            {
                // 工程仓库严格校验元数据，旧状态接口以 FormatMismatch 表达冲突。
                store.Register(new ProjectResourceDescriptor(asset), new byte[] { 1 });
                store.Register(new ProjectResourceDescriptor(reference), new byte[] { 2 });
                var adapter = new ProjectImageAssetAdapter(store);
                Assert.AreEqual(ImagePreviewStatus.NoAsset, adapter.TryOpen(null, out var stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound, adapter.TryOpen(NewAsset(), out stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ImagePreviewStatus.AssetVersionMismatch, adapter.TryOpen(
                    new ImageAssetReference(asset.ResourceId, Guid.NewGuid(), asset.FileName, asset.Format), out stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ImagePreviewStatus.FormatMismatch, adapter.TryOpen(
                    new ImageAssetReference(asset.ResourceId, asset.ContentVersion, "other.png", asset.Format), out stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ImagePreviewStatus.FormatMismatch, adapter.TryOpen(
                    new ImageAssetReference(reference.ResourceId, reference.ContentVersion, "a.png", ImageAssetFormat.Png), out stream));
                Assert.IsNull(stream);
            }
        }

        /// <summary>从真实旧仓库捕获准确版本、摘要和默认容量。</summary>
        [TestMethod]
        public void Capture_PreservesVersionsAndOriginalBytes()
        {
            var a = NewAsset();
            var b = new ImageAssetReference(a.ResourceId, Guid.NewGuid(), a.FileName, a.Format);
            using (var source = new ImageAssetStore())
            {
                source.Register(a, new byte[] { 1, 2 });
                source.Register(b, new byte[] { 3 });
                // 同一版本重复引用只迁移一次，旧仓库仍保持原样。
                using (var target = ProjectImageAssetAdapter.Capture(new[] { b, a, a }, source))
                {
                    Assert.AreEqual(2, target.VersionCount);
                    Assert.AreEqual(3L, target.TotalBytes);
                    Assert.AreEqual(ImageAssetStore.MaxAssetBytes, target.Limits.MaxResourceBytes);
                    Assert.AreEqual(ImageAssetStore.MaxTotalBytes, target.Limits.MaxTotalBytes);
                    Assert.AreEqual(ImageAssetStore.MaxVersions, target.Limits.MaxVersions);
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready,
                        target.VerifyContent(new ProjectResourceDescriptor(a), ProjectResourceDigest.Compute(new byte[] { 1, 2 })));
                    var adapter = new ProjectImageAssetAdapter(target);
                    Assert.AreEqual(ImagePreviewStatus.Ready, adapter.TryOpen(b, out var stream));
                    using (stream) Assert.AreEqual(3, stream.ReadByte());
                    Assert.AreEqual(3L, source.TotalBytes);
                }
                Assert.AreEqual(ImagePreviewStatus.Ready, source.TryOpen(a, out var original));
                using (original) Assert.AreEqual(1, original.ReadByte());
            }
        }

        /// <summary>迁移失败不会修改旧仓库或返回部分候选。</summary>
        [TestMethod]
        public void Capture_RejectsMissingOrConflictingReferences()
        {
            var a = NewAsset();
            using (var source = new ImageAssetStore())
            {
                source.Register(a, new byte[] { 1 });
                var conflict = new ImageAssetReference(a.ResourceId, a.ContentVersion, "different.png", a.Format);
                Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(new[] { a, conflict }, source));
                Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(new[] { a, NewAsset() }, source));
                Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(new[] { a, null }, source));
                Assert.AreEqual(1L, source.TotalBytes);
                Assert.AreEqual(ImagePreviewStatus.Ready, source.TryOpen(a, out var original));
                using (original) Assert.AreEqual(1, original.ReadByte());
            }
        }

        /// <summary>自定义单项、总容量及版本上限均生效。</summary>
        [TestMethod]
        public void Capture_EnforcesLimitsBeforePublication()
        {
            var a = NewAsset();
            var b = NewAsset();
            using (var source = new ImageAssetStore())
            {
                source.Register(a, new byte[] { 1, 2 });
                source.Register(b, new byte[] { 3, 4 });
                // 逐项验证三种约束，最后验证精确边界可以成功。
                Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(new[] { a }, source, new ProjectResourceLimits(1, 4, 2)));
                Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(new[] { a, b }, source, new ProjectResourceLimits(2, 3, 2)));
                Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(new[] { a, b }, source, new ProjectResourceLimits(2, 4, 1)));
                using (var target = ProjectImageAssetAdapter.Capture(new[] { a, b }, source, new ProjectResourceLimits(2, 4, 2)))
                    Assert.AreEqual(4L, target.TotalBytes);
                Assert.AreEqual(4L, source.TotalBytes);
            }
        }

        /// <summary>失败流和非起点流必须释放，不接受残缺读取。</summary>
        [TestMethod]
        public void Capture_RejectsInvalidStreamsAndDisposesThem()
        {
            var a = NewAsset();
            // 模拟接口异常返回流，核对失败路径释放。
            var stream = new MemoryStream(new byte[] { 1, 2 });
            Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(
                new[] { a }, new FixedResolver(ImagePreviewStatus.AssetNotFound, stream)));
            Assert.IsFalse(stream.CanRead);
            stream = new MemoryStream(new byte[] { 1, 2 });
            stream.Position = 1;
            Assert.ThrowsException<InvalidDataException>(() => ProjectImageAssetAdapter.Capture(
                new[] { a }, new FixedResolver(ImagePreviewStatus.Ready, stream)));
            Assert.IsFalse(stream.CanRead);
            var truncated = new MisreportedStream();
            Assert.ThrowsException<EndOfStreamException>(() => ProjectImageAssetAdapter.Capture(
                new[] { a }, new FixedResolver(ImagePreviewStatus.Ready, truncated)));
            Assert.IsFalse(truncated.CanRead);
        }

        /// <summary>创建测试用的离线图片元数据，不访问文件。</summary>
        /// <returns>独立资源引用。</returns>
        private static ImageAssetReference NewAsset()
        {
            return new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
        }

        /// <summary>固定返回指定状态和流，用于覆盖读取异常。</summary>
        private sealed class FixedResolver : IImageAssetResolver
        {
            /// <summary>预设状态。</summary>
            private readonly ImagePreviewStatus _status;
            /// <summary>预设流。</summary>
            private readonly Stream _stream;
            /// <summary>创建测试替身。</summary>
            /// <param name="status">预设状态。</param>
            /// <param name="stream">预设流。</param>
            public FixedResolver(ImagePreviewStatus status, Stream stream)
            {
                _status = status;
                _stream = stream;
            }
            /// <summary>返回预设结果。</summary>
            /// <param name="asset">测试引用。</param>
            /// <param name="stream">预设流。</param>
            /// <returns>预设状态。</returns>
            public ImagePreviewStatus TryOpen(ImageAssetReference asset, out Stream stream)
            {
                stream = _stream;
                return _status;
            }
        }

        /// <summary>声明长度大于实际数据的测试流。</summary>
        private sealed class MisreportedStream : MemoryStream
        {
            /// <summary>仅提供一个实际字节。</summary>
            public MisreportedStream() : base(new byte[] { 1 }) { }
            /// <summary>故意声明两个字节，验证提前结束。</summary>
            public override long Length => 2;
        }
    }
}
