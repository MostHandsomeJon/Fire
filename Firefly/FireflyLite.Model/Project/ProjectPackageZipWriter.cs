using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 普通离线 ZIP 写入。只保存已经冻结的描述与不透明原始字节，
    /// 不解析原始资料、不访问外部路径、不执行文档内容。
    /// </summary>
    public static class ProjectPackageZipWriter
    {
        /// <summary>固定元数据写入顺序；格式识别条目始终位于首位。</summary>
        private static readonly string[] MetadataNames =
        {
            ProjectPackageLayout.FormatEntry,
            ProjectPackageLayout.ProjectEntry,
            ProjectPackageLayout.ObjectsEntry,
            ProjectPackageLayout.ResourcesEntry
        };

        /// <summary>固定 ZIP 条目时间，不引入用户工程版本或运行时信息。</summary>
        private static readonly DateTimeOffset EntryTime =
            new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>
        /// 写入不含正式原始资源的完整普通离线 ZIP。
        /// 目标必须为调用方独占的空白临时流；失败后由调用方丢弃，不保证流回滚。
        /// </summary>
        /// <param name="destination">位于起点的空白可读可写可定位临时流，不由本方法关闭。</param>
        /// <param name="plan">已完成预检的不可变保存计划。</param>
        /// <param name="maxArchiveBytes">成品归档物理大小上限。</param>
        /// <returns>关闭归档后经现有读取端检查的实际目录声明。</returns>
        public static ProjectPackageDirectory WriteMetadataOnly(Stream destination, ProjectPackageSavePlan plan,
            long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (maxArchiveBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxArchiveBytes));

            // 1、含正式资源的计划必须走完整归档写入入口；禁止只写元数据形成残缺包。
            if (plan.Resources.Entries.Count != 0 || plan.Directory.ResourceCount != 0)
                throw new InvalidDataException("此入口仅允许无正式原始资源的离线文档。");
            ValidateDestination(destination);

            // 2、直接使用冻结的元数据字节，不重新编码、不修改原计划。
            // 使用框架创建普通单卷 ZIP，保留调用方对临时流的所有权。
            using (var archive = new ZipArchive(destination, ZipArchiveMode.Create, true, Encoding.UTF8))
                WriteMetadata(archive, plan);

            // 3、归档关闭后才有完整中央目录。复用读取端验证物理大小和实际目录。
            // 不承诺失败时回滚；宿主必须丢弃失败的临时归档。
            return InspectWrittenDirectory(destination, plan, maxArchiveBytes);
        }

        /// <summary>
        /// 将普通离线文档的冻结元数据及正式原始字节写入独占临时归档。
        /// 成功前核对实际解压字节；失败时宿主必须丢弃整个目标流。
        /// </summary>
        /// <param name="destination">空白、可读写可定位的独占临时流，由调用方释放。</param>
        /// <param name="plan">已通过预检的不可变保存计划。</param>
        /// <param name="store">原始不透明字节仓库，由调用方管理。</param>
        /// <param name="maxArchiveBytes">成品归档物理大小上限。</param>
        /// <returns>实际验证通过的独立目录，成功时目标游标回到起点。</returns>
        public static ProjectPackageDirectory Write(Stream destination, ProjectPackageSavePlan plan,
            ProjectResourceStore store, long maxArchiveBytes = ProjectPackageZipDirectory.DefaultMaxArchiveBytes)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (maxArchiveBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxArchiveBytes));
            ValidateDestination(destination);

            // 1、重新核对来源和冻结声明。在创建 ZIP 前拒绝缺失、错误版本或摘要冲突。
            // 保存计划不锁定源仓库生命周期，后续传输服务仍独立执行全量源预检。
            var resources = new ProjectPackageResources(plan.Resources.Entries, store.Limits);
            resources.ValidateDirectory(plan.Directory);
            foreach (var resource in resources.Entries)
            {
                var status = store.VerifyContent(resource.Descriptor, resource.Digest);
                if (status != ProjectResourceStoreStatus.Ready)
                    throw ProjectResourceFailure.Create(resource.Descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                        ProjectResourceFailureCode.StoreRejected, status);
            }

            // 2、复用同一归档和既有条目传输服务，按规范名称保存正式原始字节。
            // 不扫描文件系统，不写入清单外的资源，不重新解释或转换原始资料。
            ZipArchive archive = null;
            Exception primary = null;
            try
            {
                archive = new ZipArchive(destination, ZipArchiveMode.Create, true, Encoding.UTF8);
                WriteMetadata(archive, plan);
                ProjectPackageResourceContent.WriteEntries(resources, store, name =>
                {
                    var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
                    entry.LastWriteTime = EntryTime;
                    return entry.Open();
                });
            }
            catch (Exception ex)
            {
                // 3、在关闭归档前保留主异常，避免二次关闭失败替代原始资源诊断。
                primary = ex;
                throw;
            }
            finally
            {
                if (archive != null)
                {
                    try { archive.Dispose(); }
                    catch (Exception ex)
                    {
                        if (primary == null) throw;
                        ProjectResourceFailure.RecordCloseFailure(primary, ex);
                    }
                }
            }

            // 4、成品回读验证成功才返回；不是磁盘事务提交，也不承担失败流回滚。
            var directory = InspectWrittenDirectory(destination, plan, maxArchiveBytes);
            VerifyWrittenContent(destination, plan, maxArchiveBytes);
            return directory;
        }

        /// <summary>逐项回读冻结元数据和原始资源，不构建第二份完整字节仓库。</summary>
        /// <param name="destination">已关闭创建归档的稳定临时流。</param>
        /// <param name="plan">本次冻结计划。</param>
        /// <param name="maxArchiveBytes">物理归档上限。</param>
        private static void VerifyWrittenContent(Stream destination, ProjectPackageSavePlan plan, long maxArchiveBytes)
        {
            destination.Position = 0;
            using (var archive = ProjectPackageZipDirectory.OpenValidated(destination, plan.Limits,
                maxArchiveBytes, out var directory))
            {
                // 1、逐项核对元数据的真实解压字节，避免同长度错误内容通过目录检查。
                foreach (var name in MetadataNames)
                {
                    var bytes = ProjectPackageMetadataReader.ReadEntry(archive, directory, name);
                    if (!bytes.SequenceEqual(plan.GetMetadataBytes(name)))
                        throw new InvalidDataException("写入后的冻结元数据内容不一致：" + name);
                }

                // 2、增量核验准确资源条目。每次只打开一个条目，不保留第二份完整内容。
                plan.Resources.ValidateDirectory(directory);
                foreach (var resource in plan.Resources.Entries)
                {
                    using (var input = archive.GetEntry(resource.EntryName).Open())
                    {
                        var status = ProjectResourceStreamIntegrity.Verify(input, resource.Digest, plan.Limits.MaxResourceBytes);
                        if (status != ProjectResourceStoreStatus.Ready)
                            throw ProjectResourceFailure.Create(resource.Descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                                ProjectResourceFailureCode.StoreRejected, status);
                    }
                }
            }
            // 3、成功关闭回读归档后复位；目标流仍由宿主管理。
            destination.Position = 0;
        }

        /// <summary>验证目标流契约，不截断、不覆盖、不移动既有内容。</summary>
        /// <param name="destination">调用方提供的临时目标。</param>
        internal static void ValidateDestination(Stream destination)
        {
            // 可读能力用于写后目录核验，可定位能力避免隐式缓冲及位置歧义。
            if (!destination.CanRead || !destination.CanWrite || !destination.CanSeek ||
                destination.Position != 0 || destination.Length != 0)
                throw new InvalidDataException("离线归档目标必须为位于起点的空白可读写可定位流。");
        }

        /// <summary>向内部新建归档按固定顺序写入四项元数据。</summary>
        /// <param name="archive">内部独占的新建 ZIP 归档。</param>
        /// <param name="plan">已预检的冻结计划。</param>
        internal static void WriteMetadata(ZipArchive archive, ProjectPackageSavePlan plan)
        {
            // 1、仅遍历固定名称，不接受用户输入的名称，也不枚举外部文件。
            foreach (var name in MetadataNames)
            {
                var bytes = plan.GetMetadataBytes(name);
                var declaration = plan.Directory.Entries.Single(item => item.Name == name);
                if (bytes.LongLength != declaration.ByteLength ||
                    bytes.Length == 0 || bytes.Length > ProjectPackageLayout.GetMetadataLimit(name))
                    throw new InvalidDataException("冻结元数据与计划目录不一致：" + name);

                // 2、使用既有字节副本，不重新格式化 JSON，不写入额外条目。
                var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
                entry.LastWriteTime = EntryTime;
                using (var output = entry.Open())
                    output.Write(bytes, 0, bytes.Length);
            }
        }

        /// <summary>归档关闭后验证实际目录与保存计划完全一致。</summary>
        /// <param name="destination">已经完成 ZIP 关闭的临时流。</param>
        /// <param name="plan">完整保存计划。</param>
        /// <param name="maxArchiveBytes">归档物理大小上限。</param>
        /// <returns>实际目录声明快照；成功时目标游标回到起点。</returns>
        internal static ProjectPackageDirectory InspectWrittenDirectory(Stream destination,
            ProjectPackageSavePlan plan, long maxArchiveBytes)
        {
            // 1、物理上限用于成品验收，不是对写入过程的流量限制。
            destination.Position = 0;
            var actual = ProjectPackageZipDirectory.Inspect(destination, plan.Limits, maxArchiveBytes);
            if (actual.Entries.Count != plan.Directory.Entries.Count)
                throw new InvalidDataException("写入后的离线归档条目数量与计划不一致。");

            // 2、两份目录均按规范名称排序，逐项比较准确名称与声明解压长度。
            for (int i = 0; i < actual.Entries.Count; i++)
            {
                var written = actual.Entries[i];
                var expected = plan.Directory.Entries[i];
                if (!string.Equals(written.Name, expected.Name, StringComparison.Ordinal) ||
                    written.ByteLength != expected.ByteLength)
                    throw new InvalidDataException("写入后的离线归档目录与计划不一致。");
            }

            // 3、复用正式资源目录约束。此阶段只验收目录，不等同于全部字节回读验证。
            plan.Resources.ValidateDirectory(actual);
            destination.Position = 0;
            return actual;
        }
    }
}
