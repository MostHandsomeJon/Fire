using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using FireflyLite.Model.Objects;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>普通离线图片原稿映射，只保存引用及屏幕显示属性，不读取或处理图像。</summary>
    internal static class ProjectImageCodec
    {
        /// <summary>编码完整统一图片原稿。</summary>
        /// <param name="data">不可变图片记录。</param>
        /// <returns>独立图片 JSON 对象。</returns>
        internal static JObject Encode(ProjectImageData data)
        {
            // 1、资源类别由格式派生，空图片不虚构资源引用。
            // 2、互斥专属组显式为空，公共显示框始终保存。
            return new JObject(
                new JProperty("asset", data.Asset == null ? JValue.CreateNull() : (JToken)EncodeAsset(data.Asset)),
                new JProperty("display", EncodeDisplay(data.Display)),
                new JProperty("raster", data.Raster == null ? JValue.CreateNull() : (JToken)EncodeRaster(data.Raster)),
                new JProperty("vector", data.Vector == null ? JValue.CreateNull() : (JToken)EncodeVector(data.Vector)));
        }

        /// <summary>恢复完整图片原稿，不加载实际资源。</summary>
        /// <param name="value">图片专属 JSON。</param>
        /// <returns>经过领域模型校验的记录。</returns>
        internal static ProjectImageData Decode(JObject value)
        {
            // 1、四组字段均须明确存在，不能以缺项代替空值。
            ProjectDescriptionCodec.RequireFields(value, "asset", "display", "raster", "vector");
            var asset = value["asset"].Type == JTokenType.Null ? null :
                DecodeAsset(ProjectDescriptionCodec.RequireObject(value, "asset"));
            // 2、先核对类别互斥，避免解释不属于当前资源的属性。
            var kind = asset == null ? ImageSourceKind.None : asset.Kind;
            if ((kind == ImageSourceKind.Raster) != (value["raster"].Type != JTokenType.Null) ||
                (kind == ImageSourceKind.Vector) != (value["vector"].Type != JTokenType.Null))
                throw new InvalidDataException("图片资源类别与专属属性不一致。");
            // 3、复用原模型检查显示配置及引用，不自动推断或修复字段。
            return new ProjectImageData(asset, DecodeDisplay(ProjectDescriptionCodec.RequireObject(value, "display")),
                kind == ImageSourceKind.Raster ? DecodeRaster(ProjectDescriptionCodec.RequireObject(value, "raster")) : null,
                kind == ImageSourceKind.Vector ? DecodeVector(ProjectDescriptionCodec.RequireObject(value, "vector")) : null);
        }

        /// <summary>编码原始图片资源元数据，可供后续资源清单复用。</summary>
        /// <param name="asset">准确资源引用。</param>
        /// <returns>不含路径或文件字节的 JSON。</returns>
        internal static JObject EncodeAsset(ImageAssetReference asset)
        {
            // 仅保存显示文件名和准确双标识，不将文件名当作定位路径。
            return new JObject(new JProperty("resourceId", asset.ResourceId.ToString("N")),
                new JProperty("contentVersion", asset.ContentVersion.ToString("N")),
                new JProperty("fileName", ProjectDescriptionCodec.CheckedString(asset.FileName)),
                new JProperty("format", asset.Format.ToString()),
                new JProperty("nativeAspectRatio", ProjectTextCodec.OptionalNumber(asset.NativeAspectRatio)));
        }

        /// <summary>恢复不可变资源引用，不搜索文件或替换版本。</summary>
        /// <param name="value">资源元数据 JSON。</param>
        /// <returns>准确图片引用。</returns>
        internal static ImageAssetReference DecodeAsset(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "resourceId", "contentVersion", "fileName", "format", "nativeAspectRatio");
            return new ImageAssetReference(ProjectDescriptionCodec.ReadId(value, "resourceId"),
                ProjectDescriptionCodec.ReadId(value, "contentVersion"),
                ProjectDescriptionCodec.ReadString(value, "fileName"),
                ProjectTextCodec.ReadEnum<ImageAssetFormat>(value, "format"),
                ProjectTextCodec.ReadOptionalNumber(value["nativeAspectRatio"]));
        }

        /// <summary>编码公共显示框，不使用原始比例覆盖用户设置。</summary>
        /// <param name="display">原始显示配置。</param>
        /// <returns>显示 JSON。</returns>
        private static JObject EncodeDisplay(ImageDisplaySettings display)
        {
            return new JObject(new JProperty("width", display.Width), new JProperty("height", display.Height),
                new JProperty("lockAspectRatio", display.LockAspectRatio), new JProperty("opacity", display.Opacity));
        }

        /// <summary>恢复独立显示框及可见属性。</summary>
        /// <param name="value">显示 JSON。</param>
        /// <returns>经原模型检查的显示配置。</returns>
        private static ImageDisplaySettings DecodeDisplay(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "width", "height", "lockAspectRatio", "opacity");
            return new ImageDisplaySettings(ProjectObjectCodec.ReadFinite(value["width"]),
                ProjectObjectCodec.ReadFinite(value["height"]), ProjectDescriptionCodec.ReadBoolean(value, "lockAspectRatio"),
                ProjectObjectCodec.ReadFinite(value["opacity"]));
        }

        /// <summary>编码已有位图屏幕显示属性，不执行像素运算。</summary>
        /// <param name="raster">原始显示属性。</param>
        /// <returns>位图属性 JSON。</returns>
        private static JObject EncodeRaster(RasterImageSettings raster)
        {
            // 不丢弃当前显示模式下未生效的属性。
            return new JObject(new JProperty("mode", raster.Mode.ToString()),
                new JProperty("invertColors", raster.InvertColors),
                new JProperty("brightness", raster.Brightness), new JProperty("contrast", raster.Contrast),
                new JProperty("threshold", raster.Threshold));
        }

        /// <summary>恢复位图显示属性，拒绝非整数字段及非法范围。</summary>
        /// <param name="value">位图属性 JSON。</param>
        /// <returns>原模型验证的配置。</returns>
        private static RasterImageSettings DecodeRaster(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "mode", "invertColors", "brightness", "contrast", "threshold");
            var token = value["threshold"];
            // 严格整数类型及溢出检查；合法范围由现有构造函数检查。
            if (token.Type != JTokenType.Integer || !int.TryParse(token.ToString(Newtonsoft.Json.Formatting.None),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var threshold))
                throw new InvalidDataException("图片显示阈值必须为整数。");
            return new RasterImageSettings(ProjectTextCodec.ReadEnum<RasterPreviewMode>(value, "mode"),
                ProjectDescriptionCodec.ReadBoolean(value, "invertColors"),
                ProjectObjectCodec.ReadFinite(value["brightness"]), ProjectObjectCodec.ReadFinite(value["contrast"]), threshold);
        }

        /// <summary>编码矢量屏幕显示配置，不读取或修改原始几何。</summary>
        /// <param name="vector">原始显示属性。</param>
        /// <returns>矢量属性 JSON。</returns>
        private static JObject EncodeVector(VectorImageSettings vector)
        {
            // 按原顺序保留图层选择，显示全部时也不丢弃已有选择。
            var layers = new JArray();
            foreach (var layer in vector.SelectedLayers)
                layers.Add(ProjectDescriptionCodec.CheckedString(layer));
            return new JObject(new JProperty("preserveSourceColors", vector.PreserveSourceColors),
                new JProperty("showAllLayers", vector.ShowAllLayers), new JProperty("selectedLayers", layers));
        }

        /// <summary>恢复矢量图层选择描述，不检查文件中实际图层。</summary>
        /// <param name="value">矢量属性 JSON。</param>
        /// <returns>不可变图层显示配置。</returns>
        private static VectorImageSettings DecodeVector(JObject value)
        {
            ProjectDescriptionCodec.RequireFields(value, "preserveSourceColors", "showAllLayers", "selectedLayers");
            var layers = value["selectedLayers"] as JArray;
            // 1、先检查类型和现有模型数量上限，禁止将空值解释为全选。
            if (layers == null || layers.Count > 1024) throw new InvalidDataException("图片图层列表无效或超限。");
            var names = new List<string>();
            foreach (var layer in layers)
            {
                if (layer.Type != JTokenType.String) throw new InvalidDataException("图片图层名称必须为字符串。");
                names.Add(ProjectDescriptionCodec.CheckedString((string)layer));
            }
            // 2、原模型统一检查空白、长度及重复项，保持大小写及顺序。
            return new VectorImageSettings(ProjectDescriptionCodec.ReadBoolean(value, "preserveSourceColors"),
                ProjectDescriptionCodec.ReadBoolean(value, "showAllLayers"), names);
        }
    }
}
