using System;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>图片离线配置候选及值比较。只处理资源引用，不访问文件或修改资源。</summary>
    public static class ImagePropertyData
    {
        #region 公共方法

        /// <summary>建立同身份候选，公共位置、宽高及比例锁取自当前会话。</summary>
        /// <param name="item">当前原稿。</param>
        /// <param name="asset">宿主提供的资源引用，空表示清除。</param>
        /// <param name="opacity">屏幕不透明度。</param>
        /// <param name="raster">像素显示配置。</param>
        /// <param name="vector">矢量显示配置。</param>
        /// <returns>独立候选。</returns>
        public static ImageObject Build(ImageObject item, ImageAssetReference asset, double opacity,
            RasterImageSettings raster, VectorImageSettings vector)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var kind = asset == null ? ImageSourceKind.None : asset.Kind;
            // 1、只允许资源类别对应的参数组，禁止隐式转换。
            if ((kind == ImageSourceKind.Raster) != (raster != null) ||
                (kind == ImageSourceKind.Vector) != (vector != null))
                throw new ArgumentException("资源类型与专属配置不一致。");

            // 2、独立候选保留当前会话的公共显示尺寸及位置。
            var copy = (ImageObject)item.CloneForEdit();
            if (asset == null) copy.ClearAsset();
            else copy.ReplaceAsset(asset);
            copy.SetDisplay(new ImageDisplaySettings(item.Display.Width, item.Display.Height,
                item.Display.LockAspectRatio, opacity));
            if (raster != null) copy.SetRaster(raster);
            if (vector != null) copy.SetVector(vector);
            return copy;
        }

        /// <summary>比较资源引用的全部元数据，不以显示文件名代替资源身份。</summary>
        public static bool SameAsset(ImageAssetReference a, ImageAssetReference b)
        {
            return a == null ? b == null : b != null &&
                a.ResourceId == b.ResourceId && a.ContentVersion == b.ContentVersion &&
                a.Format == b.Format && a.FileName == b.FileName && a.NativeAspectRatio == b.NativeAspectRatio;
        }

        /// <summary>比较专属属性，不比较公共位置、宽高、比例锁或名称。</summary>
        public static bool Equivalent(ImageObject a, ImageObject b)
        {
            if (a == null || b == null || !SameAsset(a.Asset, b.Asset) ||
                a.Display.Opacity != b.Display.Opacity) return false;
            if (a.Raster != null)
            {
                var x = a.Raster; var y = b.Raster;
                return y != null && x.Mode == y.Mode && x.InvertColors == y.InvertColors &&
                    x.Brightness == y.Brightness && x.Contrast == y.Contrast && x.Threshold == y.Threshold;
            }
            if (a.Vector != null)
            {
                var x = a.Vector; var y = b.Vector;
                return y != null && x.PreserveSourceColors == y.PreserveSourceColors &&
                    x.ShowAllLayers == y.ShowAllLayers && x.SelectedLayers.SequenceEqual(y.SelectedLayers, StringComparer.Ordinal);
            }
            return true;
        }

        #endregion
    }

    /// <summary>资源选择请求，携带发起时的对象版本凭据，供宿主防止过期回调。</summary>
    public sealed class ImageAssetRequestEventArgs : EventArgs
    {
        /// <summary>发起资源选择时的对象凭据。</summary>
        public ObjectVersionStamp Version { get; }

        /// <summary>建立资源选择请求。</summary>
        /// <param name="version">当前对象凭据。</param>
        public ImageAssetRequestEventArgs(ObjectVersionStamp version)
        {
            Version = version ?? throw new ArgumentNullException(nameof(version));
        }
    }
}
