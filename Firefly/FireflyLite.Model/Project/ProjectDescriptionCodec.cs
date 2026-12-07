using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>独立离线工程描述快照，不包含对象、资源字节或执行状态。</summary>
    public sealed class ProjectDescriptionSnapshot
    {
        /// <summary>正式工程基础信息。</summary>
        public ProjectInfo Info { get; }
        /// <summary>用户填写的离线工件描述。</summary>
        public WorkpieceInfo Workpiece { get; }
        /// <summary>编辑工作区显示设置。</summary>
        public ProjectWorkspaceSettings Workspace { get; }

        /// <summary>构造完整且不可变的描述快照。</summary>
        /// <param name="info">工程信息。</param>
        /// <param name="workpiece">工件描述。</param>
        /// <param name="workspace">工作区设置。</param>
        public ProjectDescriptionSnapshot(ProjectInfo info, WorkpieceInfo workpiece, ProjectWorkspaceSettings workspace)
        {
            // 三个模块必须完整；不隐式补充缺失的工程字段。
            Info = info ?? throw new ArgumentNullException(nameof(info));
            Workpiece = workpiece ?? throw new ArgumentNullException(nameof(workpiece));
            Workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        }
    }

    /// <summary>
    /// format.json 和 project.json 的显式离线数据编解码。
    /// 仅构造描述模型，不解析原始资料或创建运行时对象。
    /// </summary>
    public static class ProjectDescriptionCodec
    {
        /// <summary>严格 UTF-8，无 BOM，拒绝无效字节及未配对代理字符。</summary>
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        /// <summary>格式声明的 JSON 字节。</summary>
        /// <returns>独立 UTF-8 数组。</returns>
        public static byte[] EncodeFormat()
        {
            // 内部格式修订号不进入用户可编辑工程属性。
            return Encode(new JObject(
                new JProperty("formatId", ProjectPackageLayout.FormatId),
                new JProperty("schemaRevision", ProjectPackageLayout.SchemaRevision)), ProjectPackageLayout.MaxFormatBytes);
        }

        /// <summary>检查格式标识和已支持的内部修订号。</summary>
        /// <param name="bytes">format.json 实际字节。</param>
        public static void ValidateFormat(byte[] bytes)
        {
            // 先验证 JSON 对象和精确字段集合，再确认格式标识及修订号类型和值。
            var root = ReadObject(bytes, ProjectPackageLayout.MaxFormatBytes);
            RequireFields(root, "formatId", "schemaRevision");
            if (ReadString(root, "formatId") != ProjectPackageLayout.FormatId ||
                root["schemaRevision"].Type != JTokenType.Integer ||
                root["schemaRevision"].ToString(Formatting.None) != ProjectPackageLayout.SchemaRevision.ToString(CultureInfo.InvariantCulture))
                throw new InvalidDataException("工程格式或内部存储修订号不受支持。");
        }

        /// <summary>将不可变工程描述编码为独立 JSON 字节。</summary>
        /// <param name="snapshot">需要编码的描述快照。</param>
        /// <returns>不含 BOM 的 UTF-8 字节。</returns>
        public static byte[] EncodeDescription(ProjectDescriptionSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));

            // 1、显式列出每个持久化字段；不序列化完整领域对象、类型名或额外属性。
            var info = snapshot.Info;
            var workpiece = snapshot.Workpiece;
            var workspace = snapshot.Workspace;
            var reference = workpiece.ReferenceModel;
            JToken referenceValue = reference == null ? JValue.CreateNull() : (JToken)new JObject(
                new JProperty("resourceId", reference.ResourceId.ToString("N")),
                new JProperty("contentVersion", reference.ContentVersion.ToString("N")),
                new JProperty("fileName", CheckedString(reference.FileName)));

            // 2、保留未知描述尺寸为 JSON null，单位沿用已有毫米元数据契约。
            var root = new JObject(
                new JProperty("info", new JObject(
                    new JProperty("id", info.Id.ToString("N")),
                    new JProperty("name", CheckedString(info.Name)),
                    new JProperty("description", CheckedString(info.Description)))),
                new JProperty("workpiece", new JObject(
                    new JProperty("name", CheckedString(workpiece.Name)),
                    new JProperty("material", CheckedString(workpiece.Material)),
                    new JProperty("color", CheckedString(workpiece.Color)),
                    new JProperty("lengthMm", NumberOrNull(workpiece.LengthMm)),
                    new JProperty("widthMm", NumberOrNull(workpiece.WidthMm)),
                    new JProperty("heightMm", NumberOrNull(workpiece.HeightMm)),
                    new JProperty("referenceModel", referenceValue))),
                new JProperty("workspace", new JObject(
                    new JProperty("showGrid", workspace.ShowGrid),
                    new JProperty("showAxes", workspace.ShowAxes))));

            // 3、统一编码并检查实际 UTF-8 字节上限。
            return Encode(root, ProjectPackageLayout.MaxProjectBytes);
        }

        /// <summary>从 project.json 恢复独立描述候选。</summary>
        /// <param name="bytes">原始 JSON 字节。</param>
        /// <returns>校验通过的描述快照；不代表工程资源已经存在。</returns>
        public static ProjectDescriptionSnapshot DecodeDescription(byte[] bytes)
        {
            var root = ReadObject(bytes, ProjectPackageLayout.MaxProjectBytes);
            RequireFields(root, "info", "workpiece", "workspace");
            var info = RequireObject(root, "info");
            var workpiece = RequireObject(root, "workpiece");
            var workspace = RequireObject(root, "workspace");
            RequireFields(info, "id", "name", "description");
            RequireFields(workpiece, "name", "material", "color", "lengthMm", "widthMm", "heightMm", "referenceModel");
            RequireFields(workspace, "showGrid", "showAxes");

            try
            {
                // 1、恢复描述和引用身份；不从文件名推测资源，不自动生成缺失 GUID。
                ProjectReferenceModel reference = null;
                if (workpiece["referenceModel"].Type != JTokenType.Null)
                {
                    var item = RequireObject(workpiece, "referenceModel");
                    RequireFields(item, "resourceId", "contentVersion", "fileName");
                    reference = new ProjectReferenceModel(ReadId(item, "resourceId"),
                        ReadId(item, "contentVersion"), ReadString(item, "fileName"));
                }

                // 2、复用现有领域模型校验，未知值保持 null；不从参考资料推算描述值。
                var candidateInfo = new ProjectInfo(ReadId(info, "id"), ReadString(info, "name"),
                    ReadString(info, "description"));
                var candidateWorkpiece = new WorkpieceInfo(ReadString(workpiece, "name"),
                    ReadString(workpiece, "material"), ReadString(workpiece, "color"),
                    ReadNumber(workpiece, "lengthMm"), ReadNumber(workpiece, "widthMm"),
                    ReadNumber(workpiece, "heightMm"), reference);

                // 3、避免领域构造函数静默修剪外部非规范数据。
                if (candidateInfo.Name != ReadString(info, "name") ||
                    candidateWorkpiece.Name != ReadString(workpiece, "name") ||
                    candidateWorkpiece.Material != ReadString(workpiece, "material") ||
                    candidateWorkpiece.Color != ReadString(workpiece, "color"))
                    throw new InvalidDataException("工程描述存在非规范文本。");

                return new ProjectDescriptionSnapshot(candidateInfo, candidateWorkpiece,
                    new ProjectWorkspaceSettings(ReadBoolean(workspace, "showGrid"), ReadBoolean(workspace, "showAxes")));
            }
            catch (ArgumentException ex)
            {
                // 领域字段无效属于外部文档错误，保留原始异常供诊断。
                throw new InvalidDataException("工程描述字段无效。", ex);
            }
            catch (OverflowException ex)
            {
                throw new InvalidDataException("工程描述数值超出范围。", ex);
            }
        }

        /// <summary>统一编码 JSON 并限制实际输出长度。</summary>
        /// <param name="root">显式字段构成的 JSON 对象。</param>
        /// <param name="maxBytes">实际字节上限。</param>
        /// <returns>独立 UTF-8 数组。</returns>
        internal static byte[] Encode(JObject root, int maxBytes)
        {
            // JSON 只包含已知数据字段；没有类型名或任意对象反射。
            var bytes = Utf8.GetBytes(root.ToString(Formatting.None));
            if (bytes.Length == 0 || bytes.Length > maxBytes)
                throw new InvalidDataException("工程 JSON 字节长度超限。");
            return bytes;
        }

        /// <summary>在有限字节和深度下读取 JSON 对象，拒绝重复键及尾部文档。</summary>
        /// <param name="bytes">实际 UTF-8 数据。</param>
        /// <param name="maxBytes">实际字节上限。</param>
        /// <returns>已解析的对象树。</returns>
        internal static JObject ReadObject(byte[] bytes, int maxBytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length == 0 || bytes.Length > maxBytes)
                throw new InvalidDataException("工程 JSON 字节长度无效。");

            try
            {
                // 1、严格解码，无 BOM；禁用日期字符串自动转换，设置有限解析深度。
                var text = Utf8.GetString(bytes);
                if (text[0] == '\uFEFF') throw new InvalidDataException("工程 JSON 不允许 BOM。");
                // 先检查标准语法和 Unicode 转义，再交给 JSON 库构造对象树。
                ProjectJsonSyntax.Validate(text, 8);
                using (var reader = new StringReader(text))
                using (var json = new JsonTextReader(reader)
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Double,
                    MaxDepth = 8,
                    Culture = CultureInfo.InvariantCulture
                })
                {
                    // 2、拒绝重复属性，不接受多个根对象或其他尾部数据。
                    var root = JObject.Load(json, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });
                    if (json.Read()) throw new InvalidDataException("工程 JSON 存在额外内容。");
                    return root;
                }
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("工程 JSON 解析失败。", ex);
            }
            catch (DecoderFallbackException ex)
            {
                throw new InvalidDataException("工程 JSON 不是有效 UTF-8。", ex);
            }
        }

        /// <summary>验证字段集合准确匹配；未知字段和缺失字段均拒绝。</summary>
        /// <param name="value">待检查对象。</param>
        /// <param name="names">完整的允许字段集合。</param>
        internal static void RequireFields(JObject value, params string[] names)
        {
            // 按序数比较字段名，不做大小写转换或默认值填补。
            if (value.Count != names.Length ||
                names.Any(name => value.Property(name, StringComparison.Ordinal) == null))
                throw new InvalidDataException("工程 JSON 字段缺失或包含未知字段。");
        }

        /// <summary>读取必需的子对象。</summary>
        /// <param name="value">父对象。</param>
        /// <param name="name">字段名。</param>
        /// <returns>准确类型的子对象。</returns>
        internal static JObject RequireObject(JObject value, string name)
        {
            return value[name] as JObject ?? throw new InvalidDataException("工程 JSON 对象字段无效：" + name);
        }

        /// <summary>验证字符串能够无损编码为严格 UTF-8。</summary>
        /// <param name="value">待编码的描述文本。</param>
        /// <returns>原始文本。</returns>
        internal static string CheckedString(string value)
        {
            // 在 JSON 转义前检查代理字符；不允许库替换无效字符后继续写出。
            try { Utf8.GetByteCount(value); }
            catch (EncoderFallbackException ex) { throw new InvalidDataException("工程文本包含无效 Unicode。", ex); }
            return value;
        }

        /// <summary>读取准确字符串类型，不转换布尔、数值或 null。</summary>
        /// <param name="value">父对象。</param>
        /// <param name="name">字段名。</param>
        /// <returns>原始字符串。</returns>
        internal static string ReadString(JObject value, string name)
        {
            if (value[name].Type != JTokenType.String)
                throw new InvalidDataException("工程 JSON 字符串字段无效：" + name);
            return CheckedString((string)value[name]);
        }

        /// <summary>读取规范小写非空 GUID。</summary>
        /// <param name="value">父对象。</param>
        /// <param name="name">字段名。</param>
        /// <returns>稳定标识。</returns>
        internal static Guid ReadId(JObject value, string name)
        {
            var text = ReadString(value, name);
            if (!Guid.TryParseExact(text, "N", out var id) || id == Guid.Empty || text != id.ToString("N"))
                throw new InvalidDataException("工程 JSON 标识无效：" + name);
            return id;
        }

        /// <summary>编码可选描述数值。</summary>
        /// <param name="value">可选数值。</param>
        /// <returns>JSON 数字或 null。</returns>
        private static JToken NumberOrNull(double? value)
        {
            return value.HasValue ? new JValue(value.Value) : JValue.CreateNull();
        }

        /// <summary>读取可选描述数值，拒绝字符串及非有限、非正数值。</summary>
        /// <param name="value">父对象。</param>
        /// <param name="name">字段名。</param>
        /// <returns>有限正数或 null。</returns>
        private static double? ReadNumber(JObject value, string name)
        {
            var token = value[name];
            if (token.Type == JTokenType.Null) return null;
            if (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)
                throw new InvalidDataException("工程 JSON 数字字段无效：" + name);

            // 使用不变区域的文本转换，兼容大整数而不依赖 JValue 隐式类型转换。
            if (!double.TryParse(token.ToString(Formatting.None), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var number) ||
                double.IsNaN(number) || double.IsInfinity(number) || number <= 0)
                throw new InvalidDataException("工程 JSON 描述数值无效：" + name);
            return number;
        }

        /// <summary>读取准确布尔字段。</summary>
        /// <param name="value">父对象。</param>
        /// <param name="name">字段名。</param>
        /// <returns>布尔值。</returns>
        internal static bool ReadBoolean(JObject value, string name)
        {
            if (value[name].Type != JTokenType.Boolean)
                throw new InvalidDataException("工程 JSON 布尔字段无效：" + name);
            return (bool)value[name];
        }
    }
}
