using System;
using System.IO;
using System.Runtime.CompilerServices;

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

    /// <summary>
    /// 普通离线归档磁盘保存服务。仅处理用户指定的文件和同目录临时文件，
    /// 不解析原始资料、不执行文档内容，不管理设备或应用会话。
    /// </summary>
    public static class ProjectPackageFileSaver
    {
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
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("目标文档路径不能为空。", nameof(path));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (mode != ProjectPackageFileSaveMode.CreateNew && mode != ProjectPackageFileSaveMode.ReplaceExisting)
                throw new ArgumentOutOfRangeException(nameof(mode));
            if (maxArchiveBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxArchiveBytes));

            // 1、解析明确的目标路径。不创建父目录、不隐式改变扩展名或保存方式。
            var target = Path.GetFullPath(path);
            if (!string.Equals(Path.GetExtension(target), ProjectPackageLayout.Extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("目标必须使用离线文档扩展名。", nameof(path));
            var directory = Path.GetDirectoryName(target);
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                throw new DirectoryNotFoundException("目标文档目录不存在。");
            ValidateTarget(target, mode);

            // 2、临时文件位于同一目录，使用唯一名称及 CreateNew，不能覆盖任何已有文件。
            // 只在成功取得文件所有权后执行清理，避免误删其他调用者的文件。
            var temporary = Path.Combine(directory, ".firefly-save-" + Guid.NewGuid().ToString("N") + ".tmp");
            bool ownsTemporary = false;
            Exception primary = null;
            try
            {
                ProjectPackageDirectory written;
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite,
                    FileShare.None, 64 * 1024, FileOptions.None))
                {
                    ownsTemporary = true;
                    // 3、既有写入服务执行完整归档写入、关闭及逐项回读核验。
                    written = ProjectPackageZipWriter.Write(stream, plan, store, maxArchiveBytes);
                    // 4、在关闭临时文件前请求刷新到底层存储。此操作不保证目录项断电持久性。
                    stream.Flush(true);
                }

                // 5、提交前再次检查目标基本状态，禁止把新建/替换模式相互降级。
                // 最终冲突由操作系统的 Move/Replace 决定；检查与提交不是并发版本锁。
                ValidateTarget(target, mode);
                if (mode == ProjectPackageFileSaveMode.CreateNew)
                    File.Move(temporary, target);
                else
                    File.Replace(temporary, target, null);

                // 6、只有系统提交成功才返回。不删除旧文件后再移动，也不复制覆盖作为回退。
                ownsTemporary = false;
                return written;
            }
            catch (Exception ex)
            {
                primary = ex;
                throw;
            }
            finally
            {
                // 7、仅清理由本次创建且未成功提交的临时文件。
                // 清理失败保留主异常及附加诊断；不枚举或清理其他临时文件。
                if (ownsTemporary)
                {
                    try { File.Delete(temporary); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                    {
                        if (primary == null) throw;
                        CleanupFailures.GetValue(primary, key => ex);
                    }
                }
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
