using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>离线工程数据审查级别，不代表实际文件、设备或运行状态。</summary>
    public enum ProjectValidationSeverity
    {
        /// <summary>可选信息尚未填写或存在未引用的资料。</summary>
        Information = 0,
        /// <summary>需要人工确认的配置，不自动修改原稿。</summary>
        Warning = 1,
        /// <summary>当前离线原稿记录或引用不完整。</summary>
        Error = 2
    }

    /// <summary>工程离线数据问题的稳定分类，供后续界面定位。</summary>
    public enum ProjectValidationCode
    {
        /// <summary>缺少必需的工程数据模块。</summary>
        MissingSection = 1,
        /// <summary>对象原稿记录契约尚未支持。</summary>
        UnsupportedObjectRecord = 2,
        /// <summary>对象引用目标不存在。</summary>
        MissingObjectReference = 3,
        /// <summary>对象引用自身。</summary>
        SelfObjectReference = 4,
        /// <summary>参考对象类型待确认。</summary>
        UnconfirmedObjectReferenceType = 5,
        /// <summary>图片资源内容版本未登记。</summary>
        MissingImageReference = 6,
        /// <summary>图片资源身份及版本相同但元数据冲突。</summary>
        ConflictingImageReference = 7,
        /// <summary>参考资料内容版本未登记。</summary>
        MissingModelReference = 8,
        /// <summary>参考资料身份及版本相同但元数据冲突。</summary>
        ConflictingModelReference = 9,
        /// <summary>图片尚未选择资源。</summary>
        EmptyImageDraft = 10,
        /// <summary>尚未指定参考资料。</summary>
        NoReferenceModel = 11,
        /// <summary>对象文档为空。</summary>
        EmptyDocument = 12,
        /// <summary>清单中的图片版本暂未被文档引用。</summary>
        UnreferencedImage = 13,
        /// <summary>清单中的参考资料版本暂未被工件描述引用。</summary>
        UnreferencedModel = 14
    }

    /// <summary>单项不可变校验结果，不持有可编辑对象或文件实例。</summary>
    public sealed class ProjectValidationIssue
    {
        /// <summary>稳定问题分类。</summary>
        public ProjectValidationCode Code { get; }
        /// <summary>问题级别。</summary>
        public ProjectValidationSeverity Severity { get; }
        /// <summary>工程数据模块逻辑名称，而非文件路径。</summary>
        public string Section { get; }
        /// <summary>供用户阅读的中文说明。</summary>
        public string Message { get; }
        /// <summary>关联源对象身份。</summary>
        public Guid? ObjectId { get; }
        /// <summary>关联目标对象身份。</summary>
        public Guid? ReferenceObjectId { get; }
        /// <summary>关联资源身份。</summary>
        public Guid? ResourceId { get; }
        /// <summary>关联资源内容版本。</summary>
        public Guid? ContentVersion { get; }

        /// <summary>创建单项诊断结果。</summary>
        /// <param name="code">问题分类。</param>
        /// <param name="severity">问题级别。</param>
        /// <param name="section">逻辑模块。</param>
        /// <param name="message">中文说明。</param>
        /// <param name="objectId">可选源对象身份。</param>
        /// <param name="referenceObjectId">可选目标对象身份。</param>
        /// <param name="resourceId">可选资源身份。</param>
        /// <param name="contentVersion">可选资源版本。</param>
        internal ProjectValidationIssue(ProjectValidationCode code, ProjectValidationSeverity severity,
            string section, string message, Guid? objectId = null, Guid? referenceObjectId = null,
            Guid? resourceId = null, Guid? contentVersion = null)
        {
            // 仅保留定位所需的值，不允许诊断结果反向修改源数据。
            Code = code;
            Severity = severity;
            Section = section;
            Message = message;
            ObjectId = objectId;
            ReferenceObjectId = referenceObjectId;
            ResourceId = resourceId;
            ContentVersion = contentVersion;
        }
    }

    /// <summary>一次离线数据检查的独立只读结果；不等同于磁盘保存或实际运行验收。</summary>
    public sealed class ProjectValidationResult
    {
        /// <summary>按检查顺序排列的只读问题列表。</summary>
        public IReadOnlyList<ProjectValidationIssue> Issues { get; }
        /// <summary>当前检查范围内的错误数量。</summary>
        public int ErrorCount { get; }
        /// <summary>当前检查范围内的警告数量。</summary>
        public int WarningCount { get; }
        /// <summary>当前检查范围内的普通提示数量。</summary>
        public int InformationCount { get; }
        /// <summary>当前离线数据是否存在已知错误，不表示文件可保存或可运行。</summary>
        public bool HasErrors => ErrorCount != 0;

        /// <summary>复制诊断列表并计算各级别数量。</summary>
        /// <param name="issues">本次检查产生的问题集合。</param>
        internal ProjectValidationResult(IEnumerable<ProjectValidationIssue> issues)
        {
            // 先复制再统计，保证结果与调用方后续修改无关。
            Issues = issues.ToList().AsReadOnly();
            ErrorCount = Issues.Count(item => item.Severity == ProjectValidationSeverity.Error);
            WarningCount = Issues.Count(item => item.Severity == ProjectValidationSeverity.Warning);
            InformationCount = Issues.Count(item => item.Severity == ProjectValidationSeverity.Information);
        }
    }

    /// <summary>
    /// 统一离线工程内存数据诊断。支持已构造工程及构造前候选，
    /// 不访问文件字节、不解析实际资源、不修改草稿或生成执行数据。
    /// </summary>
    public static class ProjectValidator
    {
        /// <summary>检查已有离线工程快照。</summary>
        /// <param name="project">已构造工程。</param>
        /// <returns>本次检查的独立结果。</returns>
        public static ProjectValidationResult Inspect(FireflyProject project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));

            // 使用同一候选检查入口，防止正式数据和编辑诊断规则发生分叉。
            return InspectCandidate(project.Info, project.Objects, project.Resources,
                project.Workspace, project.Workpiece);
        }

        /// <summary>检查尚未聚合的离线候选，汇总可定位的问题。</summary>
        /// <param name="info">工程基本信息。</param>
        /// <param name="objects">对象文档。</param>
        /// <param name="resources">资源清单。</param>
        /// <param name="workspace">工作区显示设置。</param>
        /// <param name="workpiece">工件描述。</param>
        /// <returns>只读诊断结果；缺失模块不会引发依赖模块的误报。</returns>
        public static ProjectValidationResult InspectCandidate(ProjectInfo info,
            ProjectObjectDocument objects, ProjectResourceManifest resources,
            ProjectWorkspaceSettings workspace, WorkpieceInfo workpiece)
        {
            var issues = new List<ProjectValidationIssue>();

            // 1、报告缺失模块。已存在的独立模块仍然检查，依赖缺失模块的检查则跳过。
            CheckSection(info, "Info", issues);
            CheckSection(objects, "Objects", issues);
            CheckSection(resources, "Resources", issues);
            CheckSection(workspace, "Workspace", issues);
            CheckSection(workpiece, "Workpiece", issues);

            // 2、复用现有对象审查结果，不重复定义文字引用或对象白名单规则。
            var images = new List<ImageObject>();
            if (objects != null)
            {
                foreach (var issue in ProjectObjectAudit.Inspect(objects))
                    issues.Add(ConvertObjectIssue(issue));
                if (objects.Count == 0)
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.EmptyDocument,
                        ProjectValidationSeverity.Information, "Objects", "尚未添加离线对象。"));

                // 3、按对象原始顺序检查无资源草稿，保留每个源对象的定位身份。
                images = objects.GetSnapshot().OfType<ImageObject>().ToList();
                foreach (var image in images.Where(item => !item.HasAsset))
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.EmptyImageDraft,
                        ProjectValidationSeverity.Information, "Objects", "图片尚未选择资源。", image.Id));
            }

            // 4、未选择参考资料仅为提示，不将阶段性新建工程误判为错误。
            if (workpiece != null && workpiece.ReferenceModel == null)
                issues.Add(new ProjectValidationIssue(ProjectValidationCode.NoReferenceModel,
                    ProjectValidationSeverity.Information, "Workpiece", "尚未指定参考资料。"));

            // 5、只有依赖模块齐全时才核对资源；不因缺少模块产生大量伪缺失问题。
            if (resources != null && objects != null)
                InspectImages(images, resources, issues);
            if (resources != null && workpiece != null)
                InspectReferenceModels(workpiece.ReferenceModel, resources, issues);

            // 6、仅发布诊断快照，调用方决定如何呈现，原数据保持不变。
            return new ProjectValidationResult(issues);
        }

        /// <summary>检查独立工程模块是否存在。</summary>
        /// <param name="section">模块实例。</param>
        /// <param name="name">稳定逻辑模块名。</param>
        /// <param name="issues">当前局部问题集合。</param>
        private static void CheckSection(object section, string name, List<ProjectValidationIssue> issues)
        {
            // 必需模块缺失时记录一项错误，不生成替代数据。
            if (section == null)
                issues.Add(new ProjectValidationIssue(ProjectValidationCode.MissingSection,
                    ProjectValidationSeverity.Error, name, "工程数据模块缺失：" + name));
        }

        /// <summary>将对象专项诊断映射为统一工程问题。</summary>
        /// <param name="issue">原始对象诊断。</param>
        /// <returns>保留原对象及目标身份的工程问题。</returns>
        private static ProjectValidationIssue ConvertObjectIssue(ProjectObjectIssue issue)
        {
            // 明确区分已知错误与尚未确定的参考类型，不静默吞掉新增分类。
            switch (issue.Kind)
            {
                case ProjectObjectIssueKind.RecordNotSupported:
                    return new ProjectValidationIssue(ProjectValidationCode.UnsupportedObjectRecord,
                        ProjectValidationSeverity.Error, "Objects", "对象原稿契约尚未完整适配。", issue.ObjectId);
                case ProjectObjectIssueKind.MissingReference:
                    return new ProjectValidationIssue(ProjectValidationCode.MissingObjectReference,
                        ProjectValidationSeverity.Error, "Objects", "参考对象不存在。", issue.ObjectId, issue.ReferenceId);
                case ProjectObjectIssueKind.SelfReference:
                    return new ProjectValidationIssue(ProjectValidationCode.SelfObjectReference,
                        ProjectValidationSeverity.Error, "Objects", "对象不能引用自身。", issue.ObjectId, issue.ReferenceId);
                case ProjectObjectIssueKind.UnconfirmedReferenceType:
                    return new ProjectValidationIssue(ProjectValidationCode.UnconfirmedObjectReferenceType,
                        ProjectValidationSeverity.Warning, "Objects", "参考对象类型尚待确认。", issue.ObjectId, issue.ReferenceId);
                default:
                    throw new ArgumentOutOfRangeException(nameof(issue), "未知对象诊断类型。");
            }
        }

        /// <summary>检查图片资源版本及引用元数据，报告未引用版本而不删除。</summary>
        /// <param name="images">当前对象文档的图片副本。</param>
        /// <param name="resources">工程资源清单。</param>
        /// <param name="issues">当前局部问题集合。</param>
        private static void InspectImages(IEnumerable<ImageObject> images,
            ProjectResourceManifest resources, List<ProjectValidationIssue> issues)
        {
            // 1、以稳定资源 ID 和内容版本建立索引；同名文件不参与匹配。
            var listed = resources.GetImages();
            var byKey = listed.ToDictionary(item => Tuple.Create(item.ResourceId, item.ContentVersion));
            var referenced = new HashSet<Tuple<Guid, Guid>>();

            // 2、逐对象检查，多个对象共享同一资源时保留各自的错误定位。
            foreach (var image in images.Where(item => item.HasAsset))
            {
                var asset = image.Asset;
                var key = Tuple.Create(asset.ResourceId, asset.ContentVersion);
                referenced.Add(key);
                if (!byKey.ContainsKey(key))
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.MissingImageReference,
                        ProjectValidationSeverity.Error, "Resources", "图片资源内容版本未登记。",
                        image.Id, resourceId: asset.ResourceId, contentVersion: asset.ContentVersion));
                else if (!resources.Contains(asset))
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.ConflictingImageReference,
                        ProjectValidationSeverity.Error, "Resources", "图片资源引用与清单元数据不一致。",
                        image.Id, resourceId: asset.ResourceId, contentVersion: asset.ContentVersion));
            }

            // 3、未引用版本可能属于待编辑资料，仅提示；不能据此自动清理资源。
            foreach (var asset in listed)
                if (!referenced.Contains(Tuple.Create(asset.ResourceId, asset.ContentVersion)))
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.UnreferencedImage,
                        ProjectValidationSeverity.Information, "Resources", "图片资源版本暂未被引用。",
                        resourceId: asset.ResourceId, contentVersion: asset.ContentVersion));
        }

        /// <summary>检查工件参考资料引用与清单版本的匹配关系。</summary>
        /// <param name="reference">可选参考资料引用。</param>
        /// <param name="resources">工程资源清单。</param>
        /// <param name="issues">当前局部问题集合。</param>
        private static void InspectReferenceModels(ProjectReferenceModel reference,
            ProjectResourceManifest resources, List<ProjectValidationIssue> issues)
        {
            // 1、资源清单已按身份和版本稳定排序；只以双标识匹配。
            var listed = resources.GetReferenceModels();
            if (reference != null)
            {
                var stored = listed.FirstOrDefault(item => item.ResourceId == reference.ResourceId &&
                    item.ContentVersion == reference.ContentVersion);
                if (stored == null)
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.MissingModelReference,
                        ProjectValidationSeverity.Error, "Resources", "参考资料内容版本未登记。",
                        resourceId: reference.ResourceId, contentVersion: reference.ContentVersion));
                else if (!resources.ContainsReferenceModel(reference))
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.ConflictingModelReference,
                        ProjectValidationSeverity.Error, "Resources", "参考资料引用与清单元数据不一致。",
                        resourceId: reference.ResourceId, contentVersion: reference.ContentVersion));
            }

            // 2、允许保留历史或待选版本，不按当前引用自动删除资料。
            foreach (var item in listed)
                if (reference == null || item.ResourceId != reference.ResourceId ||
                    item.ContentVersion != reference.ContentVersion)
                    issues.Add(new ProjectValidationIssue(ProjectValidationCode.UnreferencedModel,
                        ProjectValidationSeverity.Information, "Resources", "参考资料版本暂未被引用。",
                        resourceId: item.ResourceId, contentVersion: item.ContentVersion));
        }
    }
}
