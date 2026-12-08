using System;

namespace FireflyLite.Model.Project
{
    /// <summary>离线文件浏览类别，仅描述调用方声明，不是工程资源类别或视觉端口类型。</summary>
    public enum OfflineResourceFileKind
    {
        /// <summary>尚未声明文件类别。</summary>
        Unknown,
        /// <summary>普通图像资料。</summary>
        Image,
        /// <summary>深度图资料。</summary>
        Depth,
        /// <summary>高度图资料，不自动等同于深度图。</summary>
        Height,
        /// <summary>点云资料，不推断组织方式。</summary>
        PointCloud,
        /// <summary>网格资料，不等同于工程参考模型引用。</summary>
        Mesh
    }

    /// <summary>调用方提供的离线文件状态声明，不代表本模型已访问文件。</summary>
    public enum OfflineResourceFileStatus
    {
        /// <summary>尚无状态信息。</summary>
        Unknown,
        /// <summary>调用方报告文件缺失。</summary>
        ReportedMissing,
        /// <summary>调用方报告文件存在；不代表内容通过校验。</summary>
        ReportedPresent
    }

    /// <summary>
    /// 通用离线文件浏览元数据，不是实际载荷、工程资源联合键或资源仓库。
    /// 保留调用方原始声明，不读取文件、不解析路径、不推断格式及内容有效性。
    /// </summary>
    public sealed class OfflineResourceFileDescription
    {
        /// <summary>当前离线浏览范围内的文本资源标识。</summary>
        public string ResourceId { get; }

        /// <summary>声明的文件类别，未知时为 Unknown。</summary>
        public OfflineResourceFileKind Kind { get; }

        /// <summary>原始显示名称；不作为存储路径。</summary>
        public string DisplayName { get; }

        /// <summary>调用方声明的文件格式；未知时为空。</summary>
        public string DeclaredFormat { get; }

        /// <summary>调用方提供的来源说明；未知时为空。</summary>
        public string SourceLabel { get; }

        /// <summary>声明的文件大小（字节）；未知为空，零表示已声明零字节。</summary>
        public long? DeclaredByteLength { get; }

        /// <summary>调用方报告的存在状态；本对象不提供实际文件检查证据。</summary>
        public OfflineResourceFileStatus Status { get; }

        /// <summary>建立独立的只读文件描述，不自动补全缺失信息。</summary>
        /// <param name="resourceId">非空文本标识，保留大小写及原始空格。</param>
        /// <param name="kind">声明的浏览类别。</param>
        /// <param name="displayName">可选显示名称。</param>
        /// <param name="declaredFormat">可选文件格式声明。</param>
        /// <param name="sourceLabel">可选来源说明。</param>
        /// <param name="declaredByteLength">可选非负字节数。</param>
        /// <param name="status">调用方报告的状态。</param>
        /// <exception cref="ArgumentException">资源标识为空或仅含空白。</exception>
        /// <exception cref="ArgumentOutOfRangeException">类别、状态或字节数无效。</exception>
        public OfflineResourceFileDescription(string resourceId, OfflineResourceFileKind kind,
            string displayName = null, string declaredFormat = null, string sourceLabel = null,
            long? declaredByteLength = null, OfflineResourceFileStatus status = OfflineResourceFileStatus.Unknown)
        {
            // 1、只验证声明的基本结构，拒绝无效枚举与负长度，不检查实际文件。
            if (string.IsNullOrWhiteSpace(resourceId))
                throw new ArgumentException("资源标识不能为空。", nameof(resourceId));
            if (!Enum.IsDefined(typeof(OfflineResourceFileKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (!Enum.IsDefined(typeof(OfflineResourceFileStatus), status))
                throw new ArgumentOutOfRangeException(nameof(status));
            if (declaredByteLength.HasValue && declaredByteLength.Value < 0)
                throw new ArgumentOutOfRangeException(nameof(declaredByteLength));

            // 2、原样保留声明。文件名后缀不决定类型，缺失信息不以默认格式或零长度补齐。
            // 3、报告状态与历史元数据独立；即使报告缺失，也不删除已有名称和长度声明。
            ResourceId = resourceId;
            Kind = kind;
            DisplayName = displayName;
            DeclaredFormat = declaredFormat;
            SourceLabel = sourceLabel;
            DeclaredByteLength = declaredByteLength;
            Status = status;
        }
    }
}
