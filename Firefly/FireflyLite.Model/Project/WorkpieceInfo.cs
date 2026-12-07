using System;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 离线参考模型的不可变资源引用，仅用于文档索引和参考模型展示。
    /// 不保存模型字节、临时网格、坐标变换或设备执行数据。
    /// </summary>
    public sealed class ProjectReferenceModel
    {
        /// <summary>参考资源的稳定身份。</summary>
        public Guid ResourceId { get; }

        /// <summary>参考资源的内容版本，更换内容时应使用新的版本标识。</summary>
        public Guid ContentVersion { get; }

        /// <summary>原始显示文件名，不是实际读取路径。</summary>
        public string FileName { get; }

        /// <summary>创建 STL 参考资源引用，不读取或验证实际 STL 内容。</summary>
        /// <param name="resourceId">非空资源身份。</param>
        /// <param name="contentVersion">非空内容版本。</param>
        /// <param name="fileName">仅用于显示的 STL 文件名。</param>
        public ProjectReferenceModel(Guid resourceId, Guid contentVersion, string fileName)
        {
            // 1、资源身份与内容版本均由调用者显式提供，禁止静默补齐。
            if (resourceId == Guid.Empty)
                throw new ArgumentException("参考资源身份不能为空。", nameof(resourceId));
            if (contentVersion == Guid.Empty)
                throw new ArgumentException("参考资源内容版本不能为空。", nameof(contentVersion));

            // 2、只接收显示文件名；路径、控制字符及非 STL 扩展名均不属于本契约。
            // 扩展名校验不代表实际内容可读，资源字节检查留给后续文件服务。
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255 ||
                fileName != fileName.Trim() || fileName.IndexOfAny(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' }) >= 0 ||
                !fileName.EndsWith(".stl", StringComparison.OrdinalIgnoreCase) || fileName.Length <= 4)
                throw new ArgumentException("参考模型显示文件名无效。", nameof(fileName));
            foreach (char character in fileName)
            {
                if (char.IsControl(character))
                    throw new ArgumentException("参考模型显示文件名包含控制字符。", nameof(fileName));
            }

            // 3、仅在所有输入验证成功后发布不可变引用。
            ResourceId = resourceId;
            ContentVersion = contentVersion;
            FileName = fileName;
        }

        /// <summary>比较资源身份、内容版本和显示元数据。</summary>
        /// <param name="other">需要比较的参考模型引用。</param>
        /// <returns>所有字段一致时返回 true。</returns>
        public bool HasSameReference(ProjectReferenceModel other)
        {
            // 不依赖对象实例地址或同名文件推断内容相同。
            return other != null && ResourceId == other.ResourceId &&
                ContentVersion == other.ContentVersion &&
                string.Equals(FileName, other.FileName, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// 离线工件描述，供工程摘要和参考资料管理使用。
    /// 描述尺寸仅为用户填写的元数据，不是测量结果、坐标系定义或设备参数。
    /// </summary>
    public sealed class WorkpieceInfo
    {
        /// <summary>工件名称，未填写时为空字符串。</summary>
        public string Name { get; }

        /// <summary>材料说明，未填写时为空字符串。</summary>
        public string Material { get; }

        /// <summary>颜色说明，未填写时为空字符串。</summary>
        public string Color { get; }

        /// <summary>用户填写的长度，单位毫米；未知时为 null。</summary>
        public double? LengthMm { get; }

        /// <summary>用户填写的宽度，单位毫米；未知时为 null。</summary>
        public double? WidthMm { get; }

        /// <summary>用户填写的高度，单位毫米；未知时为 null。</summary>
        public double? HeightMm { get; }

        /// <summary>可选参考 STL 资源引用；不代表当次采集结果。</summary>
        public ProjectReferenceModel ReferenceModel { get; }

        /// <summary>创建独立的工件描述候选，允许尚未配置完整的新建工程。</summary>
        /// <param name="name">可选工件名称。</param>
        /// <param name="material">可选材料说明。</param>
        /// <param name="color">可选颜色说明。</param>
        /// <param name="lengthMm">可选长度，毫米。</param>
        /// <param name="widthMm">可选宽度，毫米。</param>
        /// <param name="heightMm">可选高度，毫米。</param>
        /// <param name="referenceModel">可选参考 STL 资源引用。</param>
        public WorkpieceInfo(string name = null, string material = null, string color = null,
            double? lengthMm = null, double? widthMm = null, double? heightMm = null,
            ProjectReferenceModel referenceModel = null)
        {
            // 1、未知尺寸保留 null，不用 0 或虚构数值补齐。
            // 已填写尺寸必须为有限正数；本处不推断实际模型大小。
            ValidateDimension(lengthMm, nameof(lengthMm));
            ValidateDimension(widthMm, nameof(widthMm));
            ValidateDimension(heightMm, nameof(heightMm));

            // 2、说明文字规范化后一次性发布；参考引用自身不可变，可安全共享。
            Name = (name ?? string.Empty).Trim();
            Material = (material ?? string.Empty).Trim();
            Color = (color ?? string.Empty).Trim();
            LengthMm = lengthMm;
            WidthMm = widthMm;
            HeightMm = heightMm;
            ReferenceModel = referenceModel;
        }

        /// <summary>比较普通工件描述及已有参考资料身份，不读取或推断实际几何。</summary>
        /// <param name="other">待比较的不可变描述。</param>
        public bool HasSameDescription(WorkpieceInfo other)
        {
            return other != null && string.Equals(Name, other.Name, StringComparison.Ordinal) &&
                string.Equals(Material, other.Material, StringComparison.Ordinal) &&
                string.Equals(Color, other.Color, StringComparison.Ordinal) &&
                LengthMm == other.LengthMm && WidthMm == other.WidthMm && HeightMm == other.HeightMm &&
                (ReferenceEquals(ReferenceModel, other.ReferenceModel) ||
                 (ReferenceModel != null && ReferenceModel.HasSameReference(other.ReferenceModel)));
        }

        /// <summary>检查单项可选描述尺寸。</summary>
        /// <param name="value">待校验的毫米数值；允许为空。</param>
        /// <param name="parameterName">异常中用于定位错误的参数名。</param>
        private static void ValidateDimension(double? value, string parameterName)
        {
            // 1、未填写的描述不属于错误。
            if (!value.HasValue) return;

            // 2、排除非有限值及非正值，避免后续摘要或序列化出现无效数字。
            double dimension = value.Value;
            if (double.IsNaN(dimension) || double.IsInfinity(dimension) || dimension <= 0)
                throw new ArgumentOutOfRangeException(parameterName, "已填写的描述尺寸必须为有限正数。");
        }
    }
}
