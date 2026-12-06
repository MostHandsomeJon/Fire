using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>条码附属的人可读文字配置，不建立独立 TextObject。</summary>
    public sealed class HumanReadableTextSettings
    {
        #region 字段与属性

        /// <summary>是否请求显示附属文字。</summary>
        public bool Enabled { get; }

        /// <summary>复用文字对象已有不可变字体配置。</summary>
        public FontSettings Font { get; }

        /// <summary>字符高度、宽度、间距及其他排版请求。</summary>
        public TextLayoutSettings Layout { get; }

        /// <summary>相对条码的水平显示偏移，毫米。</summary>
        public double OffsetX { get; }

        /// <summary>相对条码的垂直显示偏移，毫米。</summary>
        public double OffsetY { get; }

        /// <summary>独立固定文字宽度；空值表示自然尺寸。</summary>
        public double? FixedWidth { get; }

        /// <summary>独立固定文字高度；空值表示自然尺寸。</summary>
        public double? FixedHeight { get; }

        /// <summary>空引用表示显示原始内容；非空值是用户指定的普通显示文本。</summary>
        public string CustomText { get; }

        #endregion

        #region 构造函数

        /// <summary>验证并保存附属文字属性。</summary>
        /// <param name="enabled">是否显示。</param>
        /// <param name="font">字体配置。</param>
        /// <param name="layout">排版配置；不使用 Layout.FixedTextLength，固定尺寸由本组管理。</param>
        /// <param name="offsetX">水平偏移。</param>
        /// <param name="offsetY">垂直偏移。</param>
        /// <param name="fixedWidth">可选固定宽度。</param>
        /// <param name="fixedHeight">可选固定高度。</param>
        /// <param name="customText">可选自定义显示文字，不改变条码内容。</param>
        public HumanReadableTextSettings(bool enabled, FontSettings font, TextLayoutSettings layout,
            double offsetX = 0, double offsetY = 0, double? fixedWidth = null,
            double? fixedHeight = null, string customText = null)
        {
            // 1、复用字体及排版模型，但禁止两套固定尺寸同时存在。
            if (font == null || layout == null || layout.FixedTextLength.HasValue)
            {
                throw new ArgumentException("附属文字配置无效或存在重复固定尺寸。");
            }

            ObjectCoordinateRules.Check(offsetX, nameof(offsetX));
            ObjectCoordinateRules.Check(offsetY, nameof(offsetY));
            if (fixedWidth.HasValue != fixedHeight.HasValue)
            {
                throw new ArgumentException("附属文字固定宽高必须成对设置。");
            }

            if (fixedWidth.HasValue)
            {
                ObjectCoordinateRules.Check(fixedWidth.Value, nameof(fixedWidth), true);
                ObjectCoordinateRules.Check(fixedHeight.Value, nameof(fixedHeight), true);
            }

            if (customText != null && customText.Length > VariableTextSettings.MaxTextLength)
            {
                throw new ArgumentException("附属文字超过编辑上限。", nameof(customText));
            }

            // 2、显示文本与实际编码内容分离；不解释手册的占位符语法。
            Enabled = enabled;
            Font = font;
            Layout = layout;
            OffsetX = offsetX;
            OffsetY = offsetY;
            FixedWidth = fixedWidth;
            FixedHeight = fixedHeight;
            CustomText = customText;
        }

        #endregion
    }
}
