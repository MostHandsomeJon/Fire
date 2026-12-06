using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立普通像素图片读取器。仅支持静态预览及原始字节导入，不依赖编辑器对象。</summary>
    internal static class OfflineImageRaster
    {
        private const int MaxDimension=4096;
        private const long MaxPixels=16L*1024*1024;

        internal static bool TryFormat(string path,out ImageAssetFormat format)
        {
            format=default(ImageAssetFormat);
            if(string.IsNullOrWhiteSpace(path))return false;
            string extension;
            try{extension=Path.GetExtension(path).ToLowerInvariant();}
            catch(ArgumentException){return false;}
            switch(extension)
            {
                case ".png":format=ImageAssetFormat.Png;return true;
                case ".jpg":case ".jpeg":format=ImageAssetFormat.Jpeg;return true;
                case ".bmp":format=ImageAssetFormat.Bmp;return true;
                case ".tif":case ".tiff":format=ImageAssetFormat.Tiff;return true;
                case ".gif":format=ImageAssetFormat.Gif;return true;
                case ".tga":format=ImageAssetFormat.Tga;return true;
                default:return false;
            }
        }

        internal static ImagePreviewStatus ImportFile(string path,ImageAssetStore store,out ImageAssetReference asset)
        {
            asset=null;
            if(!TryFormat(path,out var format))return ImagePreviewStatus.AdapterUnavailable;
            try
            {
                using(var source=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    long length=source.Length;
                    if(length<=0)return ImagePreviewStatus.InvalidContent;
                    if(length>ImageAssetStore.MaxAssetBytes)return ImagePreviewStatus.ResourceLimitExceeded;
                    var bytes=new byte[(int)length];
                    int offset=0;
                    while(offset<bytes.Length)
                    {
                        int n=source.Read(bytes,offset,bytes.Length-offset);
                        if(n<=0)return ImagePreviewStatus.InvalidContent;
                        offset+=n;
                    }
                    if(source.ReadByte()!=-1)return ImagePreviewStatus.InvalidContent;
                    using(var buffer=new MemoryStream(bytes,false))
                    using(var image=Open(buffer,format,out var status))
                    {
                        if(image==null)return status;
                    }
                    var candidate=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),Path.GetFileName(path),format);
                    var result=store.Register(candidate,bytes);
                    if(result==ImagePreviewStatus.Ready)asset=candidate;
                    return result;
                }
            }
            catch(IOException){return ImagePreviewStatus.Failed;}
            catch(UnauthorizedAccessException){return ImagePreviewStatus.Failed;}
            catch(ArgumentException){return ImagePreviewStatus.InvalidContent;}
            catch(NotSupportedException){return ImagePreviewStatus.InvalidContent;}
            catch(ExternalException){return ImagePreviewStatus.InvalidContent;}
            catch(OutOfMemoryException){return ImagePreviewStatus.ResourceLimitExceeded;}
        }

        internal static Image Open(Stream source, ImageAssetFormat format, out ImagePreviewStatus status)
        {
            status = ImagePreviewStatus.AdapterUnavailable;
            if (format == ImageAssetFormat.Tga)
                return TgaScreenReader.Read(source, out status);
            var expected = Format(format);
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
                    if (format == ImageAssetFormat.Gif)
                        image.SelectActiveFrame(FrameDimension.Time, 0);
                    else if (format == ImageAssetFormat.Tiff)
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

        public static string Describe(ImagePreviewStatus status)
        {
            switch (status)
            {
                case ImagePreviewStatus.Ready: return "图片预检通过，尚未绘制";
                case ImagePreviewStatus.Drawn: return "静态图片显示完成";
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
