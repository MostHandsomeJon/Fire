using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace FireflyLite.Model.Project
{
    /// <summary>普通离线文档保存前的不可变计划，不持有源仓库、文件或运行时对象。</summary>
    public sealed class ProjectPackageSavePlan
    {
        /// <summary>预检完成时冻结的独占元数据字节，不向调用方暴露数组引用。</summary>
        private readonly Dictionary<string, byte[]> _metadata;

        /// <summary>本次完整文档审查结果，包含原有警告和提示。</summary>
        public ProjectValidationResult Validation { get; }

        /// <summary>正式资源的准确元数据、长度及摘要声明。</summary>
        public ProjectPackageResources Resources { get; }

        /// <summary>由实际编码字节长度与正式资源声明构成的规范目录。</summary>
        public ProjectPackageDirectory Directory { get; }

        /// <summary>本次预检采用的解压资源容量策略。</summary>
        public ProjectResourceLimits Limits { get; }

        /// <summary>仅由预检入口创建完整保存计划，接收内部独占字节所有权。</summary>
        /// <param name="metadata">四项已经编码的独占元数据数组。</param>
        /// <param name="validation">无错误的文档审查结果。</param>
        /// <param name="resources">正式资源声明。</param>
        /// <param name="limits">明确的容量策略。</param>
        internal ProjectPackageSavePlan(Dictionary<string, byte[]> metadata, ProjectValidationResult validation,
            ProjectPackageResources resources, ProjectResourceLimits limits)
        {
            // 1、固定内部字典，仅保存本次编码结果，不持有外部编辑对象。
            _metadata = new Dictionary<string, byte[]>(metadata, StringComparer.Ordinal);
            Validation = validation ?? throw new ArgumentNullException(nameof(validation));
            Resources = resources ?? throw new ArgumentNullException(nameof(resources));
            Limits = limits ?? throw new ArgumentNullException(nameof(limits));

            // 2、依据真实 JSON 字节数及资源声明构造独立目录，不估算文件大小。
            Directory = new ProjectPackageDirectory(_metadata.Select(item =>
                new ProjectPackageEntry(item.Key, item.Value.LongLength)).Concat(
                resources.Entries.Select(item => new ProjectPackageEntry(item.EntryName, item.Digest.ByteLength))), limits);
            // 3、复用与读取端相同的准确版本及逐项长度检查。
            resources.ValidateDirectory(Directory);
        }

        /// <summary>取得固定元数据的独立副本，调用方修改不会污染保存计划。</summary>
        /// <param name="name">准确固定条目名称，不接受资源路径或大小写别名。</param>
        /// <returns>完整独立的 UTF-8 字节数组。</returns>
        public byte[] GetMetadataBytes(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (!_metadata.TryGetValue(name, out var bytes))
                throw new ArgumentException("不是本计划中的固定元数据条目。", nameof(name));
            // 不公开内部数组，支持多次独立读取。
            return (byte[])bytes.Clone();
        }
    }

    /// <summary>普通离线文档保存预检，仅审查、编码及校验原始字节，不创建归档或磁盘文件。</summary>
    public static class ProjectPackageSavePreflight
    {
        /// <summary>按异常实例关联完整审查报告，不使用 Exception.Data 或跨进程序列化。</summary>
        private static readonly ConditionalWeakTable<Exception, ProjectValidationResult> Reports =
            new ConditionalWeakTable<Exception, ProjectValidationResult>();

        /// <summary>从文档审查失败异常取得完整原有诊断。</summary>
        /// <param name="exception">实际捕获的异常。</param>
        /// <param name="validation">存在报告时返回完整审查结果，否则为空。</param>
        /// <returns>存在报告时为 true。</returns>
        public static bool TryGetValidation(Exception exception, out ProjectValidationResult validation)
        {
            validation = null;
            return exception != null && Reports.TryGetValue(exception, out validation);
        }

        /// <summary>建立可供后续离线容器写入的独立预检计划；任一检查失败不返回部分计划。</summary>
        /// <param name="document">不可变普通离线文档。</param>
        /// <param name="store">调用方拥有且在预检期间保持有效的字节仓库。</param>
        /// <param name="limits">目标文档容量策略，默认与读取端一致。</param>
        /// <returns>完整独立保存计划；不表示实际文件已经保存。</returns>
        public static ProjectPackageSavePlan Prepare(FireflyProject document, ProjectResourceStore store,
            ProjectResourceLimits limits = null)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (store == null) throw new ArgumentNullException(nameof(store));
            limits = limits ?? new ProjectResourceLimits();

            // 1、先完成离线文档一致性检查，错误阻止后续编码及仓库读取。
            // 警告和提示保留在计划中，不删除、不修订任何用户原稿。
            var validation = ProjectValidator.Inspect(document);
            if (validation.HasErrors)
            {
                var exception = new InvalidDataException("离线文档保存预检失败，错误数量：" + validation.ErrorCount);
                Reports.Add(exception, validation);
                throw exception;
            }

            // 2、复用读取端的容量和精确元数据契约，只捕获正式资源。
            // 源仓库额外资料不写入计划，也不删除；目标容量可比源仓库更严格。
            if (document.Resources.TotalResourceCount > limits.MaxVersions)
                throw new InvalidDataException("正式资源清单超过目标文档数量限制。");
            var captured = ProjectPackageResources.Capture(document.Resources, store);
            var resources = new ProjectPackageResources(captured.Entries, limits);

            // 3、编码四项明确的 JSON 契约，使用实际字节数检查目录。
            // 编码失败不返回任何计划，不接触目标文件。
            var metadata = new Dictionary<string, byte[]>(StringComparer.Ordinal)
            {
                { ProjectPackageLayout.FormatEntry, ProjectDescriptionCodec.EncodeFormat() },
                { ProjectPackageLayout.ProjectEntry, ProjectDescriptionCodec.EncodeDescription(
                    new ProjectDescriptionSnapshot(document.Info, document.Workpiece, document.Workspace)) },
                { ProjectPackageLayout.ObjectsEntry, ProjectObjectCodec.Encode(document.Objects) },
                { ProjectPackageLayout.ResourcesEntry, ProjectResourceManifestCodec.Encode(resources) }
            };
            var plan = new ProjectPackageSavePlan(metadata, validation, resources, limits);

            // 4、独立核验每个正式资源的实际字节与冻结摘要，不读取或解释资料格式。
            // 即使登记状态为 Ready，也不能跳过真实内容摘要检查。
            foreach (var entry in resources.Entries)
            {
                var status = store.VerifyContent(entry.Descriptor, entry.Digest);
                if (status != ProjectResourceStoreStatus.Ready)
                    throw ProjectResourceFailure.Create(entry.Descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                        ProjectResourceFailureCode.StoreRejected, status);
            }

            // 5、全部检查完成后交付独立计划。后续写入仍须重新确认来源并核对摘要，
            // 此计划不锁定仓库生命周期，也不承担磁盘事务或物理归档大小验证。
            return plan;
        }
    }
}
