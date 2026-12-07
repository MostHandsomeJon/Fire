using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 统一图片对象的离线专属原稿。资源格式只决定内部属性类别，
    /// 不拆分对象类型，不持有文件字节、位图句柄或解析结果。
    /// </summary>
    public sealed class ProjectImageData
    {
        /// <summary>不可变原始资源引用；空值表示尚未选择资源。</summary>
        public ImageAssetReference Asset { get; }

        /// <summary>不可变公共显示框尺寸、比例锁定和不透明度。</summary>
        public ImageDisplaySettings Display { get; }

        /// <summary>像素资源专属显示属性；其他资源类型为空。</summary>
        public RasterImageSettings Raster { get; }

        /// <summary>矢量资源专属显示属性；其他资源类型为空。</summary>
        public VectorImageSettings Vector { get; }

        /// <summary>由资源格式派生的内部资源类别，不重复存储。</summary>
        public ImageSourceKind SourceKind => Asset == null ? ImageSourceKind.None : Asset.Kind;

        /// <summary>建立完整图片原稿记录，并校验资源与专属属性的对应关系。</summary>
        /// <param name="asset">原始资源引用，可为空。</param>
        /// <param name="display">必需的公共显示属性。</param>
        /// <param name="raster">像素资源必需的专属配置。</param>
        /// <param name="vector">矢量资源必需的专属配置。</param>
        public ProjectImageData(ImageAssetReference asset, ImageDisplaySettings display,
            RasterImageSettings raster, VectorImageSettings vector)
        {
            // 1、无论是否已选择资源，必须保留独立显示框属性。
            if (display == null) throw new ArgumentNullException(nameof(display));

            // 2、资源类别由已有不可变引用决定；严格要求专属属性互斥。
            // 禁止缺项时静默采用默认配置，或将旧资源的图层配置附加到像素资源。
            var kind = asset == null ? ImageSourceKind.None : asset.Kind;
            if ((kind == ImageSourceKind.Raster) != (raster != null))
                throw new ArgumentException("像素属性与图片资源类别不一致。", nameof(raster));
            if ((kind == ImageSourceKind.Vector) != (vector != null))
                throw new ArgumentException("矢量属性与图片资源类别不一致。", nameof(vector));

            // 3、所有属性组均由原模型校验且不可变，直接共享引用。
            // 实际资源内容、图层存在性和格式解析留待独立资源服务检查。
            Asset = asset;
            Display = display;
            Raster = raster;
            Vector = vector;
        }
    }
}
