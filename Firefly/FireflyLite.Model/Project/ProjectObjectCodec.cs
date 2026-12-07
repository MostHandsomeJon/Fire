using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using FireflyLite.Model.Objects;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 普通离线图形原稿的 JSON 编解码入口。支持已完整映射的基础图形、文字、条码及图片，
    /// 不保存执行设置、显示缓存或历史记录。
    /// </summary>
    public static class ProjectObjectCodec
    {
        /// <summary>本阶段对象数量上限；独立于 JSON 字节限制。</summary>
        public const int MaxObjects = 10000;

        /// <summary>编码完整对象文档，未支持的类型导致整份转换失败。</summary>
        /// <param name="document">有序离线对象文档。</param>
        /// <returns>独立 UTF-8 字节，不包含任何外部文件。</returns>
        public static byte[] Encode(ProjectObjectDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (document.Count > MaxObjects) throw new InvalidDataException("离线对象数量超限。");

            // 1、先检查完整类型范围，避免为未适配对象生成部分数据或空专属属性。
            var objects = document.GetSnapshot();
            foreach (var item in objects) RequireSupported(item.ObjectType);
            // 正式原稿转换前检查完整文档引用；未确认类型仍保留诊断。
            ValidateReferences(document);

            // 2、复用原稿记录的规范字段和身份校验；保持对象顺序。
            var records = ProjectObjectRecord.CaptureDocument(document);
            var items = new JArray();
            foreach (var record in records)
            {
                var fields = new JObject();
                foreach (var field in record.Fields.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                    fields.Add(ProjectDescriptionCodec.CheckedString(field.Key), new JValue(field.Value));

                // 3、显式映射公共字段，不序列化领域对象或反射类型。
                var item = new JObject(
                    new JProperty("id", record.Id.ToString("N")),
                    new JProperty("type", record.ObjectType.ToString()),
                    new JProperty("name", ProjectDescriptionCodec.CheckedString(record.Name)),
                    new JProperty("visible", record.Visible),
                    new JProperty("fields", fields));
                // 专属组仅在对应记录中出现，既有图形及文字格式保持不变。
                if (record.TextData != null) item.Add("text", ProjectTextCodec.Encode(record.TextData));
                if (record.BarcodeData != null) item.Add("barcode", ProjectBarcodeCodec.Encode(record.BarcodeData));
                if (record.ImageData != null) item.Add("image", ProjectImageCodec.Encode(record.ImageData));
                items.Add(item);
            }

            // 4、复用有限 UTF-8 字节编码；不输出部分成功结果。
            return ProjectDescriptionCodec.Encode(new JObject(new JProperty("objects", items)),
                ProjectPackageLayout.MaxObjectsBytes);
        }

        /// <summary>从完整对象 JSON 构造独立文档候选。</summary>
        /// <param name="bytes">objects.json 实际字节。</param>
        /// <returns>所有对象记录通过校验后的新文档。</returns>
        public static ProjectObjectDocument Decode(byte[] bytes)
        {
            var root = ProjectDescriptionCodec.ReadObject(bytes, ProjectPackageLayout.MaxObjectsBytes);
            ProjectDescriptionCodec.RequireFields(root, "objects");
            var items = root["objects"] as JArray;
            if (items == null || items.Count > MaxObjects)
                throw new InvalidDataException("离线对象列表无效或超限。");

            var records = new List<ProjectObjectRecord>();
            var identities = new HashSet<Guid>();
            try
            {
                // 1、逐项验证准确身份及类型；重复身份不得自动重新编号。
                foreach (var token in items)
                {
                    var item = token as JObject;
                    if (item == null) throw new InvalidDataException("离线对象记录必须是 JSON 对象。");
                    if (item.Property("id", StringComparison.Ordinal) == null ||
                        item.Property("type", StringComparison.Ordinal) == null)
                        throw new InvalidDataException("离线对象身份或类型缺失。");
                    var id = ProjectDescriptionCodec.ReadId(item, "id");
                    if (!identities.Add(id)) throw new InvalidDataException("离线对象身份重复。");

                    // 2、只接受已列入本阶段契约的精确类型名，不接受数字枚举或组合名称。
                    var typeName = ProjectDescriptionCodec.ReadString(item, "type");
                    if (!Enum.TryParse(typeName, false, out GeometryObjectType type) ||
                        type.ToString() != typeName)
                        throw new InvalidDataException("离线对象类型无效。");
                    RequireSupported(type);
                    // 按类型校验准确字段集合，禁止附加其他类型的专属数据。
                    if (type == GeometryObjectType.Text)
                        ProjectDescriptionCodec.RequireFields(item, "id", "type", "name", "visible", "fields", "text");
                    else if (type == GeometryObjectType.Barcode)
                        ProjectDescriptionCodec.RequireFields(item, "id", "type", "name", "visible", "fields", "barcode");
                    else if (type == GeometryObjectType.Image)
                        ProjectDescriptionCodec.RequireFields(item, "id", "type", "name", "visible", "fields", "image");
                    else
                        ProjectDescriptionCodec.RequireFields(item, "id", "type", "name", "visible", "fields");

                    // 3、原稿字段只能是有限数字，不将字符串或布尔值强制转换为数字。
                    var fields = ProjectDescriptionCodec.RequireObject(item, "fields");
                    var values = new List<KeyValuePair<string, double>>();
                    foreach (var property in fields.Properties())
                        values.Add(new KeyValuePair<string, double>(property.Name, ReadFinite(property.Value)));

                    // 4、现有记录构造器验证每种图形的完整字段集合和规范值。
                    var name = ProjectDescriptionCodec.ReadString(item, "name");
                    var record = new ProjectObjectRecord(id, type, name,
                        ProjectDescriptionCodec.ReadBoolean(item, "visible"), values,
                        type == GeometryObjectType.Text ? ProjectTextCodec.Decode(
                            ProjectDescriptionCodec.RequireObject(item, "text")) : null,
                        type == GeometryObjectType.Barcode ? ProjectBarcodeCodec.Decode(
                            ProjectDescriptionCodec.RequireObject(item, "barcode")) : null,
                        type == GeometryObjectType.Image ? ProjectImageCodec.Decode(
                            ProjectDescriptionCodec.RequireObject(item, "image")) : null);
                    if (record.Name != name) throw new InvalidDataException("离线对象名称不是规范值。");
                    records.Add(record);
                }

                // 5、全部转换成功才返回文档；不修改任何原文档或编辑集合。
                var document = ProjectObjectRecord.RestoreDocument(records);
                ValidateReferences(document);
                return document;
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException("离线对象字段无效。", ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidDataException("离线对象记录无效。", ex);
            }
            catch (OverflowException ex)
            {
                throw new InvalidDataException("离线对象数值超出范围。", ex);
            }
            catch (NotSupportedException ex)
            {
                throw new InvalidDataException("当前离线对象类型尚未支持 JSON 恢复。", ex);
            }
        }

        /// <summary>核对正式离线文档引用，不重绑、不删除对象。</summary>
        /// <param name="document">完整文档候选。</param>
        private static void ValidateReferences(ProjectObjectDocument document)
        {
            // 先由统一审查建立完整身份索引，避免误拒绝前向引用。
            // 未确认类型沿用原有警告语义；缺失及自身引用阻止正式转换。
            var issue = ProjectObjectAudit.Inspect(document).FirstOrDefault(item =>
                item.Kind == ProjectObjectIssueKind.MissingReference || item.Kind == ProjectObjectIssueKind.SelfReference);
            if (issue != null)
                throw new InvalidDataException("离线对象引用无效：" + issue.ObjectId.ToString("N") +
                    " / " + issue.Kind + " / " + issue.ReferenceId);
        }

        /// <summary>限制本阶段支持的完整原稿类别。</summary>
        /// <param name="type">原有对象类型。</param>
        private static void RequireSupported(GeometryObjectType type)
        {
            // 专属属性尚未映射的类型必须明确失败，而不是仅写入公共数值。
            switch (type)
            {
                case GeometryObjectType.Rectangle:
                case GeometryObjectType.Line:
                case GeometryObjectType.Circle:
                case GeometryObjectType.Ellipse:
                case GeometryObjectType.Polygon:
                case GeometryObjectType.Curve:
                case GeometryObjectType.Spiral:
                case GeometryObjectType.Text:
                case GeometryObjectType.Barcode:
                case GeometryObjectType.Image:
                    return;
                default:
                    throw new NotSupportedException("当前离线 JSON 原稿尚未支持：" + type);
            }
        }

        /// <summary>读取一个准确类型的有限 JSON 数值。</summary>
        /// <param name="token">原始数值节点。</param>
        /// <returns>有限双精度数值。</returns>
        internal static double ReadFinite(JToken token)
        {
            // 与描述尺寸不同，普通图形数值允许零及负数；具体约束由原记录负责。
            if ((token.Type != JTokenType.Integer && token.Type != JTokenType.Float) ||
                !double.TryParse(token.ToString(Newtonsoft.Json.Formatting.None),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                double.IsNaN(value) || double.IsInfinity(value))
                throw new InvalidDataException("离线对象原稿字段必须为有限数字。");
            return value;
        }
    }
}
