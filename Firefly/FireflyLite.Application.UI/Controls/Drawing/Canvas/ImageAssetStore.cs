using System;
using System.Collections.Generic;
using System.IO;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>按稳定资源身份及内容版本读取原始资源；不使用显示文件名定位。</summary>
    public interface IImageAssetResolver
    {
        /// <summary>成功返回独立、可读、可定位且处于起点的流，由调用方释放。</summary>
        ImagePreviewStatus TryOpen(ImageAssetReference asset, out Stream stream);
    }

    /// <summary>工程级离线内存资源仓库，保留旧内容版本以支持后续撤销。
    /// 仅存储原始字节，不解析图片、不验证实际文件格式、不持久化工程。</summary>
    public sealed class ImageAssetStore : IImageAssetResolver, IDisposable
    {
        public const int MaxAssetBytes = 16 * 1024 * 1024;
        public const long MaxTotalBytes = 64L * 1024 * 1024;
        public const int MaxVersions = 1024;

        private sealed class Entry
        {
            public ImageAssetFormat Format;
            public byte[] Bytes;
        }

        private readonly Dictionary<Guid, Dictionary<Guid, Entry>> _assets =
            new Dictionary<Guid, Dictionary<Guid, Entry>>();
        /// <summary>已登记原始字节累计大小。</summary>
        private long _totalBytes;
        /// <summary>已登记资源版本数。</summary>
        private int _versions;
        /// <summary>释放标志。</summary>
        private bool _disposed;

        /// <summary>当前存储字节数；不含已经打开的独立只读流。</summary>
        public long TotalBytes => _totalBytes;

        /// <summary>登记指定身份和版本的字节快照；重复版本不得覆盖。
        /// 调用前由导入宿主建立资源身份；当前阶段不验证图像编码内容。</summary>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
        /// <param name="bytes">原始资源字节。</param>
        /// <returns>图片处理状态。</returns>
        public ImagePreviewStatus Register(ImageAssetReference asset, byte[] bytes)
        {
            ThrowIfDisposed();
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (bytes == null || bytes.Length == 0) return ImagePreviewStatus.InvalidContent;
            if (bytes.Length > MaxAssetBytes || _totalBytes + bytes.Length > MaxTotalBytes ||
                _versions >= MaxVersions) return ImagePreviewStatus.ResourceLimitExceeded;
            if (_assets.TryGetValue(asset.ResourceId, out var versions) &&
                versions.ContainsKey(asset.ContentVersion)) return ImagePreviewStatus.AssetVersionConflict;

            // 容量和版本冲突检查完成后才克隆原始字节。
            var entry = new Entry { Format = asset.Format, Bytes = (byte[])bytes.Clone() };
            if (versions == null)
            {
                versions = new Dictionary<Guid, Entry>();
                _assets.Add(asset.ResourceId, versions);
            }
            versions.Add(asset.ContentVersion, entry);
            _totalBytes += entry.Bytes.Length;
            _versions++;
            return ImagePreviewStatus.Ready;
        }

        /// <summary>每次返回独立的只读流；不得暴露内部可写缓冲区。</summary>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
        /// <param name="stream">成功时返回独立只读流，由调用方释放。</param>
        /// <returns>图片处理状态。</returns>
        public ImagePreviewStatus TryOpen(ImageAssetReference asset, out Stream stream)
        {
            ThrowIfDisposed();
            stream = null;
            if (asset == null) return ImagePreviewStatus.NoAsset;
            if (!_assets.TryGetValue(asset.ResourceId, out var versions))
                return ImagePreviewStatus.AssetNotFound;
            if (!versions.TryGetValue(asset.ContentVersion, out var entry))
                return ImagePreviewStatus.AssetVersionMismatch;
            if (entry.Format != asset.Format) return ImagePreviewStatus.FormatMismatch;
            // 不公开可写缓冲区，已打开流独立于仓库后续清理。
            stream = new MemoryStream(entry.Bytes, 0, entry.Bytes.Length, false, false);
            return ImagePreviewStatus.Ready;
        }

        /// <summary>由工程宿主在确认没有正式对象、草稿或撤销记录引用后调用。</summary>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
        /// <returns>实际移除指定版本时返回 true。</returns>
        public bool Remove(ImageAssetReference asset)
        {
            ThrowIfDisposed();
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (!_assets.TryGetValue(asset.ResourceId, out var versions) ||
                !versions.TryGetValue(asset.ContentVersion, out var entry) ||
                entry.Format != asset.Format) return false;
            versions.Remove(asset.ContentVersion);
            if (versions.Count == 0) _assets.Remove(asset.ResourceId);
            _totalBytes -= entry.Bytes.Length;
            _versions--;
            return true;
        }

        /// <summary>仅在宿主已提供完整正式、历史及草稿资源集合时调用。
        /// 已打开的只读流仍保持可用；不修改任何对象引用。</summary>
        /// <param name="references">调用方明确提供的资源引用集合。</param>
        /// <returns>实际移除的未引用版本数。</returns>
        public int PruneUnreferenced(IEnumerable<ImageAssetReference> references)
        {
            ThrowIfDisposed();
            if(references==null)throw new ArgumentNullException(nameof(references));
            // 由明确提供的完整引用集合确定保留的资源版本。
            var keep=new HashSet<Tuple<Guid,Guid>>();
            foreach(var reference in references)
                if(reference!=null)keep.Add(Tuple.Create(reference.ResourceId,reference.ContentVersion));
            var removed=0;
            foreach(var id in new List<Guid>(_assets.Keys))
            {
                var versions=_assets[id];
                foreach(var version in new List<Guid>(versions.Keys))
                {
                    if(keep.Contains(Tuple.Create(id,version)))continue;
                    _totalBytes-=versions[version].Bytes.Length;
                    versions.Remove(version);_versions--;removed++;
                }
                if(versions.Count==0)_assets.Remove(id);
            }
            return removed;
        }

        /// <summary>释放内存仓库。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _assets.Clear();
            _totalBytes = 0;
            _versions = 0;
            _disposed = true;
        }

        /// <summary>拒绝释放后访问。</summary>
        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ImageAssetStore));
        }
    }
}
