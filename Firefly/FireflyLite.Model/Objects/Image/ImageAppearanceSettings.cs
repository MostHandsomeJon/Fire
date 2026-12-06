using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>屏幕像素图像的互斥显示模式。</summary>
    public enum RasterPreviewMode
    {
        /// <summary>彩色显示。</summary>
        Color = 0,
        /// <summary>灰度显示。</summary>
        Grayscale = 1,
        /// <summary>二值显示。</summary>
        Binary = 2,
        /// <summary>黑白半调预览。</summary>
        Halftone = 3
    }

    /// <summary>不可变像素图片的离线外观请求；不执行图像处理。</summary>
    public sealed class RasterImageSettings
    {
        #region 字段与属性

        /// <summary>当前显示模式。</summary>
        public RasterPreviewMode Mode { get; }

        /// <summary>是否反转屏幕颜色。</summary>
        public bool InvertColors { get; }

        /// <summary>亮度调整请求，-1 至 1。</summary>
        public double Brightness { get; }

        /// <summary>对比度调整请求，-1 至 1。</summary>
        public double Contrast { get; }

        /// <summary>二值显示阈值，0 至 255；其他模式不生效。</summary>
        public int Threshold { get; }

        #endregion

        #region 构造函数

        /// <summary>保存完整图像外观配置，不修改原文件。</summary>
        /// <param name="mode">显示模式。</param>
        /// <param name="invertColors">是否反色。</param>
        /// <param name="brightness">亮度请求。</param>
        /// <param name="contrast">对比度请求。</param>
        /// <param name="threshold">二值阈值。</param>
        public RasterImageSettings(RasterPreviewMode mode = RasterPreviewMode.Color,
            bool invertColors = false, double brightness = 0, double contrast = 0, int threshold = 128)
        {
            // 1、检查有限范围及模式；不将无效输入裁剪到合法范围。
            if (!Enum.IsDefined(typeof(RasterPreviewMode), mode))
            {
                throw new ArgumentOutOfRangeException(nameof(mode));
            }

            CheckAdjustment(brightness, nameof(brightness));
            CheckAdjustment(contrast, nameof(contrast));
            if (threshold < 0 || threshold > 255)
            {
                throw new ArgumentOutOfRangeException(nameof(threshold));
            }

            // 2、保存原稿之外的显示配置；模式切换时保留非生效阈值。
            Mode = mode;
            InvertColors = invertColors;
            Brightness = brightness;
            Contrast = contrast;
            Threshold = threshold;
        }

        #endregion

        #region 私有方法

        /// <summary>校验归一化调整值。</summary>
        /// <param name="value">待校验数值。</param>
        /// <param name="name">参数名称。</param>
        private static void CheckAdjustment(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < -1 || value > 1)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        #endregion
    }

    /// <summary>不可变矢量文档的屏幕显示配置；不解析、修改或排序原始几何。</summary>
    public sealed class VectorImageSettings
    {
        #region 字段与属性

        /// <summary>是否在屏幕显示中保留源文档颜色。</summary>
        public bool PreserveSourceColors { get; }

        /// <summary>是否显示全部图层；为 false 时只显示选定图层。</summary>
        public bool ShowAllLayers { get; }

        /// <summary>选定图层的逻辑名称；资源解析时还需验证存在性。</summary>
        public IReadOnlyList<string> SelectedLayers { get; }

        #endregion

        #region 构造函数

        /// <summary>复制并校验图层选择数据。</summary>
        /// <param name="preserveSourceColors">是否保留源颜色。</param>
        /// <param name="showAllLayers">是否显示全部图层。</param>
        /// <param name="selectedLayers">可选图层集合，空集合表示未选择任何图层。</param>
        public VectorImageSettings(bool preserveSourceColors = true, bool showAllLayers = true,
            IEnumerable<string> selectedLayers = null)
        {
            // 1、限制列表大小并复制，不暴露调用方的可变集合。
            string[] copy = (selectedLayers ?? Enumerable.Empty<string>()).Take(1025).ToArray();
            if (copy.Length > 1024 || copy.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 255) ||
                copy.Distinct(StringComparer.Ordinal).Count() != copy.Length)
            {
                throw new ArgumentException("图层名称或数量无效。", nameof(selectedLayers));
            }

            // 2、明确区分全选与空选择，不隐式选择其他图层。
            PreserveSourceColors = preserveSourceColors;
            ShowAllLayers = showAllLayers;
            SelectedLayers = Array.AsReadOnly(copy);
        }

        #endregion
    }
}
