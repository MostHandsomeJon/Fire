using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>工程离线资料类别，与图片内部像素或矢量分类独立。</summary>
    public enum ProjectResourceKind
    {
        /// <summary>统一图片原稿资源。</summary>
        Image = 1,
        /// <summary>参考 STL 文件资料。</summary>
        ReferenceModel = 2
    }

    /// <summary>
    /// 不可变资源键，使用稳定身份与内容版本唯一定位资料。
    /// 不使用显示名称、磁盘位置或对象身份作为资源键。
    /// </summary>
    public sealed class ProjectResourceKey : IEquatable<ProjectResourceKey>
    {
        /// <summary>稳定资源身份。</summary>
        public Guid ResourceId { get; }

        /// <summary>独立内容版本。</summary>
        public Guid ContentVersion { get; }

        /// <summary>建立有效的资源联合键。</summary>
        /// <param name="resourceId">非空资源身份。</param>
        /// <param name="contentVersion">非空内容版本。</param>
        public ProjectResourceKey(Guid resourceId, Guid contentVersion)
        {
            // 1、拒绝不完整标识，不在查询或恢复时自动生成新身份。
            if (resourceId == Guid.Empty)
                throw new ArgumentException("资源身份不能为空。", nameof(resourceId));
            if (contentVersion == Guid.Empty)
                throw new ArgumentException("资源版本不能为空。", nameof(contentVersion));

            // 2、所有字段均为只读值，可安全用作字典键。
            ResourceId = resourceId;
            ContentVersion = contentVersion;
        }

        /// <summary>判断两个资源键是否指向同一内容版本。</summary>
        /// <param name="other">另一个资源键。</param>
        /// <returns>双标识一致时返回 true。</returns>
        public bool Equals(ProjectResourceKey other)
        {
            // 不依赖引用地址、文件名或资源类别进行身份判断。
            return other != null && ResourceId == other.ResourceId &&
                ContentVersion == other.ContentVersion;
        }

        /// <summary>统一对象相等性与强类型键相等性。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>资源键双标识相同时返回 true。</returns>
        public override bool Equals(object obj)
        {
            // 非资源键对象不能通过相等性检查。
            return Equals(obj as ProjectResourceKey);
        }

        /// <summary>生成供当前进程字典使用的哈希值。</summary>
        /// <returns>与相等性规则一致的哈希值，不是文件摘要。</returns>
        public override int GetHashCode()
        {
            // 组合两个身份字段；不将此哈希用于持久化或内容完整性验证。
            unchecked
            {
                return (ResourceId.GetHashCode() * 397) ^ ContentVersion.GetHashCode();
            }
        }
    }

    /// <summary>
    /// 统一只读资源元数据视图，复用既有图片与参考资料引用。
    /// 不保存实际内容、摘要、文件路径或运行时对象。
    /// </summary>
    public sealed class ProjectResourceDescriptor
    {
        /// <summary>统一资源联合键。</summary>
        public ProjectResourceKey Key { get; }

        /// <summary>离线资料类别。</summary>
        public ProjectResourceKind Kind { get; }

        /// <summary>原始显示名称，不得用作实际存储路径。</summary>
        public string FileName { get; }

        /// <summary>图片原始引用；仅图片类别非空。</summary>
        public ImageAssetReference Image { get; }

        /// <summary>参考资料原始引用；仅参考资料类别非空。</summary>
        public ProjectReferenceModel ReferenceModel { get; }

        /// <summary>由已有图片引用建立统一视图。</summary>
        /// <param name="image">经过原模型验证的不可变图片引用。</param>
        public ProjectResourceDescriptor(ImageAssetReference image)
        {
            // 1、必须提供真实引用，不创建虚构的默认图片。
            if (image == null) throw new ArgumentNullException(nameof(image));

            // 2、沿用原始身份、名称及专属元数据；另一类别保持为空。
            Key = new ProjectResourceKey(image.ResourceId, image.ContentVersion);
            Kind = ProjectResourceKind.Image;
            FileName = image.FileName;
            Image = image;
        }

        /// <summary>由已有参考资料引用建立统一视图。</summary>
        /// <param name="referenceModel">经过原模型验证的不可变参考资料引用。</param>
        public ProjectResourceDescriptor(ProjectReferenceModel referenceModel)
        {
            // 1、必须有完整参考资料引用，不根据显示名称推断身份。
            if (referenceModel == null) throw new ArgumentNullException(nameof(referenceModel));

            // 2、只保留原始元数据，不读取、解析或转换实际文件。
            Key = new ProjectResourceKey(referenceModel.ResourceId, referenceModel.ContentVersion);
            Kind = ProjectResourceKind.ReferenceModel;
            FileName = referenceModel.FileName;
            ReferenceModel = referenceModel;
        }

        /// <summary>检查两份元数据是否完整一致。</summary>
        /// <param name="other">待比较的统一资源视图。</param>
        /// <returns>身份、类别及专属元数据全部一致时返回 true。</returns>
        public bool HasSameMetadata(ProjectResourceDescriptor other)
        {
            // 1、先比较统一身份和类别，避免跨类别或跨版本匹配。
            if (other == null || !Key.Equals(other.Key) || Kind != other.Kind)
                return false;

            // 2、保留现有专属元数据语义，不将同名资料视为相同内容。
            if (Kind == ProjectResourceKind.Image)
                return Image.Format == other.Image.Format &&
                    string.Equals(FileName, other.FileName, StringComparison.Ordinal) &&
                    Image.NativeAspectRatio == other.Image.NativeAspectRatio;

            // 3、参考资料使用既有引用一致性检查；此处不比较文件字节。
            return ReferenceModel.HasSameReference(other.ReferenceModel);
        }
    }
}
