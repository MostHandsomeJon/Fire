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
    }
}
