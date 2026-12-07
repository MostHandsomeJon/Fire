using System;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线文字属性的独立候选及值比较，不持有字体资源或外部数据。</summary>
    public static class TextPropertyData
    {
        #region 公共方法

        /// <summary>完整验证文字配置并返回同身份候选，不修改传入对象。</summary>
        /// <param name="item">当前原稿。</param>
        /// <param name="content">固定文字。</param>
        /// <param name="font">字体配置。</param>
        /// <param name="layout">排版配置。</param>
        /// <param name="shape">造型配置。</param>
        /// <param name="variables">有序变量示例。</param>
        /// <returns>独立候选文字对象。</returns>
        public static TextObject Build(TextObject item, string content, FontSettings font,
            TextLayoutSettings layout, TextShapeSettings shape, VariableTextSettings variables)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var copy = (TextObject)item.CloneForEdit();
            copy.SetTextProperties(content, font, layout, shape, variables);
            return copy;
        }

        /// <summary>比较全部文字专属属性；不比较位置、名称及显示状态。</summary>
        /// <param name="a">原稿。</param>
        /// <param name="b">候选。</param>
        /// <returns>专属配置值一致时为 true。</returns>
        public static bool Equivalent(TextObject a, TextObject b)
        {
            if (a == null || b == null) return false;
            var f = a.Font;
            var g = b.Font;
            var l = a.Layout;
            var r = b.Layout;
            return a.Content == b.Content &&
                f.Kind == g.Kind && f.FamilyName == g.FamilyName && f.Bold == g.Bold && f.Italic == g.Italic &&
                l.CharacterHeight == r.CharacterHeight && l.CharacterWidth == r.CharacterWidth &&
                l.SpaceWidth == r.SpaceWidth && l.SlantAngle == r.SlantAngle &&
                l.SpacingMode == r.SpacingMode && l.CharacterSpacing == r.CharacterSpacing &&
                l.LineSpacing == r.LineSpacing && l.Alignment == r.Alignment &&
                l.Arrangement == r.Arrangement && l.FixedTextLength == r.FixedTextLength &&
                SameShape(a.Shape, b.Shape) &&
                a.Variables.Enabled == b.Variables.Enabled &&
                a.Variables.Parts.Count == b.Variables.Parts.Count &&
                a.Variables.Parts.Zip(b.Variables.Parts, (x, y) =>
                    x.Kind == y.Kind && x.SourceKey == y.SourceKey && x.SampleText == y.SampleText).All(v => v);
        }

        #endregion

        #region 私有方法

        /// <summary>比较互斥造型及适用参数。</summary>
        private static bool SameShape(TextShapeSettings a, TextShapeSettings b)
        {
            if (a.Kind != b.Kind) return false;
            switch (a.Kind)
            {
                case TextShapeKind.Plain: return true;
                case TextShapeKind.Arc:
                    return a.Arc.Diameter == b.Arc.Diameter && a.Arc.ReferenceAngle == b.Arc.ReferenceAngle &&
                        a.Arc.AngleLimit == b.Arc.AngleLimit && a.Arc.ReverseOrder == b.Arc.ReverseOrder &&
                        a.Arc.FlipVertical == b.Arc.FlipVertical;
                case TextShapeKind.AlongCurve:
                    return a.Curve.ReferenceObjectId == b.Curve.ReferenceObjectId &&
                        a.Curve.ReverseOrder == b.Curve.ReverseOrder;
                default: return false;
            }
        }

        #endregion
    }
}
