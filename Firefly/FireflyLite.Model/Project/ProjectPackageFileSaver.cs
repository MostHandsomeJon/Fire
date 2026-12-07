using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace FireflyLite.Model.Project
{
    /// <summary>普通离线文档的显式文件提交方式。</summary>
    public enum ProjectPackageFileSaveMode
    {
        /// <summary>仅新建，不允许覆盖已存在的文件。</summary>
        CreateNew = 1,
        /// <summary>仅替换已存在的文件，不隐式转为新建。</summary>
        ReplaceExisting = 2
    }

    /// <summary>普通离线文件保存的实际失败阶段。</summary>
    public enum ProjectPackageFileSaveStage
    {
        /// <summary>目标路径及初始状态检查。</summary>
        ValidateTarget = 1,
        /// <summary>取得独占临时文件。</summary>
        CreateTemporary = 2,
        /// <summary>写入并回读验证临时归档。</summary>
        WriteArchive = 3,
        /// <summary>刷新临时文件。</summary>
        FlushTemporary = 4,
        /// <summary>关闭临时文件。</summary>
        CloseTemporary = 5,
        /// <summary>提交前再次检查目标。</summary>
        ValidateCommitTarget = 6,
        /// <summary>系统移动或替换提交。</summary>
        Commit = 7,
        /// <summary>计算待提交归档的完整物理字节摘要。</summary>
        CaptureFingerprint = 8
    }

    /// <summary>磁盘目标内容已经变化，禁止用旧会话数据静默覆盖。</summary>
    public sealed class ProjectFileConflictException : IOException
    {
        /// <summary>发生内容冲突的目标完整路径。</summary>
        public string FilePath { get; }

        /// <summary>创建明确的文件内容冲突诊断。</summary>
        /// <param name="path">发生冲突的目标路径。</param>
        internal ProjectFileConflictException(string path)
            : base("工程文件内容已发生变化，请重新打开或另存为。")
        {
            FilePath = path;
        }
    }

    /// <summary>不可变进程内保存诊断，不替换原异常或单资源诊断。</summary>
    public sealed class ProjectPackageFileSaveFailure
    {
        /// <summary>实际失败阶段。</summary>
        public ProjectPackageFileSaveStage Stage { get; }
        /// <summary>明确保存方式。</summary>
        public ProjectPackageFileSaveMode Mode { get; }
        /// <summary>已取得所有权的临时路径；不表示该文件当前仍存在。</summary>
        public string TemporaryPath { get; }
        /// <summary>是否已进入系统提交调用；此时失败后的目标状态必须由调用方核实。</summary>
        public bool CommitStateUncertain => Stage == ProjectPackageFileSaveStage.Commit;

        /// <summary>创建失败诊断快照。</summary>
        /// <param name="stage">实际阶段。</param>
        /// <param name="mode">保存方式。</param>
        /// <param name="temporaryPath">已取得所有权的临时路径或空值。</param>
        internal ProjectPackageFileSaveFailure(ProjectPackageFileSaveStage stage,
            ProjectPackageFileSaveMode mode, string temporaryPath)
        {
            Stage = stage;
            Mode = mode;
            TemporaryPath = temporaryPath;
        }
    }

    /// <summary>
    /// 普通离线归档磁盘保存服务。仅处理用户指定的文件和同目录临时文件，
    /// 不解析原始资料、不执行文档内容，不管理设备或应用会话。
    /// </summary>
    public static class ProjectPackageFileSaver
    {
        /// <summary>按实际异常实例关联保存阶段，不使用 Exception.Data。</summary>
        private static readonly ConditionalWeakTable<Exception, ProjectPackageFileSaveFailure> Failures =
            new ConditionalWeakTable<Exception, ProjectPackageFileSaveFailure>();

        /// <summary>按主异常实例保留临时文件流关闭失败，与归档内部关闭诊断分开。</summary>
        private static readonly ConditionalWeakTable<Exception, Exception> TemporaryCloseFailures =
            new ConditionalWeakTable<Exception, Exception>();

        /// <summary>取得保存阶段诊断，保留原异常类型及堆栈。</summary>
        /// <param name="exception">实际异常。</param>
        /// <param name="failure">存在时返回诊断。</param>
        /// <returns>存在诊断时为 true。</returns>
        public static bool TryGetFailure(Exception exception, out ProjectPackageFileSaveFailure failure)
        {
            failure = null;
            return exception != null && Failures.TryGetValue(exception, out failure);
        }

        /// <summary>取得临时文件流的附加关闭异常，不与资源条目关闭异常混用。</summary>
        /// <param name="exception">实际保存主异常。</param>
        /// <param name="closeFailure">存在时返回附加异常。</param>
        /// <returns>存在关闭失败时为 true。</returns>
        public static bool TryGetTemporaryCloseFailure(Exception exception, out Exception closeFailure)
        {
            closeFailure = null;
            return exception != null && TemporaryCloseFailures.TryGetValue(exception, out closeFailure);
        }

        /// <summary>按主异常实例保留临时文件清理失败，不覆盖原始诊断。</summary>
        private static readonly ConditionalWeakTable<Exception, Exception> CleanupFailures =
            new ConditionalWeakTable<Exception, Exception>();

        /// <summary>取得失败保存所关联的临时文件清理异常。</summary>
        /// <param name="exception">实际保存主异常。</param>
        /// <param name="cleanupFailure">存在附加异常时返回该异常，否则为空。</param>
        /// <returns>存在清理失败时返回 true。</returns>
        public static bool TryGetCleanupFailure(Exception exception, out Exception cleanupFailure)
        {
            cleanupFailure = null;
            return exception != null && CleanupFailures.TryGetValue(exception, out cleanupFailure);
        }

        /// <summary>
        /// 将已经冻结的普通离线文档保存计划提交至指定路径。
        /// 调用方须确保目标目录可信、独占保存操作，且已取得覆盖授权；
        /// 不提供跨进程并发版本检查或断电持久性保证。
        /// </summary>
        /// <param name="path">明确的目标文档路径。</param>
        /// <param name="plan">已完成完整性预检的保存计划。</param>
        /// <param name="store">源原始字节仓库，由调用方管理。</param>
        /// <param name="mode">显式新建或替换方式。</param>
        /// <param name="maxArchiveBytes">成品归档物理大小上限。</param>
        /// <returns>提交成功的独立归档目录声明。</returns>
        public static ProjectPackageDirectory Save(string path, ProjectPackageSavePlan plan,
            ProjectResourceStore store, ProjectPackageFileSaveMode mode,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            // 保持既有调用契约；独立文件服务不要求会话指纹。
            return SaveCore(path, plan, store, mode, maxArchiveBytes, null, false, out var ignored);
        }

        /// <summary>会话保存入口，校验旧文件指纹并返回本次真正提交的归档指纹。</summary>
        /// <param name="path">目标路径。</param>
        /// <param name="plan">冻结保存计划。</param>
        /// <param name="store">源资源仓库。</param>
        /// <param name="mode">明确新建或替换方式。</param>
        /// <param name="expected">替换时必须提供已确认的目标指纹，新建时为空。</param>
        /// <param name="fingerprint">成功时返回待提交归档的完整物理字节摘要。</param>
        /// <param name="maxArchiveBytes">物理归档容量限制。</param>
        /// <returns>实际提交的归档目录。</returns>
        internal static ProjectPackageDirectory SaveChecked(string path, ProjectPackageSavePlan plan,
            ProjectResourceStore store, ProjectPackageFileSaveMode mode, ProjectResourceDigest expected,
            out ProjectResourceDigest fingerprint,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            if ((mode == ProjectPackageFileSaveMode.ReplaceExisting) != (expected != null))
                throw new ArgumentException("会话替换必须提供目标文件指纹。", nameof(expected));
            return SaveCore(path, plan, store, mode, maxArchiveBytes, expected, true, out fingerprint);
        }

        /// <summary>统一保存事务，保持旧入口和会话入口的异常及清理契约。</summary>
        /// <param name="path">目标路径。</param>
        /// <param name="plan">冻结保存计划。</param>
        /// <param name="store">源资源仓库。</param>
        /// <param name="mode">明确提交方式。</param>
        /// <param name="maxArchiveBytes">物理容量限制。</param>
        /// <param name="expected">可选目标指纹。</param>
        /// <param name="captureFingerprint">是否计算本次归档指纹。</param>
        /// <param name="fingerprint">成功提交的归档指纹。</param>
        /// <returns>实际提交的归档目录。</returns>
        private static ProjectPackageDirectory SaveCore(string path, ProjectPackageSavePlan plan,
            ProjectResourceStore store, ProjectPackageFileSaveMode mode, long maxArchiveBytes,
            ProjectResourceDigest expected, bool captureFingerprint, out ProjectResourceDigest fingerprint)
        {
            fingerprint = null;
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("目标文档路径不能为空。", nameof(path));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (mode != ProjectPackageFileSaveMode.CreateNew && mode != ProjectPackageFileSaveMode.ReplaceExisting)
                throw new ArgumentOutOfRangeException(nameof(mode));
            if (maxArchiveBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxArchiveBytes));

            var stage = ProjectPackageFileSaveStage.ValidateTarget;
            string temporary = null;
            bool ownsTemporary = false;
            Exception primary = null;
            try
            {
                // 1、解析明确目标；不创建父目录、不隐式改变扩展名或保存方式。
                var target = Path.GetFullPath(path);
                if (!string.Equals(Path.GetExtension(target), ProjectPackageLayout.Extension, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("目标必须使用离线文档扩展名。", nameof(path));
                var directory = Path.GetDirectoryName(target);
                if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                    throw new DirectoryNotFoundException("目标文档目录不存在。");
                ValidateTarget(target, mode);
                CheckExpectedTarget(target, expected);

                // 2、独占创建同目录临时文件，仅在创建成功后取得清理责任。
                stage = ProjectPackageFileSaveStage.CreateTemporary;
                temporary = Path.Combine(directory, ".firefly-save-" + Guid.NewGuid().ToString("N") + ".tmp");
                var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite,
                    FileShare.None, 64 * 1024, FileOptions.None);
                ownsTemporary = true;
                ProjectPackageDirectory written = null;
                ProjectResourceDigest writtenFingerprint = null;

                // 3、写入、回读及刷新失败时必须保留主异常，再单独尝试关闭。
                RunWithClose(() =>
                {
                    stage = ProjectPackageFileSaveStage.WriteArchive;
                    written = ProjectPackageZipWriter.Write(stream, plan, store, maxArchiveBytes);
                    stage = ProjectPackageFileSaveStage.FlushTemporary;
                    stream.Flush(true);
                    // 在独占临时流关闭前计算指纹，不依赖提交后重新读取目标路径。
                    if (captureFingerprint)
                    {
                        stage = ProjectPackageFileSaveStage.CaptureFingerprint;
                        writtenFingerprint = ComputeFingerprint(stream);
                    }
                }, stream.Dispose, () => stage = ProjectPackageFileSaveStage.CloseTemporary);

                // 4、关闭成功才进入提交前检查，禁止新建/覆盖模式相互降级。
                stage = ProjectPackageFileSaveStage.ValidateCommitTarget;
                ValidateTarget(target, mode);
                // 再次检查已确认内容，缩小外部修改窗口；不承诺跨进程原子比较替换。
                CheckExpectedTarget(target, expected);
                stage = ProjectPackageFileSaveStage.Commit;
                if (mode == ProjectPackageFileSaveMode.CreateNew)
                    File.Move(temporary, target);
                else
                    File.Replace(temporary, target, null);

                // 5、系统提交成功后转移临时文件所有权，不再尝试删除该路径。
                ownsTemporary = false;
                fingerprint = writtenFingerprint;
                return written;
            }
            catch (Exception ex)
            {
                primary = ex;
                // 保留已有异常实例、资源诊断及堆栈。参数错误不伪装成 I/O 失败。
                if (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                    ex is NotSupportedException || ex is System.Security.SecurityException)
                    Failures.GetValue(ex, key => new ProjectPackageFileSaveFailure(stage, mode, ownsTemporary ? temporary : null));
                throw;
            }
            finally
            {
                // 6、只清理本次取得所有权且尚未提交的临时文件。
                // 不扫描目录、不清理历史残留、不尝试自动恢复目标文件。
                if (ownsTemporary) CleanupTemporary(temporary, primary, File.Delete);
            }
        }

        /// <summary>执行临时流操作及一次关闭，主失败不被关闭异常替换。</summary>
        /// <param name="work">写入和刷新操作。</param>
        /// <param name="close">关闭操作。</param>
        /// <param name="markClosing">仅无主失败时记录关闭阶段。</param>
        private static void RunWithClose(Action work, Action close, Action markClosing)
        {
            Exception primary = null;
            try { work(); }
            catch (Exception ex)
            {
                primary = ex;
                throw;
            }
            finally
            {
                // 已存在主异常时不改变其阶段；否则关闭失败应归类为关闭阶段。
                if (primary == null) markClosing();
                try { close(); }
                catch (Exception ex)
                {
                    if (primary == null) throw;
                    TemporaryCloseFailures.GetValue(primary, key => ex);
                }
            }
        }

        /// <summary>尝试删除本次拥有的临时文件，保留主失败及附加清理失败。</summary>
        /// <param name="temporary">当前事务拥有的临时路径。</param>
        /// <param name="primary">已存在的主异常或空值。</param>
        /// <param name="delete">删除操作，仅由内部调用提供。</param>
        private static void CleanupTemporary(string temporary, Exception primary, Action<string> delete)
        {
            try { delete(temporary); }
            catch (Exception ex)
            {
                // 清理失败不能掩盖已经发生的保存失败，且不自动重试或扩大清理范围。
                if (primary == null) throw;
                CleanupFailures.GetValue(primary, key => ex);
            }
        }

        /// <summary>对稳定的完整归档流计算物理长度和 SHA-256，不分配整份文件数组。</summary>
        /// <param name="stream">调用方持有的可读可定位归档流。</param>
        /// <returns>完整物理字节指纹。</returns>
        internal static ProjectResourceDigest ComputeFingerprint(Stream stream)
        {
            // 使用同一已打开流，避免通过另一个路径句柄取得不同文件的摘要。
            stream.Position = 0;
            using (var algorithm = SHA256.Create())
            {
                var length = stream.Length;
                var hash = algorithm.ComputeHash(stream);
                if (stream.Length != length || stream.Position != length)
                    throw new IOException("计算工程归档摘要期间文件长度发生变化。");
                return new ProjectResourceDigest(length, BitConverter.ToString(hash).Replace("-", string.Empty));
            }
        }

        /// <summary>检查磁盘目标是否仍为宿主明确确认的原始内容。</summary>
        /// <param name="target">完整目标路径。</param>
        /// <param name="expected">期望指纹；无指纹时保留旧入口行为。</param>
        private static void CheckExpectedTarget(string target, ProjectResourceDigest expected)
        {
            if (expected == null) return;
            using (var input = File.OpenRead(target))
            {
                // 先检查长度，避免对异常扩大的文件进行无界摘要计算。
                if (input.Length != expected.ByteLength ||
                    !expected.HasSameContent(ComputeFingerprint(input)))
                    throw new ProjectFileConflictException(target);
            }
        }

        /// <summary>检查目标基本存在状态及非普通文件属性，不修改目标。</summary>
        /// <param name="target">完整目标路径。</param>
        /// <param name="mode">明确提交模式。</param>
        private static void ValidateTarget(string target, ProjectPackageFileSaveMode mode)
        {
            // 1、存在目录、重解析点等目标不适合普通文件保存。
            FileAttributes attributes;
            try { attributes = File.GetAttributes(target); }
            catch (FileNotFoundException)
            {
                if (mode == ProjectPackageFileSaveMode.ReplaceExisting) throw;
                return;
            }
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new IOException("目标不是受支持的普通文件。");

            // 2、新建不允许覆盖；替换只对已有普通文件执行。
            if (mode == ProjectPackageFileSaveMode.CreateNew)
                throw new IOException("目标文档已经存在，不能以新建方式保存。");
        }
    }
}
