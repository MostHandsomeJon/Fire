using System;

namespace FireflyLite.Geometry
{
    /// <summary>离线模型资源的来源分类，不包含采集或设备操作。</summary>
    public enum MeshSourceKind
    {
        /// <summary>来源为外部文件。</summary>
        ExternalFile,
        /// <summary>来源为工程参考资源。</summary>
        ReferenceAsset,
        /// <summary>来源为内存中的离线预览数据。</summary>
        InMemoryPreview
    }

    /// <summary>坐标单位元数据；STL 本身不声明长度单位。</summary>
    public enum MeshLengthUnit
    {
        /// <summary>尚未声明单位。</summary>
        Unknown,
        /// <summary>毫米。</summary>
        Millimeter,
        /// <summary>厘米。</summary>
        Centimeter,
        /// <summary>米。</summary>
        Meter,
        /// <summary>英寸。</summary>
        Inch
    }

    /// <summary>
    /// 不可变离线模型文档。保存资源身份、来源、单位及网格快照。
    /// 不复制已经不可变的 TriangleMesh，也不自动换算坐标。
    /// </summary>
    public sealed class MeshDocument
    {
        #region 字段与属性

        /// <summary>调用方提供的稳定资源标识，不要求等于网格标识。</summary>
        public string ResourceId { get; }

        /// <summary>资源显示名称。</summary>
        public string Name { get; }

        /// <summary>资源来源。</summary>
        public MeshSourceKind Source { get; }

        /// <summary>声明的坐标单位，未知时必须保留 Unknown。</summary>
        public MeshLengthUnit Unit { get; }

        /// <summary>当前不可变数据快照。</summary>
        public TriangleMesh Mesh { get; }

        /// <summary>当前数据快照标识，区别于可复用的 ResourceId。</summary>
        public Guid MeshId => Mesh.MeshId;

        #endregion

        #region 构造函数

        /// <summary>创建资源文档，不修改或复制网格。</summary>
        /// <param name="resourceId">非空稳定资源标识。</param>
        /// <param name="name">非空显示名称。</param>
        /// <param name="source">来源分类。</param>
        /// <param name="unit">单位元数据。</param>
        /// <param name="mesh">独立网格快照。</param>
        public MeshDocument(string resourceId, string name, MeshSourceKind source,
            MeshLengthUnit unit, TriangleMesh mesh)
        {
            // 1、元数据必须显式合法，避免未定义枚举混入文档。
            if (string.IsNullOrWhiteSpace(resourceId) || string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("资源标识及名称不能为空。");
            }

            if (!Enum.IsDefined(typeof(MeshSourceKind), source) ||
                !Enum.IsDefined(typeof(MeshLengthUnit), unit))
            {
                throw new ArgumentException("来源或单位未定义。");
            }

            // 2、共享不可变网格，避免每次展示或修改资源名称都复制大量顶点。
            Mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
            ResourceId = resourceId;
            Name = name;
            Source = source;
            Unit = unit;
        }

        #endregion
    }
}
