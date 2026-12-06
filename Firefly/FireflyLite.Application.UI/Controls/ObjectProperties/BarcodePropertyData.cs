using System;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线条码专属配置的候选构造与值比较，不执行真实编码。</summary>
    public static class BarcodePropertyData
    {
        #region 公共方法

        /// <summary>验证完整配置并返回同身份候选，保留原对象位置。</summary>
        /// <param name="item">当前原稿。</param>
        /// <param name="content">固定内容。</param>
        /// <param name="encoding">码制参数。</param>
        /// <param name="appearance">显示配置。</param>
        /// <param name="human">附属文字。</param>
        /// <param name="variables">离线变量示例。</param>
        /// <returns>独立候选。</returns>
        public static BarcodeObject Build(BarcodeObject item, string content,
            BarcodeEncodingSettings encoding, BarcodeAppearanceSettings appearance,
            HumanReadableTextSettings human, VariableTextSettings variables)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var copy = (BarcodeObject)item.CloneForEdit();
            copy.SetBarcodeProperties(content, encoding, appearance, human, variables);
            return copy;
        }

        /// <summary>比较专属属性值，不比较名称、可见性或位置。</summary>
        /// <param name="a">原稿。</param>
        /// <param name="b">候选。</param>
        /// <returns>配置等价时为 true。</returns>
        public static bool Equivalent(BarcodeObject a, BarcodeObject b)
        {
            if (a == null || b == null) return false;
            return a.Content == b.Content && SameEncoding(a.Encoding, b.Encoding) &&
                SameAppearance(a.Appearance, b.Appearance) && SameHuman(a.HumanReadableText, b.HumanReadableText) &&
                a.Variables.Enabled == b.Variables.Enabled && a.Variables.Parts.Count == b.Variables.Parts.Count &&
                a.Variables.Parts.Zip(b.Variables.Parts, (x,y) =>
                    x.Kind == y.Kind && x.SourceKey == y.SourceKey && x.SampleText == y.SampleText).All(v => v);
        }

        #endregion

        #region 私有方法

        /// <summary>只比较当前码制适用的编码参数组。</summary>
        private static bool SameEncoding(BarcodeEncodingSettings a, BarcodeEncodingSettings b)
        {
            if (a.Symbology != b.Symbology) return false;
            switch (a.Symbology)
            {
                case BarcodeSymbology.QrCode:
                    return a.Qr.ErrorCorrection == b.Qr.ErrorCorrection && a.Qr.Version == b.Qr.Version &&
                        a.Qr.Mask == b.Qr.Mask && a.Qr.Mode == b.Qr.Mode;
                case BarcodeSymbology.DataMatrix:
                    return a.DataMatrix.Rows == b.DataMatrix.Rows && a.DataMatrix.Columns == b.DataMatrix.Columns;
                case BarcodeSymbology.Pdf417:
                    return a.Pdf417.Rows == b.Pdf417.Rows && a.Pdf417.Columns == b.Pdf417.Columns &&
                        a.Pdf417.ErrorCorrection == b.Pdf417.ErrorCorrection && a.Pdf417.Compact == b.Pdf417.Compact;
                default:
                    return a.Linear.Code39CheckCharacter == b.Linear.Code39CheckCharacter &&
                        a.Linear.Code39InterCharacterGap == b.Linear.Code39InterCharacterGap;
            }
        }

        /// <summary>比较自然尺寸、固定尺寸、静区与反色配置。</summary>
        private static bool SameAppearance(BarcodeAppearanceSettings a, BarcodeAppearanceSettings b)
        {
            return a.Size.ModuleSize == b.Size.ModuleSize && a.Size.LinearBarHeight == b.Size.LinearBarHeight &&
                a.Size.FixedWidth == b.Size.FixedWidth && a.Size.FixedHeight == b.Size.FixedHeight &&
                a.InvertPreviewColors == b.InvertPreviewColors &&
                (a.QuietZone == null ? b.QuietZone == null : b.QuietZone != null &&
                    a.QuietZone.Left == b.QuietZone.Left && a.QuietZone.Right == b.QuietZone.Right &&
                    a.QuietZone.Top == b.QuietZone.Top && a.QuietZone.Bottom == b.QuietZone.Bottom);
        }

        /// <summary>比较附属文字的字体、排版和独立显示请求，区分空串与空引用。</summary>
        private static bool SameHuman(HumanReadableTextSettings a, HumanReadableTextSettings b)
        {
            var f = a.Font; var g = b.Font;
            var l = a.Layout; var r = b.Layout;
            return a.Enabled == b.Enabled && a.OffsetX == b.OffsetX && a.OffsetY == b.OffsetY &&
                a.FixedWidth == b.FixedWidth && a.FixedHeight == b.FixedHeight && a.CustomText == b.CustomText &&
                f.Kind == g.Kind && f.FamilyName == g.FamilyName && f.Bold == g.Bold && f.Italic == g.Italic &&
                l.CharacterHeight == r.CharacterHeight && l.CharacterWidth == r.CharacterWidth &&
                l.SpaceWidth == r.SpaceWidth && l.SlantAngle == r.SlantAngle && l.SpacingMode == r.SpacingMode &&
                l.CharacterSpacing == r.CharacterSpacing && l.LineSpacing == r.LineSpacing &&
                l.Alignment == r.Alignment && l.Arrangement == r.Arrangement && l.FixedTextLength == r.FixedTextLength;
        }

        #endregion
    }
}
