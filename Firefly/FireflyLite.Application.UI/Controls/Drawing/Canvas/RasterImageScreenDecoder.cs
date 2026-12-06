using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>GDI+ 离线像素预览；GIF/TIFF 仅显示首帧/首页。
    /// 不保留原图句柄，不修改源文件，不生成加工数据。</summary>
    internal sealed class RasterImageScreenDecoder : IImageScreenDecoder
    {
        private const int MaxDimension = 4096;
        private const long MaxPixels = 16L * 1024 * 1024;

        public ImagePreviewStatus Check(Stream source, ImagePreviewRequest request)
        {
            using (var image = Open(source, request, out var status))
                return status;
        }

        public ImagePreviewStatus Draw(Stream source, ImagePreviewRequest request,
            Graphics graphics, RectangleF bounds)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            try
            {
            using (var image = Open(source, request, out var status))
            {
                if (image == null) return status;
                if (bounds.Width <= 0 || bounds.Height <= 0 ||
                    bounds.Width > 32768 || bounds.Height > 32768)
                    return ImagePreviewStatus.ViewUnavailable;
                if (request.Display.Opacity == 0) return ImagePreviewStatus.Drawn;

                // 三个目标点映射完整源图，保留浮点屏幕坐标及原始透明通道。
                // 宿主显示框是名义尺寸；比例锁定由现有尺寸编辑模块负责。
                var points = new[] { new PointF(bounds.Left,bounds.Top),
                    new PointF(bounds.Right,bounds.Top), new PointF(bounds.Left,bounds.Bottom) };
                using (var processed = RasterScreenAppearance.IsIdentity(request.Raster) ? null :
                    RasterScreenAppearance.Apply(image,request.Raster))
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetColorMatrix(new ColorMatrix
                    {
                        Matrix33 = (float)request.Display.Opacity
                    });
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    bool discrete = request.Raster.Mode == RasterPreviewMode.Binary ||
                        request.Raster.Mode == RasterPreviewMode.Halftone;
                    graphics.InterpolationMode = discrete ? InterpolationMode.NearestNeighbor :
                        InterpolationMode.HighQualityBilinear;
                    if (discrete) graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.CompositingMode = CompositingMode.SourceOver;
                    graphics.DrawImage(processed ?? image, points,
                        new RectangleF(0,0,image.Width,image.Height),GraphicsUnit.Pixel,attributes);
                }
                return ImagePreviewStatus.Drawn;
            }
            }
            catch (OutOfMemoryException) { return ImagePreviewStatus.ResourceLimitExceeded; }
        }

        internal static Image Open(Stream source, ImagePreviewRequest request, out ImagePreviewStatus status)
        {
            status = ImagePreviewStatus.UnsupportedOptions;
            if (request.SourceKind != ImageSourceKind.Raster || request.Raster == null) return null;
            if (request.Asset.Format == ImageAssetFormat.Tga)
                return TgaScreenReader.Read(source, out status);
            var expected = Format(request.Asset.Format);
            if (expected == null)
            {
                status = ImagePreviewStatus.AdapterUnavailable;
                return null;
            }

            Image image = null;
            try
            {
                image = Image.FromStream(source, true, true);
                if (image.RawFormat.Guid != expected.Guid)
                    status = ImagePreviewStatus.FormatMismatch;
                else if (image.Width <= 0 || image.Height <= 0 ||
                    image.Width > MaxDimension || image.Height > MaxDimension ||
                    (long)image.Width * image.Height > MaxPixels)
                    status = ImagePreviewStatus.ResourceLimitExceeded;
                else
                {
                    // 显式选择首页/首帧；不执行动画或多页切换。
                    if (request.Asset.Format == ImageAssetFormat.Gif)
                        image.SelectActiveFrame(FrameDimension.Time, 0);
                    else if (request.Asset.Format == ImageAssetFormat.Tiff)
                        image.SelectActiveFrame(FrameDimension.Page, 0);
                    if (image.Width <= 0 || image.Height <= 0 ||
                        image.Width > MaxDimension || image.Height > MaxDimension ||
                        (long)image.Width * image.Height > MaxPixels)
                        status = ImagePreviewStatus.ResourceLimitExceeded;
                    else
                    {
                        status = ImagePreviewStatus.Ready;
                        var result = image;
                        image = null;
                        return result;
                    }
                }
            }
            catch (ArgumentException) { status = ImagePreviewStatus.InvalidContent; }
            catch (ExternalException) { status = ImagePreviewStatus.InvalidContent; }
            catch (OutOfMemoryException) { status = ImagePreviewStatus.ResourceLimitExceeded; }
            finally { image?.Dispose(); }
            return null;
        }

        private static ImageFormat Format(ImageAssetFormat format)
        {
            switch (format)
            {
                case ImageAssetFormat.Png: return ImageFormat.Png;
                case ImageAssetFormat.Jpeg: return ImageFormat.Jpeg;
                case ImageAssetFormat.Bmp: return ImageFormat.Bmp;
                case ImageAssetFormat.Tiff: return ImageFormat.Tiff;
                case ImageAssetFormat.Gif: return ImageFormat.Gif;
                default: return null;
            }
        }
    }
}
