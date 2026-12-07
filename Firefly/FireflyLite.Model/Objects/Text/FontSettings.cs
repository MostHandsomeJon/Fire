using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>离线文字字体类别；条码不属于文字字体。</summary>
    public enum TextFontKind
    {
        /// <summary>系统 TrueType 字体。</summary>
        TrueType = 0,

        /// <summary>单线字型资源。</summary>
        SingleLine = 1,

        /// <summary>点阵字型资源。</summary>
        DotMatrix = 2,

        /// <summary>SHX 字型资源。</summary>
        Shx = 3
    }

    /// <summary>
    /// 不可变字体配置，保存字体身份及样式，不持有系统字体句柄。
    /// 字体是否存在及其样式是否可渲染由后续字体提供器检查。
    /// </summary>
    public sealed class FontSettings
    {
        #region 字段与属性

        /// <summary>字体类别，不与第三方 SDK 枚举数值绑定。</summary>
        public TextFontKind Kind { get; }

        /// <summary>字体名称，非空。</summary>
        public string FamilyName { get; }

        /// <summary>是否请求粗体样式。</summary>
        public bool Bold { get; }

        /// <summary>是否请求斜体样式。</summary>
        public bool Italic { get; }

        #endregion

        #region 构造函数

        /// <summary>构造独立字体属性。</summary>
        /// <param name="kind">字体类别。</param>
        /// <param name="familyName">字体名称。</param>
        /// <param name="bold">是否请求粗体。</param>
        /// <param name="italic">是否请求斜体。</param>
        public FontSettings(TextFontKind kind, string familyName, bool bold = false, bool italic = false)
        {
            // 1、拒绝未知类别和空名称，不隐式替换字体。
            if (!Enum.IsDefined(typeof(TextFontKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (string.IsNullOrWhiteSpace(familyName))
            {
                throw new ArgumentException("字体名称不能为空。", nameof(familyName));
            }

            // 2、只保存配置，不加载字体资源。
            Kind = kind;
            FamilyName = familyName.Trim();
            Bold = bold;
            Italic = italic;
        }

        #endregion
    }
}
