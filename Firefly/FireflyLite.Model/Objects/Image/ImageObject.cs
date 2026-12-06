using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 统一离线图片对象，允许尚未选资源的草稿。
    /// 原始资源、放置尺寸及显示属性独立保存；不持有文件内容或显示句柄。
    /// </summary>
    public sealed class ImageObject : PlanarObject
    {
        #region 字段与属性

        /// <summary>唯一图片业务类型。</summary>
        public override GeometryObjectType ObjectType => GeometryObjectType.Image;

        /// <summary>提供离线显示位置及尺寸属性，实际绑定器尚未接入。</summary>
        public override ObjectCapabilities Capabilities => ObjectCapabilities.Position | ObjectCapabilities.Size2D;

        /// <summary>显示框左下角参考点。</summary>
        public PlanarPoint Position { get; private set; }

        /// <summary>不可变资源引用；为空表示等待选择资源。</summary>
        public ImageAssetReference Asset { get; private set; }

        /// <summary>内部资源类型，始终由当前资源派生。</summary>
        public ImageSourceKind SourceKind => Asset == null ? ImageSourceKind.None : Asset.Kind;

        /// <summary>是否已配置资源引用，不代表实际文件已读取成功。</summary>
        public bool HasAsset => Asset != null;

        /// <summary>不可变公共显示属性。</summary>
        public ImageDisplaySettings Display { get; private set; }

        /// <summary>仅像素资源具有的专属属性。</summary>
        public RasterImageSettings Raster { get; private set; }

        /// <summary>仅矢量资源具有的专属属性。</summary>
        public VectorImageSettings Vector { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建无资源的默认图片草稿，不虚构文件引用。</summary>
        public ImageObject() : base("图片")
        {
            Position = default(PlanarPoint);
            Display = new ImageDisplaySettings();
        }

        #endregion

        #region 公共方法

        /// <summary>设置左下角参考位置及平面高度。</summary>
        /// <param name="position">二维位置。</param>
        /// <param name="z">平面高度。</param>
        public void SetPosition(PlanarPoint position, double z)
        {
            ObjectCoordinateRules.Check(z, nameof(z));
            Position = position;
            Z = z;
        }

        /// <summary>整体替换显示配置，不影响资源及原始数据。</summary>
        /// <param name="display">完整显示配置。</param>
        public void SetDisplay(ImageDisplaySettings display)
        {
            Display = display ?? throw new ArgumentNullException(nameof(display));
        }

        /// <summary>
        /// 更换资源引用并保留位置、名称、显示尺寸和对象 ID。
        /// 同类别保留通用像素调整；不同矢量内容清空旧图层选择。
        /// 跨类别重新建立专属属性，不隐式转换原始资源。
        /// </summary>
        /// <param name="asset">已由调用方建立的新资源引用。</param>
        public void ReplaceAsset(ImageAssetReference asset)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            // 1、根据新资源类型构建对应参数组，拒绝保留不适用属性。
            RasterImageSettings raster = null;
            VectorImageSettings vector = null;
            if (asset.Kind == ImageSourceKind.Raster)
            {
                raster = Raster ?? new RasterImageSettings();
            }
            else
            {
                bool sameContent = Asset != null && Asset.ResourceId == asset.ResourceId &&
                    Asset.ContentVersion == asset.ContentVersion && Asset.Format == asset.Format;
                vector = sameContent && Vector != null ? Vector :
                    new VectorImageSettings(Vector == null || Vector.PreserveSourceColors);
            }

            // 2、只在候选属性完整后替换引用，位置及尺寸保持不变。
            Asset = asset;
            Raster = raster;
            Vector = vector;
        }

        /// <summary>清除资源及专属属性，保留图片对象和显示框。</summary>
        public void ClearAsset()
        {
            Asset = null;
            Raster = null;
            Vector = null;
        }

        /// <summary>整体应用像素外观，只允许像素资源使用。</summary>
        /// <param name="settings">合法像素配置。</param>
        public void SetRaster(RasterImageSettings settings)
        {
            if (SourceKind != ImageSourceKind.Raster)
            {
                throw new InvalidOperationException("当前不是像素图片资源。");
            }

            Raster = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>整体应用矢量显示属性，只允许矢量资源使用。</summary>
        /// <param name="settings">合法矢量配置。</param>
        public void SetVector(VectorImageSettings settings)
        {
            if (SourceKind != ImageSourceKind.Vector)
            {
                throw new InvalidOperationException("当前不是矢量图片资源。");
            }

            Vector = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region 保护方法

        /// <summary>复制对象独立状态，安全共享不可变资源引用及配置。</summary>
        /// <returns>独立可编辑对象；资源身份与内容版本保持不变。</returns>
        protected override PlanarObject CopyGeometry()
        {
            var copy = new ImageObject();
            copy.SetPosition(Position, Z);
            copy.SetDisplay(Display);
            copy.Asset = Asset;
            copy.Raster = Raster;
            copy.Vector = Vector;
            return copy;
        }

        #endregion
    }
}
