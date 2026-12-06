using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>图片原始资源格式，仅为数据分类，并非已经支持的解析器清单。</summary>
    public enum ImageAssetFormat
    {
        /// <summary>PNG 像素图片。</summary>
        Png = 1,
        /// <summary>JPEG/JPG 像素图片。</summary>
        Jpeg = 2,
        /// <summary>BMP 像素图片。</summary>
        Bmp = 3,
        /// <summary>TIFF/TIF 像素图片。</summary>
        Tiff = 4,
        /// <summary>GIF 像素图片。</summary>
        Gif = 5,
        /// <summary>TGA 像素图片。</summary>
        Tga = 6,
        /// <summary>SVG 矢量文档。</summary>
        Svg = 7,
        /// <summary>DXF 矢量文档。</summary>
        Dxf = 8,
        /// <summary>AI 矢量文档。</summary>
        Ai = 9,
        /// <summary>PLT 矢量文档。</summary>
        Plt = 10
    }

    /// <summary>内部资源表示类型，不作为独立业务对象。</summary>
    public enum ImageSourceKind
    {
        /// <summary>尚未选择图片资源。</summary>
        None = 0,
        /// <summary>像素数据。</summary>
        Raster = 1,
        /// <summary>矢量数据。</summary>
        Vector = 2
    }

    /// <summary>
    /// 不可变图片资源引用，区分资源身份和内容快照。
    /// 文件名只用于显示；真实数据由后续工程资源服务按 ID 解析。
    /// 本类不读取文件、不持有 Bitmap、原生句柄或解析结果。
    /// </summary>
    public sealed class ImageAssetReference
    {
        #region 字段与属性

        /// <summary>稳定的工程资源身份。</summary>
        public Guid ResourceId { get; }

        /// <summary>资源本次内容的版本标识，由资源提供者生成。</summary>
        public Guid ContentVersion { get; }

        /// <summary>仅用于界面显示的原始文件名称。</summary>
        public string FileName { get; }

        /// <summary>资源格式，实际文件内容需由导入服务确认。</summary>
        public ImageAssetFormat Format { get; }

        /// <summary>由格式派生的内部资源分类。</summary>
        public ImageSourceKind Kind { get; }

        /// <summary>可选原始宽高比，未知时为空；不代表显示尺寸。</summary>
        public double? NativeAspectRatio { get; }

        #endregion

        #region 构造函数

        /// <summary>创建完整资源引用，不读取或验证实际文件内容。</summary>
        /// <param name="resourceId">非空资源 ID。</param>
        /// <param name="contentVersion">非空内容版本。</param>
        /// <param name="fileName">显示文件名，不接受目录路径。</param>
        /// <param name="format">声明的资源格式。</param>
        /// <param name="nativeAspectRatio">可选正有限宽高比。</param>
        public ImageAssetReference(Guid resourceId, Guid contentVersion, string fileName,
            ImageAssetFormat format, double? nativeAspectRatio = null)
        {
            // 1、区分稳定身份及内容版本；文件名不参与资源定位。
            if (resourceId == Guid.Empty || contentVersion == Guid.Empty)
            {
                throw new ArgumentException("资源身份和内容版本不能为空。");
            }

            if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(new[] { '/', '\\', ':', '\0' }) >= 0 ||
                fileName == "." || fileName == ".." || fileName.Length > 255)
            {
                throw new ArgumentException("资源显示名称无效。", nameof(fileName));
            }

            // 2、只接受已经声明的格式及合法的可选元数据。
            ImageSourceKind kind = GetKind(format);
            if (nativeAspectRatio.HasValue)
            {
                double ratio = nativeAspectRatio.Value;
                if (double.IsNaN(ratio) || double.IsInfinity(ratio) || ratio <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(nativeAspectRatio));
                }
            }

            // 3、完整验证后发布不可变引用，不缓存文件字节。
            ResourceId = resourceId;
            ContentVersion = contentVersion;
            FileName = fileName;
            Format = format;
            Kind = kind;
            NativeAspectRatio = nativeAspectRatio;
        }

        #endregion

        #region 公共方法

        /// <summary>明确映射资源格式，未知格式不能默认为像素图片。</summary>
        /// <param name="format">待分类格式。</param>
        /// <returns>对应内部资源类型。</returns>
        public static ImageSourceKind GetKind(ImageAssetFormat format)
        {
            switch (format)
            {
                case ImageAssetFormat.Png:
                case ImageAssetFormat.Jpeg:
                case ImageAssetFormat.Bmp:
                case ImageAssetFormat.Tiff:
                case ImageAssetFormat.Gif:
                case ImageAssetFormat.Tga:
                    return ImageSourceKind.Raster;
                case ImageAssetFormat.Svg:
                case ImageAssetFormat.Dxf:
                case ImageAssetFormat.Ai:
                case ImageAssetFormat.Plt:
                    return ImageSourceKind.Vector;
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }

        #endregion
    }
}
