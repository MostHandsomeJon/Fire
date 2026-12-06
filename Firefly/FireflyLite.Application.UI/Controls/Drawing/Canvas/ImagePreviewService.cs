using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>屏幕预览状态；资源可读取不代表编码内容已经验证。</summary>
    public enum ImagePreviewStatus
    {
        Ready, Drawn, NoAsset, AssetNotFound, AssetVersionMismatch, AssetVersionConflict,
        FormatMismatch, AdapterUnavailable, InvalidContent, ResourceLimitExceeded,
        UnsupportedOptions, ViewUnavailable, Failed
    }

    /// <summary>冻结图片原稿引用及外观；不持有文件流、位图或加工数据。</summary>
    public sealed class ImagePreviewRequest
    {
        public Guid ObjectId { get; }
        public ImageAssetReference Asset { get; }
        public ImageSourceKind SourceKind { get; }
        public ImageDisplaySettings Display { get; }
        public RasterImageSettings Raster { get; }
        public VectorImageSettings Vector { get; }

        public ImagePreviewRequest(ImageObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            ObjectId = item.Id;
            Asset = item.Asset;
            SourceKind = item.SourceKind;
            Display = item.Display;
            Raster = item.Raster;
            Vector = item.Vector;
        }
    }

    /// <summary>独立格式的离线屏幕适配器；不得关闭或保留借用的流、Graphics 或请求。
    /// 具体适配器负责实际格式、解码后资源上限及外观参数检查。</summary>
    public interface IImageScreenDecoder
    {
        ImagePreviewStatus Check(Stream source, ImagePreviewRequest request);
        ImagePreviewStatus Draw(Stream source, ImagePreviewRequest request, Graphics graphics, RectangleF bounds);
    }

    /// <summary>分派资源读取与格式适配；默认不登记任何解析器，不伪造预览。</summary>
    public sealed class ImagePreviewService
    {
        private readonly IImageAssetResolver _resolver;
        private readonly Dictionary<ImageAssetFormat, IImageScreenDecoder> _decoders =
            new Dictionary<ImageAssetFormat, IImageScreenDecoder>();

        public ImagePreviewService(IImageAssetResolver resolver,
            IEnumerable<KeyValuePair<ImageAssetFormat, IImageScreenDecoder>> decoders = null)
        {
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            if (decoders == null) return;
            foreach (var pair in decoders)
            {
                if (!Enum.IsDefined(typeof(ImageAssetFormat), pair.Key) ||
                    pair.Value == null || _decoders.ContainsKey(pair.Key))
                    throw new ArgumentException("图片适配器登记无效或重复。", nameof(decoders));
                _decoders.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>创建当前内置的像素、SVG、DXF 及 PLT 预览服务；其余格式仍返回 AdapterUnavailable。</summary>
        public static ImagePreviewService CreateScreenPreview(IImageAssetResolver resolver)
        {
            var raster = new RasterImageScreenDecoder();
            return new ImagePreviewService(resolver ?? new MissingAssetResolver(), new[]
            {
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Png,raster),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Jpeg,raster),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Bmp,raster),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Tiff,raster),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Gif,raster),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Tga,raster),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Svg,new SvgImageScreenDecoder()),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Dxf,new DxfImageScreenDecoder()),
                new KeyValuePair<ImageAssetFormat,IImageScreenDecoder>(ImageAssetFormat.Plt,new PltImageScreenDecoder())
            });
        }

        private sealed class MissingAssetResolver : IImageAssetResolver
        {
            public ImagePreviewStatus TryOpen(ImageAssetReference asset,out Stream stream)
            {
                stream = null;
                return ImagePreviewStatus.AssetNotFound;
            }
        }

        public ImagePreviewStatus Check(ImagePreviewRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return Execute(request, null, RectangleF.Empty);
        }

        /// <summary>只接受当前正式快照中的同一请求；未登记的格式不绘制。</summary>
        public ImagePreviewStatus Draw(Graphics graphics, ImagePreviewRequest request, CanvasRenderFrame frame)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (frame == null) throw new ArgumentNullException(nameof(frame));

            CanvasReference reference = null;
            foreach (var item in frame.Scene.Items)
                if (item.Id == request.ObjectId && ReferenceEquals(item.ImagePreview, request))
                { reference = item; break; }
            if (reference == null || !reference.Visible) return ImagePreviewStatus.Failed;
            if (request.Asset == null) return ImagePreviewStatus.NoAsset;

            var bounds = frame.GetReferenceFrame(reference);
            if (!Finite(bounds.X) || !Finite(bounds.Y) || !Finite(bounds.Width) ||
                !Finite(bounds.Height) || bounds.Width <= 0 || bounds.Height <= 0 ||
                bounds.Right <= 0 || bounds.Bottom <= 0 ||
                bounds.Left >= frame.Size.Width || bounds.Top >= frame.Size.Height)
                return ImagePreviewStatus.ViewUnavailable;

            var state = graphics.Save();
            try { return Execute(request, graphics, bounds); }
            finally { graphics.Restore(state); }
        }

        private ImagePreviewStatus Execute(ImagePreviewRequest request, Graphics graphics, RectangleF bounds)
        {
            if (request.Asset == null) return ImagePreviewStatus.NoAsset;
            Stream stream = null;
            try
            {
                var status = _resolver.TryOpen(request.Asset, out stream);
                if (status != ImagePreviewStatus.Ready)
                    return Normalize(status, false, false);
                if (stream == null || !stream.CanRead || !stream.CanSeek || stream.Position != 0)
                    return ImagePreviewStatus.Failed;
                if (stream.Length == 0) return ImagePreviewStatus.InvalidContent;
                if (stream.Length > ImageAssetStore.MaxAssetBytes)
                    return ImagePreviewStatus.ResourceLimitExceeded;
                if (!_decoders.TryGetValue(request.Asset.Format, out var decoder))
                    return ImagePreviewStatus.AdapterUnavailable;

                // 内置图片 Draw 自身完整验证并解析，避免每次重绘重复解析。
                if (graphics != null && (decoder is RasterImageScreenDecoder || decoder is SvgImageScreenDecoder || decoder is DxfImageScreenDecoder || decoder is PltImageScreenDecoder))
                    return Normalize(decoder.Draw(stream,request,graphics,bounds),false,true);
                status = Normalize(decoder.Check(stream, request), true, false);
                if (status != ImagePreviewStatus.Ready || graphics == null) return status;
                stream.Position = 0;
                return Normalize(decoder.Draw(stream, request, graphics, bounds), false, true);
            }
            catch (IOException) { return ImagePreviewStatus.Failed; }
            catch (UnauthorizedAccessException) { return ImagePreviewStatus.Failed; }
            catch (ExternalException) { return ImagePreviewStatus.Failed; }
            catch (InvalidOperationException) { return ImagePreviewStatus.Failed; }
            catch (NotSupportedException) { return ImagePreviewStatus.Failed; }
            catch (ArgumentException) { return ImagePreviewStatus.InvalidContent; }
            finally { stream?.Dispose(); }
        }

        private static ImagePreviewStatus Normalize(ImagePreviewStatus status, bool ready, bool drawn)
        {
            if (!Enum.IsDefined(typeof(ImagePreviewStatus), status) ||
                (status == ImagePreviewStatus.Ready && !ready) ||
                (status == ImagePreviewStatus.Drawn && !drawn))
                return ImagePreviewStatus.Failed;
            return status;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public static string Describe(ImagePreviewStatus status)
        {
            switch (status)
            {
                case ImagePreviewStatus.Ready: return "图片预检通过，尚未绘制";
                case ImagePreviewStatus.Drawn: return "离线屏幕显示完成，非加工数据";
                case ImagePreviewStatus.NoAsset: return "尚未选择图片资源";
                case ImagePreviewStatus.AssetNotFound: return "图片资源不存在";
                case ImagePreviewStatus.AssetVersionMismatch: return "图片内容版本不存在";
                case ImagePreviewStatus.AssetVersionConflict: return "图片内容版本已登记";
                case ImagePreviewStatus.FormatMismatch: return "图片资源格式不一致";
                case ImagePreviewStatus.AdapterUnavailable: return "当前格式解析器尚未接入";
                case ImagePreviewStatus.InvalidContent: return "图片内容无效";
                case ImagePreviewStatus.ResourceLimitExceeded: return "图片资源超过预览限制";
                case ImagePreviewStatus.UnsupportedOptions: return "当前图片参数尚不支持";
                case ImagePreviewStatus.ViewUnavailable: return "当前视图无法显示图片";
                default: return "图片预览失败";
            }
        }
    }
}
