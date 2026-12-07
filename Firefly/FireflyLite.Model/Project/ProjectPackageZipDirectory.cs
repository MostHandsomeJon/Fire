using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 通用离线 ZIP 目录预检，只检查归档声明及逻辑名称。
    /// 不解压条目、不访问路径、不执行内容，也不证明实际数据完整。
    /// </summary>
    public static class ProjectPackageZipDirectory
    {
        /// <summary>默认物理归档上限，独立于资源的解压容量。</summary>
        public const long DefaultMaxArchiveBytes = 320L * 1024 * 1024;

        /// <summary>中央目录物理字节上限，限制框架解析目录时的输入规模。</summary>
        public const int MaxCentralDirectoryBytes = 2 * 1024 * 1024;

        /// <summary>普通 ZIP 无注释结束记录固定长度。</summary>
        private const int EndRecordBytes = 22;

        /// <summary>读取并验证独立离线归档目录，不读取任何条目内容。</summary>
        /// <param name="source">位于起点、可读且可定位的稳定归档流；调用期间不得并发修改。</param>
        /// <param name="limits">声明解压容量策略，默认沿用资源仓库约束。</param>
        /// <param name="maxArchiveBytes">物理归档字节上限。</param>
        /// <returns>不持有源流或 ZIP 对象的不可变目录声明快照。</returns>
        public static ProjectPackageDirectory Inspect(Stream source, ProjectResourceLimits limits = null,
            long maxArchiveBytes = DefaultMaxArchiveBytes)
        {
            // 公开目录检查不保留归档对象；源流仍属于调用方。
            using (OpenValidated(source, limits, maxArchiveBytes, out var directory))
                return directory;
        }

        /// <summary>打开同一个已预检归档供内部元数据读取，失败时释放归档但不关闭源流。</summary>
        /// <param name="source">稳定、位于起点的归档输入。</param>
        /// <param name="limits">解压声明容量。</param>
        /// <param name="maxArchiveBytes">物理归档容量。</param>
        /// <param name="directory">成功时返回独立目录快照。</param>
        /// <returns>只读归档，由内部调用方负责释放。</returns>
        internal static ZipArchive OpenValidated(Stream source, ProjectResourceLimits limits,
            long maxArchiveBytes, out ProjectPackageDirectory directory)
        {
            try { return OpenCore(source, limits, maxArchiveBytes, out directory); }
            catch (Exception ex)
            {
                // 全局目录失败保留原始异常，只补充阶段诊断。
                directory = null;
                ProjectPackageReadFailure.Record(ex, ProjectPackageReadStage.Directory);
                throw;
            }
        }

        /// <summary>执行已定义的物理归档及目录声明预检。</summary>
        /// <param name="source">调用方拥有的稳定输入流。</param>
        /// <param name="limits">资源容量策略。</param>
        /// <param name="maxArchiveBytes">物理归档容量限制。</param>
        /// <param name="directory">成功时返回独立目录声明。</param>
        /// <returns>内部调用方负责释放的只读归档。</returns>
        private static ZipArchive OpenCore(Stream source, ProjectResourceLimits limits,
            long maxArchiveBytes, out ProjectPackageDirectory directory)
        {
            directory = null;
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (maxArchiveBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxArchiveBytes));
            limits = limits ?? new ProjectResourceLimits();

            // 1、在框架创建归档对象前限制物理字节和流契约，避免为顺序流隐式复制整个归档。
            if (!source.CanRead || !source.CanSeek || source.Position != 0)
                throw new InvalidDataException("离线归档必须为位于起点的可定位只读输入。");
            long archiveLength = source.Length;
            if (archiveLength < EndRecordBytes || archiveLength > maxArchiveBytes)
                throw new InvalidDataException("离线归档物理长度无效或超限。");

            // 2、预检普通单卷 ZIP 的结束记录，拒绝 ZIP64、多卷、归档注释和尾部额外内容。
            // 不自行实现解压或完整 ZIP 解析；中央目录的实际读取仍由框架负责。
            int declaredCount = ReadEndRecord(source, archiveLength, limits, out var centralOffset);

            // 3、只读打开，始终保留调用方的源流所有权。
            // 流游标会移动；调用方后续重新读取时必须显式回到起点。
            source.Position = 0;
            var archive = new ZipArchive(source, ZipArchiveMode.Read, true, Encoding.UTF8);
            try
            {
                if (archive.Entries.Count != declaredCount)
                    throw new InvalidDataException("归档实际目录数量与结束记录不一致。");

                // 4、逐项取得框架解析的原始名称及声明长度，不读取或提取条目内容。
                // 压缩长度只作声明合理性检查，不证明偏移或实际数据完整。
                var entries = new List<ProjectPackageEntry>(declaredCount);
                long remainingCompressed = centralOffset;
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.FullName) || entry.Length <= 0 ||
                        entry.CompressedLength <= 0 || entry.CompressedLength > remainingCompressed)
                        throw new InvalidDataException("归档条目声明长度或名称无效。");
                    remainingCompressed -= entry.CompressedLength;
                    entries.Add(new ProjectPackageEntry(entry.FullName, entry.Length));
                }

                // 5、统一目录模型检查规范名称、重复项、必需条目及解压容量。
                // 只发布声明快照；实际 JSON、原始字节、摘要及跨模块引用留给后续读取阶段。
                if (source.Length != archiveLength)
                    throw new InvalidDataException("归档读取期间物理长度发生变化。");
                directory = new ProjectPackageDirectory(entries, limits);
                return archive;
            }
            catch
            {
                // 目录预检失败不交付归档实例；保持调用方源流所有权。
                archive.Dispose();
                throw;
            }
        }

        /// <summary>在读取中央目录前验证受限的普通 ZIP 结束记录。</summary>
        /// <param name="source">可定位归档流。</param>
        /// <param name="archiveLength">已验证物理长度。</param>
        /// <param name="limits">资源声明数量限制。</param>
        /// <param name="centralOffset">中央目录声明起点。</param>
        /// <returns>声明的目录条目数（含四个固定元数据条目）。</returns>
        private static int ReadEndRecord(Stream source, long archiveLength, ProjectResourceLimits limits,
            out long centralOffset)
        {
            // 1、当前存储契约不需要注释、分卷或 ZIP64；结束记录必须紧邻物理末尾。
            source.Position = archiveLength - EndRecordBytes;
            using (var reader = new BinaryReader(source, Encoding.UTF8, true))
            {
                if (reader.ReadUInt32() != 0x06054b50)
                    throw new InvalidDataException("离线归档缺少受支持的 ZIP 结束记录。");
                ushort disk = reader.ReadUInt16();
                ushort centralDisk = reader.ReadUInt16();
                ushort diskCount = reader.ReadUInt16();
                ushort totalCount = reader.ReadUInt16();
                uint centralBytes = reader.ReadUInt32();
                uint offset = reader.ReadUInt32();
                ushort commentBytes = reader.ReadUInt16();

                // 2、普通单卷目录数量及位置必须明确；拒绝 ZIP64 哨兵值及数量超限。
                if (disk != 0 || centralDisk != 0 || diskCount != totalCount ||
                    totalCount == ushort.MaxValue || centralBytes == uint.MaxValue ||
                    offset == uint.MaxValue || commentBytes != 0 ||
                    totalCount < 4 || totalCount > (long)limits.MaxVersions + 4)
                    throw new InvalidDataException("离线归档结束记录不符合当前单卷存储契约。");

                // 3、每个中央目录记录至少 46 字节，使用长整数避免偏移相加溢出。
                // 限制实际目录输入规模，并要求目录与结束记录连续。
                centralOffset = offset;
                if (offset == 0 || centralBytes < totalCount * 46L ||
                    centralBytes > MaxCentralDirectoryBytes ||
                    (long)offset + centralBytes != archiveLength - EndRecordBytes)
                    throw new InvalidDataException("离线归档中央目录声明无效或超限。");

                return totalCount;
            }
        }
    }
}
