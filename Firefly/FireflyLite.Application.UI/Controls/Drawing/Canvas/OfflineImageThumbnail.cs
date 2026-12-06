using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通像素图片的独立缩略图。调用方拥有返回的 Bitmap；不缓存或改变原始资源。</summary>
    public static class OfflineImageThumbnail
    {
        public const int MaxSide=512;

        /// <summary>生成等比例独立缩略图。</summary>
        /// <param name="resource">当前不可变图片资源。</param>
        /// <param name="maxSide">缩略图最长边上限。</param>
        /// <param name="thumbnail">成功时返回独立位图，由调用方释放。</param>
        /// <param name="originalSize">成功时返回原始像素尺寸。</param>
        /// <returns>图片处理状态。</returns>
        public static ImagePreviewStatus Create(OfflineImageResource resource,int maxSide,
            out Bitmap thumbnail,out Size originalSize)
        {
            // 初始化输出，失败时不返回不完整位图。
            thumbnail=null;
            originalSize=Size.Empty;
            if(maxSide<=0||maxSide>MaxSide)throw new ArgumentOutOfRangeException(nameof(maxSide));
            if(resource==null)return ImagePreviewStatus.NoAsset;
            if(resource.Reference.Kind!=ImageSourceKind.Raster)return ImagePreviewStatus.AdapterUnavailable;
            Bitmap candidate=null;
            try
            {
                using(var stream=resource.OpenRead())
                using(var image=OfflineImageRaster.Open(stream,resource.Reference.Format,out var status))
                {
                    if(image==null)return status;
                    // 按最长边等比例缩小，不放大原图。
                    double scale=Math.Min(1d,(double)maxSide/Math.Max(image.Width,image.Height));
                    int w=Math.Max(1,(int)Math.Round(image.Width*scale));
                    int h=Math.Max(1,(int)Math.Round(image.Height*scale));
                    candidate=new Bitmap(w,h,PixelFormat.Format32bppArgb);
                    using(var graphics=Graphics.FromImage(candidate))
                    using(var attributes=new ImageAttributes())
                    {
                        graphics.Clear(Color.Transparent);
                        graphics.CompositingMode=CompositingMode.SourceCopy;
                        graphics.InterpolationMode=InterpolationMode.HighQualityBilinear;
                        attributes.SetWrapMode(WrapMode.TileFlipXY);
                        graphics.DrawImage(image,new Rectangle(0,0,w,h),0,0,image.Width,image.Height,
                            GraphicsUnit.Pixel,attributes);
                    }
                    originalSize=new Size(image.Width,image.Height);
                    // 成功时转移位图所有权，否则由 finally 清理临时对象。
                    thumbnail=candidate;candidate=null;
                    return ImagePreviewStatus.Drawn;
                }
            }
            catch(OutOfMemoryException){return ImagePreviewStatus.ResourceLimitExceeded;}
            catch(ArgumentException){return ImagePreviewStatus.InvalidContent;}
            catch(ExternalException){return ImagePreviewStatus.InvalidContent;}
            finally{candidate?.Dispose();}
        }
    }
}
