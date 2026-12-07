using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace FireflyLite.Model.Project
{
    /// <summary>普通离线资源处理的失败阶段，与外部文件或设备无关。</summary>
    public enum ProjectResourceFailureStage
    {
        /// <summary>捕获正式清单摘要。</summary>
        Capture = 1,
        /// <summary>清单和目录声明匹配。</summary>
        Directory = 2,
        /// <summary>写入前核对源仓库。</summary>
        WritePreflight = 3,
        /// <summary>创建临时目标条目。</summary>
        CreateEntry = 4,
        /// <summary>写入临时条目。</summary>
        WriteEntry = 5,
        /// <summary>打开准确来源条目。</summary>
        OpenEntry = 6,
        /// <summary>读取并验证条目字节。</summary>
        ReadEntry = 7,
        /// <summary>登记到独立候选仓库。</summary>
        Register = 8,
        /// <summary>关闭已完成传输的条目流。</summary>
        CloseEntry = 9
    }

    /// <summary>稳定的离线资源错误分类，不依赖错误消息语言。</summary>
    public enum ProjectResourceFailureCode
    {
        /// <summary>现有仓库返回非成功状态，具体原因见 StoreStatus。</summary>
        StoreRejected = 1,
        /// <summary>容器没有准确的正式条目。</summary>
        MissingEntry = 2,
        /// <summary>容器存在未登记的额外条目。</summary>
        UnexpectedEntry = 3,
        /// <summary>条目声明长度不一致。</summary>
        DirectoryLengthMismatch = 4,
        /// <summary>条目流不存在、能力或位置不符合契约。</summary>
        InvalidStream = 5,
        /// <summary>底层流数据或解压内容无效。</summary>
        InvalidData = 6,
        /// <summary>底层 I/O 失败。</summary>
        IoFailure = 7,
        /// <summary>来源或目标访问被拒绝。</summary>
        AccessDenied = 8
    }

    /// <summary>
    /// 不可变资源错误诊断。附着于现有 InvalidDataException，
    /// 保留调用方兼容性，不依赖异常消息解析或外部路径。
    /// </summary>
    public sealed class ProjectResourceFailure
    {
        /// <summary>按异常实例关联进程内诊断，不要求领域对象支持框架异常序列化。</summary>
        private static readonly ConditionalWeakTable<Exception, ProjectResourceFailure> Diagnostics =
            new ConditionalWeakTable<Exception, ProjectResourceFailure>();

        /// <summary>按主异常实例保留首次附加关闭异常；不延长主异常的生命周期。</summary>
        private static readonly ConditionalWeakTable<Exception, Exception> CloseFailures =
            new ConditionalWeakTable<Exception, Exception>();

        /// <summary>准确资源联合键。</summary>
        public ProjectResourceKey Key { get; }
        /// <summary>从准确资源身份派生的逻辑条目名称。</summary>
        public string EntryName => ProjectPackageLayout.GetResourcePath(Key);
        /// <summary>发生失败的处理阶段。</summary>
        public ProjectResourceFailureStage Stage { get; }
        /// <summary>稳定的错误分类。</summary>
        public ProjectResourceFailureCode Code { get; }
        /// <summary>仓库或内容核验状态；非此类异常时为空。</summary>
        public ProjectResourceStoreStatus? StoreStatus { get; }

        /// <summary>创建独立诊断快照。</summary>
        /// <param name="key">准确联合键。</param>
        /// <param name="stage">处理阶段。</param>
        /// <param name="code">错误类别。</param>
        /// <param name="status">可选仓库状态。</param>
        private ProjectResourceFailure(ProjectResourceKey key, ProjectResourceFailureStage stage,
            ProjectResourceFailureCode code, ProjectResourceStoreStatus? status)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Stage = stage;
            Code = code;
            StoreStatus = status;
        }

        /// <summary>尝试从离线资源异常取得结构化诊断，不解析 Message。</summary>
        /// <param name="exception">调用方捕获的异常。</param>
        /// <param name="failure">成功时返回诊断，否则为空。</param>
        /// <returns>异常包含本服务的诊断时返回 true。</returns>
        public static bool TryGet(Exception exception, out ProjectResourceFailure failure)
        {
            // .NET Framework 的 Exception.Data 限制非序列化对象。
            // 诊断只服务于当前进程，不写入异常序列化数据或文档文件。
            failure = null;
            return exception != null && Diagnostics.TryGetValue(exception, out failure);
        }

        /// <summary>创建保持原异常类型兼容的结构化资源错误。</summary>
        /// <param name="key">准确资源键。</param>
        /// <param name="stage">失败阶段。</param>
        /// <param name="code">错误类别。</param>
        /// <param name="status">可选仓库失败状态。</param>
        /// <param name="inner">可选底层异常，供诊断保留。</param>
        /// <returns>带结构化诊断的 InvalidDataException。</returns>
        internal static InvalidDataException Create(ProjectResourceKey key, ProjectResourceFailureStage stage,
            ProjectResourceFailureCode code, ProjectResourceStoreStatus? status = null, Exception inner = null)
        {
            var failure = new ProjectResourceFailure(key, stage, code, status);
            // 错误信息只包含规范名称和稳定分类；原始底层信息保留在 InnerException。
            var exception = new InvalidDataException("离线资源处理失败：" + failure.EntryName +
                " / " + stage + " / " + code + (status.HasValue ? " / " + status.Value : string.Empty), inner);
            Diagnostics.Add(exception, failure);
            return exception;
        }

        /// <summary>取得主异常关联的附加关闭异常；主异常及其原始诊断保持不变。</summary>
        /// <param name="exception">主异常实例。</param>
        /// <param name="closeFailure">成功时为附加关闭异常，否则为空。</param>
        /// <returns>存在附加关闭失败时返回 true。</returns>
        public static bool TryGetCloseFailure(Exception exception, out Exception closeFailure)
        {
            closeFailure = null;
            return exception != null && CloseFailures.TryGetValue(exception, out closeFailure);
        }

        /// <summary>记录关闭时发生的附加失败，不覆盖主异常。</summary>
        /// <param name="primary">已经发生的主异常。</param>
        /// <param name="closeFailure">关闭时发生的异常。</param>
        internal static void RecordCloseFailure(Exception primary, Exception closeFailure)
        {
            // 正常每次传输仅有一次关闭。若调用方复用同一个异常实例，保留首次附加失败。
            CloseFailures.GetValue(primary, key => closeFailure);
        }

        /// <summary>将预期的条目流异常映射为稳定分类，不吞掉编程错误。</summary>
        /// <param name="exception">捕获的底层异常。</param>
        /// <param name="code">可识别时返回分类。</param>
        /// <returns>属于受支持的流或访问异常时返回 true。</returns>
        internal static bool TryClassify(Exception exception, out ProjectResourceFailureCode code)
        {
            if (exception is InvalidDataException) code = ProjectResourceFailureCode.InvalidData;
            else if (exception is FileNotFoundException || exception is DirectoryNotFoundException)
                code = ProjectResourceFailureCode.MissingEntry;
            else if (exception is UnauthorizedAccessException) code = ProjectResourceFailureCode.AccessDenied;
            else if (exception is ObjectDisposedException || exception is NotSupportedException)
                code = ProjectResourceFailureCode.InvalidStream;
            else if (exception is IOException) code = ProjectResourceFailureCode.IoFailure;
            else { code = default(ProjectResourceFailureCode); return false; }
            return true;
        }
    }
}
