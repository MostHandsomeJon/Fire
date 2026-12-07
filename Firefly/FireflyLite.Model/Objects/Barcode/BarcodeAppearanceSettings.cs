using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>不可变四边静区请求，使用模块倍数；不保证符合具体码制标准。</summary>
    public sealed class BarcodeQuietZone
    {
        #region 字段与属性

        /// <summary>左侧留白模块数。</summary>
        public double Left { get; }
        /// <summary>右侧留白模块数。</summary>
        public double Right { get; }
        /// <summary>顶部留白模块数。</summary>
        public double Top { get; }
        /// <summary>底部留白模块数。</summary>
        public double Bottom { get; }

        #endregion

        #region 构造函数

        /// <summary>验证四边非负有限的留白请求。</summary>
        /// <param name="left">左侧模块倍数。</param>
        /// <param name="right">右侧模块倍数。</param>
        /// <param name="top">顶部模块倍数。</param>
        /// <param name="bottom">底部模块倍数。</param>
        public BarcodeQuietZone(double left, double right, double top, double bottom)
        {
            // 完整验证后保存，不自动修正为某一码制的最小静区。
            Check(left, nameof(left));
            Check(right, nameof(right));
            Check(top, nameof(top));
            Check(bottom, nameof(bottom));
            Left = left;
            Right = right;
            Top = top;
            Bottom = bottom;
        }

        #endregion

        #region 私有方法

        /// <summary>校验非负有限的模块倍数。</summary>
        /// <param name="value">待检查数值。</param>
        /// <param name="name">参数名称。</param>
        private static void Check(double value, string name)
        {
            ObjectCoordinateRules.Check(value, name);
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        #endregion
    }

    /// <summary>
    /// 不可变条码离线显示尺寸。固定尺寸是请求值，不是已测量尺寸。
    /// 实际编码模块及长宽比例必须由未来显示组件验证。
    /// </summary>
    public sealed class BarcodeSizeSettings
    {
        #region 字段与属性

        /// <summary>自然尺寸模式下请求的模块宽度，毫米。</summary>
        public double ModuleSize { get; }

        /// <summary>线性码自然条高，毫米；其他码制不使用。</summary>
        public double LinearBarHeight { get; }

        /// <summary>固定显示宽度；空值表示自然尺寸。</summary>
        public double? FixedWidth { get; }

        /// <summary>固定显示高度；空值表示自然尺寸。</summary>
        public double? FixedHeight { get; }

        /// <summary>是否请求固定尺寸。</summary>
        public bool IsFixed => FixedWidth.HasValue;

        #endregion

        #region 构造函数

        /// <summary>验证自然尺寸及完整的可选固定尺寸。</summary>
        /// <param name="moduleSize">正模块尺寸请求。</param>
        /// <param name="linearBarHeight">正线性条高请求。</param>
        /// <param name="fixedWidth">可选正宽度。</param>
        /// <param name="fixedHeight">可选正高度。</param>
        public BarcodeSizeSettings(double moduleSize = 0.5, double linearBarHeight = 10,
            double? fixedWidth = null, double? fixedHeight = null)
        {
            // 1、自然尺寸始终保存；固定宽高必须同时存在或同时为空。
            ObjectCoordinateRules.Check(moduleSize, nameof(moduleSize), true);
            ObjectCoordinateRules.Check(linearBarHeight, nameof(linearBarHeight), true);
            if (fixedWidth.HasValue != fixedHeight.HasValue)
            {
                throw new ArgumentException("固定宽度和高度必须成对设置。");
            }

            if (fixedWidth.HasValue)
            {
                ObjectCoordinateRules.Check(fixedWidth.Value, nameof(fixedWidth), true);
                ObjectCoordinateRules.Check(fixedHeight.Value, nameof(fixedHeight), true);
            }

            // 2、只保存请求，不按固定尺寸隐式拉伸模块。
            ModuleSize = moduleSize;
            LinearBarHeight = linearBarHeight;
            FixedWidth = fixedWidth;
            FixedHeight = fixedHeight;
        }

        #endregion
    }

    /// <summary>统一条码离线外观配置，与码制专属编码选项分离。</summary>
    public sealed class BarcodeAppearanceSettings
    {
        #region 字段与属性

        /// <summary>自然或固定显示尺寸请求。</summary>
        public BarcodeSizeSettings Size { get; }

        /// <summary>四边留白请求；空值表示由未来编码/显示组件采用码制默认值。</summary>
        public BarcodeQuietZone QuietZone { get; }

        /// <summary>仅用于离线屏幕预览的黑白反色选项。</summary>
        public bool InvertPreviewColors { get; }

        #endregion

        #region 构造函数

        /// <summary>保存统一的外观配置。</summary>
        /// <param name="size">尺寸配置。</param>
        /// <param name="quietZone">可选四边留白。</param>
        /// <param name="invertPreviewColors">是否反转显示颜色。</param>
        public BarcodeAppearanceSettings(BarcodeSizeSettings size, BarcodeQuietZone quietZone = null,
            bool invertPreviewColors = false)
        {
            Size = size ?? throw new ArgumentNullException(nameof(size));
            QuietZone = quietZone;
            InvertPreviewColors = invertPreviewColors;
        }

        #endregion
    }
}
