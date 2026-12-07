using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Globalization;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 离线二维图形的具名字段记录。只描述编辑原稿，不含执行参数、绘制缓存或设备状态。
    /// 当前支持十类已映射的离线对象；不是 .firefly 磁盘格式。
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

        /// <summary>文字专属原稿属性；非文字对象为空。</summary>
        public ProjectTextData TextData { get; }

        /// <summary>条码专属原稿属性；非条码对象为空。</summary>
        public ProjectBarcodeData BarcodeData { get; }

        /// <summary>图片专属原稿属性；非图片对象为空。</summary>
        public ProjectImageData ImageData { get; }

        /// <summary>建立经过校验的纯数值离线图形记录。</summary>
        /// <param name="id">非空对象标识。</param>
        /// <param name="objectType">已登记的图形类型。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="visible">是否显示。</param>
        /// <param name="fields">具名原稿字段，不允许缺项、重复项或额外字段。</param>
        public ProjectObjectRecord(Guid id, GeometryObjectType objectType, string name,
            bool visible, IEnumerable<KeyValuePair<string, double>> fields)
            : this(id, objectType, name, visible, fields, null)
        {
            // 保留既有图形构造入口，不隐式创建文字专属属性。
        }

        /// <summary>建立经过校验的离线对象记录，可包含文字专属原稿。</summary>
        /// <param name="id">非空对象标识。</param>
        /// <param name="objectType">已登记对象类型。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="visible">离线可见状态。</param>
        /// <param name="fields">具名数值原稿字段。</param>
        /// <param name="textData">文字专属属性，且仅文字对象必须提供。</param>
        public ProjectObjectRecord(Guid id, GeometryObjectType objectType, string name,
            bool visible, IEnumerable<KeyValuePair<string, double>> fields, ProjectTextData textData)
            : this(id, objectType, name, visible, fields, textData, null)
        {
            // 保留文字记录入口，不隐式创建条码属性。
        }

        /// <summary>建立经过校验的离线记录，专属数据必须与对象类型严格一致。</summary>
        /// <param name="id">原稿稳定身份。</param>
        /// <param name="objectType">统一对象类型。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="visible">离线显示状态。</param>
        /// <param name="fields">具名数值原稿。</param>
        /// <param name="textData">文字专属数据，仅文字类型需要。</param>
        /// <param name="barcodeData">条码专属数据，仅条码类型需要。</param>
        public ProjectObjectRecord(Guid id, GeometryObjectType objectType, string name,
            bool visible, IEnumerable<KeyValuePair<string, double>> fields,
            ProjectTextData textData, ProjectBarcodeData barcodeData)
            : this(id, objectType, name, visible, fields, textData, barcodeData, null)
        {
            // 保留已有文字和条码记录入口，不隐式创建图片属性。
        }

        /// <summary>建立完整离线对象记录，所有专属属性必须与对象类型一致。</summary>
        /// <param name="id">原稿稳定身份。</param>
        /// <param name="objectType">统一对象类型。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="visible">离线可见状态。</param>
        /// <param name="fields">具名数值原稿。</param>
        /// <param name="textData">文字专属数据，仅文字类型需要。</param>
        /// <param name="barcodeData">条码专属数据，仅条码类型需要。</param>
        /// <param name="imageData">图片专属数据，仅图片类型需要。</param>
        public ProjectObjectRecord(Guid id, GeometryObjectType objectType, string name,
            bool visible, IEnumerable<KeyValuePair<string, double>> fields,
            ProjectTextData textData, ProjectBarcodeData barcodeData, ProjectImageData imageData)
        {
            // 1、先校验公共身份和名称；不根据名称或对象类型重新分配身份。
            if (id == Guid.Empty)
                throw new ArgumentException("对象标识不能为空。", nameof(id));
            string validatedName = ObjectMetadata.ValidateName(name);
            if (fields == null) throw new ArgumentNullException(nameof(fields));

            // 专属属性与对象类型必须一致，禁止缺失或将文字属性附加到其他图形。
            if ((objectType == GeometryObjectType.Text) != (textData != null))
                throw new ArgumentException("文字专属属性与对象类型不一致。", nameof(textData));
            if ((objectType == GeometryObjectType.Barcode) != (barcodeData != null))
                throw new ArgumentException("条码专属属性与对象类型不一致。", nameof(barcodeData));
            if ((objectType == GeometryObjectType.Image) != (imageData != null))
                throw new ArgumentException("图片专属属性与对象类型不一致。", nameof(imageData));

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
            var shape = BuildShape(objectType, candidate, id, textData, barcodeData, imageData);
            var canonical = CaptureFields(shape);
            if (canonical.Count != candidate.Count || canonical.Any(pair =>
                !candidate.TryGetValue(pair.Key, out var value) || !pair.Value.Equals(value)))
                throw new ArgumentException("记录字段不是规范的原稿值。", nameof(fields));

            // 4、只在候选完整通过检查后发布不可变记录。
            Id = id;
            ObjectType = objectType;
            Name = validatedName;
            Visible = visible;
            Fields = new ReadOnlyDictionary<string, double>(candidate);
            TextData = textData;
            BarcodeData = barcodeData;
            ImageData = imageData;
        }

        /// <summary>从一个已支持的离线图形建立完整原稿记录。</summary>
        /// <param name="item">源图形，不会被修改。</param>
        /// <returns>独立记录。</returns>
        public static ProjectObjectRecord Capture(IGeometryObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            // 1、与专项审查使用同一适配范围，未完整支持的对象明确拒绝。
            // 不允许将点对象的部分坐标伪装成完整原稿。
            if (!ProjectObjectAudit.SupportsRecord(item))
                throw new NotSupportedException("尚未完整支持此离线图形的原稿记录：" + item.ObjectType);

            // 显式按已映射类型读取字段，不降级为其他图形。
            var fields = CaptureFields(item);

            // 2、身份和公共属性独立保存；构造记录时再次验证字段完整性。
            // 文字内容和不可变属性组单独保存，不混入数值字段或预览文本。
            var textData = item is TextObject text ? new ProjectTextData(
                text.Content, text.Font, text.Layout, text.Shape, text.Variables) : null;
            // 条码保留统一类型，由编码属性区分码制，不保存生成的编码图像。
            var barcodeData = item is BarcodeObject barcode ? new ProjectBarcodeData(
                barcode.Content, barcode.Encoding, barcode.Appearance, barcode.HumanReadableText, barcode.Variables) : null;
            // 图片仅保存原始资源引用及显示属性，不缓存位图、矢量解析结果或文件字节。
            var imageData = item is ImageObject image ? new ProjectImageData(
                image.Asset, image.Display, image.Raster, image.Vector) : null;
            return new ProjectObjectRecord(item.Id, item.ObjectType, item.Name, item.Visible,
                fields, textData, barcodeData, imageData);
        }

        /// <summary>恢复独立的离线编辑图形，保留原对象身份。</summary>
        /// <returns>全新编辑模型；不包含历史或临时显示状态。</returns>
        public IGeometryObject Restore()
        {
            // 1、重新通过公共构造及属性方法验证完整字段，生成尚未加入集合的候选。
            var candidate = BuildShape(ObjectType, Fields, Id, TextData, BarcodeData, ImageData);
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

            if (item is PolygonObject polygon)
                return CapturePolygon(polygon);
            if (item is CurveObject curve)
                return CaptureCurve(curve);
            if (item is SpiralObject spiral)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "CenterX", spiral.Center.X }, { "CenterY", spiral.Center.Y },
                    { "Z", spiral.Z }, { "Width", spiral.Width }, { "Height", spiral.Height },
                    { "Turns", spiral.Turns }, { "Shape", (int)spiral.Shape }
                };

            if (item is TextObject text)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "X", text.Position.X }, { "Y", text.Position.Y }, { "Z", text.Z }
                };

            if (item is BarcodeObject barcode)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "X", barcode.Position.X }, { "Y", barcode.Position.Y }, { "Z", barcode.Z }
                };

            if (item is ImageObject image)
                return new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    { "X", image.Position.X }, { "Y", image.Position.Y }, { "Z", image.Z }
                };

            // 2、尚未完整适配的类型不得被部分转换，避免静默丢失专属属性。
            throw new NotSupportedException("尚未完整支持此离线图形的原稿记录。");
        }

        /// <summary>依据明确字段集合构建离线图形候选。</summary>
        /// <param name="type">统一图形类型。</param>
        /// <param name="fields">已复制的字段字典。</param>
        /// <param name="id">原稿对象身份，用于文字引用校验。</param>
        /// <param name="textData">可选文字专属原稿。</param>
        /// <param name="barcodeData">可选条码专属原稿。</param>
        /// <param name="imageData">可选图片专属原稿。</param>
        /// <returns>通过现有模型校验的新实例。</returns>
        private static IGeometryObject BuildShape(GeometryObjectType type,
            IReadOnlyDictionary<string, double> fields, Guid id, ProjectTextData textData,
            ProjectBarcodeData barcodeData, ProjectImageData imageData)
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
                case GeometryObjectType.Polygon:
                    return BuildPolygon(fields);
                case GeometryObjectType.Curve:
                    return BuildCurve(fields);
                case GeometryObjectType.Spiral:
                    RequireKeys(fields, "CenterX", "CenterY", "Z", "Width", "Height", "Turns", "Shape");
                    var spiral = new SpiralObject();
                    spiral.SetAppearance(new PlanarPoint(fields["CenterX"], fields["CenterY"]),
                        fields["Z"], fields["Width"], fields["Height"], fields["Turns"],
                        (SpiralShape)ReadInteger(fields["Shape"], 0, 1, "Shape"));
                    return spiral;
                case GeometryObjectType.Text:
                    return BuildText(fields, id, textData);
                case GeometryObjectType.Barcode:
                    return BuildBarcode(fields, id, barcodeData);
                case GeometryObjectType.Image:
                    return BuildImage(fields, id, imageData);
                default:
                    // 2、拒绝尚未完成全字段映射的类型，不产生近似替代图形。
                    throw new NotSupportedException("尚未完整支持此离线图形的原稿恢复。");
            }
        }

        /// <summary>恢复统一图片原稿，不读取资源文件或生成显示结果。</summary>
        /// <param name="fields">原始放置位置及高度。</param>
        /// <param name="id">原稿稳定对象身份。</param>
        /// <param name="data">图片资源引用及完整显示属性。</param>
        /// <returns>通过原模型校验的独立图片候选。</returns>
        private static ImageObject BuildImage(IReadOnlyDictionary<string, double> fields,
            Guid id, ProjectImageData data)
        {
            // 1、完整校验位置字段，先创建独立候选，不修改现有集合。
            RequireKeys(fields, "X", "Y", "Z");
            if (data == null) throw new ArgumentNullException(nameof(data));
            var image = new ImageObject();
            image.RestoreDocumentIdentity(id);
            image.SetPosition(new PlanarPoint(fields["X"], fields["Y"]), fields["Z"]);
            image.SetDisplay(data.Display);

            // 2、无资源草稿保持无资源，不虚构文件身份或默认专属属性。
            if (data.Asset == null)
                return image;

            // 3、先恢复准确的原资源版本，再覆盖由 ReplaceAsset 建立的默认专属配置。
            // 不根据原始宽高比重新计算显示框，不丢弃非生效阈值或图层选择。
            image.ReplaceAsset(data.Asset);
            if (data.Asset.Kind == ImageSourceKind.Raster)
                image.SetRaster(data.Raster);
            else
                image.SetVector(data.Vector);

            // 4、这里只恢复引用及编辑属性，资源实际存在性由工程资源服务验证。
            return image;
        }

        /// <summary>恢复统一条码的离线原稿，不调用编码器或读取真实变量来源。</summary>
        /// <param name="fields">位置及平面高度字段。</param>
        /// <param name="id">原稿稳定对象身份。</param>
        /// <param name="data">完整条码专属属性。</param>
        /// <returns>独立的离线条码候选。</returns>
        private static BarcodeObject BuildBarcode(IReadOnlyDictionary<string, double> fields,
            Guid id, ProjectBarcodeData data)
        {
            // 1、完整检查位置字段及专属属性，缺项不使用默认值掩盖。
            RequireKeys(fields, "X", "Y", "Z");
            if (data == null) throw new ArgumentNullException(nameof(data));
            var barcode = new BarcodeObject();
            barcode.SetPosition(new PlanarPoint(fields["X"], fields["Y"]), fields["Z"]);
            barcode.RestoreDocumentIdentity(id);

            // 2、一次应用原有的完整编码配置，禁止调用 ChangeSymbology 重建默认选项。
            // 保留自动值、固定尺寸、静区和禁用的附属文字及变量配置。
            barcode.SetBarcodeProperties(data.Content, data.Encoding, data.Appearance,
                data.HumanReadableText, data.Variables);

            // 3、仅返回编辑原稿，不生成条码模块、编码图片或实际来源内容。
            return barcode;
        }

        /// <summary>恢复完整的离线文字对象，不访问字体文件或外部文字来源。</summary>
        /// <param name="fields">文字参考点及高度的具名数值。</param>
        /// <param name="id">原稿稳定对象身份。</param>
        /// <param name="data">文字原稿和不可变属性组。</param>
        /// <returns>通过现有文字模型校验的新实例。</returns>
        private static TextObject BuildText(IReadOnlyDictionary<string, double> fields,
            Guid id, ProjectTextData data)
        {
            // 1、要求全部位置字段及专属属性存在，不允许静默填入默认文字。
            RequireKeys(fields, "X", "Y", "Z");
            if (data == null) throw new ArgumentNullException(nameof(data));
            var text = new TextObject();
            text.SetPosition(new PlanarPoint(fields["X"], fields["Y"]), fields["Z"]);

            // 2、先恢复稳定身份，再应用文字属性。否则模型在临时 ID 下
            // 校验参考曲线时，可能错误接受引用自身的原稿。
            text.RestoreDocumentIdentity(id);
            text.SetTextProperties(data.Content, data.Font, data.Layout, data.Shape, data.Variables);

            // 3、保留原稿及人工示例，不求值、不加载字体、不生成轮廓。
            return text;
        }

        /// <summary>提取多边形的唯一原稿表达，区分规则参数和自定义顶点。</summary>
        /// <param name="polygon">源多边形。</param>
        /// <returns>独立的具名字段集合。</returns>
        private static Dictionary<string, double> CapturePolygon(PolygonObject polygon)
        {
            // 1、记录互斥模式和公共平面高度，不把规则模式的显示顶点写入原稿。
            var fields = new Dictionary<string, double>(StringComparer.Ordinal)
            {
                { "Z", polygon.Z }, { "Mode", polygon.IsRegular ? 1 : 0 }
            };
            if (polygon.IsRegular)
            {
                var settings = polygon.RegularSettings;
                fields.Add("CenterX", settings.Center.X);
                fields.Add("CenterY", settings.Center.Y);
                fields.Add("SideCount", settings.SideCount);
                fields.Add("Radius", settings.Radius);
                fields.Add("ReferenceCircle", (int)settings.ReferenceCircle);
                fields.Add("RotationAngle", settings.RotationAngle);
            }
            else
            {
                // 2、自定义模式按原顺序保存全部顶点；不补首点、不调整绕序。
                fields.Add("VertexCount", polygon.Vertices.Count);
                for (int i = 0; i < polygon.Vertices.Count; i++)
                    AddPoint(fields, IndexedKey("Vertex", i), polygon.Vertices[i]);
            }
            return fields;
        }

        /// <summary>恢复多边形原稿，严格拒绝两种模式字段混用。</summary>
        /// <param name="fields">已复制的数值字段。</param>
        /// <returns>验证通过的离线多边形。</returns>
        private static PolygonObject BuildPolygon(IReadOnlyDictionary<string, double> fields)
        {
            // 1、显式判别原稿模式，不根据字段缺失猜测模式。
            int mode = ReadInteger(RequireValue(fields, "Mode"), 0, 1, "Mode");
            if (mode == 1)
            {
                RequireKeys(fields, "Z", "Mode", "CenterX", "CenterY", "SideCount",
                    "Radius", "ReferenceCircle", "RotationAngle");
                var settings = new RegularPolygonSettings(
                    new PlanarPoint(fields["CenterX"], fields["CenterY"]),
                    ReadInteger(fields["SideCount"], 3, 1024, "SideCount"),
                    fields["Radius"],
                    (PolygonReferenceCircle)ReadInteger(fields["ReferenceCircle"], 0, 1, "ReferenceCircle"),
                    fields["RotationAngle"]);
                var polygon = new PolygonObject();
                polygon.SetRegular(settings, fields["Z"]);
                return polygon;
            }

            // 2、先根据实际字段数量约束顶点数，防止异常计数触发过量分配。
            // 每个顶点对应两个具名坐标，此外必须有 Z、Mode 和 VertexCount。
            int count = ReadInteger(RequireValue(fields, "VertexCount"), 3,
                Math.Max(0, (fields.Count - 3) / 2), "VertexCount");
            if ((long)count * 2 + 3 != fields.Count)
                throw new ArgumentException("多边形顶点数量与字段数量不一致。", nameof(fields));
            var points = new List<PlanarPoint>(count);
            for (int i = 0; i < count; i++)
                points.Add(ReadPoint(fields, IndexedKey("Vertex", i)));

            // 3、复用现有模型校验顶点和高度，不在记录层生成或修正几何。
            return new PolygonObject(points, RequireValue(fields, "Z"));
        }

        /// <summary>提取完整的连续贝塞尔段序列。</summary>
        /// <param name="curve">源曲线对象。</param>
        /// <returns>独立的具名原稿字段。</returns>
        private static Dictionary<string, double> CaptureCurve(CurveObject curve)
        {
            // 1、保存段数及高度，不使用只代表第一段的兼容属性。
            var fields = new Dictionary<string, double>(StringComparer.Ordinal)
            {
                { "Z", curve.Z }, { "SegmentCount", curve.Segments.Count }
            };
            // 2、按原有段顺序保存每段四个控制点；闭合状态由端点派生。
            for (int i = 0; i < curve.Segments.Count; i++)
            {
                var segment = curve.Segments[i];
                string prefix = IndexedKey("Segment", i);
                AddPoint(fields, prefix + ".P0", segment.P0);
                AddPoint(fields, prefix + ".P1", segment.P1);
                AddPoint(fields, prefix + ".P2", segment.P2);
                AddPoint(fields, prefix + ".P3", segment.P3);
            }
            return fields;
        }

        /// <summary>从具名记录恢复完整的贝塞尔段序列。</summary>
        /// <param name="fields">已复制的数值字段。</param>
        /// <returns>通过原模型连续性检查的曲线。</returns>
        private static CurveObject BuildCurve(IReadOnlyDictionary<string, double> fields)
        {
            // 1、每段八个坐标字段；先约束计数再分配集合。
            int count = ReadInteger(RequireValue(fields, "SegmentCount"), 1,
                Math.Max(0, (fields.Count - 2) / 8), "SegmentCount");
            if ((long)count * 8 + 2 != fields.Count)
                throw new ArgumentException("曲线段数量与字段数量不一致。", nameof(fields));

            // 2、按顺序恢复全部控制点，缺少任何坐标都拒绝整个记录。
            var segments = new List<BezierSegment>(count);
            for (int i = 0; i < count; i++)
            {
                string prefix = IndexedKey("Segment", i);
                segments.Add(new BezierSegment(ReadPoint(fields, prefix + ".P0"),
                    ReadPoint(fields, prefix + ".P1"), ReadPoint(fields, prefix + ".P2"),
                    ReadPoint(fields, prefix + ".P3")));
            }

            // 3、现有模型负责段有效性和连接连续性；不隐式补线。
            var curve = new CurveObject();
            curve.SetSegments(segments, RequireValue(fields, "Z"));
            return curve;
        }

        /// <summary>生成与系统语言无关的有序字段前缀。</summary>
        /// <param name="prefix">字段类别。</param>
        /// <param name="index">从零开始的顺序索引。</param>
        /// <returns>稳定字段前缀。</returns>
        private static string IndexedKey(string prefix, int index)
        {
            // 不依赖当前区域文化，保证跨电脑读取时字段名称一致。
            return prefix + "." + index.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>将二维原稿坐标写入具名字段集合。</summary>
        /// <param name="fields">本次局部字段字典。</param>
        /// <param name="prefix">点字段前缀。</param>
        /// <param name="point">原始控制点或顶点。</param>
        private static void AddPoint(Dictionary<string, double> fields, string prefix, PlanarPoint point)
        {
            // 保留精确原稿值，不取整、不转换坐标系。
            fields.Add(prefix + ".X", point.X);
            fields.Add(prefix + ".Y", point.Y);
        }

        /// <summary>读取完整的二维原稿坐标。</summary>
        /// <param name="fields">已复制的字段集合。</param>
        /// <param name="prefix">点字段前缀。</param>
        /// <returns>经原模型校验的二维点。</returns>
        private static PlanarPoint ReadPoint(IReadOnlyDictionary<string, double> fields, string prefix)
        {
            // 两个坐标必须显式存在，缺项不能默认为原点。
            return new PlanarPoint(RequireValue(fields, prefix + ".X"),
                RequireValue(fields, prefix + ".Y"));
        }

        /// <summary>读取必需的具名字段。</summary>
        /// <param name="fields">实际字段集合。</param>
        /// <param name="key">必需字段名称。</param>
        /// <returns>原始数值。</returns>
        private static double RequireValue(IReadOnlyDictionary<string, double> fields, string key)
        {
            // 统一使用可定位的参数异常，不把缺失字段转换为默认值。
            if (!fields.TryGetValue(key, out var value))
                throw new ArgumentException("缺少图形字段：" + key, nameof(fields));
            return value;
        }

        /// <summary>验证整数语义的数值字段，禁止截断小数或未知枚举。</summary>
        /// <param name="value">待验证数值。</param>
        /// <param name="min">允许的最小整数。</param>
        /// <param name="max">允许的最大整数。</param>
        /// <param name="key">字段名称，用于异常定位。</param>
        /// <returns>合法整数。</returns>
        private static int ReadInteger(double value, int min, int max, string key)
        {
            // 先验证范围及整值性质，再转换，避免小数截断及整数溢出。
            if (double.IsNaN(value) || double.IsInfinity(value) ||
                value < min || value > max || Math.Truncate(value) != value)
                throw new ArgumentException("整数图形字段无效：" + key, nameof(value));
            return (int)value;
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
