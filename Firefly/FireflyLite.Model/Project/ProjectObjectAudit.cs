using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>离线对象原稿审查发现的事项；不代表设备或执行状态。</summary>
    public enum ProjectObjectIssueKind
    {
        /// <summary>对象完整记录契约尚未提供。</summary>
        RecordNotSupported = 1,
        /// <summary>文字参考对象在当前文档中不存在。</summary>
        MissingReference = 2,
        /// <summary>文字引用自身。</summary>
        SelfReference = 3,
        /// <summary>参考对象存在，但其类型尚未确认适用于参考曲线。</summary>
        UnconfirmedReferenceType = 4
    }

    /// <summary>不可变审查事项，按稳定身份定位源对象和可选目标。</summary>
    public sealed class ProjectObjectIssue
    {
        /// <summary>事项类别。</summary>
        public ProjectObjectIssueKind Kind { get; }

        /// <summary>源对象稳定身份。</summary>
        public Guid ObjectId { get; }

        /// <summary>目标引用身份；非引用事项为空。</summary>
        public Guid? ReferenceId { get; }

        /// <summary>构造内部诊断结果，不修改被审查对象。</summary>
        /// <param name="kind">事项类别。</param>
        /// <param name="objectId">源对象身份。</param>
        /// <param name="referenceId">可选引用身份。</param>
        internal ProjectObjectIssue(ProjectObjectIssueKind kind, Guid objectId, Guid? referenceId = null)
        {
            // 诊断只保留定位信息，不持有对象实例或编辑状态。
            Kind = kind;
            ObjectId = objectId;
            ReferenceId = referenceId;
        }
    }

    /// <summary>
    /// 对离线编辑文档进行非破坏性原稿契约审查。
    /// 不执行引用解析、生成几何或读取资源，不改变草稿的保存策略。
    /// </summary>
    public static class ProjectObjectAudit
    {
        /// <summary>检查具体对象是否已经具备离线原稿记录适配。</summary>
        /// <param name="item">待审查的对象副本。</param>
        /// <returns>已明确适配时返回 true。</returns>
        public static bool SupportsRecord(IGeometryObject item)
        {
            // 1、检查实际类型，避免仅依赖可伪造的类型枚举。
            // 2、点对象尚有其他配置组，不能用仅含坐标的记录冒充完整数据。
            return item is RectangleObject || item is LineObject || item is CircleObject ||
                item is EllipseObject || item is PolygonObject || item is CurveObject ||
                item is SpiralObject || item is TextObject || item is BarcodeObject ||
                item is ImageObject;
        }

        /// <summary>按原对象顺序返回全部已发现的契约及参考对象事项。</summary>
        /// <param name="document">不可变离线文档快照。</param>
        /// <returns>独立只读诊断列表；空列表仅表示本审查未发现事项。</returns>
        public static IReadOnlyList<ProjectObjectIssue> Inspect(ProjectObjectDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            // 1、一次读取独立快照并建立身份索引。先索引全部对象，
            // 避免文字位于参考曲线之前时被错误判定为缺失。
            var objects = document.GetSnapshot();
            var byId = objects.ToDictionary(item => item.Id);
            var issues = new List<ProjectObjectIssue>();

            // 2、按文档原始顺序报告事项，不在检查过程中删除、重命名或替换对象。
            foreach (var item in objects)
            {
                if (!SupportsRecord(item))
                    issues.Add(new ProjectObjectIssue(ProjectObjectIssueKind.RecordNotSupported, item.Id));

                var text = item as TextObject;
                if (text == null || text.Shape.Curve == null)
                    continue;

                // 3、先检查自身引用，再检查目标存在性；保留准确目标 ID，
                // 方便上层定位，而不是按名称猜测或重新绑定。
                var targetId = text.Shape.Curve.ReferenceObjectId;
                if (targetId == item.Id)
                    issues.Add(new ProjectObjectIssue(ProjectObjectIssueKind.SelfReference, item.Id, targetId));
                else if (!byId.TryGetValue(targetId, out var target))
                    issues.Add(new ProjectObjectIssue(ProjectObjectIssueKind.MissingReference, item.Id, targetId));
                else if (!(target is CurveObject))
                {
                    // 4、已有模型尚未定义完整参考曲线类型白名单。
                    // 非 CurveObject 仅报告待确认，不在这里强制删除或拒绝草稿。
                    issues.Add(new ProjectObjectIssue(ProjectObjectIssueKind.UnconfirmedReferenceType, item.Id, targetId));
                }
            }

            // 5、发布只读结果，不暴露内部索引及可变集合。
            return issues.AsReadOnly();
        }
    }
}
