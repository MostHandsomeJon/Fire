using System;
using System.Globalization;
using System.IO;
using FireflyLite.Model.Objects;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>统一条码的普通离线文档原稿映射，不生成编码图像或读取变量来源。</summary>
    internal static class ProjectBarcodeCodec
    {
        /// <summary>编码完整条码专属属性。</summary>
        /// <param name="data">不可变离线条码记录。</param>
        /// <returns>独立 JSON 对象。</returns>
        internal static JObject Encode(ProjectBarcodeData data)
        {
            // 固定内容与附属显示文字、变量示例独立保存。
            return new JObject(new JProperty("content", ProjectDescriptionCodec.CheckedString(data.Content)),
                new JProperty("encoding", EncodeEncoding(data.Encoding)),
                new JProperty("appearance", EncodeAppearance(data.Appearance)),
                new JProperty("humanReadableText", EncodeHumanText(data.HumanReadableText)),
                new JProperty("variables", ProjectTextCodec.EncodeVariables(data.Variables)));
        }

        /// <summary>恢复完整条码原稿，不检查实际编码容量或渲染结果。</summary>
        /// <param name="value">条码专属 JSON 对象。</param>
        /// <returns>经过原领域模型检查的记录。</returns>
        internal static ProjectBarcodeData Decode(JObject value)
        {
            // 各组必需，缺失时不自动生成默认码制或属性。
            ProjectDescriptionCodec.RequireFields(value, "content", "encoding", "appearance", "humanReadableText", "variables");
            return new ProjectBarcodeData(ProjectDescriptionCodec.ReadString(value, "content"),
                DecodeEncoding(ProjectDescriptionCodec.RequireObject(value, "encoding")),
                DecodeAppearance(ProjectDescriptionCodec.RequireObject(value, "appearance")),
                DecodeHumanText(ProjectDescriptionCodec.RequireObject(value, "humanReadableText")),
                ProjectTextCodec.DecodeVariables(ProjectDescriptionCodec.RequireObject(value, "variables")));
        }

        /// <summary>编码码制及唯一有效参数组，类别由码制派生。</summary>
        /// <param name="encoding">现有不可变编码描述。</param>
        /// <returns>编码描述 JSON。</returns>
        private static JObject EncodeEncoding(BarcodeEncodingSettings encoding)
        {
            // 不重复保存 Family；非当前选项组明确写为 null。
            var linear = encoding.Linear;
            var qr = encoding.Qr;
            var dm = encoding.DataMatrix;
            var pdf = encoding.Pdf417;
            return new JObject(new JProperty("symbology", encoding.Symbology.ToString()),
                new JProperty("linear", linear == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("code39CheckCharacter", linear.Code39CheckCharacter),
                    new JProperty("code39InterCharacterGap", ProjectTextCodec.OptionalNumber(linear.Code39InterCharacterGap)))),
                new JProperty("qr", qr == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("errorCorrection", qr.ErrorCorrection.ToString()),
                    new JProperty("version", OptionalInteger(qr.Version)),
                    new JProperty("mask", OptionalInteger(qr.Mask)),
                    new JProperty("mode", qr.Mode.ToString()))),
                new JProperty("dataMatrix", dm == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("rows", OptionalInteger(dm.Rows)), new JProperty("columns", OptionalInteger(dm.Columns)))),
                new JProperty("pdf417", pdf == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("rows", OptionalInteger(pdf.Rows)), new JProperty("columns", OptionalInteger(pdf.Columns)),
                    new JProperty("errorCorrection", OptionalInteger(pdf.ErrorCorrection)), new JProperty("compact", pdf.Compact))));
        }

        /// <summary>恢复唯一适用的码制参数组。</summary>
        /// <param name="value">编码描述 JSON。</param>
        /// <returns>由既有工厂创建的不可变配置。</returns>
        private static BarcodeEncodingSettings DecodeEncoding(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "symbology", "linear", "qr", "dataMatrix", "pdf417");
            var symbology = ProjectTextCodec.ReadEnum<BarcodeSymbology>(value, "symbology");
            // 1、明确选择唯一有效分组，其余分组必须为空，不能忽略冲突字段。
            string active;
            switch (symbology)
            {
                case BarcodeSymbology.QrCode: active = "qr"; break;
                case BarcodeSymbology.DataMatrix: active = "dataMatrix"; break;
                case BarcodeSymbology.Pdf417: active = "pdf417"; break;
                case BarcodeSymbology.Code39:
                case BarcodeSymbology.Code128:
                case BarcodeSymbology.Ean13:
                case BarcodeSymbology.Ean8:
                case BarcodeSymbology.UpcA: active = "linear"; break;
                default: throw new InvalidDataException("未知条码码制。");
            }
            foreach (var name in new[] { "linear", "qr", "dataMatrix", "pdf417" })
                if ((name == active) != (value[name].Type != JTokenType.Null))
                    throw new InvalidDataException("条码码制与专属属性不一致。");
            var group = ProjectDescriptionCodec.RequireObject(value, active);

            // 2、按精确字段恢复，复用原模型校验整数范围、成对属性及码制互斥。
            switch (active)
            {
                case "linear":
                    ProjectDescriptionCodec.RequireFields(group, "code39CheckCharacter", "code39InterCharacterGap");
                    return BarcodeEncodingSettings.ForLinear(symbology, new LinearBarcodeOptions(
                        ProjectDescriptionCodec.ReadBoolean(group, "code39CheckCharacter"),
                        ProjectTextCodec.ReadOptionalNumber(group["code39InterCharacterGap"])));
                case "qr":
                    ProjectDescriptionCodec.RequireFields(group, "errorCorrection", "version", "mask", "mode");
                    return BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(
                        ProjectTextCodec.ReadEnum<QrErrorCorrection>(group, "errorCorrection"),
                        ReadOptionalInteger(group["version"]), ReadOptionalInteger(group["mask"]),
                        ProjectTextCodec.ReadEnum<QrEncodingMode>(group, "mode")));
                case "dataMatrix":
                    ProjectDescriptionCodec.RequireFields(group, "rows", "columns");
                    return BarcodeEncodingSettings.ForDataMatrix(new DataMatrixBarcodeOptions(
                        ReadOptionalInteger(group["rows"]), ReadOptionalInteger(group["columns"])));
                case "pdf417":
                    ProjectDescriptionCodec.RequireFields(group, "rows", "columns", "errorCorrection", "compact");
                    return BarcodeEncodingSettings.ForPdf417(new Pdf417BarcodeOptions(
                        ReadOptionalInteger(group["rows"]), ReadOptionalInteger(group["columns"]),
                        ReadOptionalInteger(group["errorCorrection"]), ProjectDescriptionCodec.ReadBoolean(group, "compact")));
                default: throw new InvalidDataException("未知条码属性组。");
            }
        }

        /// <summary>编码离线显示外观，不保存派生尺寸或像素缓存。</summary>
        /// <param name="appearance">原始外观描述。</param>
        /// <returns>外观 JSON。</returns>
        private static JObject EncodeAppearance(BarcodeAppearanceSettings appearance)
        {
            var size = appearance.Size;
            var quiet = appearance.QuietZone;
            return new JObject(new JProperty("size", new JObject(
                    new JProperty("moduleSize", size.ModuleSize), new JProperty("linearBarHeight", size.LinearBarHeight),
                    new JProperty("fixedWidth", ProjectTextCodec.OptionalNumber(size.FixedWidth)),
                    new JProperty("fixedHeight", ProjectTextCodec.OptionalNumber(size.FixedHeight)))),
                new JProperty("quietZone", quiet == null ? JValue.CreateNull() : (JToken)new JObject(
                    new JProperty("left", quiet.Left), new JProperty("right", quiet.Right),
                    new JProperty("top", quiet.Top), new JProperty("bottom", quiet.Bottom))),
                new JProperty("invertPreviewColors", appearance.InvertPreviewColors));
        }

        /// <summary>恢复显示尺寸、可选留白及反色属性。</summary>
        /// <param name="value">外观 JSON。</param>
        /// <returns>既有不可变外观配置。</returns>
        private static BarcodeAppearanceSettings DecodeAppearance(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "size", "quietZone", "invertPreviewColors");
            var size = ProjectDescriptionCodec.RequireObject(value, "size");
            ProjectDescriptionCodec.RequireFields(size, "moduleSize", "linearBarHeight", "fixedWidth", "fixedHeight");
            // 留白的 null 与显式四边零值不同，原模型负责数值范围验证。
            BarcodeQuietZone quiet = null;
            if (value["quietZone"].Type != JTokenType.Null)
            {
                var q = ProjectDescriptionCodec.RequireObject(value, "quietZone");
                ProjectDescriptionCodec.RequireFields(q, "left", "right", "top", "bottom");
                quiet = new BarcodeQuietZone(ProjectObjectCodec.ReadFinite(q["left"]), ProjectObjectCodec.ReadFinite(q["right"]),
                    ProjectObjectCodec.ReadFinite(q["top"]), ProjectObjectCodec.ReadFinite(q["bottom"]));
            }
            return new BarcodeAppearanceSettings(new BarcodeSizeSettings(
                ProjectObjectCodec.ReadFinite(size["moduleSize"]), ProjectObjectCodec.ReadFinite(size["linearBarHeight"]),
                ProjectTextCodec.ReadOptionalNumber(size["fixedWidth"]), ProjectTextCodec.ReadOptionalNumber(size["fixedHeight"])),
                quiet, ProjectDescriptionCodec.ReadBoolean(value, "invertPreviewColors"));
        }

        /// <summary>编码附属显示文字，禁用时也保留全部属性。</summary>
        /// <param name="text">原始附属文字配置。</param>
        /// <returns>独立 JSON 对象。</returns>
        private static JObject EncodeHumanText(HumanReadableTextSettings text)
        {
            // 复用文字的字体及排版映射，不创建额外文字对象。
            return new JObject(new JProperty("enabled", text.Enabled),
                new JProperty("font", ProjectTextCodec.EncodeFont(text.Font)),
                new JProperty("layout", ProjectTextCodec.EncodeLayout(text.Layout)),
                new JProperty("offsetX", text.OffsetX), new JProperty("offsetY", text.OffsetY),
                new JProperty("fixedWidth", ProjectTextCodec.OptionalNumber(text.FixedWidth)),
                new JProperty("fixedHeight", ProjectTextCodec.OptionalNumber(text.FixedHeight)),
                new JProperty("customText", text.CustomText == null ? JValue.CreateNull() :
                    new JValue(ProjectDescriptionCodec.CheckedString(text.CustomText))));
        }

        /// <summary>恢复附属显示文字，不改变固定条码原文。</summary>
        /// <param name="value">附属文字 JSON。</param>
        /// <returns>已验证的不可变显示属性。</returns>
        private static HumanReadableTextSettings DecodeHumanText(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "enabled", "font", "layout", "offsetX", "offsetY",
                "fixedWidth", "fixedHeight", "customText");
            // 自定义文本 null 与空字符串分别保存；固定尺寸冲突由原模型拒绝。
            return new HumanReadableTextSettings(ProjectDescriptionCodec.ReadBoolean(value, "enabled"),
                ProjectTextCodec.DecodeFont(ProjectDescriptionCodec.RequireObject(value, "font")),
                ProjectTextCodec.DecodeLayout(ProjectDescriptionCodec.RequireObject(value, "layout")),
                ProjectObjectCodec.ReadFinite(value["offsetX"]), ProjectObjectCodec.ReadFinite(value["offsetY"]),
                ProjectTextCodec.ReadOptionalNumber(value["fixedWidth"]), ProjectTextCodec.ReadOptionalNumber(value["fixedHeight"]),
                value["customText"].Type == JTokenType.Null ? null : ProjectDescriptionCodec.ReadString(value, "customText"));
        }

        /// <summary>编码可选整数，保持自动值与明确零值的区别。</summary>
        /// <param name="value">可选整数。</param>
        /// <returns>整数或 null 节点。</returns>
        private static JToken OptionalInteger(int? value)
        {
            return value.HasValue ? new JValue(value.Value) : JValue.CreateNull();
        }

        /// <summary>读取严格整数或空值，不接受小数或字符串转换。</summary>
        /// <param name="token">原始 JSON 节点。</param>
        /// <returns>可选整数。</returns>
        private static int? ReadOptionalInteger(JToken token)
        {
            if (token.Type == JTokenType.Null) return null;
            // 同时防止大整数溢出；原领域构造器继续检查具体范围。
            if (token.Type != JTokenType.Integer || !int.TryParse(token.ToString(Newtonsoft.Json.Formatting.None),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                throw new InvalidDataException("条码可选整数字段无效。");
            return value;
        }
    }
}
