using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>资源保护来源，可同时具有多个来源。</summary>
    [Flags]
    public enum ProjectResourceUsage
    {
        /// <summary>当前快照未发现保护来源。</summary>
        None = 0,
        /// <summary>正式工程清单，包括尚未使用的已登记资料。</summary>
        Manifest = 1,
        /// <summary>正式对象或工件描述引用。</summary>
        Document = 2,
        /// <summary>编辑集合当前对象及可达撤销、重做历史。</summary>
        EditingAndHistory = 4,
        /// <summary>尚未应用的属性草稿。</summary>
        Draft = 8,
        /// <summary>宿主明确提供的其他引用，例如待选资料。</summary>
        Additional = 16
    }

    /// <summary>离线资源引用诊断分类。</summary>
    public enum ProjectResourceUsageIssueKind
    {
        /// <summary>引用的准确版本不在仓库快照中。</summary>
        MissingVersion = 1,
        /// <summary>相同资源身份在不同资料类别中使用。</summary>
        KindConflict = 2,
        /// <summary>相同联合键具有不同元数据。</summary>
        MetadataConflict = 3
    }

    /// <summary>不可变资源引用问题及其来源。</summary>
    public sealed class ProjectResourceUsageIssue
    {
        /// <summary>问题类别。</summary>
        public ProjectResourceUsageIssueKind Kind { get; }
        /// <summary>发生问题的资源键。</summary>
        public ProjectResourceKey Key { get; }
        /// <summary>本次发现问题的引用来源。</summary>
        public ProjectResourceUsage Usage { get; }

        /// <summary>创建单项引用诊断，不修改任何源资料。</summary>
        /// <param name="kind">诊断类别。</param>
        /// <param name="key">准确资源键。</param>
        /// <param name="usage">引用来源。</param>
        internal ProjectResourceUsageIssue(ProjectResourceUsageIssueKind kind, ProjectResourceKey key,
            ProjectResourceUsage usage)
        {
            Kind = kind;
            Key = key;
            Usage = usage;
        }
    }

    /// <summary>仓库中一个准确版本及其保护来源。</summary>
    public sealed class ProjectResourceUsageEntry
    {
        /// <summary>原始不可变资源元数据。</summary>
        public ProjectResourceDescriptor Resource { get; }
        /// <summary>合并后的保护来源标志，不是引用次数。</summary>
        public ProjectResourceUsage Usage { get; }
        /// <summary>是否在本次快照中发现至少一个保护来源。</summary>
        public bool IsReferenced => Usage != ProjectResourceUsage.None;

        /// <summary>创建资源引用状态。</summary>
        /// <param name="resource">仓库资源元数据。</param>
        /// <param name="usage">保护来源标志。</param>
        internal ProjectResourceUsageEntry(ProjectResourceDescriptor resource, ProjectResourceUsage usage)
        {
            Resource = resource;
            Usage = usage;
        }
    }

    /// <summary>一次非破坏性引用审查的独立快照，不具备删除授权。</summary>
    public sealed class ProjectResourceUsageReport
    {
        /// <summary>仓库内全部版本及其保护来源。</summary>
        public IReadOnlyList<ProjectResourceUsageEntry> Entries { get; }
        /// <summary>发现的引用问题。</summary>
        public IReadOnlyList<ProjectResourceUsageIssue> Issues { get; }
        /// <summary>宿主是否明确声明已提供完整引用范围。</summary>
        public bool CompleteScopeDeclared { get; }
        /// <summary>范围已声明完整且未发现引用冲突，才允许显示候选。</summary>
        public bool CanReviewCandidates => CompleteScopeDeclared && Issues.Count == 0;
        /// <summary>供人工或后续会话复核的候选；不是删除清单或执行许可。</summary>
        public IReadOnlyList<ProjectResourceDescriptor> Candidates { get; }

        /// <summary>复制审查结果；不完整或存在问题时禁止输出清理候选。</summary>
        /// <param name="entries">仓库引用状态。</param>
        /// <param name="issues">引用问题。</param>
        /// <param name="complete">宿主完整范围声明。</param>
        internal ProjectResourceUsageReport(IEnumerable<ProjectResourceUsageEntry> entries,
            IEnumerable<ProjectResourceUsageIssue> issues, bool complete)
        {
            // 先冻结本次结果，再依据完整范围声明和诊断决定是否列出候选。
            Entries = entries.ToList().AsReadOnly();
            Issues = issues.ToList().AsReadOnly();
            CompleteScopeDeclared = complete;
            Candidates = (CanReviewCandidates
                ? Entries.Where(item => !item.IsReferenced).Select(item => item.Resource).ToList()
                : new List<ProjectResourceDescriptor>()).AsReadOnly();
        }
    }

    /// <summary>
    /// 离线资源生命周期引用审查。保护正式清单、对象、历史、草稿和显式资料，
    /// 只生成只读报告，不删除、不修改资源，不自动判断宿主引用范围完整性。
    /// </summary>
    public static class ProjectResourceUsageAudit
    {
        /// <summary>收集所有已提供的引用，并与同一仓库元数据快照比较。</summary>
        /// <param name="project">正式工程快照。</param>
        /// <param name="editing">宿主编辑集合；尚无会话时可为空。</param>
        /// <param name="drafts">宿主提供的草稿会话集合，空集合表示无草稿。</param>
        /// <param name="additional">其他显式引用集合，空集合表示无其他引用。</param>
        /// <param name="store">被审查的离线资源仓库。</param>
        /// <param name="completeScopeDeclared">宿主明确声明覆盖全部引用；默认不完整。</param>
        /// <returns>非破坏性诊断及候选快照，后续变化需重新检查。</returns>
        public static ProjectResourceUsageReport Inspect(FireflyProject project, ObjectCollection editing,
            IEnumerable<ObjectEditSession> drafts, IEnumerable<ProjectResourceDescriptor> additional,
            ProjectResourceStore store, bool completeScopeDeclared = false)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            if (drafts == null) throw new ArgumentNullException(nameof(drafts));
            if (additional == null) throw new ArgumentNullException(nameof(additional));
            if (store == null) throw new ArgumentNullException(nameof(store));

            // 1、一次取得仓库快照；不根据资源文件名推测引用，不读取字节。
            // 编辑集合和草稿由宿主在稳定的编辑上下文中提供，本方法不锁定 UI 会话。
            var inventory = store.GetResources();
            var byKey = inventory.ToDictionary(item => item.Key);
            var kinds = inventory.GroupBy(item => item.Key.ResourceId)
                .ToDictionary(group => group.Key, group => group.First().Kind);
            var usage = new Dictionary<ProjectResourceKey, ProjectResourceUsage>();
            var seen = new Dictionary<ProjectResourceKey, ProjectResourceDescriptor>();
            var issues = new List<ProjectResourceUsageIssue>();

            // 2、正式清单全部保留，包括尚未被正式对象引用的资料。
            foreach (var resource in project.Resources.GetResources())
                Add(resource, ProjectResourceUsage.Manifest, byKey, kinds, seen, usage, issues);
            foreach (var asset in project.Objects.GetImageReferences())
                Add(new ProjectResourceDescriptor(asset), ProjectResourceUsage.Document, byKey, kinds, seen, usage, issues);
            if (project.Workpiece.ReferenceModel != null)
                Add(new ProjectResourceDescriptor(project.Workpiece.ReferenceModel), ProjectResourceUsage.Document,
                    byKey, kinds, seen, usage, issues);

            // 3、复用真实集合的历史引用遍历，不重复实现撤销和重做栈。
            if (editing != null)
                foreach (var asset in editing.GetReferencedImageAssets())
                    Add(new ProjectResourceDescriptor(asset), ProjectResourceUsage.EditingAndHistory,
                        byKey, kinds, seen, usage, issues);

            // 4、未应用草稿可能持有尚未进入历史的版本，必须单独纳入。
            // 已应用会话不再是活跃草稿；未应用的过期草稿仍保守保护。
            foreach (var session in drafts)
            {
                if (session == null || editing == null || !ReferenceEquals(session.Owner, editing))
                    throw new ArgumentException("草稿必须属于本次编辑集合。", nameof(drafts));
                if (!session.IsApplied && session.Draft is ImageObject image && image.HasAsset)
                    Add(new ProjectResourceDescriptor(image.Asset), ProjectResourceUsage.Draft,
                        byKey, kinds, seen, usage, issues);
            }

            // 5、额外引用由宿主明确提供，包含其他文档或待选择资料等仍需保留的版本。
            foreach (var resource in additional)
            {
                if (resource == null) throw new ArgumentException("额外引用不能为空。", nameof(additional));
                Add(resource, ProjectResourceUsage.Additional, byKey, kinds, seen, usage, issues);
            }

            // 6、即使元数据冲突，已出现的资源键仍受保护；报告不改变原仓库。
            var entries = inventory.Select(item => new ProjectResourceUsageEntry(item,
                usage.TryGetValue(item.Key, out var flags) ? flags : ProjectResourceUsage.None));
            return new ProjectResourceUsageReport(entries, issues, completeScopeDeclared);
        }

        /// <summary>合并资源保护来源并核对类别、版本及元数据。</summary>
        /// <param name="resource">当前引用。</param>
        /// <param name="source">引用来源。</param>
        /// <param name="inventory">仓库快照索引。</param>
        /// <param name="kinds">仓库及已见引用的类别索引。</param>
        /// <param name="seen">本次已见引用元数据。</param>
        /// <param name="usage">合并后的保护标志。</param>
        /// <param name="issues">本次诊断列表。</param>
        private static void Add(ProjectResourceDescriptor resource, ProjectResourceUsage source,
            Dictionary<ProjectResourceKey, ProjectResourceDescriptor> inventory,
            Dictionary<Guid, ProjectResourceKind> kinds,
            Dictionary<ProjectResourceKey, ProjectResourceDescriptor> seen,
            Dictionary<ProjectResourceKey, ProjectResourceUsage> usage,
            List<ProjectResourceUsageIssue> issues)
        {
            // 1、优先保护键，再检查元数据。错误不能成为取消保护的理由。
            var key = resource.Key;
            usage.TryGetValue(key, out var old);
            usage[key] = old | source;

            // 2、统一身份空间要求同一资源 ID 不跨资料类别，即使版本不同。
            if (kinds.TryGetValue(key.ResourceId, out var kind) && kind != resource.Kind)
            {
                issues.Add(new ProjectResourceUsageIssue(ProjectResourceUsageIssueKind.KindConflict, key, source));
                return;
            }
            kinds[key.ResourceId] = resource.Kind;

            // 3、比较已见引用及仓库元数据，避免不同来源对同一版本的描述冲突。
            if (seen.TryGetValue(key, out var prior) && !prior.HasSameMetadata(resource))
            {
                issues.Add(new ProjectResourceUsageIssue(ProjectResourceUsageIssueKind.MetadataConflict, key, source));
                return;
            }
            seen[key] = resource;
            if (!inventory.TryGetValue(key, out var actual))
                issues.Add(new ProjectResourceUsageIssue(ProjectResourceUsageIssueKind.MissingVersion, key, source));
            else if (!actual.HasSameMetadata(resource))
                issues.Add(new ProjectResourceUsageIssue(ProjectResourceUsageIssueKind.MetadataConflict, key, source));
        }
    }
}
