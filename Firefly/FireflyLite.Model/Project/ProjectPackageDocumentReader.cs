using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace FireflyLite.Model.Project
{
    /// <summary>通过离线文档引用检查和原始资源核验的独立候选，不包含运行时状态。</summary>
    public sealed class ProjectPackageDocumentCandidate : IDisposable
    {
        /// <summary>独占已核验的内容候选。</summary>
        private readonly ProjectPackageContentCandidate _content;

        /// <summary>完整的不可变离线描述文档。</summary>
        public FireflyProject Document { get; }

        /// <summary>本次一致性审查的完整诊断，包括警告与普通提示。</summary>
        public ProjectValidationResult Validation { get; }

        /// <summary>独立目录及资源声明快照。</summary>
        public ProjectPackageMetadata Metadata => _content.Metadata;

        /// <summary>已核验的资源版本数量。</summary>
        public int ResourceCount => _content.ResourceCount;

        /// <summary>已核验的原始字节总量。</summary>
        public long ResourceBytes => _content.ResourceBytes;

        /// <summary>接收全部验证成功的离线文档及内容所有权。</summary>
        /// <param name="document">不可变离线文档。</param>
        /// <param name="validation">无错误的审查结果。</param>
        /// <param name="content">独立内容候选。</param>
        internal ProjectPackageDocumentCandidate(FireflyProject document, ProjectValidationResult validation,
            ProjectPackageContentCandidate content)
        {
            Document = document ?? throw new ArgumentNullException(nameof(document));
            Validation = validation ?? throw new ArgumentNullException(nameof(validation));
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        /// <summary>按准确资源元数据取得独立只读字节流。</summary>
        /// <param name="descriptor">准确资源描述。</param>
        /// <param name="stream">成功时返回调用方负责释放的只读流。</param>
        /// <returns>既有资源仓库状态。</returns>
        public ProjectResourceStoreStatus TryOpen(ProjectResourceDescriptor descriptor, out Stream stream)
        {
            return _content.TryOpen(descriptor, out stream);
        }

        /// <summary>释放独占内容候选；不销毁已取得的独立只读流。</summary>
        public void Dispose()
        {
            _content.Dispose();
        }
    }

    /// <summary>通用离线文档读取与一致性审查，不解析原始资料或执行文档。</summary>
    public static class ProjectPackageDocumentReader
    {
        /// <summary>按异常实例保存进程内完整审查报告，避免框架 Exception.Data 序列化限制。</summary>
        private static readonly ConditionalWeakTable<Exception, ProjectValidationResult> Reports =
            new ConditionalWeakTable<Exception, ProjectValidationResult>();

        /// <summary>从一致性检查异常取得完整诊断，不依赖错误消息解析。</summary>
        /// <param name="exception">捕获的异常。</param>
        /// <param name="validation">成功时返回独立报告，否则为空。</param>
        /// <returns>存在本服务的诊断时为 true。</returns>
        public static bool TryGetValidation(Exception exception, out ProjectValidationResult validation)
        {
            validation = null;
            return exception != null && Reports.TryGetValue(exception, out validation);
        }

        /// <summary>读取完整普通离线文档候选，任一错误均不交付部分数据。</summary>
        /// <param name="source">调用方拥有的稳定、位于起点的可读可定位输入。</param>
        /// <param name="limits">资源容量策略。</param>
        /// <param name="maxArchiveBytes">物理归档容量限制。</param>
        /// <returns>完整离线文档候选，由调用方释放。</returns>
        public static ProjectPackageDocumentCandidate Read(Stream source, ProjectResourceLimits limits = null,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            FireflyProject document = null;
            ProjectValidationResult validation = null;
            ProjectPackageContentCandidate content = null;
            try
            {
                // 1、共享同一归档读取入口；先审查完整元数据，再读取不透明原始资源。
                content = ProjectPackageContentReader.ReadCore(source, limits, maxArchiveBytes, metadata =>
                {
                    var description = metadata.Description;
                    validation = ProjectValidator.InspectCandidate(description.Info, metadata.Objects,
                        metadata.Resources.Manifest, description.Workspace, description.Workpiece);

                    // 2、错误阻止读取及发布；警告和提示完整保留，不自动修订用户原稿。
                    if (validation.HasErrors)
                    {
                        var exception = new InvalidDataException("离线文档引用一致性检查失败，错误数量：" +
                            validation.ErrorCount);
                        Reports.Add(exception, validation);
                        throw exception;
                    }

                    // 3、复用已有不可变描述聚合，不创建新身份或运行时数据。
                    document = new FireflyProject(description.Info, metadata.Objects,
                        metadata.Resources.Manifest, description.Workspace, description.Workpiece);
                });

                // 4、全部原始内容核验及归档关闭成功后才交付独立候选。
                return new ProjectPackageDocumentCandidate(document, validation, content);
            }
            catch
            {
                // 5、交付失败时释放已取得的内容；源流和现有文档均由调用方管理。
                content?.Dispose();
                throw;
            }
        }
    }
}
