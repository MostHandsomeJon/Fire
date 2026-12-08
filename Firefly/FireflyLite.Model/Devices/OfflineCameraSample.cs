using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Devices
{
    /// <summary>离线样本的来源，不代表真实设备已经完成采集。</summary>
    public enum OfflineCameraSampleOrigin
    {
        /// <summary>人工生成的模拟样本。</summary>
        Synthetic = 1,
        /// <summary>调用方提供的既有离线文件数据；本模型不负责文件读取。</summary>
        Imported = 2
    }

    /// <summary>离线样本的数据语义，与显示颜色或具体厂商无关。</summary>
    public enum OfflineCameraSampleKind
    {
        /// <summary>普通二维图像或亮度图。</summary>
        Image = 1,
        /// <summary>深度图元数据。</summary>
        Depth = 2,
        /// <summary>高度图元数据；与深度图不自动等同。</summary>
        Height = 3,
        /// <summary>点云样本元数据，不包含空间点列。</summary>
        PointCloud = 4
    }

    /// <summary>离线样本的成像来源标记，不推断双目同步或实际设备能力。</summary>
    public enum OfflineCameraView
    {
        /// <summary>来源未知或未声明。</summary>
        Unknown,
        /// <summary>单目图像。</summary>
        Mono,
        /// <summary>左侧成像单元。</summary>
        Left,
        /// <summary>右侧成像单元。</summary>
        Right,
        /// <summary>来源为已有合成结果，而非某个单独成像单元。</summary>
        Combined
    }

    /// <summary>
    /// 厂商无关的离线样本描述。所有字段由调用方提供，本类型不读取文件、
    /// 不建立设备连接、不验证真实采集或实际标定。
    /// </summary>
    public sealed class OfflineCameraSample
    {
        /// <summary>离线样本唯一标识；原始字符串保留。</summary>
        public string SampleId { get; }
        /// <summary>配置逻辑 Key；未知来源允许为空，不等同于物理序列号。</summary>
        public string CameraKey { get; }
        /// <summary>样本来源。</summary>
        public OfflineCameraSampleOrigin Origin { get; }
        /// <summary>数据语义。</summary>
        public OfflineCameraSampleKind Kind { get; }
        /// <summary>成像来源标记。</summary>
        public OfflineCameraView View { get; }
        /// <summary>图像宽度，单位像素；点云描述为空。</summary>
        public int? Width { get; }
        /// <summary>图像高度，单位像素；点云描述为空。</summary>
        public int? Height { get; }
        /// <summary>
        /// 二维样本的逻辑像素数量；仅根据声明的尺寸计算，点云描述返回 null。
        /// 不表示文件已读取、缓冲区已分配或数据内容有效。
        /// </summary>
        public long? RasterPixelCount
        {
            get
            {
                // 先提升到 Int64，再做乘法，避免两个 Int32 尺寸相乘溢出。
                return Width.HasValue && Height.HasValue ? (long?)((long)Width.Value * Height.Value) : null;
            }
        }
        /// <summary>点云记录的点数量；未知时为空，二维图像也为空。</summary>
        public long? PointCount { get; }
        /// <summary>调用方声明的数据格式，例如 Gray8；未知时为空，不做自动格式推断。</summary>
        public string Format { get; }
        /// <summary>调用方声明的数值单位；未知时为空，不做单位换算。</summary>
        public string ValueUnit { get; }
        /// <summary>已有样本时间，统一记录为 UTC；未知时为空，不使用当前时间补齐。</summary>
        public DateTimeOffset? TimestampUtc { get; }
        /// <summary>离线资源标识；仅保存文本，不打开该资源或解释为绝对路径。</summary>
        public string ResourceId { get; }

        /// <summary>创建只读离线样本描述并检查元数据自身的一致性。</summary>
        /// <param name="sampleId">非空样本标识。</param>
        /// <param name="cameraKey">可选配置 Key。</param>
        /// <param name="origin">离线来源。</param>
        /// <param name="kind">数据语义。</param>
        /// <param name="view">成像来源。</param>
        /// <param name="width">二维图像宽度；点云为空。</param>
        /// <param name="height">二维图像高度；点云为空。</param>
        /// <param name="pointCount">点云点数量；未知或非点云为空。</param>
        /// <param name="format">可选格式描述。</param>
        /// <param name="valueUnit">可选数值单位。</param>
        /// <param name="timestamp">可选样本时间，保留其实际时刻。</param>
        /// <param name="resourceId">可选离线资源标识。</param>
        /// <exception cref="ArgumentException">标识为空或维度与数据语义不一致。</exception>
        /// <exception cref="ArgumentOutOfRangeException">枚举无效、图像尺寸非正或点数量为负。</exception>
        public OfflineCameraSample(string sampleId, string cameraKey, OfflineCameraSampleOrigin origin,
            OfflineCameraSampleKind kind, OfflineCameraView view, int? width = null, int? height = null,
            long? pointCount = null, string format = null, string valueUnit = null,
            DateTimeOffset? timestamp = null, string resourceId = null)
        {
            // 1、拒绝无效枚举与缺失样本身份，避免默认枚举值被误认为模拟来源。
            if (string.IsNullOrWhiteSpace(sampleId)) throw new ArgumentException("样本标识不能为空。", nameof(sampleId));
            if (!Enum.IsDefined(typeof(OfflineCameraSampleOrigin), origin)) throw new ArgumentOutOfRangeException(nameof(origin));
            if (!Enum.IsDefined(typeof(OfflineCameraSampleKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (!Enum.IsDefined(typeof(OfflineCameraView), view)) throw new ArgumentOutOfRangeException(nameof(view));

            // 2、点数量和二维尺寸分别描述不同的数据形态，不将点数量解释为像素数量。
            if (kind == OfflineCameraSampleKind.PointCloud)
            {
                if (width.HasValue || height.HasValue) throw new ArgumentException("点云描述不接受二维尺寸。");
                if (pointCount.HasValue && pointCount.Value < 0) throw new ArgumentOutOfRangeException(nameof(pointCount));
            }
            else
            {
                if (!width.HasValue || !height.HasValue || pointCount.HasValue)
                    throw new ArgumentException("二维样本需要宽高且不接受点数量。");
                if (width.Value <= 0) throw new ArgumentOutOfRangeException(nameof(width));
                if (height.Value <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            }

            // 3、只保存值类型及不可变字符串；不保留厂家对象、图像句柄或可变数组。
            SampleId = sampleId;
            CameraKey = cameraKey;
            Origin = origin;
            Kind = kind;
            View = view;
            Width = width;
            Height = height;
            PointCount = pointCount;
            Format = format;
            ValueUnit = valueUnit;
            TimestampUtc = timestamp?.ToUniversalTime();
            ResourceId = resourceId;
        }

        /// <summary>
        /// 比较离线单通道栅格的声明元素数与逻辑像素数量。
        /// 不读取缓冲区，不校验数值、字节长度、多通道格式、行步长或图像内容。
        /// </summary>
        /// <param name="elementCount">调用方提供的元素数量，不是字节数量。</param>
        /// <returns>二维样本且元素数量与声明像素数相同时返回 true；否则返回 false。</returns>
        public bool MatchesSingleChannelElementCount(long elementCount)
        {
            // 点云没有二维像素数量；未知或错误数量不能视为匹配。
            long? expected = RasterPixelCount;
            return expected.HasValue && elementCount >= 0 && expected.Value == elementCount;
        }
    }

    /// <summary>
    /// 一组由调用方组织的离线样本清单。分组仅用于展示，
    /// 不保证帧同步、坐标配准、数据完整性或实际设备状态。
    /// </summary>
    public sealed class OfflineCameraSampleSet
    {
        /// <summary>离线分组标识。</summary>
        public string SetId { get; }
        /// <summary>按输入顺序保存的只读样本描述。</summary>
        public IReadOnlyList<OfflineCameraSample> Samples { get; }

        /// <summary>创建独立的只读清单；拒绝空条目及重复样本标识。</summary>
        /// <param name="setId">非空分组标识。</param>
        /// <param name="samples">离线样本序列，可为空集合但不能为 null。</param>
        /// <exception cref="ArgumentNullException">样本序列为空引用。</exception>
        /// <exception cref="ArgumentException">分组标识无效、包含空条目或重复标识。</exception>
        public OfflineCameraSampleSet(string setId, IEnumerable<OfflineCameraSample> samples)
        {
            if (string.IsNullOrWhiteSpace(setId)) throw new ArgumentException("分组标识不能为空。", nameof(setId));
            if (samples == null) throw new ArgumentNullException(nameof(samples));

            // 先复制输入序列，再核对唯一性，避免持有外部可变集合。
            var snapshot = samples.ToArray();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sample in snapshot)
            {
                if (sample == null || !ids.Add(sample.SampleId))
                    throw new ArgumentException("样本为空或样本标识重复。", nameof(samples));
            }

            SetId = setId;
            Samples = Array.AsReadOnly(snapshot);
        }

        /// <summary>
        /// 按原始样本 ID 查找离线描述，用于清单选中项的展示。
        /// 不读取资源文件，也不将样本标识解释为设备标识。
        /// </summary>
        /// <param name="sampleId">非空样本标识；区分大小写，保留原始空格。</param>
        /// <returns>匹配的只读描述；未找到时返回 null。</returns>
        /// <exception cref="ArgumentException">样本标识为空或仅含空白。</exception>
        public OfflineCameraSample FindById(string sampleId)
        {
            if (string.IsNullOrWhiteSpace(sampleId))
                throw new ArgumentException("样本标识不能为空。", nameof(sampleId));

            // 按与构造时去重一致的 Ordinal 规则查找，不做隐式字符串归一化。
            return Samples.FirstOrDefault(x => string.Equals(x.SampleId, sampleId, StringComparison.Ordinal));
        }

        /// <summary>
        /// 按声明的离线资源标识查找关联样本描述，仅用于资源清单浏览。
        /// 同一资源可以关联多条样本描述，不将资源标识当作唯一的样本身份。
        /// </summary>
        /// <param name="resourceId">非空资源标识，区分大小写并保留原始空格。</param>
        /// <returns>按原始清单顺序排列的只读关联结果；无匹配时为空集合。</returns>
        /// <exception cref="ArgumentException">资源标识为空或仅含空白。</exception>
        public IReadOnlyList<OfflineCameraSample> FindByResourceId(string resourceId)
        {
            if (string.IsNullOrWhiteSpace(resourceId))
                throw new ArgumentException("资源标识不能为空。", nameof(resourceId));

            // 1、只比较声明的文本身份，不解释为路径、设备 Key 或物理资源位置。
            // 2、保留所有匹配描述及原始顺序，不因资源标识重复而丢弃样本。
            // 3、返回独立只读集合；不读取文件，不建立任何运行时数据连接。
            return Array.AsReadOnly(Samples.Where(x =>
                string.Equals(x.ResourceId, resourceId, StringComparison.Ordinal)).ToArray());
        }

        /// <summary>
        /// 获取指定数据类别的离线展示清单。可选来源限制仅用于展示筛选，
        /// 不推断实际相机能力、双目同步或资源是否存在。
        /// </summary>
        /// <param name="kind">样本的数据类别。</param>
        /// <param name="view">可选成像来源；null 表示不限，Unknown 表示明确未知。</param>
        /// <returns>按原始顺序排列的独立只读列表，无匹配时为空列表。</returns>
        /// <exception cref="ArgumentOutOfRangeException">类别或成像来源枚举无效。</exception>
        public IReadOnlyList<OfflineCameraSample> FilterForDisplay(OfflineCameraSampleKind kind,
            OfflineCameraView? view = null)
        {
            // 1、明确拒绝非法枚举，避免将错误筛选条件误认为没有数据。
            if (!Enum.IsDefined(typeof(OfflineCameraSampleKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (view.HasValue && !Enum.IsDefined(typeof(OfflineCameraView), view.Value))
                throw new ArgumentOutOfRangeException(nameof(view));

            // 2、只筛选已有不可变描述，不合成或转换缺失的图像类型。
            // 3、复制结果并包装为只读集合；不改变原始样本顺序及集合。
            return Array.AsReadOnly(Samples.Where(x => x.Kind == kind
                && (!view.HasValue || x.View == view.Value)).ToArray());
        }
    }
}
