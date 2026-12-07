using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Model.Project
{
    /// <summary>离线工程基础信息。身份在重命名时保持不变。</summary>
    public sealed class ProjectInfo
    {
        /// <summary>工程稳定标识。</summary>
        public Guid Id { get; }

        /// <summary>工程显示名称，不作为文件路径。</summary>
        public string Name { get; }

        /// <summary>用户填写的工程说明。</summary>
        public string Description { get; }

        /// <summary>构造经过校验的工程信息。</summary>
        /// <param name="id">非空工程标识。</param>
        /// <param name="name">非空显示名称。</param>
        /// <param name="description">可选说明。</param>
        public ProjectInfo(Guid id, string name, string description = null)
        {
            // 1、拒绝缺失身份及名称，防止后续会话生成不一致的标识。
            if (id == Guid.Empty) throw new ArgumentException("工程标识不能为空。", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("工程名称不能为空。", nameof(name));

            // 2、统一名称首尾空白；说明按原文保存，不解析成路径或命令。
            Id = id;
            Name = name.Trim();
            Description = description ?? string.Empty;
        }
    }

    /// <summary>离线编辑工作区选项，不保存窗口、控件或显示实例。</summary>
    public sealed class ProjectWorkspaceSettings
    {
        /// <summary>是否显示编辑网格。</summary>
        public bool ShowGrid { get; }

        /// <summary>是否显示坐标轴。</summary>
        public bool ShowAxes { get; }

        /// <summary>构造工作区显示选项。</summary>
        /// <param name="showGrid">是否显示网格。</param>
        /// <param name="showAxes">是否显示坐标轴。</param>
        public ProjectWorkspaceSettings(bool showGrid = true, bool showAxes = true)
        {
            // 仅保留与文档编辑相关的显示选项，不绑定任何主题颜色或控件。
            ShowGrid = showGrid;
            ShowAxes = showAxes;
        }
    }

    /// <summary>按编辑顺序保存图形的独立内存快照，不包含选择状态和撤销记录。</summary>
    public sealed class ProjectObjectDocument
    {
        /// <summary>私有对象快照；不允许外部直接获得可修改对象的引用。</summary>
        private readonly IReadOnlyList<IGeometryObject> _objects;

        /// <summary>对象数量。</summary>
        public int Count => _objects.Count;

        /// <summary>使用已登记的离线对象建立文档快照。</summary>
        /// <param name="objects">按编辑顺序排列的对象。</param>
        public ProjectObjectDocument(IEnumerable<IGeometryObject> objects)
        {
            if (objects == null) throw new ArgumentNullException(nameof(objects));

            // 1、复用原集合的类型登记、重复身份检查和对象复制规则。
            // 临时集合只用于校验候选数据，不成为工程长期持有的编辑会话。
            var candidate = new ObjectCollection();
            foreach (var item in objects)
            {
                if (item == null) throw new ArgumentException("对象不能为空。", nameof(objects));
                candidate.Add(item);
            }

            // 2、只保留有序快照，候选集合的版本、撤销和重做历史不进入工程文档。
            _objects = candidate.GetSnapshot();
        }

        /// <summary>返回独立对象副本，供编辑器或后续文档适配器读取。</summary>
        /// <returns>顺序与身份不变的只读列表。</returns>
        public IReadOnlyList<IGeometryObject> GetSnapshot()
        {
            // 列表和每个对象均重新复制，避免编辑器修改正式文档中的对象。
            return _objects.Select(item => item.CloneForEdit()).ToList().AsReadOnly();
        }

        /// <summary>取得当前文档引用的图片内容快照。</summary>
        /// <returns>图片资源引用列表；不包括历史记录中的资源。</returns>
        public IReadOnlyList<ImageAssetReference> GetImageReferences()
        {
            // 图片资源引用自身不可变；不读取图片文件或生成预览缓存。
            return _objects.OfType<ImageObject>().Where(item => item.HasAsset)
                .Select(item => item.Asset).ToList().AsReadOnly();
        }
    }

    /// <summary>离线工程资源索引，保存图片及参考 STL 的不可变资源引用。</summary>
    public sealed class ProjectResourceManifest
    {
        /// <summary>按资源身份和内容版本区分的图片索引。</summary>
        private readonly Dictionary<Tuple<Guid, Guid>, ImageAssetReference> _images =
            new Dictionary<Tuple<Guid, Guid>, ImageAssetReference>();

        /// <summary>按资源身份和内容版本区分的参考模型索引。</summary>
        private readonly Dictionary<Tuple<Guid, Guid>, ProjectReferenceModel> _referenceModels =
            new Dictionary<Tuple<Guid, Guid>, ProjectReferenceModel>();

        /// <summary>图片内容版本数量（保持原有 API 语义）。</summary>
        public int Count => _images.Count;

        /// <summary>参考模型内容版本数量。</summary>
        public int ReferenceModelCount => _referenceModels.Count;

        /// <summary>全部离线资源内容版本数量；原 Count 仍仅统计图片。</summary>
        public long TotalResourceCount => (long)_images.Count + _referenceModels.Count;

        /// <summary>从已有图片引用构造索引。</summary>
        /// <param name="images">图片内容引用集合。</param>
        public ProjectResourceManifest(IEnumerable<ImageAssetReference> images)
            : this(images, new ProjectReferenceModel[0])
        {
            // 兼容既有仅包含图片的工程候选，不创建虚构参考资源。
        }

        /// <summary>构造包含图片及参考模型的工程资源索引。</summary>
        /// <param name="images">图片内容引用集合。</param>
        /// <param name="referenceModels">参考模型内容引用集合。</param>
        public ProjectResourceManifest(IEnumerable<ImageAssetReference> images,
            IEnumerable<ProjectReferenceModel> referenceModels)
        {
            if (images == null) throw new ArgumentNullException(nameof(images));
            if (referenceModels == null) throw new ArgumentNullException(nameof(referenceModels));

            // 1、使用双标识匹配内容版本，不把显示文件名当作资源身份。
            foreach (var image in images)
            {
                if (image == null) throw new ArgumentException("图片资源不能为空。", nameof(images));
                var key = Tuple.Create(image.ResourceId, image.ContentVersion);

                // 2、重复记录属于候选清单错误；禁止无声覆盖之前的元数据。
                if (_images.ContainsKey(key))
                    throw new ArgumentException("存在重复的图片内容版本。", nameof(images));
                _images.Add(key, image);
            }

            // 3、参考模型使用同一资源身份空间；禁止与图片共用资源 ID，
            // 同一参考资源的不同内容版本仍允许同时存在。
            var imageIds = new HashSet<Guid>(_images.Values.Select(item => item.ResourceId));
            foreach (var reference in referenceModels)
            {
                if (reference == null)
                    throw new ArgumentException("参考模型引用不能为空。", nameof(referenceModels));
                var key = Tuple.Create(reference.ResourceId, reference.ContentVersion);
                if (imageIds.Contains(reference.ResourceId) || _referenceModels.ContainsKey(key))
                    throw new ArgumentException("参考模型身份与图片冲突或存在重复内容版本。", nameof(referenceModels));
                _referenceModels.Add(key, reference);
            }
        }

        /// <summary>检查引用是否与清单中登记的内容和元数据一致。</summary>
        /// <param name="reference">待检查的图片引用。</param>
        /// <returns>身份、版本及元数据完全一致时返回 true。</returns>
        public bool Contains(ImageAssetReference reference)
        {
            // 1、先定位唯一的内容版本；缺失引用不允许自动匹配同名文件。
            if (reference == null || !_images.TryGetValue(
                Tuple.Create(reference.ResourceId, reference.ContentVersion), out var stored))
                return false;

            // 2、拒绝同一内容身份下的冲突元数据。实际字节校验留给资源服务。
            return stored.Format == reference.Format &&
                string.Equals(stored.FileName, reference.FileName, StringComparison.Ordinal) &&
                stored.NativeAspectRatio == reference.NativeAspectRatio;
        }

        /// <summary>检查参考模型引用是否与清单登记一致。</summary>
        /// <param name="reference">待检查的参考模型引用。</param>
        /// <returns>身份、版本及显示元数据一致时返回 true。</returns>
        public bool ContainsReferenceModel(ProjectReferenceModel reference)
        {
            // 先按双标识定位，再核对元数据；不以文件名推断内容身份。
            return reference != null && _referenceModels.TryGetValue(
                Tuple.Create(reference.ResourceId, reference.ContentVersion), out var stored) &&
                stored.HasSameReference(reference);
        }

        /// <summary>按统一资源键查找准确内容版本，不按文件名或最新版本回退。</summary>
        /// <param name="key">待查找的资源联合键。</param>
        /// <param name="descriptor">找到时返回独立只读元数据视图，否则为空。</param>
        /// <returns>登记了准确版本时返回 true。</returns>
        public bool TryGetResource(ProjectResourceKey key, out ProjectResourceDescriptor descriptor)
        {
            // 1、空键没有查找语义，未找到时必须返回空视图。
            if (key == null) throw new ArgumentNullException(nameof(key));
            descriptor = null;
            var lookup = Tuple.Create(key.ResourceId, key.ContentVersion);

            // 2、复用已有分类索引，避免维护第二套可能不同步的资源数据。
            // 原有构造规则已禁止同一资源身份跨类别使用。
            if (_images.TryGetValue(lookup, out var image))
                descriptor = new ProjectResourceDescriptor(image);
            else if (_referenceModels.TryGetValue(lookup, out var referenceModel))
                descriptor = new ProjectResourceDescriptor(referenceModel);

            // 3、没有对应版本时不自动选择其他版本，也不尝试磁盘查找。
            return descriptor != null;
        }

        /// <summary>枚举全部已登记资源的独立只读元数据视图。</summary>
        /// <returns>按资源身份及内容版本稳定排序的列表。</returns>
        public IReadOnlyList<ProjectResourceDescriptor> GetResources()
        {
            // 1、从既有分类索引创建统一视图，不改变原资源清单。
            var images = _images.Values.Select(item => new ProjectResourceDescriptor(item));
            var references = _referenceModels.Values.Select(item => new ProjectResourceDescriptor(item));

            // 2、统一排序，不依赖分类或字典插入顺序，便于后续文件适配。
            return images.Concat(references).OrderBy(item => item.Key.ResourceId)
                .ThenBy(item => item.Key.ContentVersion).ToList().AsReadOnly();
        }

        /// <summary>读取参考模型的只读引用列表。</summary>
        /// <returns>按资源身份及内容版本排序的列表。</returns>
        public IReadOnlyList<ProjectReferenceModel> GetReferenceModels()
        {
            // 稳定排序便于后续文件适配，且不暴露内部字典。
            return _referenceModels.Values.OrderBy(item => item.ResourceId)
                .ThenBy(item => item.ContentVersion).ToList().AsReadOnly();
        }

        /// <summary>返回独立的只读引用列表。</summary>
        /// <returns>按资源身份及版本排序的引用列表。</returns>
        public IReadOnlyList<ImageAssetReference> GetImages()
        {
            // 采用确定性顺序，不依赖字典枚举顺序，也不暴露内部索引。
            return _images.Values.OrderBy(item => item.ResourceId)
                .ThenBy(item => item.ContentVersion).ToList().AsReadOnly();
        }
    }

    /// <summary>
    /// 离线工程文档基础模型：聚合工程信息、工件描述、图形快照、资源索引及工作区选项。
    /// 不是磁盘格式契约，不包含设备运行、视觉执行或临时显示状态。
    /// </summary>
    public sealed class FireflyProject
    {
        /// <summary>工程基础信息。</summary>
        public ProjectInfo Info { get; }

        /// <summary>独立对象文档。</summary>
        public ProjectObjectDocument Objects { get; }

        /// <summary>图片及参考模型资源引用索引。</summary>
        public ProjectResourceManifest Resources { get; }

        /// <summary>离线工件描述及可选参考模型引用。</summary>
        public WorkpieceInfo Workpiece { get; }

        /// <summary>离线编辑显示设置。</summary>
        public ProjectWorkspaceSettings Workspace { get; }

        /// <summary>构造完整的离线工程基础数据候选。</summary>
        /// <param name="info">工程基础信息。</param>
        /// <param name="objects">图形文档快照。</param>
        /// <param name="resources">图片引用索引。</param>
        /// <param name="workspace">编辑显示选项。</param>
        public FireflyProject(ProjectInfo info, ProjectObjectDocument objects,
            ProjectResourceManifest resources, ProjectWorkspaceSettings workspace)
            : this(info, objects, resources, workspace, new WorkpieceInfo())
        {
            // 保留 P1.1 的构造入口，旧调用方获得未填写的工件描述。
        }

        /// <summary>构造包含工件描述的离线工程数据候选。</summary>
        /// <param name="info">工程基础信息。</param>
        /// <param name="objects">图形文档快照。</param>
        /// <param name="resources">资源引用索引。</param>
        /// <param name="workspace">编辑显示选项。</param>
        /// <param name="workpiece">工件描述及可选参考模型引用。</param>
        public FireflyProject(ProjectInfo info, ProjectObjectDocument objects,
            ProjectResourceManifest resources, ProjectWorkspaceSettings workspace, WorkpieceInfo workpiece)
        {
            // 1、先检查各模块存在，避免将部分初始化的候选暴露给编辑器。
            if (info == null) throw new ArgumentNullException(nameof(info));
            if (objects == null) throw new ArgumentNullException(nameof(objects));
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            if (workspace == null) throw new ArgumentNullException(nameof(workspace));
            if (workpiece == null) throw new ArgumentNullException(nameof(workpiece));

            // 2、检查正式对象引用的所有图片内容；尚未选图的草稿可以存在。
            // 此处只检查引用一致性，不声明资源字节已经存在或工程可以运行。
            foreach (var image in objects.GetImageReferences())
            {
                if (!resources.Contains(image))
                    throw new ArgumentException("对象引用的图片内容未登记或元数据不一致。", nameof(resources));
            }

            // 3、工件描述引用的参考模型必须登记于资源清单。
            // 未选择参考模型的新建工程允许存在，但不假定资源已加载。
            if (workpiece.ReferenceModel != null && !resources.ContainsReferenceModel(workpiece.ReferenceModel))
                throw new ArgumentException("参考模型未登记或引用元数据不一致。", nameof(resources));

            // 4、全部通过后发布不可变聚合，后续修改由新候选替换，不改变旧快照。
            Info = info;
            Objects = objects;
            Resources = resources;
            Workspace = workspace;
            Workpiece = workpiece;
        }

        /// <summary>替换工程及工件描述，保留工程身份和其他正式数据。</summary>
        /// <param name="name">新的工程显示名称。</param>
        /// <param name="description">新的工程说明。</param>
        /// <param name="workpiece">新的工件描述。</param>
        /// <returns>验证通过的独立工程候选；原工程保持不变。</returns>
        public FireflyProject WithDescription(string name, string description, WorkpieceInfo workpiece)
        {
            // 1、名称和说明变化不生成新工程身份。
            var info = new ProjectInfo(Info.Id, name, description);

            // 2、复用聚合验证检查新工件引用；失败不改变原工程的任何数据。
            return new FireflyProject(info, Objects, Resources, Workspace, workpiece);
        }

        /// <summary>建立不含任何虚构资源的空白离线工程。</summary>
        /// <param name="name">工程显示名称。</param>
        /// <returns>具有新身份的空工程文档。</returns>
        public static FireflyProject CreateNew(string name)
        {
            // 新身份只在显式新建时生成；空对象和空清单保持引用一致性。
            return new FireflyProject(new ProjectInfo(Guid.NewGuid(), name),
                new ProjectObjectDocument(new IGeometryObject[0]),
                new ProjectResourceManifest(new ImageAssetReference[0]),
                new ProjectWorkspaceSettings());
        }
    }
}
