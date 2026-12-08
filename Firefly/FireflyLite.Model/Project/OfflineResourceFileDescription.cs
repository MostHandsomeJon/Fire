using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Devices;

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

    /// <summary>离线样本与文件描述的文本身份关联状态，不是文件或内容验证结果。</summary>
    public enum OfflineResourceAssociationState
    {
        /// <summary>样本没有声明非空白资源标识。</summary>
        Undeclared,
        /// <summary>当前浏览清单中没有相同资源标识的文件描述。</summary>
        Unmatched,
        /// <summary>当前浏览清单中存在唯一匹配的描述。</summary>
        Unique,
        /// <summary>存在多条匹配描述，不自动选择第一项。</summary>
        Ambiguous
    }

    /// <summary>
    /// 单条离线浏览行，保留原始样本和所有候选文件描述。
    /// 仅用于资料展示；不代表实际文件已经读取或匹配内容已经核验。
    /// </summary>
    public sealed class OfflineResourceBrowseRow
    {
        /// <summary>所属离线样本分组标识。</summary>
        public string SetId { get; }

        /// <summary>原始不可变样本描述，包括其声明来源。</summary>
        public OfflineCameraSample Sample { get; }

        /// <summary>按原始文件清单顺序保留的只读候选描述。</summary>
        public IReadOnlyList<OfflineResourceFileDescription> Candidates { get; }

        /// <summary>仅依据声明文本及候选数量确定的浏览状态。</summary>
        public OfflineResourceAssociationState AssociationState { get; }

        /// <summary>唯一匹配的描述；缺失或存在歧义时为空，不提供默认候选。</summary>
        public OfflineResourceFileDescription UniqueDescription =>
            AssociationState == OfflineResourceAssociationState.Unique ? Candidates[0] : null;

        /// <summary>创建独立浏览行，不修改原始样本或文件描述。</summary>
        /// <param name="setId">原始样本分组标识。</param>
        /// <param name="sample">原始样本描述。</param>
        /// <param name="candidates">本次匹配的候选序列。</param>
        private OfflineResourceBrowseRow(string setId, OfflineCameraSample sample,
            IEnumerable<OfflineResourceFileDescription> candidates)
        {
            SetId = setId;
            Sample = sample;

            // 1、候选集合独立复制；候选对象本身不可变。
            Candidates = Array.AsReadOnly(candidates.ToArray());

            // 2、区分未声明与未匹配；重复候选全部保留。
            AssociationState = string.IsNullOrWhiteSpace(sample.ResourceId)
                ? OfflineResourceAssociationState.Undeclared
                : Candidates.Count == 0 ? OfflineResourceAssociationState.Unmatched
                : Candidates.Count == 1 ? OfflineResourceAssociationState.Unique
                : OfflineResourceAssociationState.Ambiguous;
        }

        /// <summary>从同一离线浏览范围内的样本清单和文件描述创建只读展示行。</summary>
        /// <param name="samples">原始离线样本分组。</param>
        /// <param name="files">文件描述序列，允许重复身份但不允许空条目。</param>
        /// <returns>与样本原始顺序一致的只读浏览行。</returns>
        /// <exception cref="ArgumentNullException">任一输入为空引用。</exception>
        /// <exception cref="ArgumentException">文件描述包含空条目。</exception>
        public static IReadOnlyList<OfflineResourceBrowseRow> Build(
            OfflineCameraSampleSet samples, IEnumerable<OfflineResourceFileDescription> files)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (files == null) throw new ArgumentNullException(nameof(files));

            // 1、一次性复制并检查输入序列，避免在枚举中丢弃非法条目。
            var snapshot = files.ToArray();
            if (snapshot.Any(file => file == null))
                throw new ArgumentException("文件描述包含空条目。", nameof(files));

            // 2、只按原始文本标识分组，保留重复描述与输入顺序。
            // 不依据名称、格式、类别、来源或状态推断实际资源身份。
            var index = snapshot.ToLookup(file => file.ResourceId, StringComparer.Ordinal);

            // 3、生成样本中心的只读浏览结果；未关联文件仍属于调用方原始清单。
            // 不读取文件、不生成载荷、不将浏览状态用于设备或运行时流程。
            return Array.AsReadOnly(samples.Samples.Select(sample =>
                new OfflineResourceBrowseRow(samples.SetId, sample,
                    string.IsNullOrWhiteSpace(sample.ResourceId)
                        ? Enumerable.Empty<OfflineResourceFileDescription>()
                        : index[sample.ResourceId])).ToArray());
        }
    }
}
