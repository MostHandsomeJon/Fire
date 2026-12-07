using System;
using System.Collections.Generic;
using System.IO;
using FireflyLite.Model.Objects;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>普通离线文字专属原稿映射，不读取外部来源或生成显示结果。</summary>
    internal static class ProjectTextCodec
    {
        /// <summary>编码原文及完整属性组。</summary>
        /// <param name="data">不可变文字原稿。</param>
        /// <returns>独立 JSON 对象。</returns>
        internal static JObject Encode(ProjectTextData data)
        {
            // 固定原文与人工示例独立保存，禁用属性也不丢弃。
            return new JObject(new JProperty("content", ProjectDescriptionCodec.CheckedString(data.Content)),
                new JProperty("font", EncodeFont(data.Font)),
                new JProperty("layout", EncodeLayout(data.Layout)),
                new JProperty("shape", EncodeShape(data.Shape)),
                new JProperty("variables", EncodeVariables(data.Variables)));
        }

        /// <summary>读取完整文字原稿。</summary>
        /// <param name="value">文字专属 JSON。</param>
        /// <returns>经过领域校验的文字记录。</returns>
        internal static ProjectTextData Decode(JObject value)
        {
            // 必需分组缺失时拒绝，不使用默认值补齐。
            ProjectDescriptionCodec.RequireFields(value, "content", "font", "layout", "shape", "variables");
            return new ProjectTextData(ProjectDescriptionCodec.ReadString(value, "content"),
                DecodeFont(ProjectDescriptionCodec.RequireObject(value, "font")),
                DecodeLayout(ProjectDescriptionCodec.RequireObject(value, "layout")),
                DecodeShape(ProjectDescriptionCodec.RequireObject(value, "shape")),
                DecodeVariables(ProjectDescriptionCodec.RequireObject(value, "variables")));
        }

        /// <summary>编码字体身份及样式，不加载字体。</summary>
        /// <param name="font">原始字体配置。</param>
        /// <returns>字体 JSON。</returns>
        internal static JObject EncodeFont(FontSettings font)
        {
            return new JObject(new JProperty("kind", font.Kind.ToString()),
                new JProperty("familyName", ProjectDescriptionCodec.CheckedString(font.FamilyName)),
                new JProperty("bold", font.Bold), new JProperty("italic", font.Italic));
        }

        /// <summary>恢复字体描述。</summary>
        /// <param name="value">字体 JSON。</param>
        /// <returns>已校验配置。</returns>
        internal static FontSettings DecodeFont(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "kind", "familyName", "bold", "italic");
            var name = ProjectDescriptionCodec.ReadString(value, "familyName");
            var result = new FontSettings(ReadEnum<TextFontKind>(value, "kind"), name,
                ProjectDescriptionCodec.ReadBoolean(value, "bold"), ProjectDescriptionCodec.ReadBoolean(value, "italic"));
            // 拒绝会被构造函数静默修剪的名称。
            if (result.FamilyName != name) throw new InvalidDataException("字体名称不是规范值。");
            return result;
        }

        /// <summary>编码完整离线排版属性。</summary>
        /// <param name="layout">原始排版配置。</param>
        /// <returns>排版 JSON。</returns>
        internal static JObject EncodeLayout(TextLayoutSettings layout)
        {
            // 显式空值与零不同；当前不生效的字距值仍保留。
            return new JObject(new JProperty("characterHeight", layout.CharacterHeight),
                new JProperty("characterWidth", OptionalNumber(layout.CharacterWidth)),
                new JProperty("spaceWidth", OptionalNumber(layout.SpaceWidth)),
                new JProperty("slantAngle", layout.SlantAngle),
                new JProperty("spacingMode", layout.SpacingMode.ToString()),
                new JProperty("characterSpacing", layout.CharacterSpacing),
                new JProperty("lineSpacing", layout.LineSpacing),
                new JProperty("alignment", layout.Alignment.ToString()),
                new JProperty("arrangement", layout.Arrangement.ToString()),
                new JProperty("fixedTextLength", OptionalNumber(layout.FixedTextLength)));
        }

        /// <summary>恢复全部排版属性。</summary>
        /// <param name="value">排版 JSON。</param>
        /// <returns>领域构造器验证的配置。</returns>
        internal static TextLayoutSettings DecodeLayout(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "characterHeight", "characterWidth", "spaceWidth",
                "slantAngle", "spacingMode", "characterSpacing", "lineSpacing", "alignment", "arrangement", "fixedTextLength");
            // 数字必须有限且类型准确；范围由现有领域模型统一检查。
            return new TextLayoutSettings(ProjectObjectCodec.ReadFinite(value["characterHeight"]),
                ReadOptionalNumber(value["characterWidth"]), ReadOptionalNumber(value["spaceWidth"]),
                ProjectObjectCodec.ReadFinite(value["slantAngle"]), ReadEnum<TextSpacingMode>(value, "spacingMode"),
                ProjectObjectCodec.ReadFinite(value["characterSpacing"]), ProjectObjectCodec.ReadFinite(value["lineSpacing"]),
                ReadEnum<TextAlignment>(value, "alignment"), ReadEnum<TextArrangement>(value, "arrangement"),
                ReadOptionalNumber(value["fixedTextLength"]));
        }

        /// <summary>编码已有离线文字造型描述。</summary>
        /// <param name="shape">原始造型属性。</param>
        /// <returns>造型 JSON。</returns>
        private static JObject EncodeShape(TextShapeSettings shape)
        {
            // 只保留原稿和引用身份，不生成曲线或排版结果。
            var arc = shape.Arc;
            var curve = shape.Curve;
            return new JObject(new JProperty("kind", shape.Kind.ToString()),
                new JProperty("arc", arc == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("diameter", arc.Diameter), new JProperty("referenceAngle", arc.ReferenceAngle),
                    new JProperty("angleLimit", OptionalNumber(arc.AngleLimit)),
                    new JProperty("reverseOrder", arc.ReverseOrder), new JProperty("flipVertical", arc.FlipVertical))),
                new JProperty("curve", curve == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("referenceObjectId", curve.ReferenceObjectId.ToString("N")),
                    new JProperty("reverseOrder", curve.ReverseOrder))));
        }

        /// <summary>恢复互斥的离线文字造型，不解析实际参考对象。</summary>
        /// <param name="value">造型 JSON。</param>
        /// <returns>原有工厂创建的配置。</returns>
        private static TextShapeSettings DecodeShape(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "kind", "arc", "curve");
            var kind = ReadEnum<TextShapeKind>(value, "kind");
            // 1、非当前模式的分组必须为空，避免隐藏数据被丢弃。
            if ((kind == TextShapeKind.Arc) != (value["arc"].Type != JTokenType.Null) ||
                (kind == TextShapeKind.AlongCurve) != (value["curve"].Type != JTokenType.Null))
                throw new InvalidDataException("文字造型属性与模式不一致。");
            // 2、复用现有工厂并检查原稿规范值。
            switch (kind)
            {
                case TextShapeKind.Plain: return TextShapeSettings.Plain();
                case TextShapeKind.Arc:
                    var arc = ProjectDescriptionCodec.RequireObject(value, "arc");
                    ProjectDescriptionCodec.RequireFields(arc, "diameter", "referenceAngle", "angleLimit", "reverseOrder", "flipVertical");
                    var angle = ProjectObjectCodec.ReadFinite(arc["referenceAngle"]);
                    var settings = new ArcTextSettings(ProjectObjectCodec.ReadFinite(arc["diameter"]), angle,
                        ReadOptionalNumber(arc["angleLimit"]), ProjectDescriptionCodec.ReadBoolean(arc, "reverseOrder"),
                        ProjectDescriptionCodec.ReadBoolean(arc, "flipVertical"));
                    if (settings.ReferenceAngle != angle) throw new InvalidDataException("文字造型角度不是规范值。");
                    return TextShapeSettings.ForArc(settings);
                case TextShapeKind.AlongCurve:
                    var curve = ProjectDescriptionCodec.RequireObject(value, "curve");
                    ProjectDescriptionCodec.RequireFields(curve, "referenceObjectId", "reverseOrder");
                    return TextShapeSettings.AlongCurve(new CurveTextSettings(
                        ProjectDescriptionCodec.ReadId(curve, "referenceObjectId"),
                        ProjectDescriptionCodec.ReadBoolean(curve, "reverseOrder")));
                default: throw new InvalidDataException("未知文字造型。");
            }
        }

        /// <summary>编码有序人工示例及逻辑来源键，不读取来源。</summary>
        /// <param name="variables">原始片段配置。</param>
        /// <returns>片段 JSON。</returns>
        internal static JObject EncodeVariables(VariableTextSettings variables)
        {
            var parts = new JArray();
            foreach (var part in variables.Parts)
                parts.Add(new JObject(new JProperty("kind", part.Kind.ToString()),
                    new JProperty("sourceKey", ProjectDescriptionCodec.CheckedString(part.SourceKey)),
                    new JProperty("sampleText", ProjectDescriptionCodec.CheckedString(part.SampleText))));
            return new JObject(new JProperty("enabled", variables.Enabled), new JProperty("parts", parts));
        }

        /// <summary>恢复有序离线片段，不执行变量求值。</summary>
        /// <param name="value">变量 JSON。</param>
        /// <returns>经过原模型约束的配置。</returns>
        internal static VariableTextSettings DecodeVariables(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "enabled", "parts");
            var parts = value["parts"] as JArray;
            if (parts == null || parts.Count > VariableTextSettings.MaxParts)
                throw new InvalidDataException("文字片段列表无效或超限。");
            // 1、逐项检查精确字段、来源枚举及规范键。
            var result = new List<VariableTextPart>();
            foreach (var token in parts)
            {
                var part = token as JObject;
                if (part == null) throw new InvalidDataException("文字片段必须为 JSON 对象。");
                ProjectDescriptionCodec.RequireFields(part, "kind", "sourceKey", "sampleText");
                var key = ProjectDescriptionCodec.ReadString(part, "sourceKey");
                var item = new VariableTextPart(ReadEnum<TextSourceKind>(part, "kind"), key,
                    ProjectDescriptionCodec.ReadString(part, "sampleText"));
                if (item.SourceKey != key) throw new InvalidDataException("文字来源键不是规范值。");
                result.Add(item);
            }
            // 2、原模型检查文本总量和启用状态，不读取任何真实来源。
            return new VariableTextSettings(ProjectDescriptionCodec.ReadBoolean(value, "enabled"), result);
        }

        /// <summary>读取准确的已定义枚举名称。</summary>
        /// <typeparam name="T">明确的枚举类型。</typeparam>
        /// <param name="value">父对象。</param>
        /// <param name="name">字段名。</param>
        /// <returns>有效枚举。</returns>
        internal static T ReadEnum<T>(JObject value, string name) where T : struct, Enum
        {
            var text = ProjectDescriptionCodec.ReadString(value, name);
            if (!Enum.TryParse(text, false, out T result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != text)
                throw new InvalidDataException("文字枚举字段无效：" + name);
            return result;
        }

        /// <summary>编码可选数字。</summary>
        /// <param name="value">原始可选值。</param>
        /// <returns>数字或 null 节点。</returns>
        internal static JToken OptionalNumber(double? value)
        {
            return value.HasValue ? new JValue(value.Value) : JValue.CreateNull();
        }

        /// <summary>读取可选有限数字。</summary>
        /// <param name="token">数字节点。</param>
        /// <returns>有限数值或 null。</returns>
        internal static double? ReadOptionalNumber(JToken token)
        {
            return token.Type == JTokenType.Null ? (double?)null : ProjectObjectCodec.ReadFinite(token);
        }
    }
}
