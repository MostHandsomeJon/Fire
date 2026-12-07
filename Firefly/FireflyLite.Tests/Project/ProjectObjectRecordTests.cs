using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Project;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Project
{
    /// <summary>离线图形原稿记录的字段、身份及完整性回归。</summary>
    [TestClass]
    public sealed class ProjectObjectRecordTests
    {
        /// <summary>四种已支持图形保留公共属性、全部具名字段与对象顺序。</summary>
        [TestMethod]
        public void Document_RoundTripPreservesIdentityAndFields()
        {
            // 1、使用非默认参数覆盖图形专属字段，包括四角圆角和开放椭圆弧。
            var rectangle = new RectangleObject(1, 2, 3, 14, 8);
            rectangle.SetRoundness(10, 20, 30, 40);
            var line = new LineObject(new PlanarPoint(2, 3), new PlanarPoint(4, 8), 1);
            var circle = new CircleObject(new PlanarPoint(7, 8), 2, 9);
            circle.SetStartAngle(35);
            var ellipse = new EllipseObject(new PlanarPoint(9, 4), 3, 6, 2);
            ellipse.SetArc(30, 350, 45);
            IGeometryObject[] objects = { rectangle, line, circle, ellipse };
            rectangle.Rename("自定义矩形");
            ellipse.SetVisible(false);

            // 2、先导出，再恢复并重新导出，验证完整字段往返。
            var source = new ProjectObjectDocument(objects);
            var records = ProjectObjectRecord.CaptureDocument(source);
            var restored = ProjectObjectRecord.RestoreDocument(records);
            var roundTrip = ProjectObjectRecord.CaptureDocument(restored);
            Assert.AreEqual(objects.Length, roundTrip.Count);
            for (int index = 0; index < records.Count; index++)
            {
                Assert.AreEqual(objects[index].Id, roundTrip[index].Id);
                Assert.AreEqual(records[index].ObjectType, roundTrip[index].ObjectType);
                Assert.AreEqual(records[index].Name, roundTrip[index].Name);
                Assert.AreEqual(records[index].Visible, roundTrip[index].Visible);
                Assert.AreEqual(records[index].Fields.Count, roundTrip[index].Fields.Count);
                foreach (var pair in records[index].Fields)
                    Assert.AreEqual(pair.Value, roundTrip[index].Fields[pair.Key]);
            }

            // 3、独立核对容易漏掉的字段，避免仅依赖同一适配器的双向比较。
            var snapshot = restored.GetSnapshot();
            Assert.AreEqual(40.0, ((RectangleObject)snapshot[0]).BottomLeftRoundness);
            Assert.AreEqual(8.0, ((LineObject)snapshot[1]).End.Y);
            Assert.AreEqual(35.0, ((CircleObject)snapshot[2]).StartAngle);
            Assert.AreEqual(45.0, ((EllipseObject)snapshot[3]).SweepAngle);
            Assert.IsFalse(snapshot[3].Visible);
        }

        /// <summary>记录隔离调用者字典、原始图形及恢复后的对象。</summary>
        [TestMethod]
        public void Record_IsolatesInputAndRestoredCopies()
        {
            // 1、由已有记录构造新记录，随后修改输入字典和源模型。
            var source = new RectangleObject(1, 2, 0, 10, 5);
            var captured = ProjectObjectRecord.Capture(source);
            var fields = captured.Fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            var record = new ProjectObjectRecord(captured.Id, captured.ObjectType, captured.Name, true, fields);
            fields["X"] = 99;
            source.SetBounds(50, 60, 0, 10, 5);

            // 2、修改一次恢复得到的独立对象，不影响记录及后续恢复。
            var first = (RectangleObject)record.Restore();
            first.SetBounds(80, 90, 0, 10, 5);
            Assert.AreEqual(1.0, record.Fields["X"]);
            Assert.AreEqual(1.0, ((RectangleObject)record.Restore()).X);
            Assert.AreEqual(captured.Id, record.Restore().Id);
        }

        /// <summary>缺失字段、额外字段、重复键及非有限值必须被拒绝。</summary>
        [TestMethod]
        public void Record_RejectsInvalidFieldSets()
        {
            // 1、使用一个完整圆记录作为合法基线，分别构造破坏后的字段集合。
            var record = ProjectObjectRecord.Capture(new CircleObject());
            var missing = record.Fields.Where(pair => pair.Key != "Radius");
            var extra = record.Fields.Concat(new[] { new KeyValuePair<string, double>("Unknown", 1) });
            var duplicate = record.Fields.Concat(new[] { new KeyValuePair<string, double>("Radius", 1) });
            var nonfinite = record.Fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            nonfinite["Radius"] = double.NaN;

            // 2、拒绝所有非法候选，不能静默补值或覆盖重复项。
            foreach (var fields in new[] { missing, extra, duplicate, nonfinite.AsEnumerable() })
                Assert.ThrowsException<ArgumentException>(() =>
                    new ProjectObjectRecord(record.Id, record.ObjectType, record.Name, true, fields));
        }

        /// <summary>现有模型的几何约束及角度规范化规则继续有效。</summary>
        [TestMethod]
        public void Record_RejectsInvalidGeometryAndNoncanonicalAngle()
        {
            // 1、半径非法时沿用现有圆模型的校验。
            var record = ProjectObjectRecord.Capture(new CircleObject());
            var fields = record.Fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            fields["Radius"] = -1;
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                new ProjectObjectRecord(record.Id, record.ObjectType, record.Name, true, fields));

            // 2、角度若会被规范化，则拒绝原记录而不是悄悄改变其内容。
            fields["Radius"] = 5;
            fields["StartAngle"] = 720;
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(record.Id, record.ObjectType, record.Name, true, fields));
        }

        /// <summary>拒绝未适配对象，混合文档不会返回部分成功的记录。</summary>
        [TestMethod]
        public void Document_RejectsUnsupportedTypes()
        {
            // 未支持的点具有其他属性组，不允许仅截取位置而造成数据丢失。
            var point = new PointObject();
            Assert.ThrowsException<NotSupportedException>(() => ProjectObjectRecord.Capture(point));
            var document = new ProjectObjectDocument(new IGeometryObject[] { new RectangleObject(), point });
            Assert.ThrowsException<NotSupportedException>(() => ProjectObjectRecord.CaptureDocument(document));
            Assert.AreEqual(2, document.Count);
        }

        /// <summary>恢复文档时拒绝重复身份和空记录。</summary>
        [TestMethod]
        public void Document_RejectsDuplicateIdentityAndNullRecord()
        {
            // 1、同一记录两次出现时，原身份冲突不能通过重新编号解决。
            var record = ProjectObjectRecord.Capture(new LineObject());
            Assert.ThrowsException<InvalidOperationException>(() =>
                ProjectObjectRecord.RestoreDocument(new[] { record, record }));

            // 2、空记录应明确报错而不是被跳过。
            Assert.ThrowsException<ArgumentException>(() =>
                ProjectObjectRecord.RestoreDocument(new[] { record, null }));
        }

        /// <summary>空对象身份及空名称必须在记录入口拒绝。</summary>
        [TestMethod]
        public void Record_RejectsInvalidMetadata()
        {
            // 使用合法字段排除几何错误的干扰，单独检查公共元数据。
            var record = ProjectObjectRecord.Capture(new RectangleObject());
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(Guid.Empty, record.ObjectType, record.Name, true, record.Fields));
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(record.Id, record.ObjectType, " ", true, record.Fields));
        }
        /// <summary>规则与自定义多边形分别保存唯一原稿并保持顶点顺序。</summary>
        [TestMethod]
        public void Polygon_RoundTripPreservesBothSourceModes()
        {
            // 1、分别构造非默认规则参数和按指定顺序排列的自定义顶点。
            var regular = new PolygonObject();
            regular.SetRegular(new RegularPolygonSettings(new PlanarPoint(2, 3), 7, 12,
                PolygonReferenceCircle.Incircle, 42), 4);
            var custom = new PolygonObject(new[] { new PlanarPoint(1, 2),
                new PlanarPoint(9, 3), new PlanarPoint(4, 8), new PlanarPoint(0, 5) }, 6);
            var regularRecord = ProjectObjectRecord.Capture(regular);
            var customRecord = ProjectObjectRecord.Capture(custom);

            // 2、核对互斥字段，确保不重复保存规则模式的派生顶点。
            Assert.IsFalse(regularRecord.Fields.ContainsKey("VertexCount"));
            Assert.IsFalse(customRecord.Fields.ContainsKey("SideCount"));
            var restoredRegular = (PolygonObject)regularRecord.Restore();
            var restoredCustom = (PolygonObject)customRecord.Restore();
            Assert.AreEqual(regular.Id, restoredRegular.Id);
            Assert.IsTrue(restoredRegular.IsRegular);
            Assert.AreEqual(7, restoredRegular.RegularSettings.SideCount);
            Assert.AreEqual(PolygonReferenceCircle.Incircle, restoredRegular.RegularSettings.ReferenceCircle);
            Assert.AreEqual(42.0, restoredRegular.RegularSettings.RotationAngle);
            Assert.AreEqual(0, restoredRegular.Vertices.Count);
            Assert.IsFalse(restoredCustom.IsRegular);
            Assert.AreEqual(custom.Id, restoredCustom.Id);
            Assert.AreEqual(custom.Z, restoredCustom.Z);
            CollectionAssert.AreEqual(custom.Vertices.ToArray(), restoredCustom.Vertices.ToArray());
        }

        /// <summary>多段闭合曲线完整保留控制点、段顺序和闭合语义。</summary>
        [TestMethod]
        public void Curve_RoundTripPreservesEverySegment()
        {
            // 1、用两段非默认闭合曲线覆盖第一段以外的控制点。
            var a = new PlanarPoint(0, 0);
            var b = new PlanarPoint(8, 0);
            var curve = new CurveObject();
            curve.SetSegments(new[] {
                new BezierSegment(a, new PlanarPoint(1, 3), new PlanarPoint(5, 4), b),
                new BezierSegment(b, new PlanarPoint(6, -2), new PlanarPoint(2, -3), a)
            }, 3);
            var record = ProjectObjectRecord.Capture(curve);
            var restored = (CurveObject)record.Restore();

            // 2、分别核对闭合状态、段数及第二段的原始控制点。
            Assert.AreEqual(curve.Id, restored.Id);
            Assert.AreEqual(2, restored.Segments.Count);
            Assert.IsTrue(restored.IsClosed);
            Assert.AreEqual(3.0, restored.Z);
            Assert.AreEqual(curve.Segments[1].P1, restored.Segments[1].P1);
            Assert.AreEqual(curve.Segments[1].P2, restored.Segments[1].P2);
            Assert.AreEqual(18, record.Fields.Count);
        }

        /// <summary>螺旋外观保留尺寸、圈数、形态和身份。</summary>
        [TestMethod]
        public void Spiral_RoundTripPreservesAppearance()
        {
            // 使用非默认矩形外观及非整数圈数，不隐式改成圆形。
            var spiral = new SpiralObject();
            spiral.SetAppearance(new PlanarPoint(3, 4), 2, 14, 8, 2.5, SpiralShape.Rectangular);
            var restored = (SpiralObject)ProjectObjectRecord.Capture(spiral).Restore();
            Assert.AreEqual(spiral.Id, restored.Id);
            Assert.AreEqual(spiral.Center, restored.Center);
            Assert.AreEqual(14.0, restored.Width);
            Assert.AreEqual(8.0, restored.Height);
            Assert.AreEqual(2.5, restored.Turns);
            Assert.AreEqual(SpiralShape.Rectangular, restored.Shape);
        }

        /// <summary>异常计数、缺失字段及互斥模式混用均应拒绝。</summary>
        [TestMethod]
        public void Polygon_RejectsMalformedVariableFields()
        {
            // 1、使用合法自定义多边形记录构造错误计数与未知字段。
            var record = ProjectObjectRecord.Capture(new PolygonObject());
            var fields = record.Fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            fields["VertexCount"] = int.MaxValue;
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(record.Id, record.ObjectType, record.Name, true, fields));
            fields["VertexCount"] = 3.5;
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(record.Id, record.ObjectType, record.Name, true, fields));

            // 2、替换某个必需坐标键，验证不能仅靠字段数量通过校验。
            fields["VertexCount"] = 3;
            fields.Remove("Vertex.0.X");
            fields.Add("SideCount", 3);
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(record.Id, record.ObjectType, record.Name, true, fields));
        }

        /// <summary>不连续曲线段和非整数外观枚举不得隐式修正。</summary>
        [TestMethod]
        public void ExtendedShapes_RejectInvalidOriginalData()
        {
            // 1、复制一段曲线的字段作为第二段，但不连接前一段终点。
            var curve = ProjectObjectRecord.Capture(new CurveObject());
            var fields = curve.Fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            fields["SegmentCount"] = 2;
            foreach (var pair in curve.Fields.Where(pair => pair.Key.StartsWith("Segment.0.", StringComparison.Ordinal)))
                fields.Add(pair.Key.Replace("Segment.0.", "Segment.1."), pair.Value);
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(curve.Id, curve.ObjectType, curve.Name, true, fields));

            // 2、外观枚举的整数约束不得通过截断小数绕过。
            var spiral = ProjectObjectRecord.Capture(new SpiralObject());
            fields = spiral.Fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            fields["Shape"] = 0.5;
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectObjectRecord(spiral.Id, spiral.ObjectType, spiral.Name, true, fields));
        }

        /// <summary>扩展图形可以与已有图形组成同一有序离线文档。</summary>
        [TestMethod]
        public void Document_RoundTripMixedExtendedShapes()
        {
            // 一次恢复全部已支持类型，核对身份及图形顺序不变。
            IGeometryObject[] source = { new RectangleObject(), new LineObject(),
                new CircleObject(), new EllipseObject(), new PolygonObject(),
                new CurveObject(), new SpiralObject() };
            var restored = ProjectObjectRecord.RestoreDocument(
                ProjectObjectRecord.CaptureDocument(new ProjectObjectDocument(source)));
            CollectionAssert.AreEqual(source.Select(item => item.Id).ToArray(),
                restored.GetSnapshot().Select(item => item.Id).ToArray());
        }

        /// <summary>普通文字保留固定原稿、字体及全部排版参数。</summary>
        [TestMethod]
        public void Text_RoundTripPreservesContentFontAndLayout()
        {
            // 1、使用非默认字体和排版，并保留原始空格及换行。
            var text = new TextObject();
            text.Rename("文字原稿");
            text.SetVisible(false);
            text.SetPosition(new PlanarPoint(3, 4), 2);
            var font = new FontSettings(TextFontKind.Shx, "示例字型", true, true);
            var layout = new TextLayoutSettings(8, 4, 0, -12, TextSpacingMode.FixedAdvance,
                5, 1.5, TextAlignment.Right, TextArrangement.Vertical, 22);
            var variables = new VariableTextSettings(false, new VariableTextPart[0]);
            text.SetTextProperties("  A\r\n中文  ", font, layout, TextShapeSettings.Plain(), variables);

            // 2、恢复后独立核对每项属性，字体不存在时也不替换原稿名称。
            var record = ProjectObjectRecord.Capture(text);
            var restored = (TextObject)record.Restore();
            Assert.AreEqual(text.Id, restored.Id);
            Assert.AreEqual(text.Name, restored.Name);
            Assert.IsFalse(restored.Visible);
            Assert.AreEqual(text.Position, restored.Position);
            Assert.AreEqual(2.0, restored.Z);
            Assert.AreEqual("  A\r\n中文  ", restored.Content);
            Assert.AreEqual(TextFontKind.Shx, restored.Font.Kind);
            Assert.AreEqual("示例字型", restored.Font.FamilyName);
            Assert.IsTrue(restored.Font.Bold);
            Assert.IsTrue(restored.Font.Italic);
            Assert.AreEqual(8.0, restored.Layout.CharacterHeight);
            Assert.AreEqual(4.0, restored.Layout.CharacterWidth.Value);
            Assert.AreEqual(0.0, restored.Layout.SpaceWidth.Value);
            Assert.AreEqual(-12.0, restored.Layout.SlantAngle);
            Assert.AreEqual(TextSpacingMode.FixedAdvance, restored.Layout.SpacingMode);
            Assert.AreEqual(5.0, restored.Layout.CharacterSpacing);
            Assert.AreEqual(1.5, restored.Layout.LineSpacing);
            Assert.AreEqual(TextAlignment.Right, restored.Layout.Alignment);
            Assert.AreEqual(TextArrangement.Vertical, restored.Layout.Arrangement);
            Assert.AreEqual(22.0, restored.Layout.FixedTextLength.Value);
            Assert.AreEqual(TextShapeKind.Plain, restored.Shape.Kind);
            Assert.IsFalse(restored.Variables.Enabled);
        }

        /// <summary>圆弧造型和关闭状态的变量配置均保留，固定原稿不被示例覆盖。</summary>
        [TestMethod]
        public void Text_RoundTripPreservesArcAndDisabledVariables()
        {
            // 1、配置圆弧文字与关闭的变量片段，故意保留默认排版中的非生效字距。
            var text = new TextObject();
            var layout = new TextLayoutSettings(characterSpacing: 2.5);
            var shape = TextShapeSettings.ForArc(new ArcTextSettings(40, 33, 120, true, true));
            var parts = new[] {
                new VariableTextPart(TextSourceKind.Literal, null, "前缀 "),
                new VariableTextPart(TextSourceKind.File, "离线来源键", "示例")
            };
            text.SetTextProperties("固定原稿", text.Font, layout, shape, new VariableTextSettings(false, parts));
            var restored = (TextObject)ProjectObjectRecord.Capture(text).Restore();

            // 2、核对可选尺寸、圆弧字段与变量片段顺序，不访问来源键。
            Assert.AreEqual("固定原稿", restored.Content);
            Assert.AreEqual("固定原稿", restored.GetPreviewText());
            Assert.IsNull(restored.Layout.CharacterWidth);
            Assert.IsNull(restored.Layout.SpaceWidth);
            Assert.IsNull(restored.Layout.FixedTextLength);
            Assert.AreEqual(2.5, restored.Layout.CharacterSpacing);
            Assert.AreEqual(TextShapeKind.Arc, restored.Shape.Kind);
            Assert.AreEqual(40.0, restored.Shape.Arc.Diameter);
            Assert.AreEqual(33.0, restored.Shape.Arc.ReferenceAngle);
            Assert.AreEqual(120.0, restored.Shape.Arc.AngleLimit.Value);
            Assert.IsTrue(restored.Shape.Arc.ReverseOrder);
            Assert.IsTrue(restored.Shape.Arc.FlipVertical);
            Assert.IsFalse(restored.Variables.Enabled);
            Assert.AreEqual(2, restored.Variables.Parts.Count);
            Assert.AreEqual("前缀 ", restored.Variables.Parts[0].SampleText);
            Assert.AreEqual(TextSourceKind.File, restored.Variables.Parts[1].Kind);
            Assert.AreEqual("离线来源键", restored.Variables.Parts[1].SourceKey);
            Assert.AreEqual("示例", restored.Variables.Parts[1].SampleText);
        }

        /// <summary>参考曲线身份与启用的变量示例在混合文档中保持一致。</summary>
        [TestMethod]
        public void Text_DocumentPreservesCurveReferenceAndEnabledVariables()
        {
            // 1、先建立参考曲线，再建立引用它的文字，保存时文字可位于曲线之前。
            var curve = new CurveObject();
            var text = new TextObject();
            var parts = new[] {
                new VariableTextPart(TextSourceKind.Literal, null, "样品-"),
                new VariableTextPart(TextSourceKind.SerialNumber, "序号示例", "001")
            };
            text.SetTextProperties("", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id, true)),
                new VariableTextSettings(true, parts));
            var source = new ProjectObjectDocument(new IGeometryObject[] { text, curve });
            var restored = ProjectObjectRecord.RestoreDocument(ProjectObjectRecord.CaptureDocument(source)).GetSnapshot();

            // 2、核对原稿与示例相互独立、引用与恢复后曲线身份一致。
            var restoredText = (TextObject)restored[0];
            Assert.AreEqual(text.Id, restoredText.Id);
            Assert.AreEqual(curve.Id, restored[1].Id);
            Assert.AreEqual(restored[1].Id, restoredText.Shape.Curve.ReferenceObjectId);
            Assert.IsTrue(restoredText.Shape.Curve.ReverseOrder);
            Assert.AreEqual(string.Empty, restoredText.Content);
            Assert.IsTrue(restoredText.Variables.Enabled);
            Assert.AreEqual("样品-001", restoredText.GetPreviewText());
            Assert.AreEqual("序号示例", restoredText.Variables.Parts[1].SourceKey);
        }

        /// <summary>恢复时必须在原身份下校验文字自身引用。</summary>
        [TestMethod]
        public void Text_RecordRejectsSelfReference()
        {
            // 直接模拟读取到的原稿，而不是经过已有文字对象的设置入口。
            var text = new TextObject();
            var record = ProjectObjectRecord.Capture(text);
            var data = new ProjectTextData(text.Content, text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(text.Id)), text.Variables);
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(
                text.Id, GeometryObjectType.Text, text.Name, true, record.Fields, data));
        }

        /// <summary>专属数据缺失、跨类型混用或位置字段缺失均不得进入记录。</summary>
        [TestMethod]
        public void Text_RecordRejectsIncompleteOrMismatchedPayload()
        {
            // 1、有效文字记录作为基线，验证旧数值入口不能隐式创建默认文字。
            var record = ProjectObjectRecord.Capture(new TextObject());
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, record.Visible, record.Fields));
            var circle = ProjectObjectRecord.Capture(new CircleObject());
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(circle.Id,
                circle.ObjectType, circle.Name, circle.Visible, circle.Fields, record.TextData));

            // 2、即使文字专属组完整，也必须提供完整位置字段。
            var missing = record.Fields.Where(pair => pair.Key != "Z");
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, true, missing, record.TextData));
            var data = record.TextData;
            Assert.ThrowsException<ArgumentNullException>(() =>
                new ProjectTextData(data.Content, null, data.Layout, data.Shape, data.Variables));
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectTextData(null, data.Font, data.Layout, data.Shape, data.Variables));
        }

        /// <summary>源文字及恢复文字的修改不改变已建立的原稿记录。</summary>
        [TestMethod]
        public void Text_RecordIsolatesOriginalAndRestoredObjects()
        {
            // 1、保存原稿后修改源对象，旧记录仍使用原不可变配置。
            var source = new TextObject();
            source.SetTextProperties("旧稿", source.Font, source.Layout, source.Shape, source.Variables);
            var record = ProjectObjectRecord.Capture(source);
            source.SetTextProperties("新稿", new FontSettings(TextFontKind.TrueType, "其他字体"),
                source.Layout, source.Shape, source.Variables);

            // 2、修改第一次恢复对象，再次恢复应仍得到原稿。
            var first = (TextObject)record.Restore();
            first.SetTextProperties("修改恢复稿", first.Font, first.Layout, first.Shape, first.Variables);
            var second = (TextObject)record.Restore();
            Assert.AreEqual("旧稿", second.Content);
            Assert.AreEqual("Arial", second.Font.FamilyName);
            Assert.AreEqual(source.Id, second.Id);
        }

        /// <summary>线性条码保留非默认编码、位置和公共显示属性。</summary>
        [TestMethod]
        public void Barcode_LinearRoundTripPreservesOriginalSettings()
        {
            // 1、设置非默认 Code39 选项、四边静区及固定显示尺寸。
            var source = new BarcodeObject();
            source.Rename("条码样例");
            source.SetVisible(false);
            source.SetPosition(new PlanarPoint(4, 5), 2);
            var encoding = BarcodeEncodingSettings.ForLinear(BarcodeSymbology.Code39, new LinearBarcodeOptions(true, 1.5));
            var appearance = new BarcodeAppearanceSettings(new BarcodeSizeSettings(0.3, 9, 40, 12),
                new BarcodeQuietZone(1, 2, 3, 4), true);
            source.SetBarcodeProperties("  ABC  ", encoding, appearance, source.HumanReadableText, source.Variables);

            // 2、独立检查原稿及全部外观字段，确保不因恢复而重置为默认 Code128。
            var record = ProjectObjectRecord.Capture(source);
            var restored = (BarcodeObject)record.Restore();
            Assert.AreEqual(source.Id, restored.Id);
            Assert.AreEqual(source.Name, restored.Name);
            Assert.IsFalse(restored.Visible);
            Assert.AreEqual(source.Position, restored.Position);
            Assert.AreEqual(2.0, restored.Z);
            Assert.AreEqual("  ABC  ", restored.Content);
            Assert.AreEqual(BarcodeSymbology.Code39, restored.Symbology);
            Assert.IsTrue(restored.Encoding.Linear.Code39CheckCharacter);
            Assert.AreEqual(1.5, restored.Encoding.Linear.Code39InterCharacterGap.Value);
            Assert.AreEqual(0.3, restored.Appearance.Size.ModuleSize);
            Assert.AreEqual(9.0, restored.Appearance.Size.LinearBarHeight);
            Assert.AreEqual(40.0, restored.Appearance.Size.FixedWidth.Value);
            Assert.AreEqual(12.0, restored.Appearance.Size.FixedHeight.Value);
            Assert.AreEqual(1.0, restored.Appearance.QuietZone.Left);
            Assert.AreEqual(2.0, restored.Appearance.QuietZone.Right);
            Assert.AreEqual(3.0, restored.Appearance.QuietZone.Top);
            Assert.AreEqual(4.0, restored.Appearance.QuietZone.Bottom);
            Assert.IsTrue(restored.Appearance.InvertPreviewColors);
        }

        /// <summary>三种非线性码的专属选项及自动值保持不变。</summary>
        [TestMethod]
        public void Barcode_MatrixAndStackedOptionsRoundTrip()
        {
            // 1、分别构造 QR、DataMatrix 与 PDF417 的非默认配置。
            var source = new BarcodeObject();
            var qr = BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(QrErrorCorrection.H, 7, 0, QrEncodingMode.Byte));
            source.SetBarcodeProperties("", qr, source.Appearance, source.HumanReadableText, source.Variables);
            var restored = (BarcodeObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.AreEqual(string.Empty, restored.Content);
            Assert.AreEqual(QrErrorCorrection.H, restored.Encoding.Qr.ErrorCorrection);
            Assert.AreEqual(7, restored.Encoding.Qr.Version.Value);
            Assert.AreEqual(0, restored.Encoding.Qr.Mask.Value);
            Assert.AreEqual(QrEncodingMode.Byte, restored.Encoding.Qr.Mode);
            Assert.IsNull(restored.Encoding.Linear);
            Assert.IsNull(restored.Appearance.QuietZone);
            Assert.IsNull(restored.Appearance.Size.FixedWidth);
            Assert.IsNull(restored.Appearance.Size.FixedHeight);

            // 2、区分指定行列与自动值，不将 null 转成 0。
            source.SetBarcodeProperties("DM", BarcodeEncodingSettings.ForDataMatrix(new DataMatrixBarcodeOptions(12, 26)),
                source.Appearance, source.HumanReadableText, source.Variables);
            restored = (BarcodeObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.AreEqual(12, restored.Encoding.DataMatrix.Rows.Value);
            Assert.AreEqual(26, restored.Encoding.DataMatrix.Columns.Value);
            Assert.IsNull(restored.Encoding.Qr);
            source.SetBarcodeProperties("PDF", BarcodeEncodingSettings.ForPdf417(new Pdf417BarcodeOptions(null, 5, 0, true)),
                source.Appearance, source.HumanReadableText, source.Variables);
            restored = (BarcodeObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.IsNull(restored.Encoding.Pdf417.Rows);
            Assert.AreEqual(5, restored.Encoding.Pdf417.Columns.Value);
            Assert.AreEqual(0, restored.Encoding.Pdf417.ErrorCorrection.Value);
            Assert.IsTrue(restored.Encoding.Pdf417.Compact);
        }

        /// <summary>现有八种码制均能作为统一条码记录恢复。</summary>
        [TestMethod]
        public void Barcode_AllRegisteredSymbologiesRemainUnified()
        {
            // 遍历已有枚举，不为不同码制引入独立对象类型。
            foreach (BarcodeSymbology symbology in Enum.GetValues(typeof(BarcodeSymbology)))
            {
                var source = new BarcodeObject();
                source.ChangeSymbology(symbology);
                var record = ProjectObjectRecord.Capture(source);
                var restored = (BarcodeObject)record.Restore();
                Assert.AreEqual(GeometryObjectType.Barcode, record.ObjectType);
                Assert.AreEqual(symbology, restored.Symbology);
                Assert.AreEqual(source.Encoding.Family, restored.Encoding.Family);
                Assert.AreEqual(source.Id, restored.Id);
            }
        }

        /// <summary>禁用附属文字和变量配置仍然保留，空自定义文字不同于 null。</summary>
        [TestMethod]
        public void Barcode_PreservesDisabledGroupsAndLiteralContent()
        {
            // 1、构造禁用但带完整配置的附属文字及变量片段。
            var source = new BarcodeObject();
            var readable = new HumanReadableTextSettings(false,
                new FontSettings(TextFontKind.TrueType, "示例字体", true, true),
                new TextLayoutSettings(3, 2, 0, -5, TextSpacingMode.ExtraGap, 0.4, 1,
                    TextAlignment.Center, TextArrangement.Horizontal), -2, 3, 15, 4, "");
            var parts = new[] { new VariableTextPart(TextSourceKind.Literal, null, "前缀"),
                new VariableTextPart(TextSourceKind.SerialNumber, "示例键", "001") };
            source.SetBarcodeProperties("固定内容", source.Encoding, source.Appearance,
                readable, new VariableTextSettings(false, parts));
            var restored = (BarcodeObject)ProjectObjectRecord.Capture(source).Restore();

            // 2、核对显示配置及变量顺序；禁用时预览仍使用固定内容。
            Assert.IsFalse(restored.HumanReadableText.Enabled);
            Assert.AreEqual("", restored.HumanReadableText.CustomText);
            Assert.AreEqual(-2.0, restored.HumanReadableText.OffsetX);
            Assert.AreEqual(3.0, restored.HumanReadableText.OffsetY);
            Assert.AreEqual(15.0, restored.HumanReadableText.FixedWidth.Value);
            Assert.AreEqual(4.0, restored.HumanReadableText.FixedHeight.Value);
            Assert.AreEqual("示例字体", restored.HumanReadableText.Font.FamilyName);
            Assert.IsTrue(restored.HumanReadableText.Font.Bold);
            Assert.AreEqual(0.4, restored.HumanReadableText.Layout.CharacterSpacing);
            Assert.IsFalse(restored.Variables.Enabled);
            Assert.AreEqual("固定内容", restored.GetPreviewContent());
            Assert.AreEqual(2, restored.Variables.Parts.Count);
            Assert.AreEqual("示例键", restored.Variables.Parts[1].SourceKey);
            Assert.AreEqual("001", restored.Variables.Parts[1].SampleText);

            // 3、启用变量后仍保留固定原稿，默认附属文字 null 不被转成空串。
            source.SetBarcodeProperties("固定内容", source.Encoding, source.Appearance,
                new BarcodeObject().HumanReadableText, new VariableTextSettings(true, parts));
            restored = (BarcodeObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.IsNull(restored.HumanReadableText.CustomText);
            Assert.AreEqual("固定内容", restored.Content);
            Assert.AreEqual("前缀001", restored.GetPreviewContent());
        }

        /// <summary>专属属性缺失、跨类型混用及位置缺项均被拒绝。</summary>
        [TestMethod]
        public void Barcode_RejectsInvalidRecordStructure()
        {
            // 1、条码必须带专属原稿，普通图形不能携带条码属性。
            var record = ProjectObjectRecord.Capture(new BarcodeObject());
            var data = record.BarcodeData;
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, true, record.Fields));
            var line = ProjectObjectRecord.Capture(new LineObject());
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(line.Id,
                line.ObjectType, line.Name, true, line.Fields, null, data));

            // 2、文字与条码属性不能同时附加；具名位置字段必须完整。
            var text = ProjectObjectRecord.Capture(new TextObject());
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, true, record.Fields, text.TextData, data));
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, true, record.Fields.Where(pair => pair.Key != "X"), null, data));
            Assert.ThrowsException<ArgumentNullException>(() => new ProjectBarcodeData(
                data.Content, null, data.Appearance, data.HumanReadableText, data.Variables));
            Assert.ThrowsException<ArgumentException>(() => new ProjectBarcodeData(
                null, data.Encoding, data.Appearance, data.HumanReadableText, data.Variables));
        }

        /// <summary>混合文档保留条码顺序和身份，独立恢复不污染旧记录。</summary>
        [TestMethod]
        public void Barcode_MixedDocumentAndSnapshotIsolation()
        {
            // 1、同时保存条码、文字和矩形，随后修改原条码。
            var barcode = new BarcodeObject();
            var text = new TextObject();
            var rectangle = new RectangleObject();
            var document = new ProjectObjectDocument(new IGeometryObject[] { barcode, text, rectangle });
            var records = ProjectObjectRecord.CaptureDocument(document);
            barcode.ChangeSymbology(BarcodeSymbology.QrCode);

            // 2、恢复后再修改候选，记录仍保留旧内容与原码制。
            var snapshot = ProjectObjectRecord.RestoreDocument(records).GetSnapshot();
            CollectionAssert.AreEqual(new[] { barcode.Id, text.Id, rectangle.Id },
                snapshot.Select(item => item.Id).ToArray());
            ((BarcodeObject)snapshot[0]).ChangeSymbology(BarcodeSymbology.DataMatrix);
            var restored = (BarcodeObject)records[0].Restore();
            Assert.AreEqual(BarcodeSymbology.Code128, restored.Symbology);
            Assert.AreEqual("Firefly-001", restored.Content);
        }

        /// <summary>无资源图片保留编辑位置及公共显示框，不生成虚构引用。</summary>
        [TestMethod]
        public void Image_EmptyDraftRoundTripPreservesDisplay()
        {
            // 1、创建尚未选择资源的图片，设置非默认位置及显示属性。
            var source = new ImageObject();
            source.Rename("空图片");
            source.SetVisible(false);
            source.SetPosition(new PlanarPoint(3, 4), 5);
            source.SetDisplay(new ImageDisplaySettings(18, 9, false, 0.4));

            // 2、恢复时保留空资源状态和用户编辑的公共属性。
            var record = ProjectObjectRecord.Capture(source);
            var restored = (ImageObject)record.Restore();
            Assert.AreEqual(source.Id, restored.Id);
            Assert.AreEqual("空图片", restored.Name);
            Assert.IsFalse(restored.Visible);
            Assert.AreEqual(source.Position, restored.Position);
            Assert.AreEqual(5.0, restored.Z);
            Assert.AreEqual(ImageSourceKind.None, record.ImageData.SourceKind);
            Assert.IsNull(restored.Asset);
            Assert.IsNull(restored.Raster);
            Assert.IsNull(restored.Vector);
            Assert.AreEqual(18.0, restored.Display.Width);
            Assert.AreEqual(9.0, restored.Display.Height);
            Assert.IsFalse(restored.Display.LockAspectRatio);
            Assert.AreEqual(0.4, restored.Display.Opacity);
        }

        /// <summary>像素原稿保留资源版本、原始宽高比和非生效阈值。</summary>
        [TestMethod]
        public void Image_RasterRoundTripPreservesReferenceAndSettings()
        {
            // 1、使用纯内存资源元数据，不访问真实图片文件。
            var source = new ImageObject();
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png, 2.5);
            source.ReplaceAsset(asset);
            source.SetDisplay(new ImageDisplaySettings(12, 7, true, 0));
            source.SetRaster(new RasterImageSettings(RasterPreviewMode.Color, true, -0.25, 0.6, 73));

            // 2、核对独立显示尺寸，不能用原始宽高比替换用户设置。
            var restored = (ImageObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.AreEqual(source.Id, restored.Id);
            Assert.AreEqual(asset.ResourceId, restored.Asset.ResourceId);
            Assert.AreEqual(asset.ContentVersion, restored.Asset.ContentVersion);
            Assert.AreEqual("sample.png", restored.Asset.FileName);
            Assert.AreEqual(ImageAssetFormat.Png, restored.Asset.Format);
            Assert.AreEqual(2.5, restored.Asset.NativeAspectRatio.Value);
            Assert.AreEqual(12.0, restored.Display.Width);
            Assert.AreEqual(7.0, restored.Display.Height);
            Assert.IsTrue(restored.Display.LockAspectRatio);
            Assert.AreEqual(0.0, restored.Display.Opacity);
            Assert.AreEqual(RasterPreviewMode.Color, restored.Raster.Mode);
            Assert.IsTrue(restored.Raster.InvertColors);
            Assert.AreEqual(-0.25, restored.Raster.Brightness);
            Assert.AreEqual(0.6, restored.Raster.Contrast);
            Assert.AreEqual(73, restored.Raster.Threshold);
            Assert.IsNull(restored.Vector);
        }

        /// <summary>矢量图片保留图层原始顺序、全选状态及空选择语义。</summary>
        [TestMethod]
        public void Image_VectorRoundTripPreservesLayerModes()
        {
            // 1、使用图层名称的人工示例，不解析实际矢量文档。
            var source = new ImageObject();
            source.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.dxf", ImageAssetFormat.Dxf));
            source.SetVector(new VectorImageSettings(false, true, new[] { "B", "a", "A" }));
            var restored = (ImageObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.IsNull(restored.Asset.NativeAspectRatio);
            Assert.IsNull(restored.Raster);
            Assert.IsFalse(restored.Vector.PreserveSourceColors);
            Assert.IsTrue(restored.Vector.ShowAllLayers);
            CollectionAssert.AreEqual(new[] { "B", "a", "A" }, restored.Vector.SelectedLayers.ToArray());

            // 2、显式空选择不得被隐式替换为显示全部图层。
            source.SetVector(new VectorImageSettings(true, false, new string[0]));
            restored = (ImageObject)ProjectObjectRecord.Capture(source).Restore();
            Assert.IsFalse(restored.Vector.ShowAllLayers);
            Assert.AreEqual(0, restored.Vector.SelectedLayers.Count);
        }

        /// <summary>所有已声明格式都保持统一图片对象和对应内部属性类别。</summary>
        [TestMethod]
        public void Image_AllDeclaredFormatsRemainUnified()
        {
            // 此处验证数据分类而非解析器能力，不读取任何格式的文件。
            foreach (ImageAssetFormat format in Enum.GetValues(typeof(ImageAssetFormat)))
            {
                var source = new ImageObject();
                source.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample", format));
                var record = ProjectObjectRecord.Capture(source);
                var restored = (ImageObject)record.Restore();
                Assert.AreEqual(GeometryObjectType.Image, record.ObjectType);
                Assert.AreEqual(format, restored.Asset.Format);
                Assert.AreEqual(ImageAssetReference.GetKind(format), restored.SourceKind);
                Assert.AreEqual(source.Raster != null, restored.Raster != null);
                Assert.AreEqual(source.Vector != null, restored.Vector != null);
            }
        }

        /// <summary>拒绝资源与属性不匹配，以及跨对象类型附加图片属性。</summary>
        [TestMethod]
        public void Image_RejectsIncompleteAndMismatchedRecords()
        {
            // 1、分别构造合法资源引用及属性组，检查非法组合。
            var raster = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var vector = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.svg", ImageAssetFormat.Svg);
            var display = new ImageDisplaySettings();
            var rs = new RasterImageSettings();
            var vs = new VectorImageSettings();
            Assert.ThrowsException<ArgumentNullException>(() => new ProjectImageData(null, null, null, null));
            Assert.ThrowsException<ArgumentException>(() => new ProjectImageData(null, display, rs, null));
            Assert.ThrowsException<ArgumentException>(() => new ProjectImageData(raster, display, null, null));
            Assert.ThrowsException<ArgumentException>(() => new ProjectImageData(raster, display, rs, vs));
            Assert.ThrowsException<ArgumentException>(() => new ProjectImageData(vector, display, rs, null));
            Assert.ThrowsException<ArgumentException>(() => new ProjectImageData(vector, display, null, null));

            // 2、专属数据不可缺失或附加于错误对象类型；位置字段同样完整校验。
            var record = ProjectObjectRecord.Capture(new ImageObject());
            var text = ProjectObjectRecord.Capture(new TextObject());
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, true, record.Fields));
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(text.Id,
                text.ObjectType, text.Name, true, text.Fields, text.TextData, null, record.ImageData));
            Assert.ThrowsException<ArgumentException>(() => new ProjectObjectRecord(record.Id,
                record.ObjectType, record.Name, true, record.Fields.Where(pair => pair.Key != "Z"),
                null, null, record.ImageData));
        }

        /// <summary>混合文档往返保留图片版本，并隔离后续资源替换和编辑。</summary>
        [TestMethod]
        public void Image_MixedDocumentPreservesVersionAndIsolation()
        {
            // 1、同一资源的两个内容版本并存，图层配置属于各自内容。
            var id = Guid.NewGuid();
            var first = new ImageAssetReference(id, Guid.NewGuid(), "sample.svg", ImageAssetFormat.Svg);
            var second = new ImageAssetReference(id, Guid.NewGuid(), "sample.svg", ImageAssetFormat.Svg);
            var a = new ImageObject();
            a.ReplaceAsset(first);
            a.SetVector(new VectorImageSettings(false, false, new[] { "old" }));
            var b = new ImageObject();
            b.ReplaceAsset(second);
            b.SetVector(new VectorImageSettings(true, false, new[] { "new" }));
            var text = new TextObject();
            var document = new ProjectObjectDocument(new IGeometryObject[] { a, text, b });
            var records = ProjectObjectRecord.CaptureDocument(document);
            a.ReplaceAsset(second);

            // 2、恢复保留顺序和准确版本，工程清单可以匹配两条引用。
            var restored = ProjectObjectRecord.RestoreDocument(records);
            var objects = restored.GetSnapshot();
            CollectionAssert.AreEqual(new[] { a.Id, text.Id, b.Id }, objects.Select(item => item.Id).ToArray());
            var refs = restored.GetImageReferences();
            Assert.AreEqual(2, refs.Count);
            Assert.AreEqual(first.ContentVersion, refs[0].ContentVersion);
            Assert.AreEqual(second.ContentVersion, refs[1].ContentVersion);
            var empty = FireflyProject.CreateNew("图片工程");
            var project = new FireflyProject(empty.Info, restored,
                new ProjectResourceManifest(new[] { first, second }), empty.Workspace);
            Assert.AreEqual(2, project.Resources.Count);

            // 3、修改一次恢复对象，不影响旧记录和独立恢复结果。
            ((ImageObject)objects[0]).ClearAsset();
            var original = (ImageObject)records[0].Restore();
            Assert.AreEqual(first.ContentVersion, original.Asset.ContentVersion);
            CollectionAssert.AreEqual(new[] { "old" }, original.Vector.SelectedLayers.ToArray());
        }

        /// <summary>对象工厂与离线记录审查的类型覆盖保持一致。</summary>
        [TestMethod]
        public void Audit_MatchesRecordSupportForRegisteredObjects()
        {
            // 遍历当前工厂登记类型，点对象必须明确报告尚未完整适配。
            foreach (var type in ObjectFactory.SupportedTypes)
            {
                var item = ObjectFactory.Create(type);
                var supported = ProjectObjectAudit.SupportsRecord(item);
                Assert.AreEqual(type != GeometryObjectType.Point, supported);
                if (supported)
                {
                    Assert.AreEqual(type, ProjectObjectRecord.Capture(item).Restore().ObjectType);
                }
                else
                {
                    Assert.ThrowsException<NotSupportedException>(() => ProjectObjectRecord.Capture(item));
                }
            }
        }

        /// <summary>参考曲线在文字之后出现时，不应错误报告缺失。</summary>
        [TestMethod]
        public void Audit_ResolvesForwardReferenceByIdentity()
        {
            // 先建立引用，再按文字、曲线顺序构造文档。
            var curve = new CurveObject();
            var text = new TextObject();
            text.SetTextProperties("原稿", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id)), text.Variables);
            var doc = new ProjectObjectDocument(new IGeometryObject[] { text, curve });
            Assert.AreEqual(0, ProjectObjectAudit.Inspect(doc).Count);
        }

        /// <summary>同名对象不能替代缺失身份，审查不会改写原引用。</summary>
        [TestMethod]
        public void Audit_ReportsMissingIdentityWithoutRebinding()
        {
            // 1、使用同名但不同身份的曲线模拟引用目标被替换。
            var original = new CurveObject();
            var replacement = new CurveObject();
            var text = new TextObject();
            text.SetTextProperties("原稿", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(original.Id)), text.Variables);
            var doc = new ProjectObjectDocument(new IGeometryObject[] { text, replacement });
            var issues = ProjectObjectAudit.Inspect(doc);

            // 2、报告准确源及目标 ID，保留草稿与原来的引用。
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ProjectObjectIssueKind.MissingReference, issues[0].Kind);
            Assert.AreEqual(text.Id, issues[0].ObjectId);
            Assert.AreEqual(original.Id, issues[0].ReferenceId.Value);
            Assert.AreEqual(original.Id, ((TextObject)doc.GetSnapshot()[0]).Shape.Curve.ReferenceObjectId);
        }

        /// <summary>未确认参考类型只报告事项，不强制删除现有草稿。</summary>
        [TestMethod]
        public void Audit_ReportsUnconfirmedTypeAndPreservesDraft()
        {
            // 当前参考曲线选择仍为预留配置，不自行制定全部允许类型。
            var rectangle = new RectangleObject();
            var text = new TextObject();
            text.SetTextProperties("原稿", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(rectangle.Id)), text.Variables);
            var doc = new ProjectObjectDocument(new IGeometryObject[] { text, rectangle });
            var issues = ProjectObjectAudit.Inspect(doc);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ProjectObjectIssueKind.UnconfirmedReferenceType, issues[0].Kind);
            Assert.AreEqual(rectangle.Id, issues[0].ReferenceId.Value);
            Assert.AreEqual(2, doc.Count);
        }

        /// <summary>混合文档完整报告事项且保持原对象顺序。</summary>
        [TestMethod]
        public void Audit_ReportsAllIssuesInDocumentOrder()
        {
            // 1、混合尚未适配对象、缺失引用及普通图片草稿。
            var point = new PointObject();
            var text = new TextObject();
            var missingId = Guid.NewGuid();
            text.SetTextProperties("原稿", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(missingId)), text.Variables);
            var image = new ImageObject();
            var doc = new ProjectObjectDocument(new IGeometryObject[] { point, text, image });
            var issues = ProjectObjectAudit.Inspect(doc);

            // 2、检查事项排序和定位信息，无资源图片草稿不属于本审查错误。
            Assert.AreEqual(2, issues.Count);
            Assert.AreEqual(ProjectObjectIssueKind.RecordNotSupported, issues[0].Kind);
            Assert.AreEqual(point.Id, issues[0].ObjectId);
            Assert.IsNull(issues[0].ReferenceId);
            Assert.AreEqual(ProjectObjectIssueKind.MissingReference, issues[1].Kind);
            Assert.AreEqual(text.Id, issues[1].ObjectId);
            Assert.AreEqual(3, doc.Count);
        }

        /// <summary>基础图形 JSON 往返保留身份、顺序、可见性和全部原稿字段。</summary>
        [TestMethod]
        public void ObjectCodec_BasicShapesRoundTrip()
        {
            // 1、覆盖四种基本图形的独立原稿及中文名称。
            var rectangle = new RectangleObject(1, 2, 0, 14, 8);
            rectangle.SetRoundness(10, 20, 30, 40);
            rectangle.Rename("中文矩形");
            var line = new LineObject(new PlanarPoint(2, 3), new PlanarPoint(4, 8), 0);
            var circle = new CircleObject(new PlanarPoint(7, 8), 0, 9);
            circle.SetStartAngle(35);
            var ellipse = new EllipseObject(new PlanarPoint(9, 4), 0, 6, 2);
            ellipse.SetArc(30, 350, 45);
            ellipse.SetVisible(false);
            var source = new ProjectObjectDocument(new IGeometryObject[] { rectangle, line, circle, ellipse });

            // 2、实际 JSON 编解码后比较完整记录与确定性输出。
            var bytes = ProjectObjectCodec.Encode(source);
            var restored = ProjectObjectCodec.Decode(bytes);
            var a = ProjectObjectRecord.CaptureDocument(source);
            var b = ProjectObjectRecord.CaptureDocument(restored);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Id, b[i].Id);
                Assert.AreEqual(a[i].Name, b[i].Name);
                Assert.AreEqual(a[i].Visible, b[i].Visible);
                Assert.AreEqual(a[i].ObjectType, b[i].ObjectType);
                Assert.AreEqual(a[i].Fields.Count, b[i].Fields.Count);
                foreach (var pair in a[i].Fields) Assert.AreEqual(pair.Value, b[i].Fields[pair.Key]);
            }
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

        /// <summary>其他已支持基础类别保持原稿表示及顺序。</summary>
        [TestMethod]
        public void ObjectCodec_PolygonCurveSpiralRoundTrip()
        {
            // 使用现有模型默认合法原稿与自定义多边形，避免重复实现几何规则。
            var custom = new PolygonObject(new[] { new PlanarPoint(1, 2),
                new PlanarPoint(9, 3), new PlanarPoint(4, 8) }, 0);
            var source = new ProjectObjectDocument(new IGeometryObject[] {
                new PolygonObject(), custom, new CurveObject(), new SpiralObject() });
            var bytes = ProjectObjectCodec.Encode(source);
            var restored = ProjectObjectCodec.Decode(bytes);
            CollectionAssert.AreEqual(source.GetSnapshot().Select(item => item.Id).ToArray(),
                restored.GetSnapshot().Select(item => item.Id).ToArray());
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

        /// <summary>空列表是合法文档，未适配类型不得静默丢失专属属性。</summary>
        [TestMethod]
        public void ObjectCodec_EmptyAndUnsupportedDocuments()
        {
            var empty = new ProjectObjectDocument(new IGeometryObject[0]);
            var bytes = ProjectObjectCodec.Encode(empty);
            Assert.AreEqual("{\"objects\":[]}", System.Text.Encoding.UTF8.GetString(bytes));
            Assert.AreEqual(0, ProjectObjectCodec.Decode(bytes).Count);
            foreach (var unsupported in new IGeometryObject[] {
                new PointObject() })
            {
                var mixed = new ProjectObjectDocument(new IGeometryObject[] { new RectangleObject(), unsupported });
                Assert.ThrowsException<NotSupportedException>(() => ProjectObjectCodec.Encode(mixed));
                Assert.AreEqual(2, mixed.Count);
            }
        }

        /// <summary>拒绝重复身份、缺失字段、额外字段及无效类型。</summary>
        [TestMethod]
        public void ObjectCodec_RejectsInvalidRecordSchema()
        {
            var shape = new CircleObject();
            var source = new ProjectObjectDocument(new IGeometryObject[] { shape });
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(source));
            var record = json.Substring(12, json.Length - 14);
            foreach (var invalid in new[] {
                "{\"objects\":[" + record + "," + record + "]}",
                json.Replace("\"type\":\"Circle\"", "\"type\":\"Text\""),
                json.Replace("\"type\":\"Circle\"", "\"type\":\"circle\""),
                json.Replace("\"type\":\"Circle\"", "\"type\":1"),
                json.Replace("\"visible\":true,", ""),
                json.Replace("\"visible\":true", "\"visible\":true,\"visible\":false"),
                json.Replace("\"fields\":{", "\"fields\":{\"Unknown\":1,"),
                json.Replace(shape.Id.ToString("N"), new string('0', 32)),
                "{\"objects\":[null]}", "{\"objects\":{}}", json + "{}" })
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
        }

        /// <summary>原稿数字、字节限制和列表容量均在读取边界检查。</summary>
        [TestMethod]
        public void ObjectCodec_RejectsInvalidNumericAndByteInputs()
        {
            var source = new ProjectObjectDocument(new IGeometryObject[] {
                new CircleObject(new PlanarPoint(1, 2), 0, 9) });
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(source));
            foreach (var invalid in new[] { json.Replace("\"Radius\":9.0", "\"Radius\":\"9\""),
                json.Replace("\"Radius\":9.0", "\"Radius\":-1"),
                json.Replace("\"Radius\":9.0", "\"Radius\":NaN") })
            {
                Assert.AreNotEqual(json, invalid);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            }
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Decode(new byte[] { 0xff }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Decode(
                new byte[ProjectPackageLayout.MaxObjectsBytes + 1]));
            var tooMany = "{\"objects\":[" + string.Join(",", Enumerable.Repeat("{}", ProjectObjectCodec.MaxObjects + 1)) + "]}";
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(tooMany)));
        }

        /// <summary>文字 JSON 完整往返，保留原文及所有排版字段。</summary>
        [TestMethod]
        public void TextCodec_PreservesFullFontAndLayout()
        {
            var text = new TextObject();
            text.Rename("文字样例");
            text.SetVisible(false);
            text.SetTextProperties("  A\r\n中文  ", new FontSettings(TextFontKind.Shx, "示例字型", true, true),
                new TextLayoutSettings(8, 4, 0, -12, TextSpacingMode.FixedAdvance, 5, 1.5,
                    TextAlignment.Right, TextArrangement.Vertical, 22), TextShapeSettings.Plain(),
                new VariableTextSettings(false, new VariableTextPart[0]));
            var doc = new ProjectObjectDocument(new IGeometryObject[] { text, new RectangleObject() });
            var bytes = ProjectObjectCodec.Encode(doc);
            var restored = ProjectObjectCodec.Decode(bytes);
            var item = (TextObject)restored.GetSnapshot()[0];
            Assert.AreEqual(text.Id, item.Id);
            Assert.IsFalse(item.Visible);
            Assert.AreEqual(text.Content, item.Content);
            Assert.AreEqual(TextFontKind.Shx, item.Font.Kind);
            Assert.AreEqual("示例字型", item.Font.FamilyName);
            Assert.IsTrue(item.Font.Bold && item.Font.Italic);
            Assert.AreEqual(0.0, item.Layout.SpaceWidth.Value);
            Assert.AreEqual(-12.0, item.Layout.SlantAngle);
            Assert.AreEqual(TextSpacingMode.FixedAdvance, item.Layout.SpacingMode);
            Assert.AreEqual(TextAlignment.Right, item.Layout.Alignment);
            Assert.AreEqual(TextArrangement.Vertical, item.Layout.Arrangement);
            Assert.AreEqual(22.0, item.Layout.FixedTextLength.Value);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

        /// <summary>圆弧显示描述及禁用片段保持完整。</summary>
        [TestMethod]
        public void TextCodec_PreservesArcAndDisabledSamples()
        {
            var text = new TextObject();
            text.SetTextProperties("固定原文", text.Font, new TextLayoutSettings(characterSpacing: 2.5),
                TextShapeSettings.ForArc(new ArcTextSettings(40, 33, null, true, true)),
                new VariableTextSettings(false, new[] {
                    new VariableTextPart(TextSourceKind.Literal, "", "前缀"),
                    new VariableTextPart(TextSourceKind.File, "示例键", "人工示例") }));
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { text }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var item = (TextObject)doc.GetSnapshot()[0];
            Assert.AreEqual("固定原文", item.Content);
            Assert.AreEqual(33.0, item.Shape.Arc.ReferenceAngle);
            Assert.IsNull(item.Shape.Arc.AngleLimit);
            Assert.IsTrue(item.Shape.Arc.ReverseOrder && item.Shape.Arc.FlipVertical);
            Assert.IsNull(item.Layout.CharacterWidth);
            Assert.AreEqual(2.5, item.Layout.CharacterSpacing);
            Assert.IsFalse(item.Variables.Enabled);
            Assert.AreEqual("示例键", item.Variables.Parts[1].SourceKey);
            Assert.AreEqual("人工示例", item.Variables.Parts[1].SampleText);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>前向参考身份及有序人工示例不被重新编号。</summary>
        [TestMethod]
        public void TextCodec_PreservesReferenceAndSampleOrder()
        {
            var text = new TextObject();
            var curve = new CurveObject();
            text.SetTextProperties("", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id, true)),
                new VariableTextSettings(true, new[] {
                    new VariableTextPart(TextSourceKind.Literal, "", "前缀"),
                    new VariableTextPart(TextSourceKind.Keyboard, "示例", "内容") }));
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new IGeometryObject[] { text, curve }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var items = doc.GetSnapshot();
            var item = (TextObject)items[0];
            Assert.AreEqual(curve.Id, items[1].Id);
            Assert.AreEqual(curve.Id, item.Shape.Curve.ReferenceObjectId);
            Assert.AreEqual("", item.Content);
            Assert.IsTrue(item.Variables.Enabled);
            Assert.AreEqual("前缀", item.Variables.Parts[0].SampleText);
            Assert.AreEqual("内容", item.Variables.Parts[1].SampleText);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>拒绝未知枚举、缺失分组、类型冲突及不规范文本。</summary>
        [TestMethod]
        public void TextCodec_RejectsInvalidSpecializedFields()
        {
            var text = new TextObject();
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { text })));
            foreach (var invalid in new[] {
                json.Replace("\"type\":\"Text\"", "\"type\":\"Circle\""),
                json.Replace("\"text\":", "\"other\":"),
                json.Replace("\"kind\":\"TrueType\"", "\"kind\":\"0\""),
                json.Replace("\"familyName\":\"Arial\"", "\"familyName\":\" Arial \""),
                json.Replace("\"spaceWidth\":null", "\"spaceWidth\":\"0\""),
                json.Replace("\"arc\":null", "\"arc\":{}"),
                json.Replace("\"enabled\":false", "\"enabled\":true"),
                json.Replace("\"content\":", "\"content\":null,\"content\":") })
            {
                Assert.AreNotEqual(json, invalid);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            }
        }

        /// <summary>拒绝自引用及超限人工片段，不修改原文档。</summary>
        [TestMethod]
        public void TextCodec_RejectsSelfReferenceAndExcessParts()
        {
            var text = new TextObject();
            var curve = new CurveObject();
            text.SetTextProperties("", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id)), text.Variables);
            var doc = new ProjectObjectDocument(new IGeometryObject[] { text, curve });
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(doc));
            var self = json.Replace("\"referenceObjectId\":\"" + curve.Id.ToString("N") + "\"",
                "\"referenceObjectId\":\"" + text.Id.ToString("N") + "\"");
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(self)));
            var excess = json.Replace("\"parts\":[]", "\"parts\":[" +
                string.Join(",", Enumerable.Repeat("{\"kind\":\"Literal\",\"sourceKey\":\"\",\"sampleText\":\"\"}", VariableTextSettings.MaxParts + 1)) + "]");
            Assert.AreNotEqual(json, excess);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(excess)));
            Assert.AreEqual(2, doc.Count);
        }

        /// <summary>八种已登记码制均保留统一类型和准确身份。</summary>
        [TestMethod]
        public void BarcodeCodec_AllSymbologiesRoundTrip()
        {
            // 构造全部默认码制，验证统一文档顺序及确定性输出。
            var objects = Enum.GetValues(typeof(BarcodeSymbology)).Cast<BarcodeSymbology>().Select(kind =>
            {
                var item = new BarcodeObject();
                item.ChangeSymbology(kind);
                return item;
            }).ToArray();
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(objects));
            var doc = ProjectObjectCodec.Decode(bytes);
            var restored = doc.GetSnapshot().Cast<BarcodeObject>().ToArray();
            CollectionAssert.AreEqual(objects.Select(x => x.Id).ToArray(), restored.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(objects.Select(x => x.Symbology).ToArray(), restored.Select(x => x.Symbology).ToArray());
            Assert.IsTrue(restored.All(x => x.ObjectType == GeometryObjectType.Barcode));
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>线性码原文、显示属性及可选附属文字准确恢复。</summary>
        [TestMethod]
        public void BarcodeCodec_PreservesLinearAndAppearance()
        {
            var item = new BarcodeObject();
            item.SetVisible(false);
            var appearance = new BarcodeAppearanceSettings(new BarcodeSizeSettings(0.3, 9, 40, 12),
                new BarcodeQuietZone(1, 2, 3, 4), true);
            var human = new HumanReadableTextSettings(false, new FontSettings(TextFontKind.TrueType, "示例字体", true),
                new TextLayoutSettings(3, 2, 0), -2, 3, 15, 4, "");
            item.SetBarcodeProperties("  ABC  ", BarcodeEncodingSettings.ForLinear(BarcodeSymbology.Code39,
                new LinearBarcodeOptions(true, 1.5)), appearance, human,
                new VariableTextSettings(false, new[] { new VariableTextPart(TextSourceKind.Literal, "", "人工示例") }));
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { item }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var restored = (BarcodeObject)doc.GetSnapshot()[0];
            Assert.AreEqual(item.Id, restored.Id);
            Assert.IsFalse(restored.Visible);
            Assert.AreEqual("  ABC  ", restored.Content);
            Assert.IsTrue(restored.Encoding.Linear.Code39CheckCharacter);
            Assert.AreEqual(1.5, restored.Encoding.Linear.Code39InterCharacterGap.Value);
            Assert.AreEqual(40.0, restored.Appearance.Size.FixedWidth.Value);
            Assert.AreEqual(4.0, restored.Appearance.QuietZone.Bottom);
            Assert.IsTrue(restored.Appearance.InvertPreviewColors);
            Assert.AreEqual("", restored.HumanReadableText.CustomText);
            Assert.IsFalse(restored.HumanReadableText.Enabled);
            Assert.AreEqual(-2.0, restored.HumanReadableText.OffsetX);
            Assert.AreEqual("示例字体", restored.HumanReadableText.Font.FamilyName);
            Assert.IsFalse(restored.Variables.Enabled);
            Assert.AreEqual("人工示例", restored.Variables.Parts[0].SampleText);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>非线性参数的自动值和明确零值不混淆。</summary>
        [TestMethod]
        public void BarcodeCodec_PreservesOptionalIntegerValues()
        {
            var qr = new BarcodeObject();
            var dm = new BarcodeObject();
            var pdf = new BarcodeObject();
            qr.SetBarcodeProperties("", BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(QrErrorCorrection.H, null, 0, QrEncodingMode.Byte)),
                qr.Appearance, qr.HumanReadableText, qr.Variables);
            dm.SetBarcodeProperties("DM", BarcodeEncodingSettings.ForDataMatrix(new DataMatrixBarcodeOptions(12, 26)),
                dm.Appearance, dm.HumanReadableText, dm.Variables);
            pdf.SetBarcodeProperties("PDF", BarcodeEncodingSettings.ForPdf417(new Pdf417BarcodeOptions(null, 5, 0, true)),
                pdf.Appearance, pdf.HumanReadableText, pdf.Variables);
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { qr, dm, pdf }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var items = doc.GetSnapshot().Cast<BarcodeObject>().ToArray();
            Assert.IsNull(items[0].Encoding.Qr.Version);
            Assert.AreEqual(0, items[0].Encoding.Qr.Mask.Value);
            Assert.AreEqual(QrErrorCorrection.H, items[0].Encoding.Qr.ErrorCorrection);
            Assert.AreEqual(26, items[1].Encoding.DataMatrix.Columns.Value);
            Assert.IsNull(items[2].Encoding.Pdf417.Rows);
            Assert.AreEqual(0, items[2].Encoding.Pdf417.ErrorCorrection.Value);
            Assert.IsTrue(items[2].Encoding.Pdf417.Compact);
            Assert.IsNull(items[0].HumanReadableText.CustomText);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>拒绝互斥属性冲突、缺项和非法整数类型。</summary>
        [TestMethod]
        public void BarcodeCodec_RejectsInvalidPayload()
        {
            var item = new BarcodeObject();
            item.ChangeSymbology(BarcodeSymbology.QrCode);
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { item })));
            foreach (var invalid in new[] { json.Replace("\"barcode\":", "\"other\":"),
                json.Replace("\"type\":\"Barcode\"", "\"type\":\"Text\""),
                json.Replace("\"linear\":null", "\"linear\":{}"),
                json.Replace("\"symbology\":\"QrCode\"", "\"symbology\":\"Code128\""),
                json.Replace("\"mask\":null", "\"mask\":0.0"),
                json.Replace("\"mask\":null", "\"mask\":2147483648"),
                json.Replace("\"mask\":null", "\"mask\":\"0\""),
                json.Replace("\"mask\":null", "\"mask\":8"),
                json.Replace("\"fixedWidth\":null", "\"fixedWidth\":5"),
                json.Replace("\"customText\":null", "\"customText\":false") })
            {
                Assert.AreNotEqual(json, invalid);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            }
        }

        /// <summary>混合对象文档的顺序和独立恢复保持一致。</summary>
        [TestMethod]
        public void BarcodeCodec_MixedDocumentIsolation()
        {
            var barcode = new BarcodeObject();
            var text = new TextObject();
            var circle = new CircleObject();
            var doc = new ProjectObjectDocument(new IGeometryObject[] { barcode, text, circle });
            var bytes = ProjectObjectCodec.Encode(doc);
            var restored = ProjectObjectCodec.Decode(bytes);
            var items = restored.GetSnapshot();
            CollectionAssert.AreEqual(new[] { barcode.Id, text.Id, circle.Id }, items.Select(x => x.Id).ToArray());
            ((BarcodeObject)items[0]).ChangeSymbology(BarcodeSymbology.DataMatrix);
            Assert.AreEqual(BarcodeSymbology.Code128, ((BarcodeObject)restored.GetSnapshot()[0]).Symbology);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

        /// <summary>空图片独立保存公共显示属性，不生成虚构资源。</summary>
        [TestMethod]
        public void ImageCodec_EmptyDraftRoundTrip()
        {
            var image = new ImageObject();
            image.Rename("空图片");
            image.SetVisible(false);
            image.SetDisplay(new ImageDisplaySettings(18, 9, false, 0.4));
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { image }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var restored = (ImageObject)doc.GetSnapshot()[0];
            Assert.AreEqual(image.Id, restored.Id);
            Assert.IsFalse(restored.Visible);
            Assert.IsNull(restored.Asset);
            Assert.IsNull(restored.Raster);
            Assert.IsNull(restored.Vector);
            Assert.AreEqual(18.0, restored.Display.Width);
            Assert.AreEqual(9.0, restored.Display.Height);
            Assert.IsFalse(restored.Display.LockAspectRatio);
            Assert.AreEqual(0.4, restored.Display.Opacity);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>保留准确资源身份与完整位图显示属性。</summary>
        [TestMethod]
        public void ImageCodec_RasterMetadataRoundTrip()
        {
            var image = new ImageObject();
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "示例.png", ImageAssetFormat.Png, 2.5);
            image.ReplaceAsset(asset);
            image.SetDisplay(new ImageDisplaySettings(12, 7, true, 0));
            image.SetRaster(new RasterImageSettings(RasterPreviewMode.Color, true, -0.25, 0.6, 73));
            // 只使用人工资源元数据，不访问真实文件。
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { image }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var restored = (ImageObject)doc.GetSnapshot()[0];
            Assert.AreEqual(asset.ResourceId, restored.Asset.ResourceId);
            Assert.AreEqual(asset.ContentVersion, restored.Asset.ContentVersion);
            Assert.AreEqual(asset.FileName, restored.Asset.FileName);
            Assert.AreEqual(2.5, restored.Asset.NativeAspectRatio.Value);
            Assert.AreEqual(12.0, restored.Display.Width);
            Assert.AreEqual(7.0, restored.Display.Height);
            Assert.AreEqual(0.0, restored.Display.Opacity);
            Assert.AreEqual(RasterPreviewMode.Color, restored.Raster.Mode);
            Assert.IsTrue(restored.Raster.InvertColors);
            Assert.AreEqual(-0.25, restored.Raster.Brightness);
            Assert.AreEqual(0.6, restored.Raster.Contrast);
            Assert.AreEqual(73, restored.Raster.Threshold);
            Assert.IsNull(restored.Vector);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>所有格式均使用统一图片类型，并保持矢量选择原始顺序。</summary>
        [TestMethod]
        public void ImageCodec_AllFormatsAndLayerSemantics()
        {
            var images = Enum.GetValues(typeof(ImageAssetFormat)).Cast<ImageAssetFormat>().Select(format =>
            {
                var image = new ImageObject();
                image.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "示例", format));
                if (image.SourceKind == ImageSourceKind.Vector)
                    image.SetVector(new VectorImageSettings(false, true, new[] { "B", "a", "A" }));
                return image;
            }).ToArray();
            var emptySelection = new ImageObject();
            emptySelection.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "空选.svg", ImageAssetFormat.Svg));
            emptySelection.SetVector(new VectorImageSettings(true, false, new string[0]));
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(images.Concat(new[] { emptySelection })));
            var doc = ProjectObjectCodec.Decode(bytes);
            var restored = doc.GetSnapshot().Cast<ImageObject>().ToArray();
            for (int i = 0; i < images.Length; i++)
            {
                Assert.AreEqual(images[i].Id, restored[i].Id);
                Assert.AreEqual(GeometryObjectType.Image, restored[i].ObjectType);
                Assert.AreEqual(images[i].Asset.Format, restored[i].Asset.Format);
                Assert.AreEqual(images[i].SourceKind, restored[i].SourceKind);
                Assert.IsNull(restored[i].Asset.NativeAspectRatio);
                if (restored[i].Vector != null)
                {
                    Assert.IsTrue(restored[i].Vector.ShowAllLayers);
                    Assert.IsFalse(restored[i].Vector.PreserveSourceColors);
                    CollectionAssert.AreEqual(new[] { "B", "a", "A" }, restored[i].Vector.SelectedLayers.ToArray());
                }
            }
            Assert.IsFalse(restored.Last().Vector.ShowAllLayers);
            Assert.AreEqual(0, restored.Last().Vector.SelectedLayers.Count);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>拒绝无效资源引用、类型冲突和非法显示字段。</summary>
        [TestMethod]
        public void ImageCodec_RejectsInvalidRasterPayload()
        {
            var image = new ImageObject();
            image.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            image.SetRaster(new RasterImageSettings(threshold: 73));
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { image })));
            foreach (var invalid in new[] {
                json.Replace("\"image\":", "\"other\":"),
                json.Replace("\"type\":\"Image\"", "\"type\":\"Circle\""),
                json.Replace("\"vector\":null", "\"vector\":{}"),
                json.Replace("\"format\":\"Png\"", "\"format\":\"Svg\""),
                json.Replace("\"format\":\"Png\"", "\"format\":\"1\""),
                json.Replace(image.Asset.ContentVersion.ToString("N"), new string('0', 32)),
                json.Replace("\"fileName\":\"a.png\"", "\"fileName\":\"../a.png\""),
                json.Replace("\"nativeAspectRatio\":null", "\"nativeAspectRatio\":0"),
                json.Replace("\"threshold\":73", "\"threshold\":73.0"),
                json.Replace("\"threshold\":73", "\"threshold\":256"),
                json.Replace("\"threshold\":73", "\"threshold\":2147483648"),
                json.Replace("\"opacity\":1.0", "\"opacity\":2.0") })
            {
                Assert.AreNotEqual(json, invalid);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            }
        }

        /// <summary>拒绝重复、错误类型及超限的图层选择。</summary>
        [TestMethod]
        public void ImageCodec_RejectsInvalidLayerLists()
        {
            var image = new ImageObject();
            image.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.svg", ImageAssetFormat.Svg));
            image.SetVector(new VectorImageSettings(false, false, new[] { "A" }));
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(new ProjectObjectDocument(new[] { image })));
            foreach (var invalid in new[] {
                json.Replace("\"selectedLayers\":[\"A\"]", "\"selectedLayers\":null"),
                json.Replace("\"selectedLayers\":[\"A\"]", "\"selectedLayers\":[\"A\",\"A\"]"),
                json.Replace("\"selectedLayers\":[\"A\"]", "\"selectedLayers\":[1]"),
                json.Replace("\"selectedLayers\":[\"A\"]", "\"selectedLayers\":[\" \"]"),
                json.Replace("\"selectedLayers\":[\"A\"]", "\"selectedLayers\":[" +
                    string.Join(",", Enumerable.Range(0, 1025).Select(i => "\"L" + i + "\"")) + "]") })
            {
                Assert.AreNotEqual(json, invalid);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            }
        }

        /// <summary>混合文档保存同一资源的准确版本，并隔离编辑快照。</summary>
        [TestMethod]
        public void ImageCodec_MixedDocumentPreservesResourceVersions()
        {
            var id = Guid.NewGuid();
            var first = new ImageAssetReference(id, Guid.NewGuid(), "sample.svg", ImageAssetFormat.Svg);
            var second = new ImageAssetReference(id, Guid.NewGuid(), "sample.svg", ImageAssetFormat.Svg);
            var a = new ImageObject();
            a.ReplaceAsset(first);
            a.SetVector(new VectorImageSettings(false, false, new[] { "old" }));
            var b = new ImageObject();
            b.ReplaceAsset(second);
            b.SetVector(new VectorImageSettings(true, false, new[] { "new" }));
            var text = new TextObject();
            var barcode = new BarcodeObject();
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new IGeometryObject[] { a, text, barcode, b }));
            var doc = ProjectObjectCodec.Decode(bytes);
            var restored = doc.GetSnapshot();
            CollectionAssert.AreEqual(new[] { a.Id, text.Id, barcode.Id, b.Id }, restored.Select(x => x.Id).ToArray());
            Assert.AreEqual(first.ContentVersion, doc.GetImageReferences()[0].ContentVersion);
            Assert.AreEqual(second.ContentVersion, doc.GetImageReferences()[1].ContentVersion);
            ((ImageObject)restored[0]).ClearAsset();
            Assert.AreEqual(first.ContentVersion, ((ImageObject)doc.GetSnapshot()[0]).Asset.ContentVersion);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(doc));
        }

        /// <summary>全部十种已映射离线类别在同一文档中保持顺序与原稿。</summary>
        [TestMethod]
        public void MixedCodec_AllSupportedTypesRoundTrip()
        {
            var curve = new CurveObject();
            var text = new TextObject();
            text.SetTextProperties("示例 😀", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id)), text.Variables);
            var image = new ImageObject();
            image.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "样例.svg", ImageAssetFormat.Svg));
            var original = new IGeometryObject[] { text, new RectangleObject(), new LineObject(),
                new CircleObject(), new EllipseObject(), new PolygonObject(), curve, new SpiralObject(),
                new BarcodeObject(), image };
            // 比较全体记录及二次编码，不依赖实际字体、文件或预览。
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(original));
            var restored = ProjectObjectCodec.Decode(bytes);
            CollectionAssert.AreEqual(original.Select(x => x.Id).ToArray(), restored.GetSnapshot().Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(original.Select(x => x.ObjectType).ToArray(), restored.GetSnapshot().Select(x => x.ObjectType).ToArray());
            Assert.AreEqual(0, ProjectObjectAudit.Inspect(restored).Count);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

        /// <summary>缺失参考对象阻止正式原稿编码与恢复，不修改原始文档。</summary>
        [TestMethod]
        public void MixedCodec_RejectsDanglingReference()
        {
            var text = new TextObject();
            var curve = new CurveObject();
            text.SetTextProperties("原稿", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id)), text.Variables);
            var incomplete = new ProjectObjectDocument(new[] { text });
            var issue = ProjectObjectAudit.Inspect(incomplete).Single();
            Assert.AreEqual(ProjectObjectIssueKind.MissingReference, issue.Kind);
            Assert.AreEqual(text.Id, issue.ObjectId);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Encode(incomplete));
            var complete = new ProjectObjectDocument(new IGeometryObject[] { text, curve });
            var json = System.Text.Encoding.UTF8.GetString(ProjectObjectCodec.Encode(complete));
            var missing = json.Replace("\"referenceObjectId\":\"" + curve.Id.ToString("N") + "\"",
                "\"referenceObjectId\":\"" + Guid.NewGuid().ToString("N") + "\"");
            Assert.AreNotEqual(json, missing);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(missing)));
            Assert.AreEqual(1, incomplete.Count);
            Assert.AreEqual(2, complete.Count);
        }

        /// <summary>尚未确认的参考类型仍保留原始身份及诊断，不自动改写。</summary>
        [TestMethod]
        public void MixedCodec_PreservesReferenceTypeWarning()
        {
            var text = new TextObject();
            var circle = new CircleObject();
            text.SetTextProperties("示例", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(circle.Id)), text.Variables);
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new IGeometryObject[] { text, circle }));
            var restored = ProjectObjectCodec.Decode(bytes);
            var issue = ProjectObjectAudit.Inspect(restored).Single();
            Assert.AreEqual(ProjectObjectIssueKind.UnconfirmedReferenceType, issue.Kind);
            Assert.AreEqual(circle.Id, issue.ReferenceId.Value);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

        /// <summary>点对象仍以准确身份报告不支持，不进行部分原稿写入。</summary>
        [TestMethod]
        public void MixedCodec_UnsupportedPointIsExplicit()
        {
            var point = new PointObject();
            var doc = new ProjectObjectDocument(new IGeometryObject[] { new TextObject(), point });
            var issue = ProjectObjectAudit.Inspect(doc).Single();
            Assert.AreEqual(ProjectObjectIssueKind.RecordNotSupported, issue.Kind);
            Assert.AreEqual(point.Id, issue.ObjectId);
            Assert.ThrowsException<NotSupportedException>(() => ProjectObjectCodec.Encode(doc));
            Assert.AreEqual(2, doc.Count);
        }

        /// <summary>标准 JSON 词法检查拒绝常见宽松语法和非法代理字符。</summary>
        [TestMethod]
        public void MixedCodec_RejectsNonstandardJsonSyntax()
        {
            // 使用真实编解码入口，覆盖格式、描述与对象共同解析边界。
            foreach (var invalid in new[] {
                "{'objects':[]}", "{\"objects\":[],}", "{/*注释*/\"objects\":[]}",
                "{\"objects\":[,]}", "{objects:[]}", "{\"objects\":[]}\u00a0",
                "{\"objects\":[01]}", "{\"objects\":[+1]}", "{\"objects\":[.5]}",
                "{\"objects\":[1.]}", "{\"objects\":[1e]}", "{\"objects\":[NaN]}",
                "{\"objects\":[\"\\uD800\"]}", "{\"objects\":[\"\\uDC00\"]}" })
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.ValidateFormat(
                System.Text.Encoding.UTF8.GetBytes("{\"formatId\":\"firefly.offline-project\",\"schemaRevision\":01}")));
            var project = FireflyProject.CreateNew("工程");
            var json = System.Text.Encoding.UTF8.GetString(ProjectDescriptionCodec.EncodeDescription(
                new ProjectDescriptionSnapshot(project.Info, project.Workpiece, project.Workspace)));
            var invalidText = json.Replace("\"description\":\"\"", "\"description\":\"\\uD800\"");
            Assert.AreNotEqual(json, invalidText);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(
                System.Text.Encoding.UTF8.GetBytes(invalidText)));
        }

        /// <summary>合法空白、指数数字及代理字符对仍能正常读取。</summary>
        [TestMethod]
        public void MixedCodec_AcceptsStandardJsonVariations()
        {
            var text = new TextObject();
            text.SetTextProperties("示例 😀", text.Font, text.Layout, text.Shape, text.Variables);
            var circle = new CircleObject(new PlanarPoint(1, 2), 0, 9);
            var bytes = ProjectObjectCodec.Encode(new ProjectObjectDocument(new IGeometryObject[] { text, circle }));
            var json = System.Text.Encoding.UTF8.GetString(bytes);
            var changed = " \t\r\n" + json.Replace("😀", "\\uD83D\\uDE00").Replace("\"Radius\":9.0", "\"Radius\":9e0") + "\r\n";
            var restored = ProjectObjectCodec.Decode(System.Text.Encoding.UTF8.GetBytes(changed));
            Assert.AreEqual("示例 😀", ((TextObject)restored.GetSnapshot()[0]).Content);
            CollectionAssert.AreEqual(bytes, ProjectObjectCodec.Encode(restored));
        }

    }
}
