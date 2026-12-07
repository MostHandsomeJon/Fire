using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 离线二维图形的具名字段记录。只描述编辑原稿，不含执行参数、绘制缓存或设备状态。
    /// 当前仅支持已完整映射的矩形、直线、圆、椭圆；不是 .firefly 磁盘格式。
    /// </summary>
    public sealed class ProjectObjectRecord
    {
        /// <summary>稳定对象身份。</summary>
        public Guid Id { get; }

        /// <summary>统一图形类型。</summary>
        public GeometryObjectType ObjectType { get; }

        /// <summary>显示名称。</summary>
        public string Name { get; }

        /// <summary>离线编辑可见性。</summary>
        public bool Visible { get; }

        /// <summary>不可变的具名原稿字段；毫米、度及百分比遵循现有图形模型。</summary>
        public IReadOnlyDictionary<string, double> Fields { get; }

        /// <summary>建立经过校验的离线图形记录。</summary>
        /// <param name="id">非空对象标识。</param>
        /// <param name="objectType">已登记的图形类型。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="visible">是否显示。</param>
        /// <param name="fields">具名原稿字段，不允许缺项、重复项或额外字段。</param>
        public ProjectObjectRecord(Guid id, GeometryObjectType objectType, string name,
            bool visible, IEnumerable<KeyValuePair<string, double>> fields)
        {
            // 1、先校验公共身份和名称；不根据名称或对象类型重新分配身份。
            if (id == Guid.Empty)
                throw new ArgumentException("对象标识不能为空。", nameof(id));
            string validatedName = ObjectMetadata.ValidateName(name);
            if (fields == null) throw new ArgumentNullException(nameof(fields));

            // 2、复制输入并拒绝重复、空键及非有限数，避免读取后再发生共享修改。
            var candidate = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var field in fields)
            {
                if (string.IsNullOrWhiteSpace(field.Key) || candidate.ContainsKey(field.Key) ||
                    double.IsNaN(field.Value) || double.IsInfinity(field.Value))
                    throw new ArgumentException("图形字段为空、重复或数值无效。", nameof(fields));
                candidate.Add(field.Key, field.Value);
            }

            // 3、复用现有模型的构造与校验逻辑。对会隐式规范化的角度，
            // 比较规范值与原记录，禁止读取时静默改变原稿。
            var shape = BuildShape(objectType, candidate);
            var canonical = CaptureFields(shape);
            if (canonical.Any(pair => !pair.Value.Equals(candidate[pair.Key])))
                throw new ArgumentException("记录字段不是规范的原稿值。", nameof(fields));

            // 4、只在候选完整通过检查后发布不可变记录。
            Id = id;
            ObjectType = objectType;
            Name = validatedName;
            Visible = visible;
            Fields = new ReadOnlyDictionary<string, double>(candidate);
        }

        /// <summary>从一个已支持的离线图形建立完整原稿记录。</summary>
        /// <param name="item">源图形，不会被修改。</param>
        /// <returns>独立记录。</returns>
        public static ProjectObjectRecord Capture(IGeometryObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            // 1、显式按已完整映射的类型读取字段；未知类型直接拒绝，不降级为其他图形。
            var fields = CaptureFields(item);

            // 2、身份和公共属性独立保存；构造记录时再次验证字段完整性。
            return new ProjectObjectRecord(item.Id, item.ObjectType, item.Name, item.Visible, fields);
        }

        /// <summary>恢复独立的离线编辑图形，保留原对象身份。</summary>
        /// <returns>全新编辑模型；不包含历史或临时显示状态。</returns>
        public IGeometryObject Restore()
        {
            // 1、重新通过公共构造及属性方法验证完整字段，生成尚未加入集合的候选。
            var candidate = BuildShape(ObjectType, Fields);
            candidate.Rename(Name);
            candidate.SetVisible(Visible);

            // 2、仅对本次新建且已验证的对象恢复身份，不能修改已有集合中的对象。
            if (candidate is RectangleObject rectangle)
                rectangle.RestoreDocumentIdentity(Id);
            else if (candidate is PlanarObject planar)
                planar.RestoreDocumentIdentity(Id);
            else
                throw new NotSupportedException("图形尚未支持身份恢复。");

            // 3、返回独立候选，集合负责后续的重复身份检查。
            return candidate;
        }

        /// <summary>按原顺序导出离线图形文档；未支持的对象会使整个转换失败。</summary>
        /// <param name="document">源对象文档。</param>
        /// <returns>只读记录列表。</returns>
        public static IReadOnlyList<ProjectObjectRecord> CaptureDocument(ProjectObjectDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            // 先在局部列表中完成全部转换，不发布部分成功的文档。
            return document.GetSnapshot().Select(Capture).ToList().AsReadOnly();
        }

        /// <summary>从完整记录列表恢复独立离线对象文档。</summary>
        /// <param name="records">按原顺序排列的记录。</param>
        /// <returns>验证通过的新文档。</returns>
        public static ProjectObjectDocument RestoreDocument(IEnumerable<ProjectObjectRecord> records)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));

            // 1、先恢复每个独立候选，空记录不得被跳过。
            var candidates = new List<IGeometryObject>();
            foreach (var record in records)
            {
                if (record == null) throw new ArgumentException("对象记录不能为空。", nameof(records));
                candidates.Add(record.Restore());
            }

            // 2、复用正式文档的对象类型及身份校验；重复标识使整体恢复失败。
            return new ProjectObjectDocument(candidates);
        }

        /// <summary>显式提取已支持图形的全部离线原稿字段。</summary>
        /// <param name="item">已知图形实例。</param>
        /// <returns>具名字段字典。</returns>
        private static Dictionary<string, double> CaptureFields(IGeometryObject item)
        {
            // 1、只读取独立原稿字段，不重复保存派生尺寸或显示结果。
            if (item is RectangleObject rectangle)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "X", rectangle.X }, { "Y", rectangle.Y }, { "Z", rectangle.Z },
                    { "Width", rectangle.Width }, { "Height", rectangle.Height },
                    { "TopLeftRoundness", rectangle.TopLeftRoundness },
                    { "TopRightRoundness", rectangle.TopRightRoundness },
                    { "BottomRightRoundness", rectangle.BottomRightRoundness },
                    { "BottomLeftRoundness", rectangle.BottomLeftRoundness }
                };
            if (item is LineObject line)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "StartX", line.Start.X }, { "StartY", line.Start.Y },
                    { "EndX", line.End.X }, { "EndY", line.End.Y }, { "Z", line.Z }
                };
            if (item is CircleObject circle)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "CenterX", circle.Center.X }, { "CenterY", circle.Center.Y },
                    { "Z", circle.Z }, { "Radius", circle.Radius }, { "StartAngle", circle.StartAngle }
                };
            if (item is EllipseObject ellipse)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "CenterX", ellipse.Center.X }, { "CenterY", ellipse.Center.Y },
                    { "Z", ellipse.Z }, { "RadiusX", ellipse.RadiusX }, { "RadiusY", ellipse.RadiusY },
                    { "RotationAngle", ellipse.RotationAngle }, { "StartAngle", ellipse.StartAngle },
                    { "SweepAngle", ellipse.SweepAngle }
                };

            // 2、尚未完整适配的类型不得被部分转换，避免静默丢失专属属性。
            throw new NotSupportedException("尚未完整支持此离线图形的原稿记录。");
        }

        /// <summary>依据明确字段集合构建离线图形候选。</summary>
        /// <param name="type">统一图形类型。</param>
        /// <param name="fields">已复制的字段字典。</param>
        /// <returns>通过现有模型校验的新实例。</returns>
        private static IGeometryObject BuildShape(GeometryObjectType type, IReadOnlyDictionary<string, double> fields)
        {
            // 1、每种图形先检查字段集合，再调用既有构造函数及专属属性方法。
            // 不使用反射写私有属性，不接受缺项默认值，也不忽略未知字段。
            switch (type)
            {
                case GeometryObjectType.Rectangle:
                    RequireKeys(fields, "X", "Y", "Z", "Width", "Height",
                        "TopLeftRoundness", "TopRightRoundness", "BottomRightRoundness", "BottomLeftRoundness");
                    var rectangle = new RectangleObject(fields["X"], fields["Y"], fields["Z"], fields["Width"], fields["Height"]);
                    rectangle.SetRoundness(fields["TopLeftRoundness"], fields["TopRightRoundness"],
                        fields["BottomRightRoundness"], fields["BottomLeftRoundness"]);
                    return rectangle;
                case GeometryObjectType.Line:
                    RequireKeys(fields, "StartX", "StartY", "EndX", "EndY", "Z");
                    return new LineObject(new PlanarPoint(fields["StartX"], fields["StartY"]),
                        new PlanarPoint(fields["EndX"], fields["EndY"]), fields["Z"]);
                case GeometryObjectType.Circle:
                    RequireKeys(fields, "CenterX", "CenterY", "Z", "Radius", "StartAngle");
                    var circle = new CircleObject(new PlanarPoint(fields["CenterX"], fields["CenterY"]),
                        fields["Z"], fields["Radius"]);
                    circle.SetStartAngle(fields["StartAngle"]);
                    return circle;
                case GeometryObjectType.Ellipse:
                    RequireKeys(fields, "CenterX", "CenterY", "Z", "RadiusX", "RadiusY",
                        "RotationAngle", "StartAngle", "SweepAngle");
                    var ellipse = new EllipseObject(new PlanarPoint(fields["CenterX"], fields["CenterY"]),
                        fields["Z"], fields["RadiusX"], fields["RadiusY"]);
                    ellipse.SetArc(fields["RotationAngle"], fields["StartAngle"], fields["SweepAngle"]);
                    return ellipse;
                default:
                    // 2、拒绝尚未完成全字段映射的类型，不产生近似替代图形。
                    throw new NotSupportedException("尚未完整支持此离线图形的原稿恢复。");
            }
        }

        /// <summary>检查字段名称与当前类型契约完全一致。</summary>
        /// <param name="fields">实际字段集合。</param>
        /// <param name="keys">要求的字段名称。</param>
        private static void RequireKeys(IReadOnlyDictionary<string, double> fields, params string[] keys)
        {
            // 字段数量与名称必须同时相符，避免同数量替换键绕过验证。
            if (fields.Count != keys.Length || keys.Any(key => !fields.ContainsKey(key)))
                throw new ArgumentException("图形记录缺少必需字段或包含未知字段。", nameof(fields));
        }
    }
}
