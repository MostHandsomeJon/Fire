using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>文字段落的水平对齐语义。</summary>
    public enum TextAlignment
    {
        /// <summary>左对齐。</summary>
        Left = 0,
        /// <summary>居中对齐。</summary>
        Center = 1,
        /// <summary>右对齐。</summary>
        Right = 2
    }

    /// <summary>离线文字排列方向。</summary>
    public enum TextArrangement
    {
        /// <summary>水平排列。</summary>
        Horizontal = 0,
        /// <summary>垂直排列。</summary>
        Vertical = 1
    }

    /// <summary>萤火自定义字距语义，不假定与第三方枚举数值等价。</summary>
    public enum TextSpacingMode
    {
        /// <summary>字体自身的默认前进距离，字距值不生效。</summary>
        FontDefault = 0,
        /// <summary>请求额外字符间隔，单位毫米。</summary>
        ExtraGap = 1,
        /// <summary>请求固定字符前进距离，单位毫米。</summary>
        FixedAdvance = 2
    }

    /// <summary>不可变文字排版配置，只表达离线设计意图，实际尺寸由显示层测量。</summary>
    public sealed class TextLayoutSettings
    {
        #region 字段与属性

        /// <summary>请求的字符高度，毫米。</summary>
        public double CharacterHeight { get; }

        /// <summary>请求的平均字符宽度；空值表示使用字体比例。</summary>
        public double? CharacterWidth { get; }

        /// <summary>请求的空格宽度；空值表示使用字体默认值。</summary>
        public double? SpaceWidth { get; }

        /// <summary>字符倾斜角，度，不等同于整个对象的旋转角。</summary>
        public double SlantAngle { get; }

        /// <summary>字符间距类型。</summary>
        public TextSpacingMode SpacingMode { get; }

        /// <summary>字距配置，毫米；默认字距模式下不生效。</summary>
        public double CharacterSpacing { get; }

        /// <summary>行之间的附加间距，毫米。</summary>
        public double LineSpacing { get; }

        /// <summary>文字对齐方式。</summary>
        public TextAlignment Alignment { get; }

        /// <summary>文字排列方式。</summary>
        public TextArrangement Arrangement { get; }

        /// <summary>固定文本长度，毫米；空值表示自然长度。</summary>
        public double? FixedTextLength { get; }

        #endregion

        #region 构造函数

        /// <summary>创建并验证完整排版配置。</summary>
        /// <param name="characterHeight">正字符高度。</param>
        /// <param name="characterWidth">可选正平均字符宽度。</param>
        /// <param name="spaceWidth">可选非负空格宽度。</param>
        /// <param name="slantAngle">字符倾斜角，严格位于 -90 至 90 度之间。</param>
        /// <param name="spacingMode">字距模式。</param>
        /// <param name="characterSpacing">字距值；固定前进距离模式要求正数。</param>
        /// <param name="lineSpacing">非负附加行间距。</param>
        /// <param name="alignment">对齐方式。</param>
        /// <param name="arrangement">排列方向。</param>
        /// <param name="fixedTextLength">可选正固定文本长度。</param>
        public TextLayoutSettings(double characterHeight = 5, double? characterWidth = null,
            double? spaceWidth = null, double slantAngle = 0,
            TextSpacingMode spacingMode = TextSpacingMode.FontDefault, double characterSpacing = 0,
            double lineSpacing = 0, TextAlignment alignment = TextAlignment.Left,
            TextArrangement arrangement = TextArrangement.Horizontal, double? fixedTextLength = null)
        {
            // 1、校验枚举和所有有限尺寸，避免无效配置进入对象草稿。
            if (!Enum.IsDefined(typeof(TextSpacingMode), spacingMode) ||
                !Enum.IsDefined(typeof(TextAlignment), alignment) ||
                !Enum.IsDefined(typeof(TextArrangement), arrangement))
            {
                throw new ArgumentException("文字排版模式未定义。");
            }

            ObjectCoordinateRules.Check(characterHeight, nameof(characterHeight), true);
            if (characterWidth.HasValue)
            {
                ObjectCoordinateRules.Check(characterWidth.Value, nameof(characterWidth), true);
            }

            if (spaceWidth.HasValue)
            {
                CheckNonNegative(spaceWidth.Value, nameof(spaceWidth));
            }

            if (fixedTextLength.HasValue)
            {
                ObjectCoordinateRules.Check(fixedTextLength.Value, nameof(fixedTextLength), true);
            }

            if (double.IsNaN(slantAngle) || double.IsInfinity(slantAngle) || slantAngle <= -90 || slantAngle >= 90)
            {
                throw new ArgumentOutOfRangeException(nameof(slantAngle));
            }

            ObjectCoordinateRules.Check(characterSpacing, nameof(characterSpacing),
                spacingMode == TextSpacingMode.FixedAdvance);
            CheckNonNegative(lineSpacing, nameof(lineSpacing));

            // 2、完成全部验证后保存配置，未生效字距仍保留供模式切换。
            CharacterHeight = characterHeight;
            CharacterWidth = characterWidth;
            SpaceWidth = spaceWidth;
            SlantAngle = slantAngle;
            SpacingMode = spacingMode;
            CharacterSpacing = characterSpacing;
            LineSpacing = lineSpacing;
            Alignment = alignment;
            Arrangement = arrangement;
            FixedTextLength = fixedTextLength;
        }

        #endregion

        #region 私有方法

        /// <summary>校验非负有限间距。</summary>
        /// <param name="value">待校验值。</param>
        /// <param name="name">参数名。</param>
        private static void CheckNonNegative(double value, string name)
        {
            ObjectCoordinateRules.Check(value, name);
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        #endregion
    }
}
