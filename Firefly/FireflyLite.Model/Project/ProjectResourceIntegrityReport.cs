using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Project
{
    /// <summary>单项离线资源完整性诊断，不持有字节或可变仓库引用。</summary>
    public sealed class ProjectResourceIntegrityEntry
    {
        /// <summary>本次核对的完整元数据。</summary>
        public ProjectResourceDescriptor Resource { get; }

        /// <summary>是否属于输入的正式资源清单。</summary>
        public bool IsListed { get; }

        /// <summary>准确定位或内容校验的结果。</summary>
        public ProjectResourceStoreStatus Status { get; }

        /// <summary>建立单项不可变检查结果。</summary>
        /// <param name="resource">本次检查的元数据。</param>
        /// <param name="isListed">是否属于正式清单。</param>
        /// <param name="status">检查状态。</param>
        internal ProjectResourceIntegrityEntry(ProjectResourceDescriptor resource, bool isListed,
            ProjectResourceStoreStatus status)
        {
            // 只记录检查结果，不发布内部字节或可修改的仓库记录。
            Resource = resource;
            IsListed = isListed;
            Status = status;
        }
    }

    /// <summary>
    /// 一次清单与仓库完整性检查的只读快照。
    /// 不等同于文件格式、外部来源认证或完整工程验收。
    /// </summary>
    public sealed class ProjectResourceIntegrityReport
    {
        /// <summary>按清单及仓库额外资料顺序排列的全部结果。</summary>
        public IReadOnlyList<ProjectResourceIntegrityEntry> Entries { get; }

        /// <summary>清单内检查项数量。</summary>
        public int ListedCount { get; }

        /// <summary>仓库中未列入当前清单的版本数；并非删除许可。</summary>
        public int UnlistedCount { get; }

        /// <summary>未通过准确定位或内容核对的检查项数。</summary>
        public int ErrorCount { get; }

        /// <summary>本次内存资源检查是否发现问题。</summary>
        public bool HasErrors => ErrorCount != 0;

        /// <summary>冻结结果并统计，不改变仓库或清单。</summary>
        /// <param name="entries">本次检查项。</param>
        internal ProjectResourceIntegrityReport(IEnumerable<ProjectResourceIntegrityEntry> entries)
        {
            // 1、复制列表，隔离后续仓库登记和调用方操作。
            Entries = entries.ToList().AsReadOnly();

            // 2、额外资源本身不是错误，只有检查失败才计入错误。
            ListedCount = Entries.Count(item => item.IsListed);
            UnlistedCount = Entries.Count - ListedCount;
            ErrorCount = Entries.Count(item => item.Status != ProjectResourceStoreStatus.Ready);
        }
    }
}
