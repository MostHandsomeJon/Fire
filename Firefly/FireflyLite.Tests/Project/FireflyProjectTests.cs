using System;
using System.Linq;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Project;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Project
{
    /// <summary>离线工程基础模型的身份、快照及引用一致性回归。</summary>
    [TestClass]
    public sealed class FireflyProjectTests
    {
        /// <summary>新建工程具有独立身份，默认不包含虚构对象和资源。</summary>
        [TestMethod]
        public void NewProject_HasIndependentIdentityAndEmptyContent()
        {
            // 创建两个同名工程，确认名称不参与身份判断。
            var first = FireflyProject.CreateNew("  样例  ");
            var second = FireflyProject.CreateNew("样例");
            Assert.AreEqual("样例", first.Info.Name);
            Assert.AreNotEqual(Guid.Empty, first.Info.Id);
            Assert.AreNotEqual(first.Info.Id, second.Info.Id);
            Assert.AreEqual(0, first.Objects.Count);
            Assert.AreEqual(0, first.Resources.Count);
            Assert.IsTrue(first.Workspace.ShowGrid);
        }

        /// <summary>拒绝无效工程身份及名称。</summary>
        [TestMethod]
        public void ProjectInfo_RejectsInvalidIdentityAndName()
        {
            // 分别验证无效身份与无效名称，不隐式生成替代值。
            Assert.ThrowsException<ArgumentException>(() => new ProjectInfo(Guid.Empty, "名称"));
            Assert.ThrowsException<ArgumentException>(() => new ProjectInfo(Guid.NewGuid(), " "));
        }

        /// <summary>对象快照保留顺序及身份，并隔离输入及输出对象修改。</summary>
        [TestMethod]
        public void Document_IsolatesObjectCopiesAndPreservesOrder()
        {
            // 1、生成独立对象文档后修改原对象，正式文档不应改变。
            var point = new PointObject(1, 2, 0);
            var image = new ImageObject();
            var document = new ProjectObjectDocument(new IGeometryObject[] { point, image });
            point.SetPosition(9, 9, 0);

            // 2、读取副本后再次修改，检查后续读取仍为最初内容。
            var snapshot = document.GetSnapshot();
            Assert.AreEqual(point.Id, snapshot[0].Id);
            Assert.AreEqual(image.Id, snapshot[1].Id);
            ((PointObject)snapshot[0]).SetPosition(8, 8, 0);
            Assert.AreEqual(1.0, ((PointObject)document.GetSnapshot()[0]).X);
        }

        /// <summary>重复对象身份不进入工程快照。</summary>
        [TestMethod]
        public void Document_RejectsDuplicateObject()
        {
            // 同一对象的编辑副本具有相同 ID，不能作为两个对象保存。
            var point = new PointObject();
            Assert.ThrowsException<InvalidOperationException>(() =>
                new ProjectObjectDocument(new[] { point, point.CloneForEdit() }));
        }

        /// <summary>图片引用缺失或元数据冲突时拒绝构造工程。</summary>
        [TestMethod]
        public void Project_RejectsMissingOrConflictingImage()
        {
            // 1、建立只有内存引用的离线图片对象，不访问文件。
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var image = new ImageObject();
            image.ReplaceAsset(asset);
            var doc = new ProjectObjectDocument(new IGeometryObject[] { image });
            var info = new ProjectInfo(Guid.NewGuid(), "工程");
            var workspace = new ProjectWorkspaceSettings();

            // 2、缺失版本与同身份的冲突元数据均不得默认为可用资源。
            Assert.ThrowsException<ArgumentException>(() => new FireflyProject(info, doc,
                new ProjectResourceManifest(new ImageAssetReference[0]), workspace));
            var conflict = new ImageAssetReference(asset.ResourceId, asset.ContentVersion, "b.png", ImageAssetFormat.Png);
            Assert.ThrowsException<ArgumentException>(() => new FireflyProject(info, doc,
                new ProjectResourceManifest(new[] { conflict }), workspace));

            // 3、完整的引用索引可以构造离线文档。
            var project = new FireflyProject(info, doc, new ProjectResourceManifest(new[] { asset }), workspace);
            Assert.AreEqual(1, project.Resources.Count);
            Assert.IsTrue(project.Resources.Contains(asset));
        }

        /// <summary>资源索引允许同一资源的不同内容版本，拒绝重复版本。</summary>
        [TestMethod]
        public void Manifest_DistinguishesVersions()
        {
            // 相同文件名不等于相同内容；使用稳定身份与版本联合索引。
            var id = Guid.NewGuid();
            var first = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var second = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var manifest = new ProjectResourceManifest(new[] { first, second });
            Assert.AreEqual(2, manifest.Count);
            Assert.IsTrue(manifest.Contains(first));
            Assert.IsTrue(manifest.Contains(second));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceManifest(new[] { first, first }));
        }
        /// <summary>新建工程允许工件描述及参考资料尚未填写。</summary>
        [TestMethod]
        public void NewProject_WorkpieceStartsUnspecified()
        {
            // 未填写的工件信息不应被隐式替换为测量值或虚构参考文件。
            var project = FireflyProject.CreateNew("工程");
            Assert.AreEqual(string.Empty, project.Workpiece.Name);
            Assert.IsNull(project.Workpiece.LengthMm);
            Assert.IsNull(project.Workpiece.WidthMm);
            Assert.IsNull(project.Workpiece.HeightMm);
            Assert.IsNull(project.Workpiece.ReferenceModel);
            Assert.AreEqual(0, project.Resources.ReferenceModelCount);
        }

        /// <summary>描述尺寸接受未知及有限正数，拒绝非法数字。</summary>
        [TestMethod]
        public void Workpiece_ValidatesOptionalDimensions()
        {
            // 1、允许分阶段填写，保留尚未提供的尺寸。
            var workpiece = new WorkpieceInfo(" 样品 ", " 材料 ", " 蓝 ", lengthMm: 12.5);
            Assert.AreEqual("样品", workpiece.Name);
            Assert.AreEqual("材料", workpiece.Material);
            Assert.AreEqual("蓝", workpiece.Color);
            Assert.AreEqual(12.5, workpiece.LengthMm.Value);
            Assert.IsNull(workpiece.WidthMm);

            // 2、分别覆盖零值、负值和非有限数字。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new WorkpieceInfo(lengthMm: 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new WorkpieceInfo(widthMm: -1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new WorkpieceInfo(heightMm: double.NaN));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new WorkpieceInfo(heightMm: double.PositiveInfinity));
        }

        /// <summary>参考模型显示名称不得冒充文件路径。</summary>
        [TestMethod]
        public void ReferenceModel_RejectsInvalidIdentityAndName()
        {
            // 1、拒绝缺失的稳定身份和内容版本。
            var id = Guid.NewGuid();
            var version = Guid.NewGuid();
            Assert.ThrowsException<ArgumentException>(() => new ProjectReferenceModel(Guid.Empty, version, "a.stl"));
            Assert.ThrowsException<ArgumentException>(() => new ProjectReferenceModel(id, Guid.Empty, "a.stl"));

            // 2、显示名称只允许普通 STL 名称，不允许目录或其他资源格式。
            Assert.ThrowsException<ArgumentException>(() => new ProjectReferenceModel(id, version, "../a.stl"));
            Assert.ThrowsException<ArgumentException>(() => new ProjectReferenceModel(id, version, "a.png"));
            Assert.ThrowsException<ArgumentException>(() => new ProjectReferenceModel(id, version, "a\n.stl"));
            Assert.AreEqual("a.STL", new ProjectReferenceModel(id, version, "a.STL").FileName);
        }

        /// <summary>工程必须明确登记所引用的参考模型内容版本。</summary>
        [TestMethod]
        public void Project_RejectsMissingOrConflictingReferenceModel()
        {
            // 1、使用纯内存元数据建立参考模型，不读取文件。
            var empty = FireflyProject.CreateNew("工程");
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var workpiece = new WorkpieceInfo(referenceModel: reference);
            Assert.ThrowsException<ArgumentException>(() =>
                empty.WithDescription("工程", null, workpiece));

            // 2、相同身份和版本但显示元数据冲突的引用不得通过校验。
            var conflict = new ProjectReferenceModel(reference.ResourceId, reference.ContentVersion, "b.stl");
            var manifest = new ProjectResourceManifest(new ImageAssetReference[0], new[] { conflict });
            Assert.ThrowsException<ArgumentException>(() =>
                new FireflyProject(empty.Info, empty.Objects, manifest, empty.Workspace, workpiece));

            // 3、登记准确的引用后允许构造离线工程候选。
            manifest = new ProjectResourceManifest(new ImageAssetReference[0], new[] { reference });
            var project = new FireflyProject(empty.Info, empty.Objects, manifest, empty.Workspace, workpiece);
            Assert.IsTrue(project.Resources.ContainsReferenceModel(reference));
            Assert.AreEqual(1, project.Resources.ReferenceModelCount);
            Assert.AreEqual(0, project.Resources.Count);
        }

        /// <summary>资源身份空间隔离资源类型，并允许同类型不同内容版本。</summary>
        [TestMethod]
        public void Manifest_RejectsCrossKindIdentityAndDuplicateReference()
        {
            // 1、同一参考资源的两个版本可并存，重复版本不可登记。
            var id = Guid.NewGuid();
            var first = new ProjectReferenceModel(id, Guid.NewGuid(), "a.stl");
            var second = new ProjectReferenceModel(id, Guid.NewGuid(), "a.stl");
            var manifest = new ProjectResourceManifest(new ImageAssetReference[0], new[] { first, second });
            Assert.AreEqual(2, manifest.GetReferenceModels().Count);
            Assert.IsTrue(manifest.ContainsReferenceModel(second));
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectResourceManifest(new ImageAssetReference[0], new[] { first, first }));

            // 2、相同资源 ID 即使版本不同，也不得跨图片和参考模型两种资源类型使用。
            var image = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            Assert.ThrowsException<ArgumentException>(() =>
                new ProjectResourceManifest(new[] { image }, new[] { first }));
        }

        /// <summary>更新描述保留工程身份，并且不修改旧快照。</summary>
        [TestMethod]
        public void Description_ReplacementPreservesIdentityAndOldSnapshot()
        {
            // 1、成功编辑产生新候选，其他不可变模块可以复用。
            var original = FireflyProject.CreateNew("旧名称");
            var edited = original.WithDescription("新名称", "新说明", new WorkpieceInfo("样品"));
            Assert.AreEqual(original.Info.Id, edited.Info.Id);
            Assert.AreEqual("旧名称", original.Info.Name);
            Assert.AreEqual(string.Empty, original.Workpiece.Name);
            Assert.AreEqual("新名称", edited.Info.Name);
            Assert.AreEqual("新说明", edited.Info.Description);
            Assert.AreEqual("样品", edited.Workpiece.Name);
            Assert.AreSame(original.Objects, edited.Objects);
            Assert.AreSame(original.Resources, edited.Resources);

            // 2、失败候选不能污染已经建立的快照。
            Assert.ThrowsException<ArgumentException>(() => edited.WithDescription(" ", null, new WorkpieceInfo()));
            Assert.AreEqual("新名称", edited.Info.Name);
        }

        /// <summary>空白新建工程仅报告可选数据未填写，不产生虚假错误。</summary>
        [TestMethod]
        public void Validation_EmptyDraftHasInformationOnly()
        {
            // 空文档与未选择参考资料是正常的分阶段编辑状态。
            var result = ProjectValidator.Inspect(FireflyProject.CreateNew("新建"));
            Assert.IsFalse(result.HasErrors);
            Assert.AreEqual(0, result.ErrorCount);
            Assert.AreEqual(0, result.WarningCount);
            Assert.AreEqual(2, result.InformationCount);
            CollectionAssert.AreEqual(new[] { ProjectValidationCode.EmptyDocument,
                ProjectValidationCode.NoReferenceModel }, result.Issues.Select(item => item.Code).ToArray());
        }

        /// <summary>缺失的模块一次性报告，依赖检查不产生连锁误报。</summary>
        [TestMethod]
        public void Validation_MissingSectionsAreAggregated()
        {
            // 五个必需模块都缺失，不构造假数据，也不报告不存在的对象或资源。
            var result = ProjectValidator.InspectCandidate(null, null, null, null, null);
            Assert.AreEqual(5, result.ErrorCount);
            Assert.AreEqual(5, result.Issues.Count);
            Assert.IsTrue(result.Issues.All(item => item.Code == ProjectValidationCode.MissingSection));
            CollectionAssert.AreEqual(new[] { "Info", "Objects", "Resources", "Workspace", "Workpiece" },
                result.Issues.Select(item => item.Section).ToArray());
        }

        /// <summary>构造前区分缺失图片版本与相同版本的元数据冲突。</summary>
        [TestMethod]
        public void Validation_DistinguishesMissingAndConflictingImageReferences()
        {
            // 1、同一资源的两个版本分别构成缺失和冲突；清单不允许同名替代。
            var empty = FireflyProject.CreateNew("工程");
            var id = Guid.NewGuid();
            var first = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var second = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var a = new ImageObject();
            var b = new ImageObject();
            a.ReplaceAsset(first);
            b.ReplaceAsset(second);
            var conflict = new ImageAssetReference(id, second.ContentVersion, "b.png", ImageAssetFormat.Png);
            var document = new ProjectObjectDocument(new IGeometryObject[] { a, b });
            var manifest = new ProjectResourceManifest(new[] { conflict });

            // 2、同时取得两个错误的源对象、资源和版本身份，不先构造正式聚合。
            var result = ProjectValidator.InspectCandidate(empty.Info, document, manifest, empty.Workspace, empty.Workpiece);
            var errors = result.Issues.Where(item => item.Severity == ProjectValidationSeverity.Error).ToArray();
            Assert.AreEqual(2, errors.Length);
            Assert.AreEqual(ProjectValidationCode.MissingImageReference, errors[0].Code);
            Assert.AreEqual(a.Id, errors[0].ObjectId.Value);
            Assert.AreEqual(first.ContentVersion, errors[0].ContentVersion.Value);
            Assert.AreEqual(ProjectValidationCode.ConflictingImageReference, errors[1].Code);
            Assert.AreEqual(b.Id, errors[1].ObjectId.Value);
            Assert.AreEqual(id, errors[1].ResourceId.Value);
            Assert.AreEqual(second.ContentVersion, errors[1].ContentVersion.Value);
            Assert.AreEqual(2, document.Count);
        }

        /// <summary>参考资料缺失与元数据冲突明确区分，原聚合保护不放宽。</summary>
        [TestMethod]
        public void Validation_DistinguishesModelReferenceErrors()
        {
            // 1、建立参考资料描述并分别使用空清单和冲突清单。
            var empty = FireflyProject.CreateNew("工程");
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var workpiece = new WorkpieceInfo(referenceModel: reference);
            var missing = ProjectValidator.InspectCandidate(empty.Info, empty.Objects,
                empty.Resources, empty.Workspace, workpiece);
            Assert.AreEqual(ProjectValidationCode.MissingModelReference,
                missing.Issues.Single(item => item.Severity == ProjectValidationSeverity.Error).Code);
            var conflict = new ProjectReferenceModel(reference.ResourceId, reference.ContentVersion, "b.stl");
            var manifest = new ProjectResourceManifest(new ImageAssetReference[0], new[] { conflict });
            var result = ProjectValidator.InspectCandidate(empty.Info, empty.Objects, manifest, empty.Workspace, workpiece);
            var error = result.Issues.Single(item => item.Severity == ProjectValidationSeverity.Error);
            Assert.AreEqual(ProjectValidationCode.ConflictingModelReference, error.Code);
            Assert.AreEqual(reference.ResourceId, error.ResourceId.Value);
            Assert.AreEqual(reference.ContentVersion, error.ContentVersion.Value);

            // 2、构造前诊断并不替代既有正式工程的严格引用检查。
            Assert.ThrowsException<ArgumentException>(() =>
                new FireflyProject(empty.Info, empty.Objects, manifest, empty.Workspace, workpiece));
        }

        /// <summary>对象诊断统一汇总，并保留不同严重级别及草稿状态。</summary>
        [TestMethod]
        public void Validation_AggregatesObjectIssuesWithoutMutation()
        {
            // 1、构造缺失引用、类型待确认、未适配点和无资源图片。
            var empty = FireflyProject.CreateNew("工程");
            var point = new PointObject();
            var missingText = new TextObject();
            var missingId = Guid.NewGuid();
            missingText.SetTextProperties("原稿", missingText.Font, missingText.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(missingId)), missingText.Variables);
            var rectangle = new RectangleObject();
            var uncertainText = new TextObject();
            uncertainText.SetTextProperties("原稿", uncertainText.Font, uncertainText.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(rectangle.Id)), uncertainText.Variables);
            var image = new ImageObject();
            var document = new ProjectObjectDocument(new IGeometryObject[] { point, missingText, uncertainText, rectangle, image });
            var project = new FireflyProject(empty.Info, document, empty.Resources, empty.Workspace);

            // 2、错误和警告分别统计；诊断不删除或重绑定原稿。
            var result = ProjectValidator.Inspect(project);
            Assert.AreEqual(2, result.ErrorCount);
            Assert.AreEqual(1, result.WarningCount);
            Assert.AreEqual(2, result.InformationCount);
            Assert.AreEqual(point.Id, result.Issues[0].ObjectId.Value);
            Assert.AreEqual(ProjectValidationCode.MissingObjectReference, result.Issues[1].Code);
            Assert.AreEqual(missingId, result.Issues[1].ReferenceObjectId.Value);
            Assert.AreEqual(ProjectValidationCode.UnconfirmedObjectReferenceType, result.Issues[2].Code);
            Assert.AreEqual(image.Id, result.Issues[3].ObjectId.Value);
            Assert.AreEqual(5, project.Objects.Count);
        }

        /// <summary>正确引用与未引用旧版本可以共存，不自动清理清单。</summary>
        [TestMethod]
        public void Validation_UnreferencedVersionsAreOnlyInformation()
        {
            // 1、每种资源各保留一个当前版本及一个未引用版本。
            var empty = FireflyProject.CreateNew("工程");
            var current = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var old = new ImageAssetReference(current.ResourceId, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var oldReference = new ProjectReferenceModel(reference.ResourceId, Guid.NewGuid(), "a.stl");
            var image = new ImageObject();
            image.ReplaceAsset(current);
            var other = new ImageObject();
            other.ReplaceAsset(current);
            var document = new ProjectObjectDocument(new IGeometryObject[] { image, other });
            var manifest = new ProjectResourceManifest(new[] { old, current }, new[] { oldReference, reference });
            var project = new FireflyProject(empty.Info, document, manifest, empty.Workspace,
                new WorkpieceInfo(referenceModel: reference));

            // 2、共享资源不重复报错；未引用版本只提示，不删除资源。
            var result = ProjectValidator.Inspect(project);
            Assert.IsFalse(result.HasErrors);
            Assert.AreEqual(0, result.WarningCount);
            Assert.AreEqual(2, result.InformationCount);
            Assert.AreEqual(ProjectValidationCode.UnreferencedImage, result.Issues[0].Code);
            Assert.AreEqual(old.ContentVersion, result.Issues[0].ContentVersion.Value);
            Assert.AreEqual(ProjectValidationCode.UnreferencedModel, result.Issues[1].Code);
            Assert.AreEqual(oldReference.ContentVersion, result.Issues[1].ContentVersion.Value);
            Assert.AreEqual(2, project.Resources.Count);
            Assert.AreEqual(2, project.Resources.ReferenceModelCount);
        }

        /// <summary>引用完整的文档无已知诊断事项，重复检查结果独立且稳定。</summary>
        [TestMethod]
        public void Validation_CompleteMetadataHasNoKnownIssues()
        {
            // 构造一个只含普通图形和已登记参考资料的纯内存工程。
            var empty = FireflyProject.CreateNew("工程");
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var project = new FireflyProject(empty.Info,
                new ProjectObjectDocument(new IGeometryObject[] { new RectangleObject() }),
                new ProjectResourceManifest(new ImageAssetReference[0], new[] { reference }),
                empty.Workspace, new WorkpieceInfo(referenceModel: reference));
            var first = ProjectValidator.Inspect(project);
            var second = ProjectValidator.Inspect(project);
            Assert.AreEqual(0, first.Issues.Count);
            Assert.AreEqual(0, second.Issues.Count);
            Assert.AreNotSame(first, second);
            Assert.ThrowsException<ArgumentNullException>(() => ProjectValidator.Inspect(null));
        }

        /// <summary>统一资源键同时比较身份与版本，并支持字典查询。</summary>
        [TestMethod]
        public void ResourceKey_UsesIdentityAndVersion()
        {
            // 1、相同双标识但不同实例应具有相等性与一致哈希。
            var id = Guid.NewGuid();
            var version = Guid.NewGuid();
            var first = new ProjectResourceKey(id, version);
            var same = new ProjectResourceKey(id, version);
            Assert.AreEqual(first, same);
            Assert.AreEqual(first.GetHashCode(), same.GetHashCode());
            var map = new System.Collections.Generic.Dictionary<ProjectResourceKey, string>();
            map.Add(first, "资料");
            Assert.AreEqual("资料", map[same]);

            // 2、任意标识不同均是独立键；空标识拒绝。
            Assert.AreNotEqual(first, new ProjectResourceKey(id, Guid.NewGuid()));
            Assert.AreNotEqual(first, new ProjectResourceKey(Guid.NewGuid(), version));
            Assert.IsFalse(first.Equals((object)null));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceKey(Guid.Empty, version));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceKey(id, Guid.Empty));
        }

        /// <summary>统一视图保留原有专属元数据，且类别互斥。</summary>
        [TestMethod]
        public void ResourceDescriptor_PreservesTypedReferences()
        {
            // 1、建立两种纯内存资料引用，不读取文件。
            var image = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.svg", ImageAssetFormat.Svg, 2.5);
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl");
            var a = new ProjectResourceDescriptor(image);
            var b = new ProjectResourceDescriptor(reference);

            // 2、检查类别、双标识、原始文件名及专属引用。
            Assert.AreEqual(ProjectResourceKind.Image, a.Kind);
            Assert.AreSame(image, a.Image);
            Assert.IsNull(a.ReferenceModel);
            Assert.AreEqual("a.svg", a.FileName);
            Assert.AreEqual(2.5, a.Image.NativeAspectRatio.Value);
            Assert.AreEqual(image.ResourceId, a.Key.ResourceId);
            Assert.AreEqual(image.ContentVersion, a.Key.ContentVersion);
            Assert.AreEqual(ProjectResourceKind.ReferenceModel, b.Kind);
            Assert.AreSame(reference, b.ReferenceModel);
            Assert.IsNull(b.Image);
            Assert.AreEqual("b.stl", b.FileName);
            Assert.ThrowsException<ArgumentNullException>(() => new ProjectResourceDescriptor((ImageAssetReference)null));
            Assert.ThrowsException<ArgumentNullException>(() => new ProjectResourceDescriptor((ProjectReferenceModel)null));
        }

        /// <summary>同一联合键不等同于元数据一致，所有专属字段均需核对。</summary>
        [TestMethod]
        public void ResourceDescriptor_DetectsConflictingMetadata()
        {
            // 1、逐项变更显示名称、格式与可选原始比例。
            var id = Guid.NewGuid();
            var version = Guid.NewGuid();
            var first = new ProjectResourceDescriptor(new ImageAssetReference(id, version, "a.png", ImageAssetFormat.Png, 2));
            Assert.IsTrue(first.HasSameMetadata(new ProjectResourceDescriptor(
                new ImageAssetReference(id, version, "a.png", ImageAssetFormat.Png, 2))));
            Assert.IsFalse(first.HasSameMetadata(new ProjectResourceDescriptor(
                new ImageAssetReference(id, version, "b.png", ImageAssetFormat.Png, 2))));
            Assert.IsFalse(first.HasSameMetadata(new ProjectResourceDescriptor(
                new ImageAssetReference(id, version, "a.png", ImageAssetFormat.Jpeg, 2))));
            Assert.IsFalse(first.HasSameMetadata(new ProjectResourceDescriptor(
                new ImageAssetReference(id, version, "a.png", ImageAssetFormat.Png))));
            Assert.IsFalse(first.HasSameMetadata(new ProjectResourceDescriptor(
                new ProjectReferenceModel(id, version, "a.stl"))));
            Assert.IsFalse(first.HasSameMetadata(null));

            // 2、参考资料同样要求准确版本及名称。
            var reference = new ProjectResourceDescriptor(new ProjectReferenceModel(id, version, "a.stl"));
            Assert.IsTrue(reference.HasSameMetadata(new ProjectResourceDescriptor(new ProjectReferenceModel(id, version, "a.stl"))));
            Assert.IsFalse(reference.HasSameMetadata(new ProjectResourceDescriptor(new ProjectReferenceModel(id, version, "b.stl"))));
            Assert.IsFalse(reference.HasSameMetadata(new ProjectResourceDescriptor(new ProjectReferenceModel(id, Guid.NewGuid(), "a.stl"))));
        }

        /// <summary>统一查找准确版本，不回退到同名或其他版本。</summary>
        [TestMethod]
        public void Manifest_ResourceLookupDoesNotFallback()
        {
            // 1、构造同名资源的不同版本及另一类别资料。
            var id = Guid.NewGuid();
            var a = new ImageAssetReference(id, Guid.NewGuid(), "same.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(id, Guid.NewGuid(), "same.png", ImageAssetFormat.Png);
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var manifest = new ProjectResourceManifest(new[] { a, b }, new[] { reference });

            // 2、精确查找两种类别，并验证不存在的版本明确返回空。
            Assert.IsTrue(manifest.TryGetResource(new ProjectResourceKey(id, b.ContentVersion), out var found));
            Assert.AreSame(b, found.Image);
            Assert.IsTrue(manifest.TryGetResource(new ProjectResourceKey(reference.ResourceId, reference.ContentVersion), out found));
            Assert.AreSame(reference, found.ReferenceModel);
            Assert.IsFalse(manifest.TryGetResource(new ProjectResourceKey(id, Guid.NewGuid()), out found));
            Assert.IsNull(found);
            Assert.ThrowsException<ArgumentNullException>(() => manifest.TryGetResource(null, out var ignored));
        }

        /// <summary>统一资源清单枚举稳定排序，保留原有计数与分类接口。</summary>
        [TestMethod]
        public void Manifest_ResourceEnumerationIsStableAndCompatible()
        {
            // 1、使用确定身份及版本，以不同插入顺序建立清单。
            var low = new Guid("00000000-0000-0000-0000-000000000001");
            var high = new Guid("00000000-0000-0000-0000-000000000002");
            var a = new ImageAssetReference(high, low, "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(high, high, "a.png", ImageAssetFormat.Png);
            var reference = new ProjectReferenceModel(low, high, "a.stl");
            var manifest = new ProjectResourceManifest(new[] { b, a }, new[] { reference });
            var reversed = new ProjectResourceManifest(new[] { a, b }, new[] { reference });

            // 2、跨类别排序一致；Count 保持只统计图片的既有约定。
            Assert.AreEqual(2, manifest.Count);
            Assert.AreEqual(1, manifest.ReferenceModelCount);
            Assert.AreEqual(3L, manifest.TotalResourceCount);
            var resources = manifest.GetResources();
            CollectionAssert.AreEqual(new[] { low, high, high }, resources.Select(item => item.Key.ResourceId).ToArray());
            CollectionAssert.AreEqual(new[] { high, low, high }, resources.Select(item => item.Key.ContentVersion).ToArray());
            CollectionAssert.AreEqual(resources.Select(item => item.Key).ToArray(),
                reversed.GetResources().Select(item => item.Key).ToArray());
            Assert.IsTrue(manifest.Contains(a));
            Assert.IsTrue(manifest.ContainsReferenceModel(reference));
            Assert.ThrowsException<NotSupportedException>(() =>
                ((System.Collections.Generic.IList<ProjectResourceDescriptor>)resources).Clear());
        }

        /// <summary>空资源清单保留真实空状态，不创建占位资源。</summary>
        [TestMethod]
        public void Manifest_EmptyUnifiedResourceView()
        {
            // 新建工程不含资源；统一查询与旧分类计数保持一致。
            var manifest = FireflyProject.CreateNew("工程").Resources;
            Assert.AreEqual(0L, manifest.TotalResourceCount);
            Assert.AreEqual(0, manifest.GetResources().Count);
            Assert.IsFalse(manifest.TryGetResource(new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid()), out var result));
            Assert.IsNull(result);
        }

        /// <summary>登记隔离输入数组，独立只读流不暴露内部缓冲区。</summary>
        [TestMethod]
        public void ResourceStore_IsolatesBytesAndReadPositions()
        {
            // 1、登记纯内存示例字节后修改输入，验证原始快照不变。
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var bytes = new byte[] { 1, 2, 3 };
            using (var store = new ProjectResourceStore())
            {
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(descriptor, bytes));
                bytes[0] = 99;

                // 2、两个流各有独立位置，均不可写且不公开底层缓冲区。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryOpen(descriptor, out var first));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryOpen(descriptor, out var second));
                using (first)
                using (second)
                {
                    Assert.IsTrue(first.CanRead);
                    Assert.IsTrue(first.CanSeek);
                    Assert.IsFalse(first.CanWrite);
                    Assert.AreEqual(1, first.ReadByte());
                    Assert.AreEqual(0L, second.Position);
                    Assert.AreEqual(1, second.ReadByte());
                    Assert.ThrowsException<NotSupportedException>(() => first.WriteByte(5));
                    Assert.IsFalse(((System.IO.MemoryStream)first).TryGetBuffer(out var ignored));
                }
                Assert.AreEqual(3L, store.TotalBytes);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>同一资源的不同内容版本独立读取，重复登记不覆盖。</summary>
        [TestMethod]
        public void ResourceStore_PreservesExactVersions()
        {
            // 同名资源的两个版本独立登记；冲突写入不得改变已有内容。
            var id = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            using (var store = new ProjectResourceStore())
            {
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(a, new byte[] { 1 }));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(b, new byte[] { 2 }));
                Assert.AreEqual(ProjectResourceStoreStatus.VersionConflict, store.Register(a, new byte[] { 9 }));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryOpen(a, out var first));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryOpen(b, out var second));
                using (first)
                using (second)
                {
                    Assert.AreEqual(1, first.ReadByte());
                    Assert.AreEqual(2, second.ReadByte());
                }
                Assert.AreEqual(2L, store.TotalBytes);
                Assert.AreEqual(2, store.VersionCount);
            }
        }

        /// <summary>读取失败时区分身份、版本、类别及元数据问题。</summary>
        [TestMethod]
        public void ResourceStore_ReportsExactLookupFailures()
        {
            // 构造相同身份不同版本、同版本不同元数据及跨类别候选。
            var id = Guid.NewGuid();
            var version = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, version, "a.png", ImageAssetFormat.Png));
            var missing = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), version, "a.png", ImageAssetFormat.Png));
            var otherVersion = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var conflict = new ProjectResourceDescriptor(new ImageAssetReference(id, version, "b.png", ImageAssetFormat.Png));
            var otherKind = new ProjectResourceDescriptor(new ProjectReferenceModel(id, Guid.NewGuid(), "a.stl"));
            using (var store = new ProjectResourceStore())
            {
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(a, new byte[] { 1 }));
                Assert.AreEqual(ProjectResourceStoreStatus.NotFound, store.TryOpen(missing, out var stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, store.TryOpen(otherVersion, out stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ProjectResourceStoreStatus.MetadataMismatch, store.TryOpen(conflict, out stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ProjectResourceStoreStatus.KindConflict, store.TryOpen(otherKind, out stream));
                Assert.IsNull(stream);
                Assert.AreEqual(ProjectResourceStoreStatus.KindConflict, store.Register(otherKind, new byte[] { 1 }));
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>单项、总字节及版本容量均在复制前检查，失败不改变计数。</summary>
        [TestMethod]
        public void ResourceStore_EnforcesAllCapacityLimits()
        {
            // 使用小容量策略覆盖边界，不需要分配大文件。
            var a = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            var b = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl"));
            var c = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "c.stl"));
            using (var store = new ProjectResourceStore(new ProjectResourceLimits(4, 6, 2)))
            {
                Assert.AreEqual(ProjectResourceStoreStatus.LimitExceeded, store.Register(a, new byte[5]));
                Assert.AreEqual(0L, store.TotalBytes);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(a, new byte[4]));
                Assert.AreEqual(ProjectResourceStoreStatus.LimitExceeded, store.Register(b, new byte[3]));
                Assert.AreEqual(4L, store.TotalBytes);
                Assert.AreEqual(1, store.VersionCount);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(b, new byte[1]));
                Assert.AreEqual(ProjectResourceStoreStatus.LimitExceeded, store.Register(c, new byte[1]));
                Assert.AreEqual(5L, store.TotalBytes);
                Assert.AreEqual(2, store.VersionCount);
            }
        }

        /// <summary>无效输入与无效容量策略明确拒绝，不生成占位内容。</summary>
        [TestMethod]
        public void ResourceStore_RejectsInvalidInputs()
        {
            var a = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            // 1、非法策略不允许构造。
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ProjectResourceLimits(0, 10, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ProjectResourceLimits(5, 4, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ProjectResourceLimits(5, 5, 0));
            using (var store = new ProjectResourceStore())
            {
                // 2、空字节和空元数据不得进入仓库。
                Assert.AreEqual(ProjectResourceStoreStatus.InvalidContent, store.Register(a, null));
                Assert.AreEqual(ProjectResourceStoreStatus.InvalidContent, store.Register(a, new byte[0]));
                Assert.ThrowsException<ArgumentNullException>(() => store.Register(null, new byte[] { 1 }));
                Assert.ThrowsException<ArgumentNullException>(() => store.TryOpen(null, out var ignored));
                Assert.AreEqual(0, store.VersionCount);
                Assert.AreEqual(0L, store.TotalBytes);
            }
        }

        /// <summary>释放后拒绝访问，已打开的独立流仍可读取。</summary>
        [TestMethod]
        public void ResourceStore_DisposalPreservesExistingReadStream()
        {
            // 1、取得流后释放仓库，重复释放不得抛出异常。
            var descriptor = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            var store = new ProjectResourceStore();
            Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(descriptor, new byte[] { 7, 8 }));
            Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryOpen(descriptor, out var stream));
            store.Dispose();
            store.Dispose();

            // 2、旧流的生命周期由调用者独立管理；仓库不能继续访问。
            using (stream)
            {
                Assert.AreEqual(7, stream.ReadByte());
                Assert.AreEqual(8, stream.ReadByte());
            }
            Assert.ThrowsException<ObjectDisposedException>(() => store.Register(descriptor, new byte[] { 9 }));
            Assert.ThrowsException<ObjectDisposedException>(() => store.TryOpen(descriptor, out var ignored));
            Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = store.TotalBytes; });
            Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = store.VersionCount; });
        }

        /// <summary>并发重复登记只能有一次成功，容量统计保持一致。</summary>
        [TestMethod]
        public void ResourceStore_ConcurrentRegistrationHasSingleWinner()
        {
            // 并发任务使用同一个不可变输入内容，避免测试自身产生数组竞争。
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var results = new ProjectResourceStoreStatus[16];
            var bytes = new byte[] { 1, 2 };
            using (var store = new ProjectResourceStore())
            {
                System.Threading.Tasks.Parallel.For(0, results.Length, index =>
                    results[index] = store.Register(descriptor, bytes));
                Assert.AreEqual(1, results.Count(item => item == ProjectResourceStoreStatus.Ready));
                Assert.AreEqual(15, results.Count(item => item == ProjectResourceStoreStatus.VersionConflict));
                Assert.AreEqual(2L, store.TotalBytes);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>使用标准已知向量验证 SHA-256 和长度，而非只比较同一实现的输出。</summary>
        [TestMethod]
        public void ResourceDigest_MatchesKnownSha256Vector()
        {
            // SHA-256("abc") 的公开标准测试向量，明确核对完整 64 字符摘要。
            var digest = ProjectResourceDigest.Compute(new byte[] { 97, 98, 99 });
            Assert.AreEqual(3L, digest.ByteLength);
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", digest.Sha256);
            Assert.IsTrue(digest.HasSameContent(new ProjectResourceDigest(3, digest.Sha256.ToUpperInvariant())));
            Assert.IsFalse(digest.HasSameContent(new ProjectResourceDigest(4, digest.Sha256)));
        }

        /// <summary>非法长度、摘要文本以及空资源内容均明确拒绝。</summary>
        [TestMethod]
        public void ResourceDigest_RejectsMalformedDeclarations()
        {
            // 检查长度、文本字符及字节输入，不将异常声明规范化成合法摘要。
            var hex = new string('a', 64);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ProjectResourceDigest(0, hex));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceDigest(1, null));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceDigest(1, hex.Substring(1)));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceDigest(1, new string('g', 64)));
            Assert.ThrowsException<ArgumentException>(() => new ProjectResourceDigest(1, " " + hex.Substring(1)));
            Assert.ThrowsException<ArgumentNullException>(() => ProjectResourceDigest.Compute(null));
            Assert.ThrowsException<ArgumentException>(() => ProjectResourceDigest.Compute(new byte[0]));
        }

        /// <summary>外部声明不匹配时拒绝登记，随后正确登记仍可成功。</summary>
        [TestMethod]
        public void ResourceStore_VerifiedRegistrationIsAtomic()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var bytes = new byte[] { 97, 98, 99 };
            var expected = ProjectResourceDigest.Compute(bytes);
            using (var store = new ProjectResourceStore())
            {
                // 1、同摘要不同长度，以及同长度不同摘要分别返回明确状态。
                Assert.AreEqual(ProjectResourceStoreStatus.ContentLengthMismatch, store.RegisterVerified(
                    descriptor, bytes, new ProjectResourceDigest(4, expected.Sha256)));
                Assert.AreEqual(ProjectResourceStoreStatus.ContentDigestMismatch, store.RegisterVerified(
                    descriptor, bytes, ProjectResourceDigest.Compute(new byte[] { 97, 98, 100 })));
                Assert.ThrowsException<ArgumentNullException>(() => store.RegisterVerified(descriptor, bytes, null));
                Assert.AreEqual(0, store.VersionCount);
                Assert.AreEqual(0L, store.TotalBytes);
                Assert.AreEqual(ProjectResourceStoreStatus.NotFound, store.TryGetDigest(descriptor, out var missing));
                Assert.IsNull(missing);

                // 2、失败没有占用身份、版本或容量，正确内容可以继续登记。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.RegisterVerified(descriptor, bytes, expected));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryGetDigest(descriptor, out var saved));
                Assert.IsTrue(expected.HasSameContent(saved));
                Assert.AreEqual(1, store.VersionCount);
                Assert.AreEqual(3L, store.TotalBytes);
            }
        }

        /// <summary>普通登记摘要从独占副本生成，后续输入修改不影响内容及摘要。</summary>
        [TestMethod]
        public void ResourceStore_DigestMatchesIsolatedContent()
        {
            var descriptor = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            var bytes = new byte[] { 1, 2, 3 };
            var expected = ProjectResourceDigest.Compute(bytes);
            using (var store = new ProjectResourceStore())
            {
                // 1、登记后修改调用者数组，检查保存的摘要及重新计算的结果。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(descriptor, bytes));
                bytes[0] = 99;
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryGetDigest(descriptor, out var actual));
                Assert.IsTrue(expected.HasSameContent(actual));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.VerifyContent(descriptor));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.VerifyContent(descriptor, expected));

                // 2、不同外部声明应被识别，且不修改仓库内容。
                Assert.AreEqual(ProjectResourceStoreStatus.ContentDigestMismatch,
                    store.VerifyContent(descriptor, ProjectResourceDigest.Compute(bytes)));
                Assert.AreEqual(ProjectResourceStoreStatus.ContentLengthMismatch,
                    store.VerifyContent(descriptor, new ProjectResourceDigest(2, expected.Sha256)));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryOpen(descriptor, out var stream));
                using (stream) Assert.AreEqual(1, stream.ReadByte());
                Assert.AreEqual(3L, store.TotalBytes);
            }
        }

        /// <summary>相同字节的不同版本独立存在，摘要不替代资源联合键。</summary>
        [TestMethod]
        public void ResourceStore_SameDigestDoesNotMergeVersions()
        {
            // 同一资源的两个准确版本均登记相同字节，不进行隐式合并或去重。
            var id = Guid.NewGuid();
            var first = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var second = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            using (var store = new ProjectResourceStore())
            {
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(first, new byte[] { 1 }));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(second, new byte[] { 1 }));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryGetDigest(first, out var a));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.TryGetDigest(second, out var b));
                Assert.IsTrue(a.HasSameContent(b));
                Assert.AreNotEqual(first.Key, second.Key);
                Assert.AreEqual(2, store.VersionCount);
                Assert.AreEqual(2L, store.TotalBytes);
            }
        }

        /// <summary>摘要查询和完整性检查沿用精确定位，不泄露其他版本摘要。</summary>
        [TestMethod]
        public void ResourceStore_DigestLookupPreservesFailureSemantics()
        {
            var id = Guid.NewGuid();
            var version = Guid.NewGuid();
            var first = new ProjectResourceDescriptor(new ImageAssetReference(id, version, "a.png", ImageAssetFormat.Png));
            var conflict = new ProjectResourceDescriptor(new ImageAssetReference(id, version, "b.png", ImageAssetFormat.Png));
            var missing = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var kind = new ProjectResourceDescriptor(new ProjectReferenceModel(id, version, "a.stl"));
            using (var store = new ProjectResourceStore())
            {
                // 1、检查各失败类别及空输出。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(first, new byte[] { 1 }));
                Assert.AreEqual(ProjectResourceStoreStatus.MetadataMismatch, store.TryGetDigest(conflict, out var digest));
                Assert.IsNull(digest);
                Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, store.TryGetDigest(missing, out digest));
                Assert.IsNull(digest);
                Assert.AreEqual(ProjectResourceStoreStatus.KindConflict, store.VerifyContent(kind));
                Assert.AreEqual(ProjectResourceStoreStatus.MetadataMismatch, store.VerifyContent(conflict));
                Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, store.VerifyContent(missing));

                // 2、释放后不允许取得摘要或继续验证。
                store.Dispose();
                Assert.ThrowsException<ObjectDisposedException>(() => store.TryGetDigest(first, out var ignored));
                Assert.ThrowsException<ObjectDisposedException>(() => store.VerifyContent(first));
            }
        }

        /// <summary>带摘要登记保留原有容量及重复版本约束。</summary>
        [TestMethod]
        public void ResourceStore_VerifiedRegistrationRespectsExistingLimits()
        {
            var first = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            var second = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl"));
            var bytes = new byte[] { 1, 2 };
            var expected = ProjectResourceDigest.Compute(bytes);
            using (var store = new ProjectResourceStore(new ProjectResourceLimits(2, 2, 1)))
            {
                // 即使声明正确也不能突破容量限制或覆盖已登记版本。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.RegisterVerified(first, bytes, expected));
                Assert.AreEqual(ProjectResourceStoreStatus.VersionConflict, store.RegisterVerified(first, bytes, expected));
                Assert.AreEqual(ProjectResourceStoreStatus.LimitExceeded, store.RegisterVerified(second, bytes, expected));
                Assert.AreEqual(1, store.VersionCount);
                Assert.AreEqual(2L, store.TotalBytes);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.VerifyContent(first, expected));
            }
        }

        /// <summary>正式清单与对象引用均保护，未登记到清单的仓库版本才可能成为候选。</summary>
        [TestMethod]
        public void UsageAudit_ProtectsManifestAndDocument()
        {
            var empty = FireflyProject.CreateNew("工程");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png);
            var extra = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "extra.stl"));
            var image = new ImageObject();
            image.ReplaceAsset(a);
            var project = new FireflyProject(empty.Info, new ProjectObjectDocument(new[] { image }),
                new ProjectResourceManifest(new[] { a, b }), empty.Workspace);
            using (var store = new ProjectResourceStore())
            {
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1 });
                store.Register(new ProjectResourceDescriptor(b), new byte[] { 2 });
                store.Register(extra, new byte[] { 3 });
                // 1、默认不声明完整范围，即使没有问题也不列出候选。
                var partial = ProjectResourceUsageAudit.Inspect(project, null, new ObjectEditSession[0],
                    new ProjectResourceDescriptor[0], store);
                Assert.IsFalse(partial.CanReviewCandidates);
                Assert.AreEqual(0, partial.Candidates.Count);

                // 2、完整范围声明下，正式清单保留，候选只包含额外版本。
                var report = ProjectResourceUsageAudit.Inspect(project, null, new ObjectEditSession[0],
                    new ProjectResourceDescriptor[0], store, true);
                Assert.IsTrue(report.CanReviewCandidates);
                Assert.AreEqual(ProjectResourceUsage.Manifest | ProjectResourceUsage.Document,
                    report.Entries.Single(item => item.Resource.Key.ResourceId == a.ResourceId).Usage);
                Assert.AreEqual(ProjectResourceUsage.Manifest,
                    report.Entries.Single(item => item.Resource.Key.ResourceId == b.ResourceId).Usage);
                Assert.AreEqual(extra.Key, report.Candidates.Single().Key);
                Assert.AreEqual(3, store.VersionCount);
                Assert.AreEqual(3L, store.TotalBytes);
            }
        }

        /// <summary>撤销重做及未应用草稿保护各自准确版本。</summary>
        [TestMethod]
        public void UsageAudit_ProtectsHistoryAndDraftVersions()
        {
            var project = FireflyProject.CreateNew("工程");
            var id = Guid.NewGuid();
            var a = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var c = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var image = new ImageObject();
            image.ReplaceAsset(a);
            var editing = new ObjectCollection();
            editing.Add(image);
            var applied = editing.BeginEdit(image.Id);
            ((ImageObject)applied.Draft).ReplaceAsset(b);
            Assert.IsTrue(editing.TryApply(applied));
            Assert.IsTrue(editing.TryUndo());
            var draft = editing.BeginEdit(image.Id);
            ((ImageObject)draft.Draft).ReplaceAsset(c);
            using (var store = new ProjectResourceStore())
            {
                // 当前 a、重做 b、未应用草稿 c 均应受保护。
                foreach (var asset in new[] { a, b, c })
                    store.Register(new ProjectResourceDescriptor(asset), new byte[] { 1 });
                var report = ProjectResourceUsageAudit.Inspect(project, editing, new[] { applied, draft },
                    new ProjectResourceDescriptor[0], store, true);
                Assert.IsTrue(report.CanReviewCandidates);
                Assert.AreEqual(0, report.Candidates.Count);
                Assert.AreEqual(ProjectResourceUsage.EditingAndHistory,
                    report.Entries.Single(item => item.Resource.Key.ContentVersion == b.ContentVersion).Usage);
                Assert.AreEqual(ProjectResourceUsage.Draft,
                    report.Entries.Single(item => item.Resource.Key.ContentVersion == c.ContentVersion).Usage);
                Assert.IsTrue(editing.CanRedo);
            }
        }

        /// <summary>宿主额外引用与工件描述共同保护参考资料，版本不回退。</summary>
        [TestMethod]
        public void UsageAudit_ProtectsReferenceModelAndAdditional()
        {
            var empty = FireflyProject.CreateNew("工程");
            var a = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var b = new ProjectResourceDescriptor(new ProjectReferenceModel(a.ResourceId, Guid.NewGuid(), "a.stl"));
            var project = new FireflyProject(empty.Info, empty.Objects,
                new ProjectResourceManifest(new ImageAssetReference[0], new[] { a }), empty.Workspace,
                new WorkpieceInfo(referenceModel: a));
            using (var store = new ProjectResourceStore())
            {
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1 });
                store.Register(b, new byte[] { 2 });
                var report = ProjectResourceUsageAudit.Inspect(project, null, new ObjectEditSession[0], new[] { b }, store, true);
                Assert.AreEqual(0, report.Candidates.Count);
                Assert.AreEqual(ProjectResourceUsage.Manifest | ProjectResourceUsage.Document,
                    report.Entries.Single(item => item.Resource.Key.ContentVersion == a.ContentVersion).Usage);
                Assert.AreEqual(ProjectResourceUsage.Additional,
                    report.Entries.Single(item => item.Resource.Key.Equals(b.Key)).Usage);
            }
        }

        /// <summary>缺失、冲突引用均阻止候选输出，不修改原数据。</summary>
        [TestMethod]
        public void UsageAudit_RejectsCandidatesOnReferenceIssues()
        {
            var project = FireflyProject.CreateNew("工程");
            var id = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var conflict = new ProjectResourceDescriptor(new ImageAssetReference(id, a.Key.ContentVersion, "b.png", ImageAssetFormat.Png));
            var missing = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var cross = new ProjectResourceDescriptor(new ProjectReferenceModel(id, Guid.NewGuid(), "a.stl"));
            var extra = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl"));
            using (var store = new ProjectResourceStore())
            {
                store.Register(a, new byte[] { 1 });
                store.Register(extra, new byte[] { 2 });
                var report = ProjectResourceUsageAudit.Inspect(project, null, new ObjectEditSession[0],
                    new[] { conflict, missing, cross }, store, true);
                CollectionAssert.AreEqual(new[] { ProjectResourceUsageIssueKind.MetadataConflict,
                    ProjectResourceUsageIssueKind.MissingVersion, ProjectResourceUsageIssueKind.KindConflict },
                    report.Issues.Select(item => item.Kind).ToArray());
                Assert.IsFalse(report.CanReviewCandidates);
                Assert.AreEqual(0, report.Candidates.Count);
                Assert.IsTrue(report.Entries.Single(item => item.Resource.Key.Equals(a.Key)).IsReferenced);
                Assert.AreEqual(2, store.VersionCount);
            }
        }

        /// <summary>草稿范围必须明确，不接受其他编辑集合的会话。</summary>
        [TestMethod]
        public void UsageAudit_RejectsInvalidScopeInputs()
        {
            var project = FireflyProject.CreateNew("工程");
            var editing = new ObjectCollection();
            var other = new ObjectCollection();
            var image = new ImageObject();
            other.Add(image);
            using (var store = new ProjectResourceStore())
            {
                Assert.ThrowsException<ArgumentNullException>(() => ProjectResourceUsageAudit.Inspect(
                    project, editing, null, new ProjectResourceDescriptor[0], store));
                Assert.ThrowsException<ArgumentException>(() => ProjectResourceUsageAudit.Inspect(
                    project, editing, new[] { other.BeginEdit(image.Id) }, new ProjectResourceDescriptor[0], store, true));
                Assert.ThrowsException<ArgumentException>(() => ProjectResourceUsageAudit.Inspect(
                    project, editing, new ObjectEditSession[0], new ProjectResourceDescriptor[] { null }, store, true));
            }
        }

        /// <summary>仓库元数据枚举与旧报告均为独立只读快照。</summary>
        [TestMethod]
        public void UsageAudit_SnapshotIsReadOnlyAndNotLive()
        {
            var project = FireflyProject.CreateNew("工程");
            var a = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            var b = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl"));
            using (var store = new ProjectResourceStore())
            {
                store.Register(a, new byte[] { 1 });
                var inventory = store.GetResources();
                var report = ProjectResourceUsageAudit.Inspect(project, null, new ObjectEditSession[0],
                    new ProjectResourceDescriptor[0], store, true);
                store.Register(b, new byte[] { 2 });
                Assert.AreEqual(1, inventory.Count);
                Assert.AreEqual(1, report.Candidates.Count);
                Assert.AreEqual(2, store.GetResources().Count);
                Assert.ThrowsException<NotSupportedException>(() =>
                    ((System.Collections.Generic.IList<ProjectResourceDescriptor>)inventory).Clear());
                Assert.ThrowsException<NotSupportedException>(() =>
                    ((System.Collections.Generic.IList<ProjectResourceDescriptor>)report.Candidates).Clear());
            }
        }

        /// <summary>正式清单和额外资料均校验内容，额外资料不是删除候选。</summary>
        [TestMethod]
        public void IntegrityReport_VerifiesListedAndUnlistedResources()
        {
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl");
            var extra = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "c.png", ImageAssetFormat.Png));
            var manifest = new ProjectResourceManifest(new[] { a }, new[] { b });
            using (var store = new ProjectResourceStore())
            {
                // 1、登记两类正式资料和一个额外版本，仅使用人工字节。
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1 });
                store.Register(new ProjectResourceDescriptor(b), new byte[] { 2 });
                store.Register(extra, new byte[] { 3 });
                var report = store.InspectManifest(manifest);

                // 2、所有资源均核对成功；额外资料单独计数且不清理。
                Assert.IsFalse(report.HasErrors);
                Assert.AreEqual(2, report.ListedCount);
                Assert.AreEqual(1, report.UnlistedCount);
                Assert.AreEqual(extra.Key, report.Entries.Last().Resource.Key);
                Assert.IsFalse(report.Entries.Last().IsListed);
                Assert.IsTrue(report.Entries.All(item => item.Status == ProjectResourceStoreStatus.Ready));
                Assert.AreEqual(3, store.VersionCount);
                Assert.AreEqual(3L, store.TotalBytes);
            }
        }

        /// <summary>一次报告缺失身份、版本、类别及元数据冲突，不在首个错误处停止。</summary>
        [TestMethod]
        public void IntegrityReport_AggregatesDistinctLookupFailures()
        {
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png);
            var c = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "c.png", ImageAssetFormat.Png);
            var d = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "d.stl");
            var manifest = new ProjectResourceManifest(new[] { a, b, c }, new[] { d });
            using (var store = new ProjectResourceStore())
            {
                // 1、a 完全缺失；b 只有另一版本；c 同键不同名称；d 的身份被另一类别占用。
                store.Register(new ProjectResourceDescriptor(new ImageAssetReference(b.ResourceId, Guid.NewGuid(), b.FileName, b.Format)), new byte[] { 1 });
                store.Register(new ProjectResourceDescriptor(new ImageAssetReference(c.ResourceId, c.ContentVersion, "other.png", c.Format)), new byte[] { 2 });
                store.Register(new ProjectResourceDescriptor(new ImageAssetReference(d.ResourceId, Guid.NewGuid(), "d.png", ImageAssetFormat.Png)), new byte[] { 3 });
                var report = store.InspectManifest(manifest);
                var listed = report.Entries.Where(item => item.IsListed).ToDictionary(item => item.Resource.Key.ResourceId);

                // 2、四个正式错误均精确定位，两个额外版本仍被单独检查。
                Assert.AreEqual(4, report.ErrorCount);
                Assert.AreEqual(4, report.ListedCount);
                Assert.AreEqual(2, report.UnlistedCount);
                Assert.AreEqual(ProjectResourceStoreStatus.NotFound, listed[a.ResourceId].Status);
                Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, listed[b.ResourceId].Status);
                Assert.AreEqual(ProjectResourceStoreStatus.MetadataMismatch, listed[c.ResourceId].Status);
                Assert.AreEqual(ProjectResourceStoreStatus.KindConflict, listed[d.ResourceId].Status);
                Assert.AreEqual(3, store.VersionCount);
            }
        }

        /// <summary>空清单和报告快照遵循真实空状态、只读及释放边界。</summary>
        [TestMethod]
        public void IntegrityReport_EmptyAndSnapshotSemantics()
        {
            var manifest = FireflyProject.CreateNew("工程").Resources;
            var asset = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl"));
            using (var store = new ProjectResourceStore())
            {
                // 1、空仓库不虚构检查项；报告独立于后续登记。
                var empty = store.InspectManifest(manifest);
                Assert.AreEqual(0, empty.Entries.Count);
                Assert.IsFalse(empty.HasErrors);
                store.Register(asset, new byte[] { 1 });
                var next = store.InspectManifest(manifest);
                Assert.AreEqual(0, empty.Entries.Count);
                Assert.AreEqual(1, next.UnlistedCount);
                Assert.IsFalse(next.HasErrors);
                Assert.ThrowsException<NotSupportedException>(() =>
                    ((System.Collections.Generic.IList<ProjectResourceIntegrityEntry>)next.Entries).Clear());

                // 2、空清单参数及已释放仓库均明确拒绝。
                Assert.ThrowsException<ArgumentNullException>(() => store.InspectManifest(null));
                store.Dispose();
                Assert.ThrowsException<ObjectDisposedException>(() => store.InspectManifest(manifest));
                Assert.AreEqual(1, next.Entries.Count);
            }
        }

        /// <summary>完整性检查和引用生命周期分析的语义保持分离。</summary>
        [TestMethod]
        public void IntegrityReport_DoesNotAuthorizeResourceCleanup()
        {
            var project = FireflyProject.CreateNew("工程");
            var asset = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            using (var store = new ProjectResourceStore())
            {
                // 已登记但未列入清单的资源仍被宿主额外引用保护。
                store.Register(asset, new byte[] { 1 });
                var integrity = store.InspectManifest(project.Resources);
                Assert.AreEqual(1, integrity.UnlistedCount);
                Assert.IsFalse(integrity.HasErrors);
                var usage = ProjectResourceUsageAudit.Inspect(project, null, new ObjectEditSession[0], new[] { asset }, store, true);
                Assert.AreEqual(0, usage.Candidates.Count);
                Assert.AreEqual(ProjectResourceUsage.Additional, usage.Entries.Single().Usage);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>规范资源名称只由双 GUID 生成，能够无损恢复准确键。</summary>
        [TestMethod]
        public void PackageLayout_ResourcePathUsesExactIdentity()
        {
            var id = new Guid("abcdef01-2345-6789-abcd-ef0123456789");
            var version = new Guid("abcdef02-2345-6789-abcd-ef0123456789");
            var key = new ProjectResourceKey(id, version);
            var path = ProjectPackageLayout.GetResourcePath(key);
            Assert.AreEqual("assets/abcdef0123456789abcdef0123456789/abcdef0223456789abcdef0123456789.bin", path);
            Assert.IsTrue(ProjectPackageLayout.TryGetResourceKey(path, out var restored));
            Assert.AreEqual(key, restored);
            Assert.ThrowsException<ArgumentNullException>(() => ProjectPackageLayout.GetResourcePath(null));
        }

        /// <summary>拒绝资源路径别名、额外层级、绝对路径和无效标识。</summary>
        [TestMethod]
        public void PackageLayout_RejectsNoncanonicalNames()
        {
            var path = ProjectPackageLayout.GetResourcePath(new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid()));
            foreach (var invalid in new[] { null, "", "/" + path, "../" + path,
                path.Replace('/', '\\'), path.ToUpperInvariant(), path.Replace("assets/", "assets/./"),
                path + "/", path + ".bin", "assets/" + new string('0', 32) + path.Substring(39) })
            {
                // 不修复非规范名称；失败时不发布任何资源键。
                Assert.IsFalse(ProjectPackageLayout.TryGetResourceKey(invalid, out var key));
                Assert.IsNull(key);
            }
        }

        /// <summary>空工程也包含四项元数据，目录结果独立且只读。</summary>
        [TestMethod]
        public void PackageDirectory_EmptyProjectHasRequiredMetadata()
        {
            var entries = PackageMetadataEntries();
            var directory = new ProjectPackageDirectory(entries.Reverse());
            directory.ValidateManifest(FireflyProject.CreateNew("工程").Resources);
            Assert.AreEqual(4, directory.Entries.Count);
            Assert.AreEqual(0, directory.ResourceCount);
            Assert.AreEqual(0L, directory.ResourceBytes);
            Assert.AreEqual(4L, directory.MetadataBytes);
            Assert.AreEqual(ProjectPackageLayout.FormatEntry, directory.Entries[0].Name);
            Assert.ThrowsException<NotSupportedException>(() =>
                ((System.Collections.Generic.IList<ProjectPackageEntry>)directory.Entries).Clear());
            entries[0] = null;
            Assert.AreEqual(4, directory.Entries.Count);
        }

        /// <summary>必需元数据、唯一条目及严格名称规则不能绕过。</summary>
        [TestMethod]
        public void PackageDirectory_RejectsInvalidDirectoryDeclarations()
        {
            var entries = PackageMetadataEntries();
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Take(3)));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new[] { entries[0] })));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new[] { new ProjectPackageEntry("assets/", 1) })));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new[] { new ProjectPackageEntry("PROJECT.JSON", 1) })));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new ProjectPackageEntry[] { null })));
            Assert.ThrowsException<ArgumentException>(() => new ProjectPackageEntry("", 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ProjectPackageEntry("format.json", 0));
        }

        /// <summary>目录预检限制声明解压长度、资源总量及数量。</summary>
        [TestMethod]
        public void PackageDirectory_EnforcesDeclaredCapacity()
        {
            var entries = PackageMetadataEntries();
            var first = ProjectPackageLayout.GetResourcePath(new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid()));
            var second = ProjectPackageLayout.GetResourcePath(new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid()));
            var limits = new ProjectResourceLimits(4, 6, 2);
            // 1、超大声明拒绝，无需分配相应字节。
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new[] { new ProjectPackageEntry(first, long.MaxValue) }), limits));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new[] { new ProjectPackageEntry(first, 4), new ProjectPackageEntry(second, 3) }), limits));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Concat(new[] { new ProjectPackageEntry(first, 1), new ProjectPackageEntry(second, 1) }), new ProjectResourceLimits(4, 6, 1)));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageDirectory(entries.Select(item => item.Name == ProjectPackageLayout.FormatEntry ? new ProjectPackageEntry(item.Name, ProjectPackageLayout.MaxFormatBytes + 1L) : item)));
            // 2、准确边界可通过，元数据容量与资源分开统计。
            var directory = new ProjectPackageDirectory(entries.Concat(new[] { new ProjectPackageEntry(first, 4), new ProjectPackageEntry(second, 2) }), limits);
            Assert.AreEqual(6L, directory.ResourceBytes);
            Assert.AreEqual(2, directory.ResourceCount);
        }

        /// <summary>清单必须与目录准确版本集合一致，不因数量相同而自动替换。</summary>
        [TestMethod]
        public void PackageDirectory_MatchesManifestByExactVersion()
        {
            var image = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var model = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var manifest = new ProjectResourceManifest(new[] { image }, new[] { model });
            var entries = PackageMetadataEntries().Concat(manifest.GetResources().Select(resource =>
                new ProjectPackageEntry(ProjectPackageLayout.GetResourcePath(resource.Key), 1))).ToArray();
            var directory = new ProjectPackageDirectory(entries);
            directory.ValidateManifest(manifest);
            // 相同身份和名称但不同版本，不允许回退或替换。
            var different = new ProjectReferenceModel(model.ResourceId, Guid.NewGuid(), model.FileName);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => directory.ValidateManifest(new ProjectResourceManifest(new[] { image }, new[] { different })));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => directory.ValidateManifest(new ProjectResourceManifest(new[] { image })));
            Assert.ThrowsException<ArgumentNullException>(() => directory.ValidateManifest(null));
        }

        /// <summary>构造最小的四项元数据长度声明，不代表真实 JSON 内容。</summary>
        /// <returns>独立测试目录条目数组。</returns>
        private static ProjectPackageEntry[] PackageMetadataEntries()
        {
            // 使用人工长度测试目录规则，不访问磁盘。
            return new[] { new ProjectPackageEntry(ProjectPackageLayout.FormatEntry, 1),
                new ProjectPackageEntry(ProjectPackageLayout.ProjectEntry, 1),
                new ProjectPackageEntry(ProjectPackageLayout.ObjectsEntry, 1),
                new ProjectPackageEntry(ProjectPackageLayout.ResourcesEntry, 1) };
        }

        /// <summary>格式声明独立于用户描述，拒绝其他格式及修订号。</summary>
        [TestMethod]
        public void DescriptionCodec_ValidatesFormatIdentity()
        {
            var bytes = ProjectDescriptionCodec.EncodeFormat();
            ProjectDescriptionCodec.ValidateFormat(bytes);
            var json = System.Text.Encoding.UTF8.GetString(bytes);
            Assert.AreEqual("{\"formatId\":\"firefly.offline-project\",\"schemaRevision\":1}", json);
            foreach (var invalid in new[] { json.Replace("firefly.offline-project", "odoc"),
                json.Replace(":1", ":2"), json.Replace(":1", ":\"1\""), json.Replace(":1", ":1.0"),
                json.Replace("\"schemaRevision\":1", "\"schemaRevision\":1,\"schemaRevision\":1"),
                json + "{}", "{}" })
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectDescriptionCodec.ValidateFormat(System.Text.Encoding.UTF8.GetBytes(invalid)));
        }

        /// <summary>空白工程描述往返保留稳定身份、空字段及未知值。</summary>
        [TestMethod]
        public void DescriptionCodec_EmptyProjectRoundTrip()
        {
            var project = FireflyProject.CreateNew("空白工程");
            var snapshot = new ProjectDescriptionSnapshot(project.Info, project.Workpiece, project.Workspace);
            var bytes = ProjectDescriptionCodec.EncodeDescription(snapshot);
            var restored = ProjectDescriptionCodec.DecodeDescription(bytes);
            Assert.AreEqual(project.Info.Id, restored.Info.Id);
            Assert.AreEqual("空白工程", restored.Info.Name);
            Assert.AreEqual(string.Empty, restored.Info.Description);
            Assert.IsNull(restored.Workpiece.ReferenceModel);
            Assert.IsNull(restored.Workpiece.LengthMm);
            Assert.IsTrue(restored.Workspace.ShowGrid);
            Assert.IsTrue(restored.Workspace.ShowAxes);
            CollectionAssert.AreEqual(bytes, ProjectDescriptionCodec.EncodeDescription(restored));
        }

        /// <summary>中文、换行、日期样式字符串及准确引用保留原始描述语义。</summary>
        [TestMethod]
        public void DescriptionCodec_PreservesCompleteMetadata()
        {
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "参考资料.stl");
            var info = new ProjectInfo(Guid.NewGuid(), "样例", "说明\n\t\"原文\" 😀");
            var workpiece = new WorkpieceInfo("样品", "2026-12-07T00:00:00Z", "蓝色", 2.25, null, 0.125, reference);
            var snapshot = new ProjectDescriptionSnapshot(info, workpiece, new ProjectWorkspaceSettings(false, true));
            var bytes = ProjectDescriptionCodec.EncodeDescription(snapshot);
            var restored = ProjectDescriptionCodec.DecodeDescription(bytes);
            Assert.AreEqual(info.Id, restored.Info.Id);
            Assert.AreEqual(info.Description, restored.Info.Description);
            Assert.AreEqual(workpiece.Material, restored.Workpiece.Material);
            Assert.AreEqual(workpiece.LengthMm, restored.Workpiece.LengthMm);
            Assert.IsNull(restored.Workpiece.WidthMm);
            Assert.AreEqual(workpiece.HeightMm, restored.Workpiece.HeightMm);
            Assert.IsTrue(reference.HasSameReference(restored.Workpiece.ReferenceModel));
            Assert.IsFalse(restored.Workspace.ShowGrid);
            Assert.IsTrue(restored.Workspace.ShowAxes);
            CollectionAssert.AreEqual(bytes, ProjectDescriptionCodec.EncodeDescription(restored));
        }

        /// <summary>缺失、重复、未知及大小写错误字段均拒绝，不做默认值填补。</summary>
        [TestMethod]
        public void DescriptionCodec_RejectsFieldSchemaErrors()
        {
            var project = FireflyProject.CreateNew("工程");
            var json = System.Text.Encoding.UTF8.GetString(ProjectDescriptionCodec.EncodeDescription(
                new ProjectDescriptionSnapshot(project.Info, project.Workpiece, project.Workspace)));
            foreach (var invalid in new[] { json.Replace("\"showAxes\":true", "\"showAxes\":true,\"extra\":false"),
                json.Replace(",\"showAxes\":true", ""), json.Replace("\"showAxes\"", "\"ShowAxes\""),
                json.Replace("\"showAxes\":true", "\"showAxes\":true,\"showAxes\":false"),
                json.Replace("\"showAxes\":true", "\"showAxes\":1"), json.Replace("\"lengthMm\":null", "\"lengthMm\":\"1\""),
                json.Replace("\"lengthMm\":null", "\"lengthMm\":0"), json.Replace("\"lengthMm\":null", "\"lengthMm\":-1"),
                json.Replace("\"lengthMm\":null", "\"lengthMm\":NaN"),
                json.Replace(project.Info.Id.ToString("N"), new string('0', 32)), json + "{}" })
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(
                    System.Text.Encoding.UTF8.GetBytes(invalid)));
        }

        /// <summary>实际 UTF-8 长度、无效编码及深层内容不能绕过解析边界。</summary>
        [TestMethod]
        public void DescriptionCodec_RejectsInvalidByteBoundaries()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ProjectDescriptionCodec.DecodeDescription(null));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(new byte[0]));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(new byte[] { 0xff, 0xfe }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(
                new byte[ProjectPackageLayout.MaxProjectBytes + 1]));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.ValidateFormat(
                new byte[ProjectPackageLayout.MaxFormatBytes + 1]));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(
                System.Text.Encoding.UTF8.GetBytes("\uFEFF{}")));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.DecodeDescription(
                System.Text.Encoding.UTF8.GetBytes("{\"x\":" + new string('[', 20) + "0" + new string(']', 20) + "}")));
        }

        /// <summary>编码同样检查字节容量及原始 Unicode，不将非法文本写入包。</summary>
        [TestMethod]
        public void DescriptionCodec_RejectsOversizedAndInvalidTextOnWrite()
        {
            var workspace = new ProjectWorkspaceSettings();
            var workpiece = new WorkpieceInfo();
            var oversized = new ProjectDescriptionSnapshot(new ProjectInfo(Guid.NewGuid(), "工程",
                new string('中', ProjectPackageLayout.MaxProjectBytes / 2)), workpiece, workspace);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.EncodeDescription(oversized));
            var invalid = new ProjectDescriptionSnapshot(new ProjectInfo(Guid.NewGuid(), "工程", new string((char)0xD800, 1)),
                workpiece, workspace);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectDescriptionCodec.EncodeDescription(invalid));
            Assert.ThrowsException<ArgumentNullException>(() => ProjectDescriptionCodec.EncodeDescription(null));
        }

        /// <summary>描述编解码与区域设置无关，保留小数和显式空值。</summary>
        [TestMethod]
        public void DescriptionCodec_UsesInvariantNumberRepresentation()
        {
            var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
                var snapshot = new ProjectDescriptionSnapshot(new ProjectInfo(Guid.NewGuid(), "工程"),
                    new WorkpieceInfo(lengthMm: 12.5), new ProjectWorkspaceSettings());
                var bytes = ProjectDescriptionCodec.EncodeDescription(snapshot);
                StringAssert.Contains(System.Text.Encoding.UTF8.GetString(bytes), "\"lengthMm\":12.5");
                var restored = ProjectDescriptionCodec.DecodeDescription(bytes);
                Assert.AreEqual(12.5, restored.Workpiece.LengthMm.Value);
                Assert.IsNull(restored.Workpiece.WidthMm);
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        /// <summary>空正式清单具有明确 JSON 表示，恢复后保持空状态。</summary>
        [TestMethod]
        public void ResourceManifestCodec_EmptyRoundTrip()
        {
            var manifest = FireflyProject.CreateNew("工程").Resources;
            using (var store = new ProjectResourceStore())
            {
                var snapshot = ProjectPackageResources.Capture(manifest, store);
                var bytes = ProjectResourceManifestCodec.Encode(snapshot);
                Assert.AreEqual("{\"resources\":[]}", System.Text.Encoding.UTF8.GetString(bytes));
                var restored = ProjectResourceManifestCodec.Decode(bytes);
                Assert.AreEqual(0, restored.Entries.Count);
                Assert.AreEqual(0L, restored.TotalBytes);
                Assert.AreEqual(0L, restored.Manifest.TotalResourceCount);
                CollectionAssert.AreEqual(bytes, ProjectResourceManifestCodec.Encode(restored));
            }
        }

        /// <summary>混合资源及同身份多个版本保留准确元数据与独立摘要。</summary>
        [TestMethod]
        public void ResourceManifestCodec_MixedResourcesRoundTrip()
        {
            var id = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "示例.png", ImageAssetFormat.Png, 2.5));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "示例.png", ImageAssetFormat.Png));
            var c = new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "参考.stl"));
            var entries = new[] { new ProjectPackageResource(a, ProjectResourceDigest.Compute(new byte[] { 1 })),
                new ProjectPackageResource(b, ProjectResourceDigest.Compute(new byte[] { 2, 3 })),
                new ProjectPackageResource(c, ProjectResourceDigest.Compute(new byte[] { 4, 5, 6 })) };
            var snapshot = new ProjectPackageResources(entries);
            var bytes = ProjectResourceManifestCodec.Encode(snapshot);
            var restored = ProjectResourceManifestCodec.Decode(bytes);
            Assert.AreEqual(6L, restored.TotalBytes);
            Assert.AreEqual(3L, restored.Manifest.TotalResourceCount);
            foreach (var entry in entries)
            {
                var found = restored.Entries.Single(item => item.Descriptor.Key.Equals(entry.Descriptor.Key));
                Assert.IsTrue(entry.Descriptor.HasSameMetadata(found.Descriptor));
                Assert.IsTrue(entry.Digest.HasSameContent(found.Digest));
                Assert.AreEqual(entry.EntryName, found.EntryName);
            }
            CollectionAssert.AreEqual(bytes, ProjectResourceManifestCodec.Encode(restored));
            CollectionAssert.AreEqual(bytes, ProjectResourceManifestCodec.Encode(new ProjectPackageResources(entries.Reverse())));
        }

        /// <summary>仅捕获正式清单版本，未登记或冲突资源明确失败。</summary>
        [TestMethod]
        public void ResourceManifestCodec_CaptureOnlyFormalResources()
        {
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(a.ResourceId, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var conflict = new ImageAssetReference(a.ResourceId, a.ContentVersion, "other.png", ImageAssetFormat.Png);
            using (var store = new ProjectResourceStore())
            {
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1, 2 });
                store.Register(new ProjectResourceDescriptor(b), new byte[] { 3 });
                var result = ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { a }), store);
                Assert.AreEqual(1, result.Entries.Count);
                Assert.AreEqual(a.ContentVersion, result.Entries[0].Descriptor.Key.ContentVersion);
                Assert.AreEqual(2L, result.TotalBytes);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResources.Capture(
                    new ProjectResourceManifest(new[] { conflict }), store));
                var missing = new ImageAssetReference(a.ResourceId, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResources.Capture(
                    new ProjectResourceManifest(new[] { missing }), store));
                Assert.AreEqual(2, store.VersionCount);
            }
        }

        /// <summary>目录与清单的逐版本声明长度必须一致。</summary>
        [TestMethod]
        public void ResourceManifestCodec_ValidatesDirectoryLengths()
        {
            var a = new ProjectPackageResource(new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl")),
                ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var b = new ProjectPackageResource(new ProjectResourceDescriptor(new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "b.stl")),
                ProjectResourceDigest.Compute(new byte[] { 3 }));
            var snapshot = new ProjectPackageResources(new[] { a, b });
            var correct = new ProjectPackageDirectory(PackageMetadataEntries().Concat(new[] {
                new ProjectPackageEntry(a.EntryName, 2), new ProjectPackageEntry(b.EntryName, 1) }));
            snapshot.ValidateDirectory(correct);
            // 合计相同但两个版本长度互换，必须拒绝。
            var swapped = new ProjectPackageDirectory(PackageMetadataEntries().Concat(new[] {
                new ProjectPackageEntry(a.EntryName, 1), new ProjectPackageEntry(b.EntryName, 2) }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => snapshot.ValidateDirectory(swapped));
        }

        /// <summary>严格拒绝非法声明字段、摘要及长度。</summary>
        [TestMethod]
        public void ResourceManifestCodec_RejectsInvalidJsonFields()
        {
            var digest = new ProjectResourceDigest(2, new string('a', 64));
            var entry = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), digest);
            var json = System.Text.Encoding.UTF8.GetString(ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { entry })));
            foreach (var invalid in new[] {
                json.Replace("\"kind\":\"Image\"", "\"kind\":\"ReferenceModel\""),
                json.Replace("\"kind\":\"Image\"", "\"kind\":\"1\""),
                json.Replace("\"byteLength\":2", "\"byteLength\":0"),
                json.Replace("\"byteLength\":2", "\"byteLength\":2.0"),
                json.Replace("\"byteLength\":2", "\"byteLength\":\"2\""),
                json.Replace("\"byteLength\":2", "\"byteLength\":9223372036854775808"),
                json.Replace(digest.Sha256, new string('A', 64)),
                json.Replace(digest.Sha256, new string('g', 64)),
                json.Replace(digest.Sha256, "abc"),
                json.Replace("\"sha256\":", "\"unknown\":"),
                json.Replace("\"byteLength\":2", "\"byteLength\":2,\"byteLength\":2") })
            {
                Assert.AreNotEqual(json, invalid);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectResourceManifestCodec.Decode(System.Text.Encoding.UTF8.GetBytes(invalid)));
            }
        }

        /// <summary>清单容量、重复键及跨类别身份冲突均拦截。</summary>
        [TestMethod]
        public void ResourceManifestCodec_RejectsConflictsAndLimits()
        {
            var id = Guid.NewGuid();
            var digest = new ProjectResourceDigest(4, new string('a', 64));
            var a = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), digest);
            var b = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "b.png", ImageAssetFormat.Png)), digest);
            var cross = new ProjectPackageResource(new ProjectResourceDescriptor(new ProjectReferenceModel(id, Guid.NewGuid(), "c.stl")), digest);
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageResources(new[] { a, a }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageResources(new[] { a, cross }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageResources(new[] { a }, new ProjectResourceLimits(3, 8, 2)));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => new ProjectPackageResources(new[] { a, b }, new ProjectResourceLimits(4, 7, 2)));
            var bytes = ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { a, b }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectResourceManifestCodec.Decode(bytes, new ProjectResourceLimits(4, 8, 1)));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectResourceManifestCodec.Decode(bytes, new ProjectResourceLimits(4, 7, 2)));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectResourceManifestCodec.Decode(new byte[ProjectPackageLayout.MaxResourcesBytes + 1]));
            Assert.AreEqual(8L, ProjectResourceManifestCodec.Decode(bytes, new ProjectResourceLimits(4, 8, 2)).TotalBytes);
        }

        /// <summary>准确版本原始字节独立写入与恢复，不纳入清单外历史资料。</summary>
        [TestMethod]
        public void ResourceContent_RoundTripsExactVersions()
        {
            var id = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var extra = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var payloads = new System.Collections.Generic.Dictionary<string, System.IO.MemoryStream>(StringComparer.Ordinal);
            var first = new byte[] { 0, 1, 255, 3 };
            var second = new byte[70001];
            for (int i = 0; i < second.Length; i++) second[i] = (byte)(i % 251);
            using (var store = new ProjectResourceStore())
            {
                store.Register(a, first);
                store.Register(b, second);
                store.Register(extra, new byte[] { 5 });
                var resources = ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { a.Image, b.Image }), store);
                ProjectPackageResourceContent.WriteEntries(resources, store, name =>
                {
                    var output = new System.IO.MemoryStream();
                    payloads.Add(name, output);
                    return output;
                });
                // 1、目标流已释放，原始内容和版本名称分别保持准确。
                Assert.AreEqual(2, payloads.Count);
                Assert.IsTrue(payloads.Values.All(stream => !stream.CanWrite));
                CollectionAssert.AreEqual(first, payloads[ProjectPackageLayout.GetResourcePath(a.Key)].ToArray());
                CollectionAssert.AreEqual(second, payloads[ProjectPackageLayout.GetResourcePath(b.Key)].ToArray());
                var directory = ResourceContentDirectory(resources);
                using (var restored = ProjectPackageResourceContent.ReadEntries(resources, directory,
                    name => new System.IO.MemoryStream(payloads[name].ToArray(), false)))
                {
                    // 2、新候选与源仓库相互独立，准确版本及真实字节摘要均核验。
                    Assert.AreEqual(2, restored.VersionCount);
                    Assert.AreEqual(3, store.VersionCount);
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, restored.VerifyContent(a, ProjectResourceDigest.Compute(first)));
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, restored.VerifyContent(b, ProjectResourceDigest.Compute(second)));
                    Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, restored.TryOpen(extra, out var unused));
                    Assert.IsNull(unused);
                }
            }
        }

        /// <summary>空正式资源清单不请求任何目标或来源条目。</summary>
        [TestMethod]
        public void ResourceContent_EmptyManifestInvokesNoCallbacks()
        {
            using (var store = new ProjectResourceStore())
            {
                var resources = ProjectPackageResources.Capture(FireflyProject.CreateNew("工程").Resources, store);
                ProjectPackageResourceContent.WriteEntries(resources, store, name => { Assert.Fail("不应创建条目"); return null; });
                using (var restored = ProjectPackageResourceContent.ReadEntries(resources, ResourceContentDirectory(resources),
                    name => { Assert.Fail("不应读取条目"); return null; }))
                    Assert.AreEqual(0, restored.VersionCount);
            }
        }

        /// <summary>任何源资源预检失败时，尚未创建任何临时容器条目。</summary>
        [TestMethod]
        public void ResourceContent_WritePreflightsAllResources()
        {
            var a = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png));
            var digest = ProjectResourceDigest.Compute(new byte[] { 1 });
            var resources = new ProjectPackageResources(new[] { new ProjectPackageResource(a, digest), new ProjectPackageResource(b, digest) });
            using (var store = new ProjectResourceStore())
            {
                store.Register(a, new byte[] { 1 });
                int calls = 0;
                Func<string, System.IO.Stream> create = name => { calls++; return new System.IO.MemoryStream(); };
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.WriteEntries(resources, store, create));
                Assert.AreEqual(0, calls);
                // 同长度不同内容也不能进入目标容器。
                store.Register(b, new byte[] { 2 });
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.WriteEntries(resources, store, create));
                Assert.AreEqual(0, calls);
            }
        }

        /// <summary>目录版本、声明长度与容量不匹配时拒绝打开任何资源条目。</summary>
        [TestMethod]
        public void ResourceContent_ReadPreflightsDirectoryAndLimits()
        {
            var resource = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var resources = new ProjectPackageResources(new[] { resource });
            int calls = 0;
            Func<string, System.IO.Stream> open = name => { calls++; return null; };
            var incorrect = new ProjectPackageDirectory(PackageMetadataEntries().Concat(new[] { new ProjectPackageEntry(resource.EntryName, 1) }));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(resources, incorrect, open));
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(resources,
                ResourceContentDirectory(resources), open, new ProjectResourceLimits(1, 1, 1)));
            Assert.AreEqual(0, calls);
        }

        /// <summary>真实内容长度错误、摘要错误或缺失时不交付候选，已打开流释放。</summary>
        [TestMethod]
        public void ResourceContent_RejectsInvalidContentAndClosesStreams()
        {
            var resource = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var resources = new ProjectPackageResources(new[] { resource });
            var directory = ResourceContentDirectory(resources);
            foreach (var invalid in new[] { new byte[] { 1 }, new byte[] { 1, 2, 3 }, new byte[] { 1, 9 } })
            {
                var stream = new System.IO.MemoryStream(invalid, false);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(resources, directory, name => stream));
                Assert.IsFalse(stream.CanRead);
            }
            Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(resources, directory, name => null));
        }

        /// <summary>非空目标流被拒绝且关闭，不覆写或追加既有字节。</summary>
        [TestMethod]
        public void ResourceContent_RejectsNonemptyDestination()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            using (var store = new ProjectResourceStore())
            {
                store.Register(descriptor, new byte[] { 1, 2 });
                var resources = ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { descriptor.Image }), store);
                var target = new System.IO.MemoryStream(new byte[] { 9, 8 });
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.WriteEntries(resources, store, name => target));
                Assert.IsFalse(target.CanWrite);
                CollectionAssert.AreEqual(new byte[] { 9, 8 }, target.ToArray());
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>为通用条目传输测试构造准确的逻辑目录，不创建磁盘文件。</summary>
        /// <param name="resources">正式资源声明。</param>
        /// <returns>经预检的完整目录。</returns>
        private static ProjectPackageDirectory ResourceContentDirectory(ProjectPackageResources resources)
        {
            return new ProjectPackageDirectory(PackageMetadataEntries().Concat(resources.Entries.Select(
                entry => new ProjectPackageEntry(entry.EntryName, entry.Digest.ByteLength))));
        }

        /// <summary>顺序流使用合法短读取完成增量摘要核验，验证不负责关闭源流。</summary>
        [TestMethod]
        public void ResourceStreamIntegrity_VerifiesShortSequentialReads()
        {
            var bytes = new byte[70003];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(i % 251);
            using (var stream = new SequentialIntegrityStream(bytes, 137))
            {
                Assert.AreEqual(ProjectResourceStoreStatus.Ready,
                    ProjectResourceStreamIntegrity.Verify(stream, ProjectResourceDigest.Compute(bytes)));
                Assert.AreEqual(bytes.Length, stream.BytesRead);
                Assert.IsTrue(stream.CanRead);
                Assert.IsTrue(stream.ReadCalls > 1);
            }
        }

        /// <summary>顺序流区分实际长度错误和同长度摘要错误，并限制末尾探测。</summary>
        [TestMethod]
        public void ResourceStreamIntegrity_DistinguishesContentErrors()
        {
            var digest = ProjectResourceDigest.Compute(new byte[] { 1, 2, 3 });
            using (var truncated = new SequentialIntegrityStream(new byte[] { 1, 2 }, 1))
                Assert.AreEqual(ProjectResourceStoreStatus.ContentLengthMismatch,
                    ProjectResourceStreamIntegrity.Verify(truncated, digest));
            using (var extra = new SequentialIntegrityStream(new byte[] { 1, 2, 3, 4, 5 }, 2))
            {
                Assert.AreEqual(ProjectResourceStoreStatus.ContentLengthMismatch,
                    ProjectResourceStreamIntegrity.Verify(extra, digest));
                Assert.AreEqual(4, extra.BytesRead);
            }
            using (var different = new SequentialIntegrityStream(new byte[] { 1, 9, 3 }, 2))
                Assert.AreEqual(ProjectResourceStoreStatus.ContentDigestMismatch,
                    ProjectResourceStreamIntegrity.Verify(different, digest));
        }

        /// <summary>容量及参数错误在读取前拦截，不按超大声明分配。</summary>
        [TestMethod]
        public void ResourceStreamIntegrity_RejectsBeforeReading()
        {
            var digest = new ProjectResourceDigest(long.MaxValue, new string('a', 64));
            using (var stream = new SequentialIntegrityStream(new byte[] { 1 }, 1))
            {
                Assert.AreEqual(ProjectResourceStoreStatus.LimitExceeded,
                    ProjectResourceStreamIntegrity.Verify(stream, digest, 8));
                Assert.AreEqual(0, stream.ReadCalls);
                Assert.ThrowsException<ArgumentOutOfRangeException>(() => ProjectResourceStreamIntegrity.Verify(stream, digest, 0));
                Assert.ThrowsException<ArgumentNullException>(() => ProjectResourceStreamIntegrity.Verify(stream, null));
                Assert.AreEqual(0, stream.ReadCalls);
            }
        }

        /// <summary>可定位流的错误起点及非法返回计数不得通过。</summary>
        [TestMethod]
        public void ResourceStreamIntegrity_RejectsBrokenStreamContracts()
        {
            var digest = ProjectResourceDigest.Compute(new byte[] { 1, 2 });
            using (var stream = new System.IO.MemoryStream(new byte[] { 1, 2 }))
            {
                stream.Position = 1;
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectResourceStreamIntegrity.Verify(stream, digest));
            }
            foreach (int mode in new[] { 1, 2, 3 })
                using (var stream = new SequentialIntegrityStream(new byte[] { 1, 2 }, 2, mode))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectResourceStreamIntegrity.Verify(stream, digest));
        }

        /// <summary>资源恢复接入顺序流验证，成功时释放源流并保留原始内容。</summary>
        [TestMethod]
        public void ResourceStreamIntegrity_IntegratedSequentialRestore()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var bytes = new byte[] { 1, 2, 3, 4 };
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(bytes));
            var resources = new ProjectPackageResources(new[] { resource });
            var stream = new SequentialIntegrityStream(bytes, 1);
            using (var restored = ProjectPackageResourceContent.ReadEntries(resources,
                ResourceContentDirectory(resources), name => stream))
            {
                Assert.AreEqual(1, restored.VersionCount);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, restored.VerifyContent(descriptor, resource.Digest));
            }
            Assert.IsFalse(stream.CanRead);
        }

        /// <summary>顺序流恢复失败时释放流，不返回部分候选。</summary>
        [TestMethod]
        public void ResourceStreamIntegrity_IntegratedFailureReleasesStream()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var resources = new ProjectPackageResources(new[] { resource });
            foreach (var bytes in new[] { new byte[] { 1 }, new byte[] { 1, 2, 3 }, new byte[] { 1, 9 } })
            {
                var stream = new SequentialIntegrityStream(bytes, 1);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(
                    resources, ResourceContentDirectory(resources), name => stream));
                Assert.IsFalse(stream.CanRead);
            }
        }

        /// <summary>独立的测试顺序流，可模拟短读取及违反读取契约的行为。</summary>
        private sealed class SequentialIntegrityStream : System.IO.Stream
        {
            /// <summary>实际内容及游标。</summary>
            private readonly System.IO.MemoryStream _inner;
            /// <summary>单次读取最大长度。</summary>
            private readonly int _chunk;
            /// <summary>测试异常模式，0 为正常。</summary>
            private readonly int _mode;
            /// <summary>是否已经释放。</summary>
            private bool _disposed;
            /// <summary>实际读取次数。</summary>
            public int ReadCalls { get; private set; }
            /// <summary>累计读取字节。</summary>
            public int BytesRead { get; private set; }

            /// <summary>构造独立的测试输入。</summary>
            /// <param name="bytes">测试字节。</param>
            /// <param name="chunk">单次读取上限。</param>
            /// <param name="mode">负数、超额、错误游标的模拟模式。</param>
            public SequentialIntegrityStream(byte[] bytes, int chunk, int mode = 0)
            {
                _inner = new System.IO.MemoryStream(bytes, false);
                _chunk = chunk;
                _mode = mode;
            }

            /// <summary>读取能力。</summary>
            public override bool CanRead => !_disposed;
            /// <summary>仅游标异常模式声明可定位。</summary>
            public override bool CanSeek => _mode == 3 && !_disposed;
            /// <summary>不支持写入。</summary>
            public override bool CanWrite => false;
            /// <summary>正常顺序流不提供长度。</summary>
            public override long Length => CanSeek ? _inner.Length : throw new NotSupportedException();
            /// <summary>正常顺序流不提供游标。</summary>
            public override long Position
            {
                get => CanSeek ? _inner.Position : throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            /// <summary>按限制读取，或模拟异常返回。</summary>
            /// <param name="buffer">目标缓冲区。</param>
            /// <param name="offset">目标偏移。</param>
            /// <param name="count">请求数量。</param>
            /// <returns>实际数量或故意错误的测试结果。</returns>
            public override int Read(byte[] buffer, int offset, int count)
            {
                ReadCalls++;
                // 模拟负计数、超额计数及返回正数但游标不前进。
                if (_mode == 1) return -1;
                if (_mode == 2) return count + 1;
                if (_mode == 3) return 1;
                int actual = _inner.Read(buffer, offset, Math.Min(count, _chunk));
                BytesRead += actual;
                return actual;
            }

            /// <summary>测试流无写缓存。</summary>
            public override void Flush() { }
            /// <summary>禁止定位操作。</summary>
            public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new NotSupportedException();
            /// <summary>禁止修改长度。</summary>
            public override void SetLength(long value) => throw new NotSupportedException();
            /// <summary>禁止写入。</summary>
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            /// <summary>释放内部测试流并记录状态。</summary>
            /// <param name="disposing">是否释放托管资源。</param>
            protected override void Dispose(bool disposing)
            {
                if (disposing) _inner.Dispose();
                _disposed = true;
                base.Dispose(disposing);
            }
        }

        /// <summary>捕获失败保留准确版本和既有仓库状态，不依赖异常消息。</summary>
        [TestMethod]
        public void ResourceFailure_CaptureDistinguishesMissingAndConflict()
        {
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var missing = new ImageAssetReference(a.ResourceId, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var conflict = new ImageAssetReference(a.ResourceId, a.ContentVersion, "b.png", ImageAssetFormat.Png);
            using (var store = new ProjectResourceStore())
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { a }), store));
                AssertResourceFailure(ex, new ProjectResourceKey(a.ResourceId, a.ContentVersion),
                    ProjectResourceFailureStage.Capture, ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.NotFound);
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1 });
                ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { missing }), store));
                AssertResourceFailure(ex, new ProjectResourceKey(missing.ResourceId, missing.ContentVersion),
                    ProjectResourceFailureStage.Capture, ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.VersionNotFound);
                ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { conflict }), store));
                AssertResourceFailure(ex, new ProjectResourceKey(a.ResourceId, a.ContentVersion),
                    ProjectResourceFailureStage.Capture, ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.MetadataMismatch);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>目录缺项、额外版本、长度错误均报告准确资源键。</summary>
        [TestMethod]
        public void ResourceFailure_DirectoryIdentifiesExactEntry()
        {
            var a = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var resources = new ProjectPackageResources(new[] { a });
            var missing = new ProjectPackageDirectory(PackageMetadataEntries());
            var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => resources.ValidateDirectory(missing));
            AssertResourceFailure(ex, a.Descriptor.Key, ProjectResourceFailureStage.Directory, ProjectResourceFailureCode.MissingEntry);
            var wrong = new ProjectPackageDirectory(PackageMetadataEntries().Concat(new[] { new ProjectPackageEntry(a.EntryName, 1) }));
            ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => resources.ValidateDirectory(wrong));
            AssertResourceFailure(ex, a.Descriptor.Key, ProjectResourceFailureStage.Directory,
                ProjectResourceFailureCode.DirectoryLengthMismatch, ProjectResourceStoreStatus.ContentLengthMismatch);
            var extra = new ProjectResourceKey(a.Descriptor.Key.ResourceId, Guid.NewGuid());
            var extended = new ProjectPackageDirectory(ResourceContentDirectory(resources).Entries.Concat(
                new[] { new ProjectPackageEntry(ProjectPackageLayout.GetResourcePath(extra), 1) }));
            ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => resources.ValidateDirectory(extended));
            AssertResourceFailure(ex, extra, ProjectResourceFailureStage.Directory, ProjectResourceFailureCode.UnexpectedEntry);
        }

        /// <summary>实际内容长度和摘要失败保留精确状态，包括可定位流。</summary>
        [TestMethod]
        public void ResourceFailure_ReadPreservesIntegrityStatus()
        {
            var resource = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var resources = new ProjectPackageResources(new[] { resource });
            foreach (var bytes in new[] { new byte[] { 1 }, new byte[] { 1, 2, 3 }, new byte[] { 1, 9 } })
            {
                var stream = new System.IO.MemoryStream(bytes, false);
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(
                    resources, ResourceContentDirectory(resources), name => stream));
                AssertResourceFailure(ex, resource.Descriptor.Key, ProjectResourceFailureStage.ReadEntry, ProjectResourceFailureCode.StoreRejected,
                    bytes.Length == 2 ? ProjectResourceStoreStatus.ContentDigestMismatch : ProjectResourceStoreStatus.ContentLengthMismatch);
                Assert.IsFalse(stream.CanRead);
            }
        }

        /// <summary>条目打开失败的原始异常和阶段得以保留，非预期编程错误不被吞掉。</summary>
        [TestMethod]
        public void ResourceFailure_OpenRetainsUnderlyingException()
        {
            var resource = new ProjectPackageResource(new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png)), ProjectResourceDigest.Compute(new byte[] { 1 }));
            var resources = new ProjectPackageResources(new[] { resource });
            var directory = ResourceContentDirectory(resources);
            var cause = new System.IO.FileNotFoundException("测试来源缺失");
            var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                ProjectPackageResourceContent.ReadEntries(resources, directory, name => throw cause));
            AssertResourceFailure(ex, resource.Descriptor.Key, ProjectResourceFailureStage.OpenEntry, ProjectResourceFailureCode.MissingEntry);
            Assert.AreSame(cause, ex.InnerException);
            ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                ProjectPackageResourceContent.ReadEntries(resources, directory, name => null));
            AssertResourceFailure(ex, resource.Descriptor.Key, ProjectResourceFailureStage.OpenEntry, ProjectResourceFailureCode.MissingEntry);
            Assert.ThrowsException<ArgumentException>(() => ProjectPackageResourceContent.ReadEntries(resources, directory,
                name => throw new ArgumentException("测试调用错误")));
        }

        /// <summary>写入预检错误和目标访问异常分别报告阶段，源仓库保持不变。</summary>
        [TestMethod]
        public void ResourceFailure_WriteRetainsStageAndStatus()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1 }));
            var resources = new ProjectPackageResources(new[] { resource });
            using (var store = new ProjectResourceStore())
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResourceContent.WriteEntries(resources, store, name => { Assert.Fail("不应创建条目"); return null; }));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.NotFound);
                store.Register(descriptor, new byte[] { 1 });
                var cause = new UnauthorizedAccessException("测试目标拒绝");
                ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResourceContent.WriteEntries(resources, store, name => throw cause));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.CreateEntry, ProjectResourceFailureCode.AccessDenied);
                Assert.AreSame(cause, ex.InnerException);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>第二个条目失败时不返回部分仓库，先前条目和失败条目流均释放。</summary>
        [TestMethod]
        public void ResourceFailure_MultiEntryFailureIsolated()
        {
            var a = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png));
            var digest = ProjectResourceDigest.Compute(new byte[] { 1 });
            var resources = new ProjectPackageResources(new[] { new ProjectPackageResource(a, digest), new ProjectPackageResource(b, digest) });
            var first = new System.IO.MemoryStream(new byte[] { 1 }, false);
            var second = new System.IO.MemoryStream(new byte[] { 9 }, false);
            int calls = 0;
            var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                ProjectPackageResourceContent.ReadEntries(resources, ResourceContentDirectory(resources), name =>
                {
                    Assert.AreEqual(resources.Entries[calls].EntryName, name);
                    return calls++ == 0 ? first : second;
                }));
            AssertResourceFailure(ex, resources.Entries[1].Descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
            Assert.AreEqual(2, calls);
            Assert.IsFalse(first.CanRead);
            Assert.IsFalse(second.CanRead);
            // 同一声明可使用新的独立流再次完整恢复，无需修改原文档或清单。
            using (var restored = ProjectPackageResourceContent.ReadEntries(resources, ResourceContentDirectory(resources),
                name => new System.IO.MemoryStream(new byte[] { 1 }, false)))
                Assert.AreEqual(2, restored.VersionCount);
        }

        /// <summary>断言结构化错误身份、阶段及状态，不比较本地化消息。</summary>
        /// <param name="exception">实际异常。</param>
        /// <param name="key">预期准确资源键。</param>
        /// <param name="stage">预期阶段。</param>
        /// <param name="code">预期类别。</param>
        /// <param name="status">可选预期仓库状态。</param>
        private static void AssertResourceFailure(Exception exception, ProjectResourceKey key,
            ProjectResourceFailureStage stage, ProjectResourceFailureCode code, ProjectResourceStoreStatus? status = null)
        {
            Assert.IsTrue(ProjectResourceFailure.TryGet(exception, out var failure));
            Assert.AreEqual(key, failure.Key);
            Assert.AreEqual(ProjectPackageLayout.GetResourcePath(key), failure.EntryName);
            Assert.AreEqual(stage, failure.Stage);
            Assert.AreEqual(code, failure.Code);
            Assert.AreEqual(status, failure.StoreStatus);
            Assert.IsFalse(ProjectResourceFailure.TryGet(new Exception(), out var unrelated));
            Assert.IsNull(unrelated);
        }

        /// <summary>真实框架异常不依赖 Data 可序列化对象，诊断按异常实例隔离。</summary>
        [TestMethod]
        public void ResourceRegression_DiagnosticsAreInstanceScoped()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resources = new ProjectPackageResources(new[] { new ProjectPackageResource(descriptor,
                ProjectResourceDigest.Compute(new byte[] { 1 })) });
            using (var store = new ProjectResourceStore())
            {
                var a = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResourceContent.WriteEntries(resources, store, name => null));
                var b = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResourceContent.WriteEntries(resources, store, name => null));
                Assert.IsTrue(ProjectResourceFailure.TryGet(a, out var first));
                Assert.IsTrue(ProjectResourceFailure.TryGet(b, out var second));
                Assert.AreNotSame(first, second);
                Assert.AreEqual(first.Key, second.Key);
                Assert.IsFalse(ProjectResourceFailure.TryGet(null, out var unused));
                Assert.IsFalse(ProjectResourceFailure.TryGet(new System.IO.InvalidDataException(a.Message), out unused));
                Assert.IsFalse(ProjectResourceFailure.TryGetCloseFailure(a, out var close));
                Assert.IsNull(close);
            }
        }

        /// <summary>内容摘要错误与关闭异常同时发生时，保留主诊断和附加失败。</summary>
        [TestMethod]
        public void ResourceRegression_ReadAndCloseFailurePreserved()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1 }));
            var resources = new ProjectPackageResources(new[] { resource });
            var closeCause = new System.IO.IOException("测试关闭异常");
            var input = new FailingEntryStream(new byte[] { 9 }, null, closeCause);
            var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(
                resources, ResourceContentDirectory(resources), name => input));
            AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
            Assert.IsTrue(ProjectResourceFailure.TryGetCloseFailure(ex, out var close));
            AssertResourceFailure(close, descriptor.Key, ProjectResourceFailureStage.CloseEntry, ProjectResourceFailureCode.IoFailure);
            Assert.AreSame(closeCause, close.InnerException);
            Assert.AreEqual(1, input.CloseCalls);
            Assert.IsFalse(input.CanRead);
        }

        /// <summary>内容正确但关闭失败时，候选仓库不得返回。</summary>
        [TestMethod]
        public void ResourceRegression_CloseOnlyPreventsCandidate()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1 }));
            var resources = new ProjectPackageResources(new[] { resource });
            var closeCause = new System.IO.IOException("测试关闭异常");
            var input = new FailingEntryStream(new byte[] { 1 }, null, closeCause);
            var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageResourceContent.ReadEntries(
                resources, ResourceContentDirectory(resources), name => input));
            AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.CloseEntry, ProjectResourceFailureCode.IoFailure);
            Assert.AreSame(closeCause, ex.InnerException);
            Assert.IsFalse(ProjectResourceFailure.TryGetCloseFailure(ex, out var unused));
            Assert.AreEqual(1, input.CloseCalls);
            using (var restored = ProjectPackageResourceContent.ReadEntries(resources, ResourceContentDirectory(resources),
                name => new System.IO.MemoryStream(new byte[] { 1 }, false)))
                Assert.AreEqual(1, restored.VersionCount);
        }

        /// <summary>写入及关闭同时失败时保留真实原因，不修改源仓库。</summary>
        [TestMethod]
        public void ResourceRegression_WriteAndCloseFailurePreserved()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var writeCause = new System.IO.IOException("测试写入异常");
            var closeCause = new System.IO.IOException("测试关闭异常");
            var target = new FailingEntryStream(null, writeCause, closeCause);
            using (var store = new ProjectResourceStore())
            {
                store.Register(descriptor, new byte[] { 1, 2 });
                var resources = ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { descriptor.Image }), store);
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageResourceContent.WriteEntries(resources, store, name => target));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.WriteEntry, ProjectResourceFailureCode.IoFailure);
                Assert.AreSame(writeCause, ex.InnerException);
                Assert.IsTrue(ProjectResourceFailure.TryGetCloseFailure(ex, out var close));
                AssertResourceFailure(close, descriptor.Key, ProjectResourceFailureStage.CloseEntry, ProjectResourceFailureCode.IoFailure);
                Assert.AreSame(closeCause, close.InnerException);
                Assert.AreEqual(1, target.CloseCalls);
                Assert.AreEqual(1, store.VersionCount);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.VerifyContent(descriptor, resources.Entries[0].Digest));
            }
        }

        /// <summary>非预期程序异常保持原实例，关闭失败不替换该异常。</summary>
        [TestMethod]
        public void ResourceRegression_UnexpectedFailureNotMasked()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var cause = new ArgumentException("测试调用错误");
            var closeCause = new System.IO.IOException("测试关闭异常");
            var target = new FailingEntryStream(null, cause, closeCause);
            using (var store = new ProjectResourceStore())
            {
                store.Register(descriptor, new byte[] { 1 });
                var resources = ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { descriptor.Image }), store);
                var ex = Assert.ThrowsException<ArgumentException>(() =>
                    ProjectPackageResourceContent.WriteEntries(resources, store, name => target));
                Assert.AreSame(cause, ex);
                Assert.IsFalse(ProjectResourceFailure.TryGet(ex, out var unused));
                Assert.IsTrue(ProjectResourceFailure.TryGetCloseFailure(ex, out var close));
                Assert.AreSame(closeCause, close.InnerException);
                Assert.AreEqual(1, target.CloseCalls);
            }
        }

        /// <summary>人工原始字节的清单编解码、目录、传输和完整性联合往返。</summary>
        [TestMethod]
        public void ResourceRegression_ManifestAndContentRoundTrip()
        {
            var id = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            using (var store = new ProjectResourceStore())
            {
                store.Register(a, new byte[] { 1, 2 });
                store.Register(b, new byte[] { 3, 4, 5 });
                var original = ProjectPackageResources.Capture(new ProjectResourceManifest(new[] { a.Image, b.Image }), store);
                var json = ProjectResourceManifestCodec.Encode(original);
                var declarations = ProjectResourceManifestCodec.Decode(json);
                var streams = new System.Collections.Generic.Dictionary<string, System.IO.MemoryStream>();
                ProjectPackageResourceContent.WriteEntries(declarations, store, name =>
                {
                    var stream = new System.IO.MemoryStream();
                    streams.Add(name, stream);
                    return stream;
                });
                using (var restored = ProjectPackageResourceContent.ReadEntries(declarations,
                    ResourceContentDirectory(declarations), name => new SequentialIntegrityStream(streams[name].ToArray(), 1)))
                {
                    var captured = ProjectPackageResources.Capture(declarations.Manifest, restored);
                    CollectionAssert.AreEqual(json, ProjectResourceManifestCodec.Encode(captured));
                    Assert.AreEqual(2, restored.VersionCount);
                    foreach (var entry in captured.Entries)
                        Assert.AreEqual(ProjectResourceStoreStatus.Ready, restored.VerifyContent(entry.Descriptor, entry.Digest));
                }
            }
        }

        /// <summary>测试用内存流，可独立模拟写入及关闭失败。</summary>
        private sealed class FailingEntryStream : System.IO.MemoryStream
        {
            /// <summary>可选写入异常。</summary>
            private readonly Exception _writeFailure;
            /// <summary>可选关闭异常。</summary>
            private readonly Exception _closeFailure;
            /// <summary>关闭尝试次数。</summary>
            public int CloseCalls { get; private set; }

            /// <summary>创建测试流，空输入表示可写的空白条目。</summary>
            /// <param name="bytes">可选初始字节。</param>
            /// <param name="writeFailure">可选写入失败。</param>
            /// <param name="closeFailure">可选关闭失败。</param>
            public FailingEntryStream(byte[] bytes, Exception writeFailure, Exception closeFailure)
            {
                // 使用基础可扩展内存流；初始化时直接调用基类以避免模拟写入故障。
                if (bytes != null)
                {
                    base.Write(bytes, 0, bytes.Length);
                    Position = 0;
                }
                _writeFailure = writeFailure;
                _closeFailure = closeFailure;
            }

            /// <summary>执行正常写入或抛出指定测试异常。</summary>
            /// <param name="buffer">原始字节。</param>
            /// <param name="offset">源偏移。</param>
            /// <param name="count">字节数量。</param>
            public override void Write(byte[] buffer, int offset, int count)
            {
                if (_writeFailure != null) throw _writeFailure;
                base.Write(buffer, offset, count);
            }

            /// <summary>先释放基础流，再模拟关闭异常。</summary>
            /// <param name="disposing">是否释放托管对象。</param>
            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                if (disposing)
                {
                    CloseCalls++;
                    if (_closeFailure != null) throw _closeFailure;
                }
            }
        }

        /// <summary>真实 ZIP 目录读取得到准确名称和声明长度，不关闭调用方源流。</summary>
        [TestMethod]
        public void ZipDirectory_InspectsOrdinaryArchive()
        {
            var key = new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid());
            var name = ProjectPackageLayout.GetResourcePath(key);
            var declarations = PackageMetadataEntries().Concat(new[] { new ProjectPackageEntry(name, 7) }).ToArray();
            using (var stream = new System.IO.MemoryStream(CreateDirectoryZip(declarations), false))
            {
                var directory = ProjectPackageZipDirectory.Inspect(stream);
                Assert.AreEqual(5, directory.Entries.Count);
                Assert.AreEqual(1, directory.ResourceCount);
                Assert.AreEqual(7L, directory.ResourceBytes);
                Assert.AreEqual(declarations.Where(x => x.Name != name).Sum(x => x.ByteLength), directory.MetadataBytes);
                Assert.AreEqual(7L, directory.Entries.Single(x => x.Name == name).ByteLength);
                CollectionAssert.AreEqual(declarations.Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                    directory.Entries.Select(x => x.Name).ToArray());
                Assert.IsTrue(stream.CanRead);
                stream.Position = 0;
                Assert.AreEqual(5, ProjectPackageZipDirectory.Inspect(stream).Entries.Count);
            }
        }

        /// <summary>四个元数据条目即使没有资源，也能构成合法声明目录。</summary>
        [TestMethod]
        public void ZipDirectory_EmptyResourceDirectory()
        {
            using (var stream = new System.IO.MemoryStream(CreateDirectoryZip(PackageMetadataEntries()), false))
            {
                var directory = ProjectPackageZipDirectory.Inspect(stream);
                Assert.AreEqual(4, directory.Entries.Count);
                Assert.AreEqual(0, directory.ResourceCount);
                Assert.AreEqual(0L, directory.ResourceBytes);
            }
        }

        /// <summary>实际归档中的重复、未知、非规范名称和缺失元数据均拒绝。</summary>
        [TestMethod]
        public void ZipDirectory_RejectsInvalidEntryNames()
        {
            var required = PackageMetadataEntries().ToArray();
            foreach (var name in new[] { ProjectPackageLayout.FormatEntry, "Format.json", "../extra.bin",
                "/extra.bin", "assets/", "unknown.txt" })
            {
                using (var stream = new System.IO.MemoryStream(CreateDirectoryZip(required.Concat(
                    new[] { new ProjectPackageEntry(name, 1) })), false))
                {
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream));
                    Assert.IsTrue(stream.CanRead);
                }
            }
            using (var stream = new System.IO.MemoryStream(CreateDirectoryZip(required.Take(3)), false))
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream));
        }

        /// <summary>物理长度、解压单项/总量和数量分别受独立限制。</summary>
        [TestMethod]
        public void ZipDirectory_EnforcesIndependentLimits()
        {
            var a = new ProjectPackageEntry(ProjectPackageLayout.GetResourcePath(
                new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid())), 8);
            var b = new ProjectPackageEntry(ProjectPackageLayout.GetResourcePath(
                new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid())), 8);
            var bytes = CreateDirectoryZip(PackageMetadataEntries().Concat(new[] { a, b }));
            using (var stream = new System.IO.MemoryStream(bytes, false))
            {
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream,
                    maxArchiveBytes: bytes.Length - 1));
                Assert.AreEqual(0L, stream.Position);
            }
            foreach (var limits in new[] { new ProjectResourceLimits(7, 16, 2),
                new ProjectResourceLimits(8, 15, 2), new ProjectResourceLimits(8, 16, 1) })
                using (var stream = new System.IO.MemoryStream(bytes, false))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream, limits));
            using (var stream = new System.IO.MemoryStream(bytes, false))
                Assert.AreEqual(16L, ProjectPackageZipDirectory.Inspect(stream, new ProjectResourceLimits(8, 16, 2)).ResourceBytes);
        }

        /// <summary>结束记录损坏、分卷、ZIP64 标识、注释及尾部额外字节均拒绝。</summary>
        [TestMethod]
        public void ZipDirectory_RejectsUnsupportedEndRecords()
        {
            var bytes = CreateDirectoryZip(PackageMetadataEntries());
            int end = bytes.Length - 22;
            // 仅修改人工归档的结束记录，验证预检边界，不生成或读取真实资料。
            foreach (int offset in new[] { 0, 4, 6, 8, 10, 12, 16, 20 })
            {
                var invalid = (byte[])bytes.Clone();
                invalid[end + offset] ^= 0x40;
                using (var stream = new System.IO.MemoryStream(invalid, false))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream));
            }
            var zip64 = (byte[])bytes.Clone();
            zip64[end + 8] = zip64[end + 9] = zip64[end + 10] = zip64[end + 11] = 255;
            foreach (var invalid in new[] { zip64, bytes.Concat(new byte[] { 1 }).ToArray(),
                bytes.Take(bytes.Length - 1).ToArray(), new byte[] { 1, 2, 3 } })
                using (var stream = new System.IO.MemoryStream(invalid, false))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream));
        }

        /// <summary>禁止顺序输入及非零游标，拒绝后保持调用方流所有权。</summary>
        [TestMethod]
        public void ZipDirectory_RejectsInvalidStreamContract()
        {
            var bytes = CreateDirectoryZip(PackageMetadataEntries());
            using (var source = new SequentialIntegrityStream(bytes, 4))
            {
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(source));
                Assert.AreEqual(0, source.ReadCalls);
                Assert.IsTrue(source.CanRead);
            }
            using (var stream = new System.IO.MemoryStream(bytes, false))
            {
                stream.Position = 1;
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipDirectory.Inspect(stream));
                Assert.AreEqual(1L, stream.Position);
                Assert.IsTrue(stream.CanRead);
            }
        }

        /// <summary>生成仅包含人工占位字节的普通内存 ZIP，用于实际目录预检测试。</summary>
        /// <param name="entries">测试目录声明。</param>
        /// <returns>独立 ZIP 字节，不访问文件系统。</returns>
        private static byte[] CreateDirectoryZip(System.Collections.Generic.IEnumerable<ProjectPackageEntry> entries)
        {
            using (var stream = new System.IO.MemoryStream())
            {
                using (var archive = new System.IO.Compression.ZipArchive(stream,
                    System.IO.Compression.ZipArchiveMode.Create, true))
                {
                    // 占位内容只用于检验目录长度，不代表有效 JSON 或真实资源文件。
                    foreach (var item in entries)
                    {
                        var entry = archive.CreateEntry(item.Name, System.IO.Compression.CompressionLevel.NoCompression);
                        using (var output = entry.Open())
                        {
                            var bytes = new byte[checked((int)item.ByteLength)];
                            output.Write(bytes, 0, bytes.Length);
                        }
                    }
                }
                return stream.ToArray();
            }
        }

        /// <summary>四项真实 JSON 独立恢复，保留描述与原稿身份，源流仍归调用方。</summary>
        [TestMethod]
        public void MetadataReader_RoundTripsIndependentMetadata()
        {
            var project = FireflyProject.CreateNew("样例工程");
            var circle = new CircleObject();
            circle.Rename("样例圆");
            var entries = CreateMetadataEntries(project, new ProjectObjectDocument(new[] { circle }));
            var bytes = CreateMetadataZip(entries);
            ProjectPackageMetadata restored;
            using (var stream = new System.IO.MemoryStream(bytes, false))
            {
                restored = ProjectPackageMetadataReader.Read(stream);
                Assert.IsTrue(stream.CanRead);
            }
            Assert.AreEqual(project.Info.Id, restored.Description.Info.Id);
            Assert.AreEqual("样例工程", restored.Description.Info.Name);
            Assert.AreEqual(circle.Id, restored.Objects.GetSnapshot()[0].Id);
            Assert.AreEqual("样例圆", restored.Objects.GetSnapshot()[0].Name);
            Assert.AreEqual(4, restored.Directory.Entries.Count);
            Assert.AreEqual(0, restored.Resources.Entries.Count);
        }

        /// <summary>格式识别优先于其他 JSON，错误格式不读取后续内容。</summary>
        [TestMethod]
        public void MetadataReader_RejectsUnsupportedFormatFirst()
        {
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.FormatEntry] = System.Text.Encoding.UTF8.GetBytes(
                "{\"formatId\":\"firefly.offline-project\",\"schemaRevision\":2}");
            entries[ProjectPackageLayout.ProjectEntry] = new byte[] { 255 };
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageMetadataReader.Read(stream));
                Assert.IsTrue(stream.CanRead);
            }
        }

        /// <summary>任何固定条目的非法 JSON 均不能产生元数据候选。</summary>
        [TestMethod]
        public void MetadataReader_RejectsInvalidJsonInEverySection()
        {
            foreach (var name in new[] { ProjectPackageLayout.FormatEntry, ProjectPackageLayout.ProjectEntry,
                ProjectPackageLayout.ObjectsEntry, ProjectPackageLayout.ResourcesEntry })
            {
                var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
                entries[name] = System.Text.Encoding.UTF8.GetBytes("{\"invalid\":true}");
                using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
                {
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageMetadataReader.Read(stream));
                    Assert.IsTrue(stream.CanRead);
                }
            }
        }

        /// <summary>只恢复资源声明；同长度不同摘要的人工资源尚不在元数据读取范围内。</summary>
        [TestMethod]
        public void MetadataReader_DoesNotReadResourcePayload()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(),
                "sample.png", ImageAssetFormat.Png));
            var declaration = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { declaration }));
            entries[declaration.EntryName] = new byte[] { 9, 9 };
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var restored = ProjectPackageMetadataReader.Read(stream);
                Assert.AreEqual(1, restored.Resources.Entries.Count);
                Assert.IsTrue(declaration.Digest.HasSameContent(restored.Resources.Entries[0].Digest));
                Assert.AreEqual(2L, restored.Directory.ResourceBytes);
            }
        }

        /// <summary>资源清单与真实 ZIP 目录声明的缺失、额外或长度冲突均拒绝。</summary>
        [TestMethod]
        public void MetadataReader_RejectsResourceDirectoryConflicts()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(),
                "sample.png", ImageAssetFormat.Png));
            var declaration = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { declaration }));
            foreach (var payload in new[] { null, new byte[] { 1 }, new byte[] { 1, 2, 3 } })
            {
                if (payload == null) entries.Remove(declaration.EntryName);
                else entries[declaration.EntryName] = payload;
                using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageMetadataReader.Read(stream));
            }
            entries[declaration.EntryName] = new byte[] { 1, 2 };
            entries[ProjectPackageLayout.GetResourcePath(new ProjectResourceKey(Guid.NewGuid(), Guid.NewGuid()))] = new byte[] { 1 };
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageMetadataReader.Read(stream));
        }

        /// <summary>中央目录中元数据长度声明被修改时，不接受短读或额外实际解压字节。</summary>
        [TestMethod]
        public void MetadataReader_RejectsIncorrectActualMetadataLength()
        {
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            var original = CreateMetadataZip(entries);
            // 测试归档由框架生成；末尾普通 ZIP 结束记录包含中央目录起点。
            int central = BitConverter.ToInt32(original, original.Length - 22 + 16);
            int size = entries[ProjectPackageLayout.FormatEntry].Length;
            Assert.AreEqual(0x02014b50u, BitConverter.ToUInt32(original, central));
            Assert.AreEqual(ProjectPackageLayout.FormatEntry,
                System.Text.Encoding.UTF8.GetString(original, central + 46, BitConverter.ToUInt16(original, central + 28)));
            foreach (int declared in new[] { size - 1, size + 1 })
            {
                var invalid = (byte[])original.Clone();
                Array.Copy(BitConverter.GetBytes(declared), 0, invalid, central + 24, 4);
                using (var stream = new System.IO.MemoryStream(invalid, false))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageMetadataReader.Read(stream));
            }
        }

        /// <summary>生成四项独立人工元数据，供实际归档读取测试复用。</summary>
        /// <param name="project">离线描述模型。</param>
        /// <param name="objects">可选普通图形原稿。</param>
        /// <returns>按固定名称组织的独立字节。</returns>
        private static System.Collections.Generic.Dictionary<string, byte[]> CreateMetadataEntries(
            FireflyProject project, ProjectObjectDocument objects = null)
        {
            return new System.Collections.Generic.Dictionary<string, byte[]>(StringComparer.Ordinal)
            {
                { ProjectPackageLayout.FormatEntry, ProjectDescriptionCodec.EncodeFormat() },
                { ProjectPackageLayout.ProjectEntry, ProjectDescriptionCodec.EncodeDescription(
                    new ProjectDescriptionSnapshot(project.Info, project.Workpiece, project.Workspace)) },
                { ProjectPackageLayout.ObjectsEntry, ProjectObjectCodec.Encode(objects ?? project.Objects) },
                { ProjectPackageLayout.ResourcesEntry, ProjectResourceManifestCodec.Encode(
                    new ProjectPackageResources(new ProjectPackageResource[0])) }
            };
        }

        /// <summary>构建实际内存 ZIP，固定先写格式条目，其余顺序不限。</summary>
        /// <param name="entries">人工条目内容。</param>
        /// <returns>独立归档字节。</returns>
        private static byte[] CreateMetadataZip(System.Collections.Generic.Dictionary<string, byte[]> entries)
        {
            using (var stream = new System.IO.MemoryStream())
            {
                using (var archive = new System.IO.Compression.ZipArchive(stream,
                    System.IO.Compression.ZipArchiveMode.Create, true))
                {
                    // 确保格式条目位于第一条，供声明长度修改测试确定定位。
                    foreach (var pair in entries.OrderBy(item => item.Key == ProjectPackageLayout.FormatEntry ? 0 : 1))
                    {
                        var entry = archive.CreateEntry(pair.Key, System.IO.Compression.CompressionLevel.Optimal);
                        using (var output = entry.Open()) output.Write(pair.Value, 0, pair.Value.Length);
                    }
                }
                return stream.ToArray();
            }
        }

        /// <summary>无资源归档也返回完整独立候选，源流所有权保持不变。</summary>
        [TestMethod]
        public void ContentReader_EmptyResourcesRoundTrip()
        {
            var project = FireflyProject.CreateNew("空文档");
            var bytes = CreateMetadataZip(CreateMetadataEntries(project));
            using (var source = new System.IO.MemoryStream(bytes, false))
            using (var candidate = ProjectPackageContentReader.Read(source))
            {
                Assert.AreEqual(project.Info.Id, candidate.Metadata.Description.Info.Id);
                Assert.AreEqual(0, candidate.ResourceCount);
                Assert.AreEqual(0L, candidate.ResourceBytes);
                Assert.IsTrue(source.CanRead);
            }
        }

        /// <summary>同一资源的多个准确版本保留原始字节，关闭源流后候选仍可独立读取。</summary>
        [TestMethod]
        public void ContentReader_RestoresIndependentExactVersions()
        {
            var id = Guid.NewGuid();
            var a = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var first = new byte[] { 0, 1, 255 };
            var second = new byte[70001];
            for (int i = 0; i < second.Length; i++) second[i] = (byte)(i % 251);
            var declarations = new ProjectPackageResources(new[] {
                new ProjectPackageResource(a, ProjectResourceDigest.Compute(first)),
                new ProjectPackageResource(b, ProjectResourceDigest.Compute(second)) });
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("样例"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(declarations);
            entries[ProjectPackageLayout.GetResourcePath(a.Key)] = first;
            entries[ProjectPackageLayout.GetResourcePath(b.Key)] = second;
            ProjectPackageContentCandidate candidate;
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                candidate = ProjectPackageContentReader.Read(source);
                Assert.IsTrue(source.CanRead);
            }
            using (candidate)
            {
                Assert.AreEqual(2, candidate.ResourceCount);
                Assert.AreEqual((long)first.Length + second.Length, candidate.ResourceBytes);
                AssertCandidateBytes(candidate, a, first);
                AssertCandidateBytes(candidate, b, second);
                var missing = new ProjectResourceDescriptor(new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
                Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, candidate.TryOpen(missing, out var unused));
                Assert.IsNull(unused);
                var conflict = new ProjectResourceDescriptor(new ImageAssetReference(id, a.Key.ContentVersion, "other.png", ImageAssetFormat.Png));
                Assert.AreEqual(ProjectResourceStoreStatus.MetadataMismatch, candidate.TryOpen(conflict, out unused));
            }
        }

        /// <summary>同长度损坏内容被拒绝，准确版本诊断仍可取得。</summary>
        [TestMethod]
        public void ContentReader_RejectsDigestMismatch()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { resource }));
            entries[resource.EntryName] = new byte[] { 1, 9 };
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageContentReader.Read(source));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
                Assert.IsTrue(source.CanRead);
            }
        }

        /// <summary>真实 ZIP 中缺失资源或声明长度冲突保留目录诊断。</summary>
        [TestMethod]
        public void ContentReader_RejectsDirectoryMismatch()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(new byte[] { 1, 2 }));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { resource }));
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageContentReader.Read(source));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.Directory, ProjectResourceFailureCode.MissingEntry);
            }
            entries[resource.EntryName] = new byte[] { 1 };
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageContentReader.Read(source));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.Directory,
                    ProjectResourceFailureCode.DirectoryLengthMismatch, ProjectResourceStoreStatus.ContentLengthMismatch);
            }
        }

        /// <summary>后续条目摘要失败时不交付部分候选；修正人工归档后可重新恢复。</summary>
        [TestMethod]
        public void ContentReader_LaterFailureDoesNotPublishPartialCandidate()
        {
            var a = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var b = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png));
            var digest = ProjectResourceDigest.Compute(new byte[] { 1 });
            var resources = new ProjectPackageResources(new[] { new ProjectPackageResource(a, digest), new ProjectPackageResource(b, digest) });
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(resources);
            entries[resources.Entries[0].EntryName] = new byte[] { 1 };
            entries[resources.Entries[1].EntryName] = new byte[] { 9 };
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageContentReader.Read(source));
                AssertResourceFailure(ex, resources.Entries[1].Descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
                Assert.IsTrue(source.CanRead);
            }
            entries[resources.Entries[1].EntryName] = new byte[] { 1 };
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            using (var restored = ProjectPackageContentReader.Read(source))
                Assert.AreEqual(2, restored.ResourceCount);
        }

        /// <summary>候选释放后禁止新资源读取，已交付只读流仍可独立使用。</summary>
        [TestMethod]
        public void ContentReader_CandidateOwnsStoreLifetime()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var bytes = new byte[] { 4, 5 };
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(bytes));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("工程"));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(new ProjectPackageResources(new[] { resource }));
            entries[resource.EntryName] = bytes;
            using (var source = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            using (var candidate = ProjectPackageContentReader.Read(source))
            {
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, candidate.TryOpen(descriptor, out var stream));
                using (stream)
                {
                    Assert.IsFalse(stream.CanWrite);
                    candidate.Dispose();
                    candidate.Dispose();
                    Assert.ThrowsException<ObjectDisposedException>(() => candidate.TryOpen(descriptor, out var ignored));
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = candidate.ResourceCount; });
                    Assert.AreEqual(4, stream.ReadByte());
                    Assert.AreEqual(5, stream.ReadByte());
                    Assert.AreEqual(-1, stream.ReadByte());
                }
                Assert.IsTrue(source.CanRead);
            }
        }

        /// <summary>按准确元数据核对独立只读流的全部原始字节。</summary>
        /// <param name="candidate">已核验候选。</param>
        /// <param name="descriptor">准确资源元数据。</param>
        /// <param name="expected">预期人工字节。</param>
        private static void AssertCandidateBytes(ProjectPackageContentCandidate candidate,
            ProjectResourceDescriptor descriptor, byte[] expected)
        {
            Assert.AreEqual(ProjectResourceStoreStatus.Ready, candidate.TryOpen(descriptor, out var stream));
            using (stream)
            using (var output = new System.IO.MemoryStream())
            {
                Assert.IsFalse(stream.CanWrite);
                stream.CopyTo(output);
                CollectionAssert.AreEqual(expected, output.ToArray());
            }
        }

        /// <summary>完整普通离线文档候选保留身份、原稿、资源与提示。</summary>
        [TestMethod]
        public void DocumentReader_RestoresConsistentDocument()
        {
            var project = FireflyProject.CreateNew("样例");
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
            var image = new ImageObject();
            image.ReplaceAsset(asset);
            var descriptor = new ProjectResourceDescriptor(asset);
            var bytes = new byte[] { 1, 2, 3 };
            var entries = CreateMetadataEntries(project, new ProjectObjectDocument(new[] { image }));
            SetDocumentResource(entries, descriptor, bytes);
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            using (var candidate = ProjectPackageDocumentReader.Read(stream))
            {
                Assert.AreEqual(project.Info.Id, candidate.Document.Info.Id);
                Assert.AreEqual(image.Id, candidate.Document.Objects.GetSnapshot()[0].Id);
                Assert.IsTrue(candidate.Document.Resources.Contains(asset));
                Assert.IsFalse(candidate.Validation.HasErrors);
                Assert.IsTrue(candidate.Validation.Issues.Any(x => x.Code == ProjectValidationCode.NoReferenceModel));
                Assert.AreEqual(1, candidate.ResourceCount);
                Assert.AreEqual(3L, candidate.ResourceBytes);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, candidate.TryOpen(descriptor, out var data));
                using (data)
                using (var output = new System.IO.MemoryStream())
                {
                    Assert.IsFalse(data.CanWrite);
                    data.CopyTo(output);
                    CollectionAssert.AreEqual(bytes, output.ToArray());
                }
                Assert.IsTrue(stream.CanRead);
            }
        }

        /// <summary>缺失图片版本报告准确对象及资源身份，不返回部分文档。</summary>
        [TestMethod]
        public void DocumentReader_RejectsMissingImageReference()
        {
            var image = new ImageObject();
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            image.ReplaceAsset(asset);
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("样例"), new ProjectObjectDocument(new[] { image }));
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsTrue(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                var issue = report.Issues.Single(x => x.Code == ProjectValidationCode.MissingImageReference);
                Assert.AreEqual(image.Id, issue.ObjectId.Value);
                Assert.AreEqual(asset.ResourceId, issue.ResourceId.Value);
                Assert.AreEqual(asset.ContentVersion, issue.ContentVersion.Value);
                Assert.IsTrue(stream.CanRead);
            }
        }

        /// <summary>同一准确版本的显示元数据冲突不会被静默修订。</summary>
        [TestMethod]
        public void DocumentReader_RejectsConflictingImageReference()
        {
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var conflict = new ImageAssetReference(asset.ResourceId, asset.ContentVersion, "b.png", ImageAssetFormat.Png);
            var image = new ImageObject();
            image.ReplaceAsset(asset);
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("样例"), new ProjectObjectDocument(new[] { image }));
            SetDocumentResource(entries, new ProjectResourceDescriptor(conflict), new byte[] { 1 });
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsTrue(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                Assert.AreEqual(1, report.ErrorCount);
                Assert.AreEqual(image.Id, report.Issues.Single(x => x.Code == ProjectValidationCode.ConflictingImageReference).ObjectId.Value);
            }
        }

        /// <summary>离线参考资料引用缺失或元数据冲突保留准确诊断，不读取资料格式。</summary>
        [TestMethod]
        public void DocumentReader_RejectsReferenceMetadataConflicts()
        {
            var project = FireflyProject.CreateNew("样例");
            var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "a.stl");
            var entries = CreateMetadataEntries(project);
            entries[ProjectPackageLayout.ProjectEntry] = ProjectDescriptionCodec.EncodeDescription(
                new ProjectDescriptionSnapshot(project.Info, new WorkpieceInfo(referenceModel: reference), project.Workspace));
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsTrue(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                Assert.AreEqual(reference.ResourceId, report.Issues.Single(x => x.Code == ProjectValidationCode.MissingModelReference).ResourceId.Value);
            }
            var conflict = new ProjectReferenceModel(reference.ResourceId, reference.ContentVersion, "b.stl");
            SetDocumentResource(entries, new ProjectResourceDescriptor(conflict), new byte[] { 1 });
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsTrue(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                Assert.AreEqual(reference.ContentVersion, report.Issues.Single(x => x.Code == ProjectValidationCode.ConflictingModelReference).ContentVersion.Value);
            }
        }

        /// <summary>警告、空图片和未引用资料保留在独立报告及文档中。</summary>
        [TestMethod]
        public void DocumentReader_PreservesWarningsAndUnusedResources()
        {
            var text = new TextObject();
            var rectangle = new RectangleObject();
            text.SetTextProperties("示例", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(rectangle.Id)), text.Variables);
            var image = new ImageObject();
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("样例"),
                new ProjectObjectDocument(new IGeometryObject[] { text, rectangle, image }));
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            SetDocumentResource(entries, new ProjectResourceDescriptor(asset), new byte[] { 1 });
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            using (var candidate = ProjectPackageDocumentReader.Read(stream))
            {
                Assert.IsFalse(candidate.Validation.HasErrors);
                Assert.AreEqual(1, candidate.Validation.WarningCount);
                Assert.IsTrue(candidate.Validation.Issues.Any(x => x.Code == ProjectValidationCode.EmptyImageDraft));
                Assert.IsTrue(candidate.Validation.Issues.Any(x => x.Code == ProjectValidationCode.UnreferencedImage));
                Assert.AreEqual(3, candidate.Document.Objects.Count);
                Assert.AreEqual(1, candidate.ResourceCount);
            }
        }

        /// <summary>跨模块错误优先于损坏资源读取；元数据修正后摘要失败仍阻止交付。</summary>
        [TestMethod]
        public void DocumentReader_ValidatesBeforeResourceRecovery()
        {
            var project = FireflyProject.CreateNew("样例");
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var missing = new ImageObject();
            missing.ReplaceAsset(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "missing.png", ImageAssetFormat.Png));
            var entries = CreateMetadataEntries(project, new ProjectObjectDocument(new[] { missing }));
            var descriptor = new ProjectResourceDescriptor(asset);
            SetDocumentResource(entries, descriptor, new byte[] { 1 });
            entries[ProjectPackageLayout.GetResourcePath(descriptor.Key)] = new byte[] { 9 };
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsTrue(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                Assert.IsTrue(report.HasErrors);
                Assert.IsFalse(ProjectResourceFailure.TryGet(ex, out var unused));
            }
            entries[ProjectPackageLayout.ObjectsEntry] = ProjectObjectCodec.Encode(project.Objects);
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsFalse(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
            }
        }

        /// <summary>为人工归档添加一项原始资源声明和不透明测试字节。</summary>
        /// <param name="entries">内存归档条目。</param>
        /// <param name="descriptor">准确资源描述。</param>
        /// <param name="bytes">人工测试字节。</param>
        private static void SetDocumentResource(System.Collections.Generic.Dictionary<string, byte[]> entries,
            ProjectResourceDescriptor descriptor, byte[] bytes)
        {
            var resource = new ProjectPackageResource(descriptor, ProjectResourceDigest.Compute(bytes));
            entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(
                new ProjectPackageResources(new[] { resource }));
            entries[resource.EntryName] = bytes;
        }

        /// <summary>四个固定元数据的无效 JSON 分别报告准确阶段，保持既有异常类型。</summary>
        [TestMethod]
        public void PackageReadRegression_ReportsEveryMetadataStage()
        {
            var names = new[] { ProjectPackageLayout.FormatEntry, ProjectPackageLayout.ProjectEntry,
                ProjectPackageLayout.ObjectsEntry, ProjectPackageLayout.ResourcesEntry };
            var stages = new[] { ProjectPackageReadStage.Format, ProjectPackageReadStage.Description,
                ProjectPackageReadStage.Objects, ProjectPackageReadStage.Resources };
            for (int i = 0; i < names.Length; i++)
            {
                var entries = CreateMetadataEntries(FireflyProject.CreateNew("普通文档"));
                entries[names[i]] = new byte[] { 123 };
                using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
                {
                    var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                    AssertPackageReadFailure(ex, stages[i], names[i]);
                    Assert.IsTrue(stream.CanRead);
                    Assert.IsFalse(ProjectResourceFailure.TryGet(ex, out var unused));
                }
            }
        }

        /// <summary>全局物理容量与目录缺项报告目录阶段，不虚构条目名称。</summary>
        [TestMethod]
        public void PackageReadRegression_ReportsDirectoryStage()
        {
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("普通文档"));
            var valid = CreateMetadataZip(entries);
            using (var stream = new System.IO.MemoryStream(valid, false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageMetadataReader.Read(stream, maxArchiveBytes: valid.Length - 1));
                AssertPackageReadFailure(ex, ProjectPackageReadStage.Directory, null);
                Assert.AreEqual(0L, stream.Position);
            }
            entries.Remove(ProjectPackageLayout.ObjectsEntry);
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                AssertPackageReadFailure(ex, ProjectPackageReadStage.Directory, null);
                Assert.IsTrue(stream.CanRead);
            }
        }

        /// <summary>资源清单与目录冲突同时保留全局阶段及原始准确资源诊断。</summary>
        [TestMethod]
        public void PackageReadRegression_PreservesBothDirectoryDiagnostics()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("普通文档"));
            SetDocumentResource(entries, descriptor, new byte[] { 1, 2 });
            entries.Remove(ProjectPackageLayout.GetResourcePath(descriptor.Key));
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                AssertPackageReadFailure(ex, ProjectPackageReadStage.ResourceDirectory, ProjectPackageLayout.ResourcesEntry);
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.Directory, ProjectResourceFailureCode.MissingEntry);
            }
        }

        /// <summary>元数据失败不污染后续成功候选，也不改变独立文档身份。</summary>
        [TestMethod]
        public void PackageReadRegression_FailureThenIndependentSuccess()
        {
            var project = FireflyProject.CreateNew("普通文档");
            var entries = CreateMetadataEntries(project);
            var valid = CreateMetadataZip(entries);
            entries[ProjectPackageLayout.ObjectsEntry] = new byte[] { 123 };
            using (var bad = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(bad));
                AssertPackageReadFailure(ex, ProjectPackageReadStage.Objects, ProjectPackageLayout.ObjectsEntry);
            }
            using (var good = new System.IO.MemoryStream(valid, false))
            using (var first = ProjectPackageDocumentReader.Read(good))
            {
                good.Position = 0;
                using (var second = ProjectPackageDocumentReader.Read(good))
                {
                    Assert.AreEqual(project.Info.Id, first.Document.Info.Id);
                    Assert.AreEqual(project.Info.Id, second.Document.Info.Id);
                    Assert.AreNotSame(first.Document, second.Document);
                    first.Dispose();
                    Assert.AreEqual(0, second.ResourceCount);
                    Assert.IsFalse(second.Validation.HasErrors);
                }
            }
        }

        /// <summary>完整候选的实际资源错误不被误标为元数据阶段错误。</summary>
        [TestMethod]
        public void PackageReadRegression_SeparatesContentFailure()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png));
            var entries = CreateMetadataEntries(FireflyProject.CreateNew("普通文档"));
            SetDocumentResource(entries, descriptor, new byte[] { 1 });
            entries[ProjectPackageLayout.GetResourcePath(descriptor.Key)] = new byte[] { 9 };
            using (var stream = new System.IO.MemoryStream(CreateMetadataZip(entries), false))
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                Assert.IsFalse(ProjectPackageReadFailure.TryGet(ex, out var unused));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
            }
        }

        /// <summary>不为调用参数错误创建虚假读取诊断，诊断按实例隔离。</summary>
        [TestMethod]
        public void PackageReadRegression_DiagnosticsAreInstanceScoped()
        {
            var ex = Assert.ThrowsException<ArgumentNullException>(() => ProjectPackageMetadataReader.Read(null));
            Assert.IsFalse(ProjectPackageReadFailure.TryGet(ex, out var unused));
            Assert.IsFalse(ProjectPackageReadFailure.TryGet(null, out unused));
            using (var stream = new System.IO.MemoryStream(new byte[] { 1, 2 }, false))
            {
                var first = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageDocumentReader.Read(stream));
                AssertPackageReadFailure(first, ProjectPackageReadStage.Directory, null);
                Assert.IsFalse(ProjectPackageReadFailure.TryGet(new System.IO.InvalidDataException(first.Message), out unused));
            }
        }

        /// <summary>比较稳定阶段和固定条目，不解析本地化错误消息。</summary>
        /// <param name="exception">实际异常。</param>
        /// <param name="stage">预期读取阶段。</param>
        /// <param name="entryName">固定名称或空值。</param>
        private static void AssertPackageReadFailure(Exception exception, ProjectPackageReadStage stage, string entryName)
        {
            Assert.IsTrue(ProjectPackageReadFailure.TryGet(exception, out var failure));
            Assert.AreEqual(stage, failure.Stage);
            Assert.AreEqual(entryName, failure.EntryName);
        }

        /// <summary>空文档预检冻结四项有效 JSON，并保留原有信息提示。</summary>
        [TestMethod]
        public void SavePreflight_EmptyDocumentCreatesCompletePlan()
        {
            var document = FireflyProject.CreateNew("普通文档");
            using (var store = new ProjectResourceStore())
            {
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                Assert.AreEqual(4, plan.Directory.Entries.Count);
                Assert.AreEqual(0, plan.Directory.ResourceCount);
                Assert.AreEqual(0, plan.Resources.Entries.Count);
                Assert.IsFalse(plan.Validation.HasErrors);
                Assert.IsTrue(plan.Validation.Issues.Any(x => x.Code == ProjectValidationCode.EmptyDocument));
                ProjectDescriptionCodec.ValidateFormat(plan.GetMetadataBytes(ProjectPackageLayout.FormatEntry));
                Assert.AreEqual(document.Info.Id, ProjectDescriptionCodec.DecodeDescription(
                    plan.GetMetadataBytes(ProjectPackageLayout.ProjectEntry)).Info.Id);
                Assert.AreEqual(0, ProjectObjectCodec.Decode(plan.GetMetadataBytes(ProjectPackageLayout.ObjectsEntry)).Count);
                Assert.AreEqual(0, ProjectResourceManifestCodec.Decode(
                    plan.GetMetadataBytes(ProjectPackageLayout.ResourcesEntry)).Entries.Count);
                foreach (var entry in plan.Directory.Entries)
                    Assert.AreEqual(entry.ByteLength, plan.GetMetadataBytes(entry.Name).LongLength);
            }
        }

        /// <summary>正式版本及原始摘要准确冻结，未登记到文档的历史版本不写入计划。</summary>
        [TestMethod]
        public void SavePreflight_PreservesFormalVersionsAndWarnings()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(a.ResourceId, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var image = new ImageObject();
            image.ReplaceAsset(a);
            var text = new TextObject();
            var rectangle = new RectangleObject();
            text.SetTextProperties("示例", text.Font, text.Layout,
                TextShapeSettings.AlongCurve(new CurveTextSettings(rectangle.Id)), text.Variables);
            var document = new FireflyProject(empty.Info,
                new ProjectObjectDocument(new IGeometryObject[] { image, text, rectangle }),
                new ProjectResourceManifest(new[] { a }), empty.Workspace);
            using (var store = new ProjectResourceStore())
            {
                var descriptor = new ProjectResourceDescriptor(a);
                var bytes = new byte[] { 1, 2, 3 };
                store.Register(descriptor, bytes);
                store.Register(new ProjectResourceDescriptor(b), new byte[] { 9 });
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                Assert.AreEqual(1, plan.Validation.WarningCount);
                Assert.AreEqual(1, plan.Resources.Entries.Count);
                Assert.AreEqual(1, plan.Directory.ResourceCount);
                Assert.AreEqual(3L, plan.Directory.ResourceBytes);
                Assert.IsTrue(plan.Resources.Entries[0].Descriptor.HasSameMetadata(descriptor));
                Assert.IsTrue(plan.Resources.Entries[0].Digest.HasSameContent(ProjectResourceDigest.Compute(bytes)));
                Assert.AreEqual(2, store.VersionCount);
                CollectionAssert.AreEqual(new[] { image.Id, text.Id, rectangle.Id }, ProjectObjectCodec.Decode(
                    plan.GetMetadataBytes(ProjectPackageLayout.ObjectsEntry)).GetSnapshot().Select(x => x.Id).ToArray());
            }
        }

        /// <summary>预检计划独立于源仓库生命周期及调用方对返回数组的修改。</summary>
        [TestMethod]
        public void SavePreflight_MetadataBytesAreIsolated()
        {
            var document = FireflyProject.CreateNew("普通文档");
            ProjectPackageSavePlan first;
            ProjectPackageSavePlan second;
            using (var store = new ProjectResourceStore())
            {
                first = ProjectPackageSavePreflight.Prepare(document, store);
                second = ProjectPackageSavePreflight.Prepare(document, store);
            }
            foreach (var item in first.Directory.Entries)
            {
                var bytes = first.GetMetadataBytes(item.Name);
                bytes[0] ^= 0x7f;
                CollectionAssert.AreEqual(second.GetMetadataBytes(item.Name), first.GetMetadataBytes(item.Name));
            }
            Assert.ThrowsException<ArgumentException>(() => first.GetMetadataBytes("Format.json"));
            Assert.ThrowsException<ArgumentException>(() => first.GetMetadataBytes("assets/extra.bin"));
            Assert.ThrowsException<ArgumentNullException>(() => first.GetMetadataBytes(null));
        }

        /// <summary>未支持对象拒绝预检，提供完整审查报告而不是有损序列化。</summary>
        [TestMethod]
        public void SavePreflight_RejectsUnsupportedDocumentBeforeResources()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var point = new PointObject();
            var document = new FireflyProject(empty.Info, new ProjectObjectDocument(new[] { point }),
                empty.Resources, empty.Workspace);
            // 已释放仓库不能被访问；文档错误必须先拦截。
            var store = new ProjectResourceStore();
            store.Dispose();
            var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                ProjectPackageSavePreflight.Prepare(document, store));
            Assert.IsTrue(ProjectPackageSavePreflight.TryGetValidation(ex, out var report));
            Assert.AreEqual(point.Id, report.Issues.Single(x => x.Code == ProjectValidationCode.UnsupportedObjectRecord).ObjectId.Value);
            Assert.IsFalse(ProjectPackageSavePreflight.TryGetValidation(new System.IO.InvalidDataException(ex.Message), out var unused));
            Assert.AreEqual(1, document.Objects.Count);
        }

        /// <summary>缺失准确版本及元数据冲突仍使用原有单资源诊断。</summary>
        [TestMethod]
        public void SavePreflight_RejectsMissingOrConflictingResource()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var document = new FireflyProject(empty.Info, empty.Objects, new ProjectResourceManifest(new[] { a }), empty.Workspace);
            using (var store = new ProjectResourceStore())
            {
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageSavePreflight.Prepare(document, store));
                var key = new ProjectResourceKey(a.ResourceId, a.ContentVersion);
                AssertResourceFailure(ex, key, ProjectResourceFailureStage.Capture,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.NotFound);
                var other = new ImageAssetReference(a.ResourceId, a.ContentVersion, "other.png", ImageAssetFormat.Png);
                store.Register(new ProjectResourceDescriptor(other), new byte[] { 1 });
                ex = Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageSavePreflight.Prepare(document, store));
                AssertResourceFailure(ex, key, ProjectResourceFailureStage.Capture,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.MetadataMismatch);
                Assert.AreEqual(1, store.VersionCount);
                Assert.IsFalse(ProjectPackageSavePreflight.TryGetValidation(ex, out var unused));
            }
        }

        /// <summary>目标资源容量和实际 JSON 字节上限独立检查，失败不改变原稿或仓库。</summary>
        [TestMethod]
        public void SavePreflight_RejectsLimitsAndInvalidMetadata()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png);
            var document = new FireflyProject(empty.Info, empty.Objects, new ProjectResourceManifest(new[] { a, b }), empty.Workspace);
            using (var store = new ProjectResourceStore())
            {
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1, 2 });
                store.Register(new ProjectResourceDescriptor(b), new byte[] { 3, 4 });
                foreach (var limits in new[] { new ProjectResourceLimits(1, 4, 2),
                    new ProjectResourceLimits(2, 3, 2), new ProjectResourceLimits(2, 4, 1) })
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageSavePreflight.Prepare(document, store, limits));
                Assert.AreEqual(4L, ProjectPackageSavePreflight.Prepare(document, store,
                    new ProjectResourceLimits(2, 4, 2)).Resources.TotalBytes);
                var invalid = empty.WithDescription("普通文档", new string((char)0xD800, 1), empty.Workpiece);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageSavePreflight.Prepare(invalid, store));
                var oversized = empty.WithDescription("普通文档", new string('a', ProjectPackageLayout.MaxProjectBytes), empty.Workpiece);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageSavePreflight.Prepare(oversized, store));
                Assert.AreEqual(2, store.VersionCount);
                Assert.AreEqual(4L, store.TotalBytes);
            }
        }

        /// <summary>实际无资源 ZIP 写入后可通过既有完整离线读取入口恢复。</summary>
        [TestMethod]
        public void ZipWriter_MetadataOnlyRoundTrip()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var text = new TextObject();
            text.SetTextProperties("示例 😀", text.Font, text.Layout, text.Shape, text.Variables);
            var document = new FireflyProject(empty.Info, new ProjectObjectDocument(new[] { text }),
                empty.Resources, empty.Workspace);
            using (var store = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                var directory = ProjectPackageZipWriter.WriteMetadataOnly(output, plan);
                Assert.AreEqual(4, directory.Entries.Count);
                Assert.AreEqual(0, directory.ResourceCount);
                Assert.AreEqual(0L, output.Position);
                Assert.IsTrue(output.CanWrite);
                using (var candidate = ProjectPackageDocumentReader.Read(output))
                {
                    Assert.AreEqual(document.Info.Id, candidate.Document.Info.Id);
                    Assert.AreEqual(text.Id, candidate.Document.Objects.GetSnapshot()[0].Id);
                    Assert.AreEqual("示例 😀", ((TextObject)candidate.Document.Objects.GetSnapshot()[0]).Content);
                    Assert.AreEqual(0, candidate.ResourceCount);
                    Assert.IsFalse(candidate.Validation.HasErrors);
                }
                Assert.IsTrue(output.CanRead);
            }
        }

        /// <summary>四项元数据按固定顺序写入，实际解压内容与冻结字节完全相同。</summary>
        [TestMethod]
        public void ZipWriter_PreservesFrozenMetadataBytes()
        {
            using (var store = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                ProjectPackageZipWriter.WriteMetadataOnly(output, plan);
                using (var archive = new System.IO.Compression.ZipArchive(output, System.IO.Compression.ZipArchiveMode.Read, true))
                {
                    CollectionAssert.AreEqual(new[] { ProjectPackageLayout.FormatEntry, ProjectPackageLayout.ProjectEntry,
                        ProjectPackageLayout.ObjectsEntry, ProjectPackageLayout.ResourcesEntry },
                        archive.Entries.Select(x => x.FullName).ToArray());
                    foreach (var entry in archive.Entries)
                    {
                        using (var input = entry.Open())
                        using (var bytes = new System.IO.MemoryStream())
                        {
                            input.CopyTo(bytes);
                            CollectionAssert.AreEqual(plan.GetMetadataBytes(entry.FullName), bytes.ToArray());
                            Assert.AreEqual(1980, entry.LastWriteTime.Year);
                        }
                    }
                }
            }
        }

        /// <summary>含正式原始资源的计划不能通过只写元数据入口生成残缺归档。</summary>
        [TestMethod]
        public void ZipWriter_RejectsPlansWithResourcesBeforeWriting()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var document = new FireflyProject(empty.Info, empty.Objects, new ProjectResourceManifest(new[] { asset }), empty.Workspace);
            using (var store = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                store.Register(new ProjectResourceDescriptor(asset), new byte[] { 1 });
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipWriter.WriteMetadataOnly(output, plan));
                Assert.AreEqual(0L, output.Length);
                Assert.AreEqual(0L, output.Position);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>非空、只读或不可定位目标在写入前拒绝，不改动现有内容。</summary>
        [TestMethod]
        public void ZipWriter_RejectsInvalidDestinationContracts()
        {
            using (var store = new ProjectResourceStore())
            {
                var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                using (var occupied = new System.IO.MemoryStream(new byte[] { 1, 2 }))
                {
                    occupied.Position = 1;
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipWriter.WriteMetadataOnly(occupied, plan));
                    Assert.AreEqual(1L, occupied.Position);
                    CollectionAssert.AreEqual(new byte[] { 1, 2 }, occupied.ToArray());
                }
                using (var readOnly = new System.IO.MemoryStream(new byte[0], false))
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipWriter.WriteMetadataOnly(readOnly, plan));
                using (var sequential = new SequentialIntegrityStream(new byte[0], 1))
                {
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipWriter.WriteMetadataOnly(sequential, plan));
                    Assert.AreEqual(0, sequential.ReadCalls);
                    Assert.IsTrue(sequential.CanRead);
                }
            }
        }

        /// <summary>物理成品上限独立验收；失败目标仍由调用方负责丢弃。</summary>
        [TestMethod]
        public void ZipWriter_EnforcesFinalPhysicalLimit()
        {
            using (var store = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            using (var retry = new System.IO.MemoryStream())
            {
                var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageZipWriter.WriteMetadataOnly(output, plan, 1));
                Assert.IsTrue(output.CanWrite);
                Assert.IsTrue(output.Length > 1);
                var directory = ProjectPackageZipWriter.WriteMetadataOnly(retry, plan);
                Assert.AreEqual(4, directory.Entries.Count);
                Assert.AreEqual(0L, retry.Position);
                Assert.ThrowsException<ArgumentOutOfRangeException>(() => ProjectPackageZipWriter.WriteMetadataOnly(
                    new System.IO.MemoryStream(), plan, 0));
            }
        }

        /// <summary>底层写入失败不关闭宿主流，冻结计划仍可用于新临时流。</summary>
        [TestMethod]
        public void ZipWriter_FailureKeepsPlanAndCallerOwnership()
        {
            using (var store = new ProjectResourceStore())
            using (var output = new FailingEntryStream(null, new System.IO.IOException("测试写入异常"), null))
            using (var retry = new System.IO.MemoryStream())
            {
                var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                Assert.ThrowsException<System.IO.IOException>(() => ProjectPackageZipWriter.WriteMetadataOnly(output, plan));
                Assert.IsTrue(output.CanWrite);
                Assert.AreEqual(0, output.CloseCalls);
                Assert.AreEqual(4, ProjectPackageZipWriter.WriteMetadataOnly(retry, plan).Entries.Count);
            }
        }

        /// <summary>普通离线归档保留准确版本和人工字节，排除清单外历史资源。</summary>
        [TestMethod]
        public void ZipResourceWriter_RoundTripsExactVersions()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var id = Guid.NewGuid();
            var a = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var extra = new ImageAssetReference(id, Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var image = new ImageObject();
            image.ReplaceAsset(a);
            var document = new FireflyProject(empty.Info, new ProjectObjectDocument(new[] { image }),
                new ProjectResourceManifest(new[] { a, b }), empty.Workspace);
            var first = new byte[] { 0, 255, 1 };
            var second = new byte[70003];
            for (int i = 0; i < second.Length; i++) second[i] = (byte)(i % 251);
            using (var store = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                var da = new ProjectResourceDescriptor(a);
                var db = new ProjectResourceDescriptor(b);
                store.Register(da, first);
                store.Register(db, second);
                store.Register(new ProjectResourceDescriptor(extra), new byte[] { 9 });
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                var directory = ProjectPackageZipWriter.Write(output, plan, store);
                Assert.AreEqual(6, directory.Entries.Count);
                Assert.AreEqual(2, directory.ResourceCount);
                Assert.AreEqual(70006L, directory.ResourceBytes);
                Assert.AreEqual(0L, output.Position);
                Assert.AreEqual(3, store.VersionCount);
                using (var restored = ProjectPackageDocumentReader.Read(output))
                {
                    Assert.AreEqual(document.Info.Id, restored.Document.Info.Id);
                    Assert.AreEqual(image.Id, restored.Document.Objects.GetSnapshot()[0].Id);
                    Assert.AreEqual(2, restored.ResourceCount);
                    foreach (var pair in new[] { Tuple.Create(da, first), Tuple.Create(db, second) })
                    {
                        Assert.AreEqual(ProjectResourceStoreStatus.Ready, restored.TryOpen(pair.Item1, out var stream));
                        using (stream)
                        using (var buffer = new System.IO.MemoryStream())
                        {
                            stream.CopyTo(buffer);
                            CollectionAssert.AreEqual(pair.Item2, buffer.ToArray());
                        }
                    }
                    Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound,
                        restored.TryOpen(new ProjectResourceDescriptor(extra), out var unused));
                    Assert.IsNull(unused);
                }
            }
        }

        /// <summary>空资源计划也能通过完整入口，保留旧入口的内容语义。</summary>
        [TestMethod]
        public void ZipResourceWriter_EmptyPlanRemainsCompatible()
        {
            using (var store = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                Assert.AreEqual(4, ProjectPackageZipWriter.Write(output, plan, store).Entries.Count);
                using (var restored = ProjectPackageDocumentReader.Read(output))
                    Assert.AreEqual(0, restored.ResourceCount);
                Assert.IsTrue(output.CanWrite);
            }
        }

        /// <summary>来源缺失及同长度摘要冲突必须在创建归档前拒绝。</summary>
        [TestMethod]
        public void ZipResourceWriter_RejectsChangedSourceBeforeWriting()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var descriptor = new ProjectResourceDescriptor(asset);
            var document = new FireflyProject(empty.Info, empty.Objects,
                new ProjectResourceManifest(new[] { asset }), empty.Workspace);
            using (var original = new ProjectResourceStore())
            using (var other = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                original.Register(descriptor, new byte[] { 1, 2 });
                var plan = ProjectPackageSavePreflight.Prepare(document, original);
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageZipWriter.Write(output, plan, other));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.NotFound);
                Assert.AreEqual(0L, output.Length);
                other.Register(descriptor, new byte[] { 1, 9 });
                ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageZipWriter.Write(output, plan, other));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
                Assert.AreEqual(0L, output.Length);
                Assert.AreEqual(0L, output.Position);
                Assert.AreEqual(1, original.VersionCount);
            }
        }

        /// <summary>不同元数据的同一版本不得替代冻结的准确资源。</summary>
        [TestMethod]
        public void ZipResourceWriter_RejectsConflictingMetadata()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var b = new ImageAssetReference(a.ResourceId, a.ContentVersion, "other.png", ImageAssetFormat.Png);
            var document = new FireflyProject(empty.Info, empty.Objects,
                new ProjectResourceManifest(new[] { a }), empty.Workspace);
            using (var original = new ProjectResourceStore())
            using (var other = new ProjectResourceStore())
            using (var output = new System.IO.MemoryStream())
            {
                original.Register(new ProjectResourceDescriptor(a), new byte[] { 1 });
                other.Register(new ProjectResourceDescriptor(b), new byte[] { 1 });
                var plan = ProjectPackageSavePreflight.Prepare(document, original);
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    ProjectPackageZipWriter.Write(output, plan, other));
                AssertResourceFailure(ex, new ProjectResourceKey(a.ResourceId, a.ContentVersion),
                    ProjectResourceFailureStage.WritePreflight, ProjectResourceFailureCode.StoreRejected,
                    ProjectResourceStoreStatus.MetadataMismatch);
                Assert.AreEqual(0L, output.Length);
            }
        }

        /// <summary>完整入口拒绝非空目标，成品容量失败后同一计划可以在新流重试。</summary>
        [TestMethod]
        public void ZipResourceWriter_TargetAndPhysicalLimits()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var document = new FireflyProject(empty.Info, empty.Objects,
                new ProjectResourceManifest(new[] { a }), empty.Workspace);
            using (var store = new ProjectResourceStore())
            using (var occupied = new System.IO.MemoryStream(new byte[] { 7, 8 }))
            using (var limited = new System.IO.MemoryStream())
            using (var retry = new System.IO.MemoryStream())
            {
                store.Register(new ProjectResourceDescriptor(a), new byte[] { 1, 2 });
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipWriter.Write(occupied, plan, store));
                CollectionAssert.AreEqual(new byte[] { 7, 8 }, occupied.ToArray());
                Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectPackageZipWriter.Write(limited, plan, store, 1));
                Assert.IsTrue(limited.CanWrite);
                Assert.AreEqual(1, ProjectPackageZipWriter.Write(retry, plan, store).ResourceCount);
                Assert.AreEqual(0L, retry.Position);
                Assert.AreEqual(1, store.VersionCount);
            }
        }

        /// <summary>归档底层写失败时保留主异常及宿主所有权，计划不被修改。</summary>
        [TestMethod]
        public void ZipResourceWriter_WriteFailureKeepsSourceAndPlan()
        {
            var empty = FireflyProject.CreateNew("普通文档");
            var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
            var descriptor = new ProjectResourceDescriptor(a);
            var document = new FireflyProject(empty.Info, empty.Objects,
                new ProjectResourceManifest(new[] { a }), empty.Workspace);
            var cause = new System.IO.IOException("测试写入失败");
            using (var store = new ProjectResourceStore())
            using (var failing = new FailingEntryStream(null, cause, null))
            using (var retry = new System.IO.MemoryStream())
            {
                store.Register(descriptor, new byte[] { 1 });
                var plan = ProjectPackageSavePreflight.Prepare(document, store);
                var ex = Assert.ThrowsException<System.IO.IOException>(() => ProjectPackageZipWriter.Write(failing, plan, store));
                Assert.AreSame(cause, ex);
                Assert.IsTrue(failing.CanWrite);
                Assert.AreEqual(0, failing.CloseCalls);
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.VerifyContent(descriptor, plan.Resources.Entries[0].Digest));
                Assert.AreEqual(1, ProjectPackageZipWriter.Write(retry, plan, store).ResourceCount);
            }
        }

        /// <summary>新建实际磁盘归档，读取端可独立恢复且没有遗留临时文件。</summary>
        [TestMethod]
        public void FileSaver_CreateNewRoundTrip()
        {
            WithSaveTestDirectory(directory =>
            {
                var document = FireflyProject.CreateNew("普通文档");
                var path = System.IO.Path.Combine(directory, "new.firefly");
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(document, store);
                    var result = ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.CreateNew);
                    Assert.AreEqual(4, result.Entries.Count);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                        Assert.AreEqual(document.Info.Id, restored.Document.Info.Id);
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>显式替换完成后，新归档可读取，目标文件名不发生变化。</summary>
        [TestMethod]
        public void FileSaver_ReplacesExistingDocument()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "replace.firefly");
                using (var store = new ProjectResourceStore())
                {
                    var first = FireflyProject.CreateNew("第一份文档");
                    var second = FireflyProject.CreateNew("第二份文档");
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(first, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(second, store),
                        store, ProjectPackageFileSaveMode.ReplaceExisting);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                        Assert.AreEqual(second.Info.Id, restored.Document.Info.Id);
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>两种提交模式不能隐式相互切换，原文件字节不受影响。</summary>
        [TestMethod]
        public void FileSaver_RequiresExplicitSaveMode()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "existing.firefly");
                var missing = System.IO.Path.Combine(directory, "missing.firefly");
                var original = new byte[] { 1, 2, 3 };
                System.IO.File.WriteAllBytes(path, original);
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                    Assert.ThrowsException<System.IO.IOException>(() =>
                        ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.CreateNew));
                    Assert.ThrowsException<System.IO.FileNotFoundException>(() =>
                        ProjectPackageFileSaver.Save(missing, plan, store, ProjectPackageFileSaveMode.ReplaceExisting));
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(path));
                    Assert.IsFalse(System.IO.File.Exists(missing));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>完整写入或成品验证失败时，原有文件不被覆盖，临时文件被清理。</summary>
        [TestMethod]
        public void FileSaver_FailedValidationPreservesOriginal()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "original.firefly");
                var empty = FireflyProject.CreateNew("普通文档");
                using (var store = new ProjectResourceStore())
                {
                    var original = ProjectPackageSavePreflight.Prepare(empty, store);
                    ProjectPackageFileSaver.Save(path, original, store, ProjectPackageFileSaveMode.CreateNew);
                    var before = System.IO.File.ReadAllBytes(path);
                    var next = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("新的文档"), store);
                    var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        ProjectPackageFileSaver.Save(path, next, store, ProjectPackageFileSaveMode.ReplaceExisting, 1));
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                    Assert.IsFalse(ProjectPackageFileSaver.TryGetCleanupFailure(ex, out var unused));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                    var missing = System.IO.Path.Combine(directory, "failed.firefly");
                    Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        ProjectPackageFileSaver.Save(missing, next, store, ProjectPackageFileSaveMode.CreateNew, 1));
                    Assert.IsFalse(System.IO.File.Exists(missing));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>Windows 文件共享冲突时禁止删除原文件或进行非原子覆盖回退。</summary>
        [TestMethod]
        public void FileSaver_LockedTargetRetainsOriginal()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "locked.firefly");
                var original = new byte[] { 4, 5, 6 };
                System.IO.File.WriteAllBytes(path, original);
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                    // 独占读取不允许删除或替换目标；失败时不进行降级写入。
                    using (var locked = new System.IO.FileStream(path, System.IO.FileMode.Open,
                        System.IO.FileAccess.Read, System.IO.FileShare.Read))
                    {
                        Assert.ThrowsException<System.IO.IOException>(() =>
                            ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.ReplaceExisting));
                        Assert.AreEqual(original.Length, locked.Length);
                    }
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>非法扩展名、提交模式及缺失父目录在创建临时文件前拦截。</summary>
        [TestMethod]
        public void FileSaver_RejectsInvalidTargetBeforeCreatingFiles()
        {
            WithSaveTestDirectory(directory =>
            {
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                    Assert.ThrowsException<ArgumentException>(() => ProjectPackageFileSaver.Save(
                        System.IO.Path.Combine(directory, "wrong.txt"), plan, store, ProjectPackageFileSaveMode.CreateNew));
                    Assert.ThrowsException<ArgumentOutOfRangeException>(() => ProjectPackageFileSaver.Save(
                        System.IO.Path.Combine(directory, "wrong.firefly"), plan, store, (ProjectPackageFileSaveMode)0));
                    Assert.ThrowsException<System.IO.DirectoryNotFoundException>(() => ProjectPackageFileSaver.Save(
                        System.IO.Path.Combine(directory, "missing", "new.firefly"), plan, store, ProjectPackageFileSaveMode.CreateNew));
                    Assert.AreEqual(0, System.IO.Directory.GetFileSystemEntries(directory).Length);
                }
            });
        }

        /// <summary>仅在测试专用独占目录进行磁盘保存回归，不接触外部文件。</summary>
        /// <param name="test">使用独立测试目录的操作。</param>
        private static void WithSaveTestDirectory(Action<string> test)
        {
            var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Firefly.SaveTest." + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try { test(directory); }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        /// <summary>目标初始冲突提供阶段诊断，不产生临时路径。</summary>
        [TestMethod]
        public void FileSaveRecovery_ReportsInitialTargetFailure()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "existing.firefly");
                System.IO.File.WriteAllBytes(path, new byte[] { 1 });
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                    var ex = Assert.ThrowsException<System.IO.IOException>(() =>
                        ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.CreateNew));
                    Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                    Assert.AreEqual(ProjectPackageFileSaveStage.ValidateTarget, failure.Stage);
                    Assert.AreEqual(ProjectPackageFileSaveMode.CreateNew, failure.Mode);
                    Assert.IsNull(failure.TemporaryPath);
                    Assert.IsFalse(failure.CommitStateUncertain);
                    Assert.IsFalse(ProjectPackageFileSaver.TryGetFailure(new System.IO.IOException(ex.Message), out var unused));
                    CollectionAssert.AreEqual(new byte[] { 1 }, System.IO.File.ReadAllBytes(path));
                }
            });
        }

        /// <summary>归档验证失败保留实际阶段及临时身份，只清理自身文件。</summary>
        [TestMethod]
        public void FileSaveRecovery_ValidationFailureCleansOnlyOwnedTemporary()
        {
            WithSaveTestDirectory(directory =>
            {
                var other = System.IO.Path.Combine(directory, ".firefly-save-other.tmp");
                var path = System.IO.Path.Combine(directory, "new.firefly");
                System.IO.File.WriteAllBytes(other, new byte[] { 7, 8 });
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(FireflyProject.CreateNew("普通文档"), store);
                    var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.CreateNew, 1));
                    Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                    Assert.AreEqual(ProjectPackageFileSaveStage.WriteArchive, failure.Stage);
                    Assert.AreEqual(directory, System.IO.Path.GetDirectoryName(failure.TemporaryPath));
                    Assert.IsFalse(System.IO.File.Exists(failure.TemporaryPath));
                    Assert.IsFalse(failure.CommitStateUncertain);
                    Assert.IsFalse(ProjectPackageFileSaver.TryGetCleanupFailure(ex, out var unused));
                    CollectionAssert.AreEqual(new byte[] { 7, 8 }, System.IO.File.ReadAllBytes(other));
                    Assert.IsFalse(System.IO.File.Exists(path));
                    ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.CreateNew);
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>文件共享冲突保留提交阶段的不确定状态；解除冲突后独立重试。</summary>
        [TestMethod]
        public void FileSaveRecovery_CommitFailureAndRetry()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "replace.firefly");
                using (var store = new ProjectResourceStore())
                {
                    var first = FireflyProject.CreateNew("旧文档");
                    var next = FireflyProject.CreateNew("新文档");
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(first, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    var original = System.IO.File.ReadAllBytes(path);
                    var plan = ProjectPackageSavePreflight.Prepare(next, store);
                    using (var locked = new System.IO.FileStream(path, System.IO.FileMode.Open,
                        System.IO.FileAccess.Read, System.IO.FileShare.Read))
                    {
                        var ex = Assert.ThrowsException<System.IO.IOException>(() =>
                            ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.ReplaceExisting));
                        Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                        Assert.AreEqual(ProjectPackageFileSaveStage.Commit, failure.Stage);
                        Assert.IsTrue(failure.CommitStateUncertain);
                        Assert.IsFalse(System.IO.File.Exists(failure.TemporaryPath));
                    }
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(path));
                    ProjectPackageFileSaver.Save(path, plan, store, ProjectPackageFileSaveMode.ReplaceExisting);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                        Assert.AreEqual(next.Info.Id, restored.Document.Info.Id);
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>故障注入：写入及关闭同时失败时主异常不被替换，关闭只尝试一次。</summary>
        [TestMethod]
        public void FileSaveRecovery_PreservesPrimaryAndCloseFailure()
        {
            var primary = new System.IO.IOException("测试主异常");
            var close = new System.IO.IOException("测试关闭异常");
            int calls = 0;
            bool closing = false;
            // 使用反射验证私有生命周期边界，不在生产公开接口增加故障注入参数。
            var method = typeof(ProjectPackageFileSaver).GetMethod("RunWithClose",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(method);
            var ex = Assert.ThrowsException<System.Reflection.TargetInvocationException>(() => method.Invoke(null,
                new object[] { (Action)(() => throw primary), (Action)(() => { calls++; throw close; }),
                    (Action)(() => closing = true) }));
            Assert.AreSame(primary, ex.InnerException);
            Assert.IsTrue(ProjectPackageFileSaver.TryGetTemporaryCloseFailure(primary, out var actual));
            Assert.AreSame(close, actual);
            Assert.AreEqual(1, calls);
            Assert.IsFalse(closing);

            // 单独关闭失败应直接成为主异常，且标记关闭阶段。
            ex = Assert.ThrowsException<System.Reflection.TargetInvocationException>(() => method.Invoke(null,
                new object[] { (Action)(() => { }), (Action)(() => { calls++; throw close; }),
                    (Action)(() => closing = true) }));
            Assert.AreSame(close, ex.InnerException);
            Assert.IsTrue(closing);
            Assert.AreEqual(2, calls);
        }

        /// <summary>故障注入：清理异常只附加于主异常，不重复删除或扩大范围。</summary>
        [TestMethod]
        public void FileSaveRecovery_PreservesCleanupFailure()
        {
            var primary = new System.IO.IOException("测试主异常");
            var cleanup = new UnauthorizedAccessException("测试清理拒绝");
            var method = typeof(ProjectPackageFileSaver).GetMethod("CleanupTemporary",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(method);
            int calls = 0;
            Action<string> delete = path =>
            {
                Assert.AreEqual("owned.tmp", path);
                calls++;
                throw cleanup;
            };
            method.Invoke(null, new object[] { "owned.tmp", primary, delete });
            Assert.IsTrue(ProjectPackageFileSaver.TryGetCleanupFailure(primary, out var actual));
            Assert.AreSame(cleanup, actual);
            Assert.AreEqual(1, calls);
            Assert.IsFalse(ProjectPackageFileSaver.TryGetCleanupFailure(new Exception(), out var unused));
            var ex = Assert.ThrowsException<System.Reflection.TargetInvocationException>(() =>
                method.Invoke(null, new object[] { "owned.tmp", null, delete }));
            Assert.AreSame(cleanup, ex.InnerException);
            Assert.AreEqual(2, calls);
        }

        /// <summary>原有单资源诊断与磁盘阶段诊断并存，失败后原文件及源仓库保持独立。</summary>
        [TestMethod]
        public void FileSaveRecovery_PreservesResourceDiagnostics()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "new.firefly");
                var empty = FireflyProject.CreateNew("普通文档");
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
                var descriptor = new ProjectResourceDescriptor(asset);
                var document = new FireflyProject(empty.Info, empty.Objects,
                    new ProjectResourceManifest(new[] { asset }), empty.Workspace);
                using (var original = new ProjectResourceStore())
                using (var missing = new ProjectResourceStore())
                {
                    original.Register(descriptor, new byte[] { 1 });
                    var plan = ProjectPackageSavePreflight.Prepare(document, original);
                    var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        ProjectPackageFileSaver.Save(path, plan, missing, ProjectPackageFileSaveMode.CreateNew));
                    AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                        ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.NotFound);
                    Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                    Assert.AreEqual(ProjectPackageFileSaveStage.WriteArchive, failure.Stage);
                    Assert.IsFalse(System.IO.File.Exists(failure.TemporaryPath));
                    Assert.AreEqual(0, System.IO.Directory.GetFileSystemEntries(directory).Length);
                    Assert.AreEqual(1, original.VersionCount);
                    ProjectPackageFileSaver.Save(path, plan, original, ProjectPackageFileSaveMode.CreateNew);
                    Assert.IsTrue(System.IO.File.Exists(path));
                }
            });
        }

        /// <summary>同一普通离线文档连续覆盖保存，身份、内容及工作区设置保持准确。</summary>
        [TestMethod]
        public void SaveServiceRegression_ConsecutiveReplacementPreservesIdentity()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "连续保存.firefly");
                var initial = FireflyProject.CreateNew("初始文档");
                var text = new TextObject();
                text.SetTextProperties("普通文字", text.Font, text.Layout, text.Shape, text.Variables);
                var document = new FireflyProject(initial.Info, new ProjectObjectDocument(new[] { text }),
                    initial.Resources, new ProjectWorkspaceSettings(false, true));
                using (var store = new ProjectResourceStore())
                {
                    // 1、首次新建；后续只更新描述，不生成新的文档或对象身份。
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(document, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    for (int i = 1; i <= 3; i++)
                    {
                        document = document.WithDescription("普通文档 " + i, "说明 " + i, document.Workpiece);
                        var plan = ProjectPackageSavePreflight.Prepare(document, store);
                        var directorySnapshot = ProjectPackageFileSaver.Save(path, plan, store,
                            ProjectPackageFileSaveMode.ReplaceExisting);
                        Assert.AreEqual(4, directorySnapshot.Entries.Count);
                        // 2、每次从真实磁盘独立读取，不复用旧候选。
                        using (var input = System.IO.File.OpenRead(path))
                        using (var restored = ProjectPackageDocumentReader.Read(input))
                        {
                            Assert.AreEqual(initial.Info.Id, restored.Document.Info.Id);
                            Assert.AreEqual(document.Info.Name, restored.Document.Info.Name);
                            Assert.AreEqual(document.Info.Description, restored.Document.Info.Description);
                            Assert.AreEqual(text.Id, restored.Document.Objects.GetSnapshot()[0].Id);
                            Assert.IsFalse(restored.Document.Workspace.ShowGrid);
                            Assert.IsTrue(restored.Document.Workspace.ShowAxes);
                        }
                        CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                    }
                }
            });
        }

        /// <summary>同名资源切换准确内容版本后，旧候选、旧流和新磁盘文件相互独立。</summary>
        [TestMethod]
        public void SaveServiceRegression_ReplacementKeepsOldCandidateIndependent()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "versions.firefly");
                var empty = FireflyProject.CreateNew("普通文档");
                var id = Guid.NewGuid();
                var first = new ImageAssetReference(id, Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var second = new ImageAssetReference(id, Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var firstDescriptor = new ProjectResourceDescriptor(first);
                var secondDescriptor = new ProjectResourceDescriptor(second);
                var firstBytes = new byte[] { 0, 1, 255 };
                var secondBytes = new byte[] { 3, 4, 5, 6 };
                var image = new ImageObject();
                image.ReplaceAsset(first);
                var original = new FireflyProject(empty.Info, new ProjectObjectDocument(new[] { image }),
                    new ProjectResourceManifest(new[] { first }), empty.Workspace);
                using (var store = new ProjectResourceStore())
                {
                    store.Register(firstDescriptor, firstBytes);
                    store.Register(secondDescriptor, secondBytes);
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(original, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    // 1、释放磁盘输入流，但继续持有已核验的独立旧候选。
                    ProjectPackageDocumentCandidate old;
                    using (var input = System.IO.File.OpenRead(path))
                        old = ProjectPackageDocumentReader.Read(input);
                    using (old)
                    {
                        Assert.AreEqual(ProjectResourceStoreStatus.Ready, old.TryOpen(firstDescriptor, out var retained));
                        using (retained)
                        {
                            // 2、保留对象身份，构造新的正式快照；历史版本留在源仓库。
                            image.ReplaceAsset(second);
                            var updated = new FireflyProject(empty.Info, new ProjectObjectDocument(new[] { image }),
                                new ProjectResourceManifest(new[] { second }), empty.Workspace);
                            ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(updated, store),
                                store, ProjectPackageFileSaveMode.ReplaceExisting);
                            using (var input = System.IO.File.OpenRead(path))
                            using (var current = ProjectPackageDocumentReader.Read(input))
                            {
                                Assert.AreEqual(image.Id, current.Document.Objects.GetSnapshot()[0].Id);
                                Assert.AreEqual(second.ContentVersion, ((ImageObject)current.Document.Objects.GetSnapshot()[0]).Asset.ContentVersion);
                                Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, current.TryOpen(firstDescriptor, out var missing));
                                Assert.IsNull(missing);
                                AssertCandidateBytes(current, secondDescriptor, secondBytes);
                            }
                            Assert.AreEqual(first.ContentVersion, ((ImageObject)old.Document.Objects.GetSnapshot()[0]).Asset.ContentVersion);
                            AssertCandidateBytes(old, firstDescriptor, firstBytes);
                            old.Dispose();
                            using (var bytes = new System.IO.MemoryStream())
                            {
                                retained.CopyTo(bytes);
                                CollectionAssert.AreEqual(firstBytes, bytes.ToArray());
                            }
                        }
                    }
                    Assert.AreEqual(2, store.VersionCount);
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>磁盘读取后重新建立独立原始字节仓库，再次保存时四项冻结元数据一致。</summary>
        [TestMethod]
        public void SaveServiceRegression_ReopenedDocumentCanBeSavedIndependently()
        {
            WithSaveTestDirectory(directory =>
            {
                var firstPath = System.IO.Path.Combine(directory, "first.firefly");
                var secondPath = System.IO.Path.Combine(directory, "second.firefly");
                var empty = FireflyProject.CreateNew("普通文档");
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.svg", ImageAssetFormat.Svg);
                var descriptor = new ProjectResourceDescriptor(asset);
                var image = new ImageObject();
                image.ReplaceAsset(asset);
                var document = new FireflyProject(empty.Info, new ProjectObjectDocument(new IGeometryObject[] { image, new TextObject() }),
                    new ProjectResourceManifest(new[] { asset }), new ProjectWorkspaceSettings(true, false));
                var payload = new byte[] { 9, 0, 2, 255 };
                ProjectPackageSavePlan originalPlan;
                using (var source = new ProjectResourceStore())
                {
                    source.Register(descriptor, payload);
                    originalPlan = ProjectPackageSavePreflight.Prepare(document, source);
                    ProjectPackageFileSaver.Save(firstPath, originalPlan, source, ProjectPackageFileSaveMode.CreateNew);
                }
                // 1、原始仓库已释放，只从磁盘候选获得明确登记的原始字节。
                using (var input = System.IO.File.OpenRead(firstPath))
                using (var candidate = ProjectPackageDocumentReader.Read(input))
                using (var reopenedStore = new ProjectResourceStore())
                {
                    foreach (var entry in candidate.Metadata.Resources.Entries)
                    {
                        Assert.AreEqual(ProjectResourceStoreStatus.Ready, candidate.TryOpen(entry.Descriptor, out var resource));
                        using (resource)
                        using (var bytes = new System.IO.MemoryStream())
                        {
                            resource.CopyTo(bytes);
                            Assert.AreEqual(ProjectResourceStoreStatus.Ready,
                                reopenedStore.RegisterVerified(entry.Descriptor, bytes.ToArray(), entry.Digest));
                        }
                    }
                    // 2、比较逻辑字节，不假定不同压缩实现生成的物理 ZIP 完全相同。
                    var reopenedPlan = ProjectPackageSavePreflight.Prepare(candidate.Document, reopenedStore);
                    foreach (var name in new[] { ProjectPackageLayout.FormatEntry, ProjectPackageLayout.ProjectEntry,
                        ProjectPackageLayout.ObjectsEntry, ProjectPackageLayout.ResourcesEntry })
                        CollectionAssert.AreEqual(originalPlan.GetMetadataBytes(name), reopenedPlan.GetMetadataBytes(name));
                    ProjectPackageFileSaver.Save(secondPath, reopenedPlan, reopenedStore, ProjectPackageFileSaveMode.CreateNew);
                }
                using (var input = System.IO.File.OpenRead(secondPath))
                using (var restored = ProjectPackageDocumentReader.Read(input))
                {
                    Assert.AreEqual(document.Info.Id, restored.Document.Info.Id);
                    AssertCandidateBytes(restored, descriptor, payload);
                    Assert.IsFalse(restored.Document.Workspace.ShowAxes);
                }
                Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
            });
        }

        /// <summary>缺失及同长度错误资源不能覆盖原文档，恢复来源后同一计划可重试。</summary>
        [TestMethod]
        public void SaveServiceRegression_FailedResourceReplacementPreservesFile()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "preserve.firefly");
                var original = FireflyProject.CreateNew("旧文档");
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var descriptor = new ProjectResourceDescriptor(asset);
                var updated = new FireflyProject(original.Info, original.Objects,
                    new ProjectResourceManifest(new[] { asset }), original.Workspace);
                using (var source = new ProjectResourceStore())
                using (var incorrect = new ProjectResourceStore())
                {
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(original, source),
                        source, ProjectPackageFileSaveMode.CreateNew);
                    var before = System.IO.File.ReadAllBytes(path);
                    source.Register(descriptor, new byte[] { 1, 2 });
                    var plan = ProjectPackageSavePreflight.Prepare(updated, source);
                    // 1、先验证缺失版本，再验证相同长度的错误内容。
                    foreach (var expected in new[] { ProjectResourceStoreStatus.NotFound,
                        ProjectResourceStoreStatus.ContentDigestMismatch })
                    {
                        if (expected == ProjectResourceStoreStatus.ContentDigestMismatch)
                            incorrect.Register(descriptor, new byte[] { 1, 9 });
                        var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                            ProjectPackageFileSaver.Save(path, plan, incorrect, ProjectPackageFileSaveMode.ReplaceExisting));
                        AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.WritePreflight,
                            ProjectResourceFailureCode.StoreRejected, expected);
                        Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                        Assert.AreEqual(ProjectPackageFileSaveStage.WriteArchive, failure.Stage);
                        Assert.IsFalse(failure.CommitStateUncertain);
                        Assert.IsFalse(System.IO.File.Exists(failure.TemporaryPath));
                        CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                        CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                    }
                    // 2、源数据正确后再显式重试，不自动覆盖或重建原文件。
                    ProjectPackageFileSaver.Save(path, plan, source, ProjectPackageFileSaveMode.ReplaceExisting);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                        AssertCandidateBytes(restored, descriptor, new byte[] { 1, 2 });
                }
            });
        }

        /// <summary>文档预检失败不进入磁盘事务；完整审查报告与已有文件保持不变。</summary>
        [TestMethod]
        public void SaveServiceRegression_InvalidDocumentDoesNotEnterTransaction()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "valid.firefly");
                var original = FireflyProject.CreateNew("普通文档");
                using (var store = new ProjectResourceStore())
                {
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(original, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    var before = System.IO.File.ReadAllBytes(path);
                    var point = new PointObject();
                    var invalid = new FireflyProject(original.Info, new ProjectObjectDocument(new[] { point }),
                        original.Resources, original.Workspace);
                    // 不支持的普通对象仍按原契约拒绝，不将原稿部分写入。
                    var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        ProjectPackageSavePreflight.Prepare(invalid, store));
                    Assert.IsTrue(ProjectPackageSavePreflight.TryGetValidation(ex, out var report));
                    Assert.IsTrue(report.HasErrors);
                    Assert.AreEqual(point.Id, report.Issues.Single(x => x.Code == ProjectValidationCode.UnsupportedObjectRecord).ObjectId.Value);
                    Assert.IsFalse(ProjectPackageFileSaver.TryGetFailure(ex, out var unused));
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>连续使用同一冻结计划保存不同目标，保持各文件独立且保留原审查提示。</summary>
        [TestMethod]
        public void SaveServiceRegression_ReusedPlanKeepsIndependentTargets()
        {
            WithSaveTestDirectory(directory =>
            {
                var document = FireflyProject.CreateNew("普通文档");
                var first = System.IO.Path.Combine(directory, "one.firefly");
                var second = System.IO.Path.Combine(directory, "two.firefly");
                using (var store = new ProjectResourceStore())
                {
                    var plan = ProjectPackageSavePreflight.Prepare(document, store);
                    ProjectPackageFileSaver.Save(first, plan, store, ProjectPackageFileSaveMode.CreateNew);
                    ProjectPackageFileSaver.Save(second, plan, store, ProjectPackageFileSaveMode.CreateNew);
                    var before = System.IO.File.ReadAllBytes(second);
                    var changed = document.WithDescription("仅修改第一份", "新说明", document.Workpiece);
                    ProjectPackageFileSaver.Save(first, ProjectPackageSavePreflight.Prepare(changed, store),
                        store, ProjectPackageFileSaveMode.ReplaceExisting);
                    // 同一保存计划不绑定路径，也不修改另一份已保存文档。
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(second));
                    using (var input = System.IO.File.OpenRead(second))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreEqual(document.Info.Id, restored.Document.Info.Id);
                        Assert.AreEqual(document.Info.Name, restored.Document.Info.Name);
                        CollectionAssert.AreEqual(plan.Validation.Issues.Select(x => x.Code).ToArray(),
                            restored.Validation.Issues.Select(x => x.Code).ToArray());
                        Assert.IsFalse(restored.Validation.HasErrors);
                    }
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }


        /// <summary>全部已支持对象、工件描述及正式资源经真实磁盘往返后保持原始契约。</summary>
        [TestMethod]
        public void PackageRoundTrip_AllSupportedObjectsAndReferenceResources()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "完整离线文档.firefly");
                var empty = FireflyProject.CreateNew("完整离线文档");
                var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "参考资料.stl");
                var currentAsset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "原稿.svg", ImageAssetFormat.Svg);
                var historyAsset = new ImageAssetReference(currentAsset.ResourceId, Guid.NewGuid(), "原稿.svg", ImageAssetFormat.Svg);
                var referenceDescriptor = new ProjectResourceDescriptor(reference);
                var currentDescriptor = new ProjectResourceDescriptor(currentAsset);
                var historyDescriptor = new ProjectResourceDescriptor(historyAsset);
                var referenceBytes = new byte[] { 2, 0, 3 };
                var currentBytes = new byte[] { 8, 255, 0, 1 };
                var curve = new CurveObject();
                var text = new TextObject();
                text.SetTextProperties("普通原稿", text.Font, text.Layout,
                    TextShapeSettings.AlongCurve(new CurveTextSettings(curve.Id)), text.Variables);
                var image = new ImageObject();
                image.ReplaceAsset(currentAsset);
                var objects = new IGeometryObject[] { text, new RectangleObject(), new LineObject(),
                    new CircleObject(), new EllipseObject(), new PolygonObject(), curve, new SpiralObject(),
                    new BarcodeObject(), image };
                var workpiece = new WorkpieceInfo("样品", "普通资料", "蓝色", 2.25, null, 0.125, reference);
                var document = new FireflyProject(empty.Info, new ProjectObjectDocument(objects),
                    new ProjectResourceManifest(new[] { currentAsset }, new[] { reference }),
                    new ProjectWorkspaceSettings(false, true), workpiece);
                using (var source = new ProjectResourceStore())
                {
                    // 1、正式资源与历史版本同时存在于源仓库，仅正式清单进入归档。
                    source.Register(referenceDescriptor, referenceBytes);
                    source.Register(currentDescriptor, currentBytes);
                    source.Register(historyDescriptor, new byte[] { 7, 6 });
                    var plan = ProjectPackageSavePreflight.Prepare(document, source);
                    ProjectPackageFileSaver.Save(path, plan, source, ProjectPackageFileSaveMode.CreateNew);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var candidate = ProjectPackageDocumentReader.Read(input))
                    {
                        // 2、核对对象身份、顺序、类别、参考描述与所有逻辑元数据。
                        Assert.AreEqual(document.Info.Id, candidate.Document.Info.Id);
                        CollectionAssert.AreEqual(objects.Select(x => x.Id).ToArray(),
                            candidate.Document.Objects.GetSnapshot().Select(x => x.Id).ToArray());
                        CollectionAssert.AreEqual(objects.Select(x => x.ObjectType).ToArray(),
                            candidate.Document.Objects.GetSnapshot().Select(x => x.ObjectType).ToArray());
                        Assert.IsTrue(reference.HasSameReference(candidate.Document.Workpiece.ReferenceModel));
                        Assert.AreEqual(workpiece.LengthMm, candidate.Document.Workpiece.LengthMm);
                        Assert.IsNull(candidate.Document.Workpiece.WidthMm);
                        Assert.IsFalse(candidate.Document.Workspace.ShowGrid);
                        Assert.IsTrue(candidate.Document.Workspace.ShowAxes);
                        var restoredPlan = ProjectPackageSavePreflight.Prepare(candidate.Document, source);
                        foreach (var name in new[] { ProjectPackageLayout.FormatEntry, ProjectPackageLayout.ProjectEntry,
                            ProjectPackageLayout.ObjectsEntry, ProjectPackageLayout.ResourcesEntry })
                            CollectionAssert.AreEqual(plan.GetMetadataBytes(name), restoredPlan.GetMetadataBytes(name));
                        CollectionAssert.AreEqual(plan.Validation.Issues.Select(x => x.Code).ToArray(),
                            candidate.Validation.Issues.Select(x => x.Code).ToArray());
                        // 3、实际磁盘候选只能返回正式原始字节，不回退到历史版本。
                        Assert.AreEqual(2, candidate.ResourceCount);
                        Assert.AreEqual(7L, candidate.ResourceBytes);
                        AssertCandidateBytes(candidate, currentDescriptor, currentBytes);
                        AssertCandidateBytes(candidate, referenceDescriptor, referenceBytes);
                        Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound,
                            candidate.TryOpen(historyDescriptor, out var missing));
                        Assert.IsNull(missing);
                    }
                    Assert.AreEqual(3, source.VersionCount);
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>同一实际归档在精确容量边界可恢复，收紧任一读取边界不改变磁盘或后续候选。</summary>
        [TestMethod]
        public void PackageRoundTrip_ReadLimitsAreIndependentAndNonDestructive()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "边界.firefly");
                var empty = FireflyProject.CreateNew("离线边界");
                var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
                var b = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png);
                var first = new ProjectResourceDescriptor(a);
                var second = new ProjectResourceDescriptor(b);
                var document = new FireflyProject(empty.Info, empty.Objects,
                    new ProjectResourceManifest(new[] { a, b }), empty.Workspace);
                using (var store = new ProjectResourceStore())
                {
                    // 1、创建具有两个准确资源版本的普通离线文件。
                    store.Register(first, new byte[] { 1, 2 });
                    store.Register(second, new byte[] { 3, 4 });
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(document, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                }
                var before = System.IO.File.ReadAllBytes(path);
                var exact = new ProjectResourceLimits(2, 4, 2);
                // 2、分别降低单项、总量、版本数及物理归档上限，确保拒绝而非部分恢复。
                foreach (var limit in new[] { new ProjectResourceLimits(1, 4, 2),
                    new ProjectResourceLimits(2, 3, 2), new ProjectResourceLimits(2, 4, 1) })
                {
                    using (var input = System.IO.File.OpenRead(path))
                    {
                        Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                            ProjectPackageDocumentReader.Read(input, limit, before.LongLength));
                        Assert.IsTrue(input.CanRead);
                    }
                }
                using (var input = System.IO.File.OpenRead(path))
                {
                    Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        ProjectPackageDocumentReader.Read(input, exact, before.LongLength - 1));
                    Assert.IsTrue(input.CanRead);
                }
                // 3、失败后重新读取同一未改变的文件，精确边界应恢复全部内容。
                CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                using (var input = System.IO.File.OpenRead(path))
                using (var restored = ProjectPackageDocumentReader.Read(input, exact, before.LongLength))
                {
                    Assert.AreEqual(document.Info.Id, restored.Document.Info.Id);
                    Assert.AreEqual(2, restored.ResourceCount);
                    Assert.AreEqual(4L, restored.ResourceBytes);
                    AssertCandidateBytes(restored, first, new byte[] { 1, 2 });
                    AssertCandidateBytes(restored, second, new byte[] { 3, 4 });
                }
                CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
            });
        }


        /// <summary>真实磁盘归档损坏时准确区分物理目录、固定元数据及资源目录错误。</summary>
        [TestMethod]
        public void PackageRoundTrip_DamagedDiskArchivesKeepAccurateDiagnostics()
        {
            WithSaveTestDirectory(directory =>
            {
                var project = FireflyProject.CreateNew("普通离线文档");
                var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                    Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png));
                var payload = new byte[] { 1, 0, 255 };
                var entries = CreateMetadataEntries(project);
                SetDocumentResource(entries, descriptor, payload);
                var valid = CreateMetadataZip(entries);
                var path = System.IO.Path.Combine(directory, "damaged.firefly");
                // 1、独立构造三类损坏文件：物理归档、固定 JSON、资源声明与目录不一致。
                var malformed = valid.Take(valid.Length - 1).ToArray();
                var originalObjects = entries[ProjectPackageLayout.ObjectsEntry];
                entries[ProjectPackageLayout.ObjectsEntry] = new byte[] { 123 };
                var invalidObjects = CreateMetadataZip(entries);
                entries[ProjectPackageLayout.ObjectsEntry] = originalObjects;
                var resourceName = ProjectPackageLayout.GetResourcePath(descriptor.Key);
                entries[resourceName] = new byte[] { 1 };
                var invalidLength = CreateMetadataZip(entries);
                entries.Remove(resourceName);
                var missingResource = CreateMetadataZip(entries);
                var cases = new[] { malformed, invalidObjects, invalidLength, missingResource };
                for (int i = 0; i < cases.Length; i++)
                {
                    // 2、使用真实磁盘输入验证完整文档读取入口，不依赖内部解码器调用。
                    System.IO.File.WriteAllBytes(path, cases[i]);
                    using (var input = System.IO.File.OpenRead(path))
                    {
                        var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                            ProjectPackageDocumentReader.Read(input));
                        if (i == 0)
                            AssertPackageReadFailure(ex, ProjectPackageReadStage.Directory, null);
                        else if (i == 1)
                            AssertPackageReadFailure(ex, ProjectPackageReadStage.Objects, ProjectPackageLayout.ObjectsEntry);
                        else
                        {
                            AssertPackageReadFailure(ex, ProjectPackageReadStage.ResourceDirectory,
                                ProjectPackageLayout.ResourcesEntry);
                            if (i == 2)
                                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.Directory,
                                    ProjectResourceFailureCode.DirectoryLengthMismatch,
                                    ProjectResourceStoreStatus.ContentLengthMismatch);
                            else
                                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.Directory,
                                    ProjectResourceFailureCode.MissingEntry);
                        }
                        Assert.IsFalse(ProjectPackageDocumentReader.TryGetValidation(ex, out var report));
                        Assert.IsNull(report);
                        Assert.IsTrue(input.CanRead);
                    }
                    // 3、失败不改写、不修复、不删除原始文件，也不留下辅助文件。
                    CollectionAssert.AreEqual(cases[i], System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
                // 4、显式提供正确文件后，独立读取应恢复原始内容及身份。
                System.IO.File.WriteAllBytes(path, valid);
                using (var input = System.IO.File.OpenRead(path))
                using (var restored = ProjectPackageDocumentReader.Read(input))
                {
                    Assert.AreEqual(project.Info.Id, restored.Document.Info.Id);
                    AssertCandidateBytes(restored, descriptor, payload);
                    Assert.IsFalse(restored.Validation.HasErrors);
                }
            });
        }

        /// <summary>后续资源摘要失败不污染既有候选，修正归档后仍可恢复独立完整候选。</summary>
        [TestMethod]
        public void PackageRoundTrip_LaterResourceFailurePreservesExistingCandidate()
        {
            WithSaveTestDirectory(directory =>
            {
                var project = FireflyProject.CreateNew("普通离线文档");
                var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
                var b = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png);
                var imageA = new ImageObject();
                var imageB = new ImageObject();
                imageA.ReplaceAsset(a);
                imageB.ReplaceAsset(b);
                var entries = CreateMetadataEntries(project, new ProjectObjectDocument(new[] { imageA, imageB }));
                var payload = new byte[] { 2, 0, 8 };
                var digest = ProjectResourceDigest.Compute(payload);
                var resources = new ProjectPackageResources(new[] {
                    new ProjectPackageResource(new ProjectResourceDescriptor(a), digest),
                    new ProjectPackageResource(new ProjectResourceDescriptor(b), digest) });
                entries[ProjectPackageLayout.ResourcesEntry] = ProjectResourceManifestCodec.Encode(resources);
                foreach (var item in resources.Entries)
                    entries[item.EntryName] = payload;
                var valid = CreateMetadataZip(entries);
                var firstPath = System.IO.Path.Combine(directory, "original.firefly");
                var secondPath = System.IO.Path.Combine(directory, "candidate.firefly");
                System.IO.File.WriteAllBytes(firstPath, valid);
                ProjectPackageDocumentCandidate original;
                using (var input = System.IO.File.OpenRead(firstPath))
                    original = ProjectPackageDocumentReader.Read(input);
                using (original)
                {
                    // 1、保持已发布候选独立；仅破坏规范读取顺序中的第二份原始资源。
                    var later = resources.Entries[1];
                    entries[later.EntryName] = new byte[] { 2, 0, 9 };
                    var damaged = CreateMetadataZip(entries);
                    System.IO.File.WriteAllBytes(secondPath, damaged);
                    using (var input = System.IO.File.OpenRead(secondPath))
                    {
                        var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                            ProjectPackageDocumentReader.Read(input));
                        AssertResourceFailure(ex, later.Descriptor.Key, ProjectResourceFailureStage.ReadEntry,
                            ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.ContentDigestMismatch);
                        Assert.IsFalse(ProjectPackageReadFailure.TryGet(ex, out var metadataFailure));
                        Assert.IsFalse(ProjectPackageDocumentReader.TryGetValidation(ex, out var validation));
                        Assert.IsTrue(input.CanRead);
                    }
                    // 2、失败归档及既有文件保持原字节；旧候选的两份资源仍可读取。
                    CollectionAssert.AreEqual(valid, System.IO.File.ReadAllBytes(firstPath));
                    CollectionAssert.AreEqual(damaged, System.IO.File.ReadAllBytes(secondPath));
                    Assert.AreEqual(2, original.ResourceCount);
                    foreach (var item in resources.Entries)
                        AssertCandidateBytes(original, item.Descriptor, payload);
                    // 3、修正测试文件后重新打开，不复用失败候选或共享资源生命周期。
                    System.IO.File.WriteAllBytes(secondPath, valid);
                    using (var input = System.IO.File.OpenRead(secondPath))
                    using (var recovered = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreNotSame(original.Document, recovered.Document);
                        Assert.AreEqual(project.Info.Id, recovered.Document.Info.Id);
                        CollectionAssert.AreEqual(new[] { imageA.Id, imageB.Id },
                            recovered.Document.Objects.GetSnapshot().Select(item => item.Id).ToArray());
                        original.Dispose();
                        foreach (var item in resources.Entries)
                            AssertCandidateBytes(recovered, item.Descriptor, payload);
                        Assert.IsFalse(recovered.Validation.HasErrors);
                    }
                }
                Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
            });
        }


        /// <summary>共享图片的逐次移除、正式清单调整及撤销恢复均保持磁盘与历史资源隔离。</summary>
        [TestMethod]
        public void PackageRoundTrip_SharedImageRemovalPreservesHistoryAndManifest()
        {
            WithSaveTestDirectory(directory =>
            {
                var initial = FireflyProject.CreateNew("普通离线文档");
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "shared.png", ImageAssetFormat.Png);
                var descriptor = new ProjectResourceDescriptor(asset);
                var payload = new byte[] { 1, 0, 7 };
                var image = new ImageObject();
                image.ReplaceAsset(asset);
                var editing = new ObjectCollection();
                editing.Add(image);
                var duplicateId = editing.Duplicate(image.Id);
                var path = System.IO.Path.Combine(directory, "shared.firefly");
                using (var store = new ProjectResourceStore())
                {
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(descriptor, payload));
                    // 1、两个对象共享准确资源版本，移除其中一个仍须保存同一份原稿。
                    Assert.IsTrue(editing.Remove(duplicateId));
                    var manifest = new ProjectResourceManifest(new[] { asset });
                    var single = new FireflyProject(initial.Info, new ProjectObjectDocument(editing.GetSnapshot()),
                        manifest, initial.Workspace);
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(single, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreEqual(image.Id, restored.Document.Objects.GetSnapshot().Single().Id);
                        Assert.AreEqual(1, restored.ResourceCount);
                        AssertCandidateBytes(restored, descriptor, payload);
                    }
                    // 2、最后一个对象移除后，正式清单仍然保护资源；保存不能擅自删减清单。
                    Assert.IsTrue(editing.Remove(image.Id));
                    var retained = new FireflyProject(initial.Info, new ProjectObjectDocument(editing.GetSnapshot()),
                        manifest, initial.Workspace);
                    var report = ProjectResourceUsageAudit.Inspect(retained, editing, new ObjectEditSession[0],
                        new ProjectResourceDescriptor[0], store, true);
                    Assert.IsTrue(report.CanReviewCandidates);
                    Assert.AreEqual(ProjectResourceUsage.Manifest | ProjectResourceUsage.EditingAndHistory,
                        report.Entries.Single().Usage);
                    Assert.AreEqual(0, report.Candidates.Count);
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(retained, store),
                        store, ProjectPackageFileSaveMode.ReplaceExisting);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreEqual(0, restored.Document.Objects.Count);
                        Assert.AreEqual(1, restored.ResourceCount);
                        AssertCandidateBytes(restored, descriptor, payload);
                    }
                    // 3、明确调整正式清单后，资源只受编辑历史保护，不再写入新的文件。
                    var excluded = new FireflyProject(initial.Info, retained.Objects, initial.Resources, initial.Workspace);
                    report = ProjectResourceUsageAudit.Inspect(excluded, editing, new ObjectEditSession[0],
                        new ProjectResourceDescriptor[0], store, true);
                    Assert.AreEqual(ProjectResourceUsage.EditingAndHistory, report.Entries.Single().Usage);
                    Assert.AreEqual(0, report.Candidates.Count);
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(excluded, store),
                        store, ProjectPackageFileSaveMode.ReplaceExisting);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreEqual(0, restored.Document.Objects.Count);
                        Assert.AreEqual(0, restored.ResourceCount);
                        Assert.AreEqual(ProjectResourceStoreStatus.NotFound, restored.TryOpen(descriptor, out var missing));
                        Assert.IsNull(missing);
                    }
                    // 4、撤销对象移除、恢复正式清单后，依旧能使用原资源保存，不重新生成资源身份。
                    Assert.IsTrue(editing.TryUndo());
                    var recovered = new FireflyProject(initial.Info, new ProjectObjectDocument(editing.GetSnapshot()),
                        manifest, initial.Workspace);
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(recovered, store),
                        store, ProjectPackageFileSaveMode.ReplaceExisting);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreEqual(image.Id, restored.Document.Objects.GetSnapshot().Single().Id);
                        AssertCandidateBytes(restored, descriptor, payload);
                    }
                    Assert.AreEqual(1, store.VersionCount);
                    Assert.IsTrue(editing.CanRedo);
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>重做分支失效与未应用草稿独立保护，不将编辑临时版本写入正式文件。</summary>
        [TestMethod]
        public void PackageRoundTrip_DiscardedRedoAndDraftRemainSeparateFromSavedResources()
        {
            WithSaveTestDirectory(directory =>
            {
                var empty = FireflyProject.CreateNew("普通离线文档");
                var id = Guid.NewGuid();
                var a = new ImageAssetReference(id, Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var b = new ImageAssetReference(id, Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var c = new ImageAssetReference(id, Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var image = new ImageObject();
                image.ReplaceAsset(a);
                var editing = new ObjectCollection();
                editing.Add(image);
                var applied = editing.BeginEdit(image.Id);
                ((ImageObject)applied.Draft).ReplaceAsset(b);
                Assert.IsTrue(editing.TryApply(applied));
                Assert.IsTrue(editing.TryUndo());
                var draft = editing.BeginEdit(image.Id);
                ((ImageObject)draft.Draft).ReplaceAsset(c);
                var first = new FireflyProject(empty.Info, new ProjectObjectDocument(editing.GetSnapshot()),
                    new ProjectResourceManifest(new[] { a }), empty.Workspace);
                var path = System.IO.Path.Combine(directory, "draft.firefly");
                using (var store = new ProjectResourceStore())
                {
                    var descriptors = new[] { new ProjectResourceDescriptor(a), new ProjectResourceDescriptor(b),
                        new ProjectResourceDescriptor(c) };
                    for (int i = 0; i < descriptors.Length; i++)
                        Assert.AreEqual(ProjectResourceStoreStatus.Ready, store.Register(descriptors[i], new[] { (byte)(i + 1) }));
                    // 1、当前版本、重做版本和草稿版本分别保留，不将草稿发布到正式文档。
                    var before = ProjectResourceUsageAudit.Inspect(first, editing, new[] { applied, draft },
                        new ProjectResourceDescriptor[0], store, true);
                    Assert.IsTrue(before.CanReviewCandidates);
                    Assert.AreEqual(0, before.Candidates.Count);
                    Assert.AreEqual(ProjectResourceUsage.EditingAndHistory,
                        before.Entries.Single(item => item.Resource.Key.Equals(descriptors[1].Key)).Usage);
                    Assert.AreEqual(ProjectResourceUsage.Draft,
                        before.Entries.Single(item => item.Resource.Key.Equals(descriptors[2].Key)).Usage);
                    // 2、添加普通对象后重做分支清空，旧报告仍为独立快照。
                    editing.Add(new TextObject());
                    Assert.IsFalse(editing.CanRedo);
                    var current = new FireflyProject(empty.Info, new ProjectObjectDocument(editing.GetSnapshot()),
                        first.Resources, empty.Workspace);
                    var after = ProjectResourceUsageAudit.Inspect(current, editing, new[] { applied, draft },
                        new ProjectResourceDescriptor[0], store, true);
                    Assert.IsTrue(after.CanReviewCandidates);
                    Assert.AreEqual(descriptors[1].Key, after.Candidates.Single().Key);
                    Assert.AreEqual(ProjectResourceUsage.Draft,
                        after.Entries.Single(item => item.Resource.Key.Equals(descriptors[2].Key)).Usage);
                    Assert.AreEqual(0, before.Candidates.Count);
                    // 3、正式归档仅包含当前原稿；审查和保存均不删除仓库中的其他版本。
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(current, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                    using (var input = System.IO.File.OpenRead(path))
                    using (var restored = ProjectPackageDocumentReader.Read(input))
                    {
                        Assert.AreEqual(2, restored.Document.Objects.Count);
                        Assert.AreEqual(a.ContentVersion, ((ImageObject)restored.Document.Objects.GetSnapshot()[0]).Asset.ContentVersion);
                        Assert.AreEqual(1, restored.ResourceCount);
                        AssertCandidateBytes(restored, descriptors[0], new byte[] { 1 });
                        foreach (var descriptor in descriptors.Skip(1))
                        {
                            Assert.AreEqual(ProjectResourceStoreStatus.VersionNotFound, restored.TryOpen(descriptor, out var missing));
                            Assert.IsNull(missing);
                        }
                    }
                    Assert.IsFalse(draft.IsApplied);
                    Assert.AreEqual(c.ContentVersion, ((ImageObject)draft.Draft).Asset.ContentVersion);
                    Assert.AreEqual(3, store.VersionCount);
                    Assert.AreEqual(3L, store.TotalBytes);
                }
            });
        }


        /// <summary>新建工程会话具有独立身份、空资源、无保存路径及明确未保存状态。</summary>
        [TestMethod]
        public void ProjectSession_NewInstancesAreIndependentAndUnsaved()
        {
            using (var first = ProjectSession.CreateNew("普通文档"))
            using (var second = ProjectSession.CreateNew("普通文档"))
            {
                // 同名工程仍拥有独立身份，不把空文档误认为已经保存。
                Assert.AreNotEqual(first.Current.Info.Id, second.Current.Info.Id);
                Assert.IsTrue(first.IsDirty);
                Assert.IsTrue(second.IsDirty);
                Assert.IsNull(first.FilePath);
                Assert.IsNull(first.SavedBaseline);
                Assert.AreEqual(0, first.Current.Objects.Count);
                Assert.AreEqual(0L, first.Current.Resources.TotalResourceCount);
                Assert.AreEqual(0, first.ResourceCount);
                Assert.AreEqual(0, second.ResourceCount);
            }
        }

        /// <summary>资源登记不修改正式文档，两个会话及已取得的只读流相互独立。</summary>
        [TestMethod]
        public void ProjectSession_ResourceOwnershipAndDisposalAreIndependent()
        {
            var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png));
            var bytes = new byte[] { 1, 2, 3 };
            using (var first = ProjectSession.CreateNew("第一份"))
            using (var second = ProjectSession.CreateNew("第二份"))
            {
                var snapshot = first.Current;
                // 1、登记资源不等于正式应用；输入数组也不能反向修改仓库字节。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, first.RegisterResource(descriptor, bytes));
                bytes[0] = 9;
                Assert.AreSame(snapshot, first.Current);
                Assert.AreEqual(0L, first.Current.Resources.TotalResourceCount);
                Assert.AreEqual(1, first.ResourceCount);
                Assert.AreEqual(ProjectResourceStoreStatus.NotFound, second.TryOpenResource(descriptor, out var missing));
                Assert.IsNull(missing);
                Assert.AreEqual(ProjectResourceStoreStatus.VersionConflict, first.RegisterResource(descriptor, bytes));
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, first.TryOpenResource(descriptor, out var retained));
                using (retained)
                {
                    // 2、释放会话不影响已交付的只读流或另一个独立会话。
                    first.Dispose();
                    first.Dispose();
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = first.Current; });
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = first.ResourceCount; });
                    Assert.ThrowsException<ObjectDisposedException>(() => first.RegisterResource(descriptor, bytes));
                    Assert.ThrowsException<ObjectDisposedException>(() => first.TryOpenResource(descriptor, out var unused));
                    Assert.IsFalse(retained.CanWrite);
                    Assert.AreEqual(1, retained.ReadByte());
                    Assert.AreEqual(2, retained.ReadByte());
                    Assert.AreEqual(3, retained.ReadByte());
                    Assert.AreEqual(0, second.ResourceCount);
                    Assert.IsTrue(second.IsDirty);
                }
            }
        }

        /// <summary>打开已保存的完整归档建立干净基线，释放磁盘输入并独占资源。</summary>
        [TestMethod]
        public void ProjectSession_OpenSavedRestoresBaselineAndIndependentResources()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "session.firefly");
                var initial = FireflyProject.CreateNew("普通文档");
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var descriptor = new ProjectResourceDescriptor(asset);
                var image = new ImageObject();
                image.ReplaceAsset(asset);
                var project = new FireflyProject(initial.Info, new ProjectObjectDocument(new[] { image }),
                    new ProjectResourceManifest(new[] { asset }), initial.Workspace);
                using (var store = new ProjectResourceStore())
                {
                    store.Register(descriptor, new byte[] { 4, 5 });
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(project, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                }
                var before = System.IO.File.ReadAllBytes(path);
                using (var first = ProjectSession.OpenSaved(path))
                using (var second = ProjectSession.OpenSaved(path))
                {
                    // 1、身份、正式快照及保存路径来自真实归档，不生成新的工程身份。
                    Assert.AreEqual(project.Info.Id, first.Current.Info.Id);
                    Assert.AreEqual(image.Id, first.Current.Objects.GetSnapshot().Single().Id);
                    Assert.AreSame(first.Current, first.SavedBaseline);
                    Assert.AreEqual(System.IO.Path.GetFullPath(path), first.FilePath);
                    Assert.IsFalse(first.IsDirty);
                    Assert.AreEqual(1, first.ResourceCount);
                    Assert.AreNotSame(first.Current, second.Current);
                    // 2、打开后不再持有磁盘句柄；读取及临时资源登记均不写盘。
                    using (var exclusive = new System.IO.FileStream(path, System.IO.FileMode.Open,
                        System.IO.FileAccess.Read, System.IO.FileShare.None))
                        Assert.AreEqual(before.LongLength, exclusive.Length);
                    var pending = new ProjectResourceDescriptor(new ImageAssetReference(
                        Guid.NewGuid(), Guid.NewGuid(), "pending.png", ImageAssetFormat.Png));
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, first.RegisterResource(pending, new byte[] { 7 }));
                    Assert.IsFalse(first.IsDirty);
                    Assert.AreEqual(1L, first.Current.Resources.TotalResourceCount);
                    Assert.AreEqual(1, second.ResourceCount);
                    first.Dispose();
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, second.TryOpenResource(descriptor, out var stream));
                    using (stream)
                    {
                        Assert.AreEqual(4, stream.ReadByte());
                        Assert.AreEqual(5, stream.ReadByte());
                    }
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                }
            });
        }

        /// <summary>无效文件不能建立保存基线，失败不修改磁盘或已有会话。</summary>
        [TestMethod]
        public void ProjectSession_InvalidOpenDoesNotChangeExistingSessionOrFile()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "legacy.firefly");
                var bytes = System.Text.Encoding.UTF8.GetBytes("<FireflyProject><Objects /></FireflyProject>");
                System.IO.File.WriteAllBytes(path, bytes);
                using (var existing = ProjectSession.CreateNew("已有普通文档"))
                {
                    var snapshot = existing.Current;
                    // 旧 XML 与 ZIP 契约不同，拒绝读取，不执行隐式迁移。
                    Assert.ThrowsException<System.IO.InvalidDataException>(() => ProjectSession.OpenSaved(path));
                    Assert.ThrowsException<System.IO.FileNotFoundException>(() =>
                        ProjectSession.OpenSaved(System.IO.Path.Combine(directory, "missing.firefly")));
                    Assert.AreSame(snapshot, existing.Current);
                    Assert.IsTrue(existing.IsDirty);
                    Assert.IsNull(existing.FilePath);
                    Assert.IsNull(existing.SavedBaseline);
                    CollectionAssert.AreEqual(bytes, System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }


        /// <summary>合法归档改名后不得建立不可原路径保存的会话，大小写扩展名保持兼容。</summary>
        [TestMethod]
        public void ProjectSession_OpenRequiresSameExtensionAsSave()
        {
            WithSaveTestDirectory(directory =>
            {
                var valid = System.IO.Path.Combine(directory, "valid.FIREFLY");
                var renamed = System.IO.Path.Combine(directory, "renamed.zip");
                using (var source = ProjectSession.CreateNew("普通文档"))
                {
                    source.SaveAs(valid);
                    var original = System.IO.File.ReadAllBytes(valid);
                    System.IO.File.WriteAllBytes(renamed, original);

                    // 1、大小写不同的合法扩展名仍可正常读取，身份来自归档。
                    using (var restored = ProjectSession.OpenSaved(valid))
                    {
                        Assert.AreEqual(source.Current.Info.Id, restored.Current.Info.Id);
                        Assert.AreEqual(valid, restored.FilePath);
                        Assert.IsFalse(restored.IsDirty);
                    }

                    // 2、即使内容完整，也不建立与保存路径契约冲突的会话。
                    var error = Assert.ThrowsException<ArgumentException>(() => ProjectSession.OpenSaved(renamed));
                    Assert.AreEqual("path", error.ParamName);
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(valid));
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(renamed));
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>扩展名拒绝与取消操作均保留当前文档、活动草稿及目标文件。</summary>
        [TestMethod]
        public void ProjectSessionManager_WrongExtensionKeepsCurrentDraft()
        {
            WithSaveTestDirectory(directory =>
            {
                var valid = System.IO.Path.Combine(directory, "source.firefly");
                var renamed = System.IO.Path.Combine(directory, "candidate.txt");
                using (var source = ProjectSession.CreateNew("候选文档"))
                using (var manager = new ProjectSessionManager())
                {
                    source.SaveAs(valid);
                    var bytes = System.IO.File.ReadAllBytes(valid);
                    System.IO.File.WriteAllBytes(renamed, bytes);
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.NewProject("当前文档"));
                    var current = manager.Current;
                    var baseline = current.Current;
                    var draft = current.BeginDraft();
                    draft.Info = new ProjectInfo(baseline.Info.Id, "未应用名称");

                    // 1、取消优先于目标路径检查，不能放弃活动草稿。
                    Assert.AreEqual(ProjectTransitionResult.Cancelled,
                        manager.OpenProject(renamed, ProjectLeaveDecision.Cancel));

                    // 2、即使明确允许放弃，候选失败也不得提前释放旧会话。
                    Assert.ThrowsException<ArgumentException>(() =>
                        manager.OpenProject(renamed, ProjectLeaveDecision.Discard));
                    Assert.AreSame(current, manager.Current);
                    Assert.AreSame(baseline, current.Current);
                    Assert.IsTrue(current.HasActiveDraft);
                    Assert.IsFalse(draft.IsClosed);
                    Assert.AreEqual("未应用名称", draft.Info.Name);
                    Assert.IsNull(current.FilePath);
                    CollectionAssert.AreEqual(bytes, System.IO.File.ReadAllBytes(valid));
                    CollectionAssert.AreEqual(bytes, System.IO.File.ReadAllBytes(renamed));
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>草稿编辑和放弃不改变正式快照，拒绝并行及已经关闭的草稿。</summary>
        [TestMethod]
        public void ProjectSession_DraftIsolationAndDiscard()
        {
            using (var session = ProjectSession.CreateNew("原工程"))
            using (var other = ProjectSession.CreateNew("其他工程"))
            {
                var original = session.Current;
                var draft = session.BeginDraft();
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsFalse(session.HasDraftChanges);
                Assert.ThrowsException<InvalidOperationException>(() => session.BeginDraft());
                // 1、替换草稿模块，不触及正式快照或保存基线。
                draft.Info = new ProjectInfo(original.Info.Id, "新名称", "新说明");
                draft.Objects = new ProjectObjectDocument(new[] { new TextObject() });
                Assert.IsTrue(session.HasDraftChanges);
                Assert.AreSame(original, session.Current);
                Assert.AreEqual(0, original.Objects.Count);
                Assert.IsFalse(other.TryApplyDraft(draft, out var foreignReport));
                Assert.IsNull(foreignReport);
                Assert.IsFalse(other.DiscardDraft(draft));
                // 2、放弃后旧草稿不可再次应用，新的草稿仍从正式数据建立。
                Assert.IsTrue(session.DiscardDraft(draft));
                Assert.IsTrue(draft.IsClosed);
                Assert.IsFalse(session.HasActiveDraft);
                Assert.IsFalse(session.HasDraftChanges);
                Assert.AreSame(original, session.Current);
                var next = session.BeginDraft();
                Assert.IsFalse(session.TryApplyDraft(draft, out var staleReport));
                Assert.IsNull(staleReport);
                Assert.IsFalse(next.HasChanges);
                Assert.AreEqual("原工程", next.Info.Name);
                session.Dispose();
                Assert.IsTrue(next.IsClosed);
                Assert.ThrowsException<ObjectDisposedException>(() => session.BeginDraft());
            }
        }

        /// <summary>正式应用保留工程身份、独立对象快照及已保存磁盘基线。</summary>
        [TestMethod]
        public void ProjectSession_ApplyDraftPublishesOnlyValidatedSnapshot()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "draft.firefly");
                var original = FireflyProject.CreateNew("已保存");
                using (var store = new ProjectResourceStore())
                    ProjectPackageFileSaver.Save(path, ProjectPackageSavePreflight.Prepare(original, store),
                        store, ProjectPackageFileSaveMode.CreateNew);
                var before = System.IO.File.ReadAllBytes(path);
                using (var session = ProjectSession.OpenSaved(path))
                {
                    var baseline = session.SavedBaseline;
                    // 1、未修改的草稿应用不改变干净状态。
                    Assert.IsTrue(session.TryApplyDraft(session.BeginDraft(), out var unchangedReport));
                    Assert.IsFalse(unchangedReport.HasErrors);
                    Assert.AreSame(baseline, session.Current);
                    Assert.IsFalse(session.IsDirty);
                    // 2、正式应用新快照，路径及保存基线仍指向原文件。
                    var draft = session.BeginDraft();
                    var text = new TextObject();
                    draft.Info = new ProjectInfo(baseline.Info.Id, "修改名称");
                    draft.Objects = new ProjectObjectDocument(new[] { text });
                    draft.Workspace = new ProjectWorkspaceSettings(false, true);
                    Assert.IsFalse(session.IsDirty);
                    Assert.IsTrue(session.HasDraftChanges);
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    Assert.IsFalse(report.HasErrors);
                    Assert.IsTrue(draft.IsClosed);
                    Assert.IsFalse(session.HasActiveDraft);
                    Assert.IsTrue(session.IsDirty);
                    Assert.AreSame(baseline, session.SavedBaseline);
                    Assert.AreEqual(path, session.FilePath);
                    Assert.AreEqual(baseline.Info.Id, session.Current.Info.Id);
                    Assert.AreEqual(text.Id, session.Current.Objects.GetSnapshot().Single().Id);
                    Assert.IsFalse(session.Current.Workspace.ShowGrid);
                    // 3、修改已结束草稿及取出的对象副本均不改变已发布快照。
                    var published = session.Current;
                    draft.Info = new ProjectInfo(baseline.Info.Id, "后续修改");
                    draft.Objects = baseline.Objects;
                    Assert.IsFalse(session.TryApplyDraft(draft, out var closedReport));
                    Assert.IsNull(closedReport);
                    Assert.AreSame(published, session.Current);
                    Assert.AreEqual("修改名称", session.Current.Info.Name);
                    Assert.AreEqual(1, session.Current.Objects.Count);
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                }
            });
        }

        /// <summary>名称和说明的规范化、恢复及失败保护不改变其他草稿模块。</summary>
        [TestMethod]
        public void ProjectInfo_UpdateRestoresBaselineAndPreservesOtherDraftChanges()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "info.firefly");
                using (var session = ProjectSession.CreateNew("原名称"))
                {
                    session.SaveAs(path);
                    var baseline = session.Current;
                    var bytes = System.IO.File.ReadAllBytes(path);
                    var draft = session.BeginDraft();

                    // 1、规范化后的名称与空说明相同，不产生新的模块快照。
                    draft.SetProjectInfo("  原名称  ", null);
                    Assert.AreSame(baseline.Info, draft.Info);
                    Assert.IsFalse(draft.HasChanges);

                    // 2、真实修改保留身份及说明原文；重复输入复用当前信息。
                    var description = "  第一行\r\n第二行  ";
                    draft.SetProjectInfo(" 新名称 ", description);
                    var changed = draft.Info;
                    Assert.AreEqual(baseline.Info.Id, changed.Id);
                    Assert.AreEqual("新名称", changed.Name);
                    Assert.AreEqual(description, changed.Description);
                    draft.SetProjectInfo("新名称", description);
                    Assert.AreSame(changed, draft.Info);
                    Assert.IsTrue(draft.HasChanges);
                    Assert.AreSame(baseline, session.Current);
                    Assert.IsFalse(session.IsDirty);

                    // 3、无效输入不能覆盖已接受的草稿信息。
                    Assert.ThrowsException<ArgumentException>(() => draft.SetProjectInfo("   ", "其他说明"));
                    Assert.AreSame(changed, draft.Info);

                    // 4、恢复名称及说明只消除基础信息修改，保留工作区修改。
                    draft.SetWorkspaceDisplayOptions(false, true);
                    draft.SetProjectInfo("原名称", string.Empty);
                    Assert.AreSame(baseline.Info, draft.Info);
                    Assert.IsTrue(draft.HasChanges);
                    draft.SetWorkspaceDisplayOptions(true, true);
                    Assert.IsFalse(draft.HasChanges);
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    Assert.IsFalse(report.HasErrors);
                    Assert.AreSame(baseline, session.Current);
                    Assert.IsFalse(session.IsDirty);
                    CollectionAssert.AreEqual(bytes, System.IO.File.ReadAllBytes(path));

                    // 5、已经结束的草稿拒绝通过此入口再次编辑。
                    Assert.ThrowsException<InvalidOperationException>(() => draft.SetProjectInfo("其他名称", null));
                }
            });
        }

        /// <summary>普通文档名称与多行说明应用、保存、重新打开及放弃互不混淆。</summary>
        [TestMethod]
        public void ProjectInfo_UpdateRoundTripAndDiscardPreservesIdentity()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "metadata.firefly");
                using (var session = ProjectSession.CreateNew("初始名称"))
                {
                    session.SaveAs(path);
                    var baseline = session.Current;
                    var original = System.IO.File.ReadAllBytes(path);
                    var description = "  备注：第一行\n第二行  ";
                    var draft = session.BeginDraft();
                    draft.SetProjectInfo(" 新名称 ", description);

                    // 1、应用仅发布内存中的新基础信息，磁盘和其他模块保持原状。
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    Assert.IsFalse(report.HasErrors);
                    Assert.IsTrue(session.IsDirty);
                    Assert.AreSame(baseline, session.SavedBaseline);
                    Assert.AreSame(baseline.Objects, session.Current.Objects);
                    Assert.AreSame(baseline.Resources, session.Current.Resources);
                    Assert.AreSame(baseline.Workspace, session.Current.Workspace);
                    Assert.AreSame(baseline.Workpiece, session.Current.Workpiece);
                    Assert.AreEqual(path, session.FilePath);
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(path));

                    // 2、明确保存后读取同一文件，名称与路径独立、身份不变、说明原样恢复。
                    session.Save();
                    Assert.IsFalse(session.IsDirty);
                    using (var restored = ProjectSession.OpenSaved(path))
                    {
                        Assert.AreEqual(baseline.Info.Id, restored.Current.Info.Id);
                        Assert.AreEqual("新名称", restored.Current.Info.Name);
                        Assert.AreEqual(description, restored.Current.Info.Description);
                        Assert.AreEqual(path, restored.FilePath);
                    }

                    // 3、放弃后续基础信息草稿不会修改正式快照或文件。
                    var saved = session.Current;
                    var savedBytes = System.IO.File.ReadAllBytes(path);
                    var abandoned = session.BeginDraft();
                    abandoned.SetProjectInfo("放弃名称", null);
                    Assert.IsTrue(session.DiscardDraft(abandoned));
                    Assert.AreSame(saved, session.Current);
                    Assert.IsFalse(session.IsDirty);
                    CollectionAssert.AreEqual(savedBytes, System.IO.File.ReadAllBytes(path));
                    Assert.AreEqual(1, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>显示选项重复设置或恢复基线时不产生虚假的正式修改。</summary>
        [TestMethod]
        public void ProjectWorkspace_DisplayOptionsRestoreDraftBaseline()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "workspace.firefly");
                using (var session = ProjectSession.CreateNew("显示配置"))
                {
                    session.SaveAs(path);
                    var baseline = session.Current;
                    var original = System.IO.File.ReadAllBytes(path);
                    var draft = session.BeginDraft();

                    // 1、重复默认配置复用基线；实际修改只更新活动草稿。
                    draft.SetWorkspaceDisplayOptions(true, true);
                    Assert.AreSame(baseline.Workspace, draft.Workspace);
                    Assert.IsFalse(draft.HasChanges);
                    draft.SetWorkspaceDisplayOptions(false, false);
                    var changed = draft.Workspace;
                    Assert.IsTrue(draft.HasChanges);
                    Assert.IsFalse(session.IsDirty);
                    Assert.AreSame(baseline, session.Current);
                    draft.SetWorkspaceDisplayOptions(false, false);
                    Assert.AreSame(changed, draft.Workspace);

                    // 2、恢复显示选项不清除其他模块修改；取消其他修改后恢复干净状态。
                    draft.Info = new ProjectInfo(baseline.Info.Id, "另一名称");
                    draft.SetWorkspaceDisplayOptions(true, true);
                    Assert.AreSame(baseline.Workspace, draft.Workspace);
                    Assert.IsTrue(draft.HasChanges);
                    draft.Info = baseline.Info;
                    Assert.IsFalse(draft.HasChanges);
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    Assert.IsFalse(report.HasErrors);
                    Assert.AreSame(baseline, session.Current);
                    Assert.IsFalse(session.IsDirty);
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(path));

                    // 3、已结束草稿不能再通过新入口修改显示配置。
                    Assert.ThrowsException<InvalidOperationException>(() =>
                        draft.SetWorkspaceDisplayOptions(false, true));
                }
            });
        }

        /// <summary>四种普通显示组合均可保存恢复；未应用及放弃的选项不进入文件。</summary>
        [TestMethod]
        public void ProjectWorkspace_DisplayOptionsRoundTripAndDiscard()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "display.firefly");
                using (var session = ProjectSession.CreateNew("显示配置"))
                {
                    session.SaveAs(path);
                    var identity = session.Current.Info.Id;
                    foreach (var grid in new[] { false, true })
                    foreach (var axes in new[] { false, true })
                    {
                        var before = session.Current;
                        var bytes = System.IO.File.ReadAllBytes(path);
                        var draft = session.BeginDraft();

                        // 1、配置仅进入草稿，正式数据与磁盘保持原状。
                        draft.SetWorkspaceDisplayOptions(grid, axes);
                        Assert.AreSame(before, session.Current);
                        Assert.IsFalse(session.IsDirty);
                        Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                        Assert.IsFalse(report.HasErrors);
                        CollectionAssert.AreEqual(bytes, System.IO.File.ReadAllBytes(path));
                        Assert.AreEqual(grid, session.Current.Workspace.ShowGrid);
                        Assert.AreEqual(axes, session.Current.Workspace.ShowAxes);

                        // 2、显式保存后重新读取，两个布尔值独立恢复，文档身份不变。
                        session.Save();
                        using (var restored = ProjectSession.OpenSaved(path))
                        {
                            Assert.AreEqual(identity, restored.Current.Info.Id);
                            Assert.AreEqual(grid, restored.Current.Workspace.ShowGrid);
                            Assert.AreEqual(axes, restored.Current.Workspace.ShowAxes);
                        }

                        // 3、放弃显示草稿不改变正式配置或已保存字节。
                        var published = session.Current;
                        var saved = System.IO.File.ReadAllBytes(path);
                        var abandoned = session.BeginDraft();
                        abandoned.SetWorkspaceDisplayOptions(!grid, !axes);
                        Assert.IsTrue(session.DiscardDraft(abandoned));
                        Assert.AreSame(published, session.Current);
                        Assert.IsFalse(session.IsDirty);
                        CollectionAssert.AreEqual(saved, System.IO.File.ReadAllBytes(path));
                    }
                }
            });
        }

        /// <summary>无效模块、工程身份及不支持对象均拒绝发布，保留草稿供修正。</summary>
        [TestMethod]
        public void ProjectSession_InvalidDraftCanBeCorrectedWithoutPublication()
        {
            using (var session = ProjectSession.CreateNew("原工程"))
            {
                var original = session.Current;
                var draft = session.BeginDraft();
                draft.Info = new ProjectInfo(Guid.NewGuid(), "其他身份");
                Assert.IsFalse(session.TryApplyDraft(draft, out var identityReport));
                Assert.IsNull(identityReport);
                draft.Info = original.Info;
                draft.Workspace = null;
                Assert.IsFalse(session.TryApplyDraft(draft, out var missingReport));
                Assert.IsTrue(missingReport.Issues.Any(x => x.Code == ProjectValidationCode.MissingSection));
                draft.Workspace = original.Workspace;
                var point = new PointObject();
                draft.Objects = new ProjectObjectDocument(new[] { point });
                Assert.IsFalse(session.TryApplyDraft(draft, out var unsupportedReport));
                Assert.IsTrue(unsupportedReport.Issues.Any(x => x.Code == ProjectValidationCode.UnsupportedObjectRecord));
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsFalse(draft.IsClosed);
                // 修正同一活动草稿，无需重新建立工程身份或丢弃其他模块。
                draft.Objects = new ProjectObjectDocument(new[] { new RectangleObject() });
                Assert.IsTrue(session.TryApplyDraft(draft, out var corrected));
                Assert.IsFalse(corrected.HasErrors);
                Assert.AreEqual(original.Info.Id, session.Current.Info.Id);
                Assert.AreEqual(1, session.Current.Objects.Count);
            }
        }

        /// <summary>草稿资源缺失时保留正式快照及诊断，登记准确原稿后允许重新应用。</summary>
        [TestMethod]
        public void ProjectSession_DraftResourceFailureRetainsDraftAndBaseline()
        {
            using (var session = ProjectSession.CreateNew("普通工程"))
            {
                var original = session.Current;
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var descriptor = new ProjectResourceDescriptor(asset);
                var image = new ImageObject();
                image.ReplaceAsset(asset);
                var draft = session.BeginDraft();
                draft.Objects = new ProjectObjectDocument(new[] { image });
                Assert.IsFalse(session.TryApplyDraft(draft, out var missingReference));
                Assert.IsTrue(missingReference.Issues.Any(x => x.Code == ProjectValidationCode.MissingImageReference));
                draft.Resources = new ProjectResourceManifest(new[] { asset });
                // 1、清单存在不等同于真实字节存在，复用既有准确资源诊断。
                var ex = Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    session.TryApplyDraft(draft, out var unused));
                AssertResourceFailure(ex, descriptor.Key, ProjectResourceFailureStage.Capture,
                    ProjectResourceFailureCode.StoreRejected, ProjectResourceStoreStatus.NotFound);
                Assert.AreSame(original, session.Current);
                Assert.IsNull(session.SavedBaseline);
                Assert.IsNull(session.FilePath);
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsFalse(draft.IsClosed);
                // 2、仅登记不透明人工字节后重试，正式清单及对象一起发布。
                Assert.AreEqual(ProjectResourceStoreStatus.Ready, session.RegisterResource(descriptor, new byte[] { 1, 2 }));
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                Assert.IsFalse(report.HasErrors);
                Assert.IsTrue(session.Current.Resources.Contains(asset));
                Assert.AreEqual(image.Id, session.Current.Objects.GetSnapshot().Single().Id);
                Assert.AreEqual(1, session.ResourceCount);
            }
        }


        /// <summary>首次另存与后续连续保存更新真实路径和基线，且恢复正式内容。</summary>
        [TestMethod]
        public void ProjectSession_SaveAsAndSavePublishBaselineOnlyAfterCommit()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "session.firefly");
                using (var session = ProjectSession.CreateNew("初始工程"))
                {
                    // 1、新建不写盘，普通保存要求先明确选择目标。
                    Assert.ThrowsException<InvalidOperationException>(() => session.Save());
                    Assert.IsTrue(session.IsDirty);
                    Assert.AreEqual(0, System.IO.Directory.GetFiles(directory).Length);
                    session.SaveAs(path);
                    Assert.AreSame(session.Current, session.SavedBaseline);
                    Assert.AreEqual(path, session.FilePath);
                    Assert.IsFalse(session.IsDirty);
                    // 2、修改正式快照后连续保存，第二次使用本次提交的物理指纹。
                    for (int i = 1; i <= 2; i++)
                    {
                        var draft = session.BeginDraft();
                        draft.Info = new ProjectInfo(session.Current.Info.Id, "工程 " + i);
                        Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                        Assert.IsTrue(session.IsDirty);
                        session.Save();
                        Assert.AreSame(session.Current, session.SavedBaseline);
                        Assert.IsFalse(session.IsDirty);
                        using (var reopened = ProjectSession.OpenSaved(path))
                        {
                            Assert.AreEqual(session.Current.Info.Id, reopened.Current.Info.Id);
                            Assert.AreEqual("工程 " + i, reopened.Current.Info.Name);
                        }
                    }
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>活动草稿阻止保存，目标冲突及失败另存均保留正式数据和保存状态。</summary>
        [TestMethod]
        public void ProjectSession_SaveRejectsDraftAndPreservesStateOnFailure()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "saved.firefly");
                var occupied = System.IO.Path.Combine(directory, "occupied.firefly");
                using (var session = ProjectSession.CreateNew("原工程"))
                {
                    session.SaveAs(path);
                    var before = System.IO.File.ReadAllBytes(path);
                    var baseline = session.SavedBaseline;
                    var draft = session.BeginDraft();
                    draft.Info = new ProjectInfo(session.Current.Info.Id, "修改工程");
                    // 1、任何活动草稿都必须先得到明确处理，不隐式应用或放弃。
                    Assert.ThrowsException<InvalidOperationException>(() => session.Save());
                    Assert.ThrowsException<InvalidOperationException>(() => session.SaveAs(occupied));
                    Assert.IsTrue(session.HasDraftChanges);
                    Assert.IsFalse(draft.IsClosed);
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    var current = session.Current;
                    // 2、默认另存禁止覆盖，失败不能把正式修改标记为已保存。
                    System.IO.File.WriteAllBytes(occupied, new byte[] { 9, 8, 7 });
                    Assert.ThrowsException<System.IO.IOException>(() => session.SaveAs(occupied));
                    Assert.AreSame(current, session.Current);
                    Assert.AreSame(baseline, session.SavedBaseline);
                    Assert.AreEqual(path, session.FilePath);
                    Assert.IsTrue(session.IsDirty);
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new byte[] { 9, 8, 7 }, System.IO.File.ReadAllBytes(occupied));
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>外部文件内容发生同长度变化时检测指纹冲突，另存可独立保全正式修改。</summary>
        [TestMethod]
        public void ProjectSession_ExternalFileChangeBlocksOverwriteAndAllowsNewTarget()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "original.firefly");
                var recovery = System.IO.Path.Combine(directory, "recovery.firefly");
                using (var session = ProjectSession.CreateNew("原工程"))
                {
                    session.SaveAs(path);
                    var baseline = session.SavedBaseline;
                    var draft = session.BeginDraft();
                    draft.Info = new ProjectInfo(session.Current.Info.Id, "本地修改");
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    var current = session.Current;
                    // 1、保持物理长度不变，模拟外部修改；不能只依赖文件大小或时间。
                    var external = System.IO.File.ReadAllBytes(path);
                    external[0] ^= 1;
                    System.IO.File.WriteAllBytes(path, external);
                    var ex = Assert.ThrowsException<ProjectFileConflictException>(() => session.Save());
                    Assert.AreEqual(path, ex.FilePath);
                    Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                    Assert.AreEqual(ProjectPackageFileSaveStage.ValidateTarget, failure.Stage);
                    Assert.IsFalse(failure.CommitStateUncertain);
                    Assert.ThrowsException<InvalidOperationException>(() => session.SaveAs(path, ProjectPackageFileSaveMode.ReplaceExisting));
                    Assert.AreSame(baseline, session.SavedBaseline);
                    Assert.AreSame(current, session.Current);
                    Assert.AreEqual(path, session.FilePath);
                    Assert.IsTrue(session.IsDirty);
                    // 2、另存新文件后原冲突文件仍保持外部字节，恢复文件具有当前工程身份。
                    session.SaveAs(recovery);
                    Assert.IsFalse(session.IsDirty);
                    Assert.AreSame(current, session.SavedBaseline);
                    Assert.AreEqual(recovery, session.FilePath);
                    CollectionAssert.AreEqual(external, System.IO.File.ReadAllBytes(path));
                    using (var restored = ProjectSession.OpenSaved(recovery))
                    {
                        Assert.AreEqual(current.Info.Id, restored.Current.Info.Id);
                        Assert.AreEqual("本地修改", restored.Current.Info.Name);
                    }
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>明确另存覆盖只接受有效新格式目标，不覆盖旧 XML，原文件保持独立。</summary>
        [TestMethod]
        public void ProjectSession_ExplicitSaveAsReplacementPreservesLegacyAndSource()
        {
            WithSaveTestDirectory(directory =>
            {
                var source = System.IO.Path.Combine(directory, "source.firefly");
                var target = System.IO.Path.Combine(directory, "target.firefly");
                var legacy = System.IO.Path.Combine(directory, "legacy.firefly");
                var xml = System.Text.Encoding.UTF8.GetBytes("<FireflyProject><Objects /></FireflyProject>");
                System.IO.File.WriteAllBytes(legacy, xml);
                using (var session = ProjectSession.CreateNew("源工程"))
                using (var other = ProjectSession.CreateNew("其他工程"))
                {
                    session.SaveAs(source);
                    other.SaveAs(target);
                    var original = System.IO.File.ReadAllBytes(source);
                    // 1、即使指定覆盖，旧格式也不能被静默迁移。
                    Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        session.SaveAs(legacy, ProjectPackageFileSaveMode.ReplaceExisting));
                    Assert.AreEqual(source, session.FilePath);
                    CollectionAssert.AreEqual(xml, System.IO.File.ReadAllBytes(legacy));
                    // 2、明确替换有效新格式目标后仅切换当前会话路径。
                    session.SaveAs(target, ProjectPackageFileSaveMode.ReplaceExisting);
                    Assert.AreEqual(target, session.FilePath);
                    Assert.IsFalse(session.IsDirty);
                    Assert.AreSame(session.Current, session.SavedBaseline);
                    using (var restored = ProjectSession.OpenSaved(target))
                        Assert.AreEqual(session.Current.Info.Id, restored.Current.Info.Id);
                    Assert.ThrowsException<ProjectFileConflictException>(() => other.Save());
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(source));
                    Assert.AreEqual(3, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>原文件被移除时不自动重建，保存失败保留路径及正式修改。</summary>
        [TestMethod]
        public void ProjectSession_MissingSavedFileDoesNotSilentlyRecreate()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "missing.firefly");
                using (var session = ProjectSession.CreateNew("普通工程"))
                {
                    session.SaveAs(path);
                    var baseline = session.SavedBaseline;
                    var draft = session.BeginDraft();
                    draft.Info = new ProjectInfo(session.Current.Info.Id, "未保存修改");
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    var current = session.Current;
                    // 已有目标消失后保持替换语义，不自动降级为新建。
                    System.IO.File.Delete(path);
                    Assert.ThrowsException<System.IO.FileNotFoundException>(() => session.Save());
                    Assert.IsFalse(System.IO.File.Exists(path));
                    Assert.AreEqual(0, System.IO.Directory.GetFiles(directory).Length);
                    Assert.AreSame(current, session.Current);
                    Assert.AreSame(baseline, session.SavedBaseline);
                    Assert.AreEqual(path, session.FilePath);
                    Assert.IsTrue(session.IsDirty);
                }
            });
        }


        /// <summary>取消或未取得授权时不读取无效目标，也不放弃当前草稿。</summary>
        [TestMethod]
        public void ProjectSessionManager_CancelAndUnresolvedDraftKeepCurrent()
        {
            using (var manager = new ProjectSessionManager())
            {
                Assert.IsFalse(manager.HasProject);
                Assert.AreEqual(ProjectTransitionResult.Completed, manager.NewProject("旧工程"));
                var old = manager.Current;
                var draft = old.BeginDraft();
                draft.Info = new ProjectInfo(old.Current.Info.Id, "草稿名称");
                Assert.IsTrue(manager.RequiresLeaveDecision);
                // 1、取消及默认保护不访问目标；草稿和正式快照保持原样。
                Assert.AreEqual(ProjectTransitionResult.Cancelled,
                    manager.OpenProject(null, ProjectLeaveDecision.Cancel));
                Assert.AreEqual(ProjectTransitionResult.RequiresDecision, manager.NewProject(null));
                Assert.AreEqual(ProjectTransitionResult.RequiresDecision, manager.CloseProject());
                Assert.AreEqual(ProjectTransitionResult.RequiresDraftResolution,
                    manager.OpenProject(null, ProjectLeaveDecision.Save));
                Assert.AreSame(old, manager.Current);
                Assert.IsFalse(draft.IsClosed);
                Assert.AreEqual("旧工程", old.Current.Info.Name);
                // 2、显式处理草稿后仍需新建工程的实际保存路径。
                Assert.IsTrue(old.TryApplyDraft(draft, out var report));
                Assert.AreEqual(ProjectTransitionResult.RequiresSavePath,
                    manager.CloseProject(ProjectLeaveDecision.Save));
                Assert.AreEqual("草稿名称", old.Current.Info.Name);
                Assert.IsTrue(old.IsDirty);
            }
        }

        /// <summary>目标读取失败时即使明确放弃旧工程也保留旧草稿及资源。</summary>
        [TestMethod]
        public void ProjectSessionManager_InvalidTargetRetainsOldDraftAndResources()
        {
            WithSaveTestDirectory(directory =>
            {
                var bad = System.IO.Path.Combine(directory, "bad.firefly");
                var bytes = new byte[] { 1, 2, 3 };
                System.IO.File.WriteAllBytes(bad, bytes);
                using (var manager = new ProjectSessionManager())
                {
                    manager.NewProject("旧工程");
                    var old = manager.Current;
                    var draft = old.BeginDraft();
                    var descriptor = new ProjectResourceDescriptor(new ImageAssetReference(
                        Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png));
                    old.RegisterResource(descriptor, new byte[] { 8 });
                    draft.Info = new ProjectInfo(old.Current.Info.Id, "修改草稿");
                    // 1、目标损坏不能触发旧工程释放或草稿丢失。
                    Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                        manager.OpenProject(bad, ProjectLeaveDecision.Discard));
                    Assert.ThrowsException<ArgumentException>(() =>
                        manager.NewProject(null, ProjectLeaveDecision.Discard));
                    Assert.AreSame(old, manager.Current);
                    Assert.IsTrue(old.HasDraftChanges);
                    Assert.IsFalse(draft.IsClosed);
                    Assert.AreEqual(1, old.ResourceCount);
                    CollectionAssert.AreEqual(bytes, System.IO.File.ReadAllBytes(bad));
                    // 2、有效新建成功后才关闭旧会话；已交付的独立资源流仍可读取。
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, old.TryOpenResource(descriptor, out var stream));
                    using (stream)
                    {
                        Assert.AreEqual(ProjectTransitionResult.Completed,
                            manager.NewProject("新工程", ProjectLeaveDecision.Discard));
                        Assert.AreNotSame(old, manager.Current);
                        Assert.AreEqual("新工程", manager.Current.Current.Info.Name);
                        Assert.AreEqual(0, manager.Current.ResourceCount);
                        Assert.IsTrue(draft.IsClosed);
                        Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = old.Current; });
                        Assert.AreEqual(8, stream.ReadByte());
                    }
                }
            });
        }

        /// <summary>新建未保存工程在切换前成功另存，目标会话和原文件相互独立。</summary>
        [TestMethod]
        public void ProjectSessionManager_SaveBeforeOpenTransfersOwnership()
        {
            WithSaveTestDirectory(directory =>
            {
                var target = System.IO.Path.Combine(directory, "target.firefly");
                var saved = System.IO.Path.Combine(directory, "saved.firefly");
                Guid targetId;
                using (var targetSession = ProjectSession.CreateNew("目标工程"))
                {
                    targetSession.SaveAs(target);
                    targetId = targetSession.Current.Info.Id;
                }
                using (var manager = new ProjectSessionManager())
                {
                    manager.NewProject("原工程");
                    var old = manager.Current;
                    var oldId = old.Current.Info.Id;
                    var draft = old.BeginDraft();
                    draft.Objects = new ProjectObjectDocument(new[] { new TextObject() });
                    Assert.IsTrue(old.TryApplyDraft(draft, out var report));
                    var before = System.IO.File.ReadAllBytes(target);
                    // 先准备目标，再保存旧工程；切换完成后旧会话由管理器释放。
                    Assert.AreEqual(ProjectTransitionResult.Completed,
                        manager.OpenProject(target, ProjectLeaveDecision.Save, saved));
                    Assert.AreEqual(targetId, manager.Current.Current.Info.Id);
                    Assert.IsFalse(manager.Current.IsDirty);
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = old.Current; });
                    using (var restored = ProjectSession.OpenSaved(saved))
                    {
                        Assert.AreEqual(oldId, restored.Current.Info.Id);
                        Assert.AreEqual(1, restored.Current.Objects.Count);
                    }
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(target));
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }

        /// <summary>目标读取失败或旧文件保存冲突时保留当前会话及原始诊断。</summary>
        [TestMethod]
        public void ProjectSessionManager_SaveFailureBlocksSwitchAndClose()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "current.firefly");
                var target = System.IO.Path.Combine(directory, "target.firefly");
                using (var other = ProjectSession.CreateNew("目标工程"))
                    other.SaveAs(target);
                using (var manager = new ProjectSessionManager())
                {
                    manager.NewProject("原工程");
                    var old = manager.Current;
                    old.SaveAs(path);
                    var baseline = old.SavedBaseline;
                    var draft = old.BeginDraft();
                    draft.Info = new ProjectInfo(old.Current.Info.Id, "正式修改");
                    Assert.IsTrue(old.TryApplyDraft(draft, out var report));
                    var current = old.Current;
                    var original = System.IO.File.ReadAllBytes(path);
                    // 1、目标无法读取时不先保存旧工程，不改变正式数据与基线。
                    Assert.ThrowsException<System.IO.FileNotFoundException>(() =>
                        manager.OpenProject(System.IO.Path.Combine(directory, "missing.firefly"), ProjectLeaveDecision.Save));
                    CollectionAssert.AreEqual(original, System.IO.File.ReadAllBytes(path));
                    Assert.AreSame(baseline, old.SavedBaseline);
                    // 2、已修改的外部文件使保存失败；切换和关闭均被阻止。
                    var external = (byte[])original.Clone();
                    external[0] ^= 1;
                    System.IO.File.WriteAllBytes(path, external);
                    var ex = Assert.ThrowsException<ProjectFileConflictException>(() =>
                        manager.OpenProject(target, ProjectLeaveDecision.Save));
                    Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                    Assert.AreEqual(ProjectPackageFileSaveStage.ValidateTarget, failure.Stage);
                    Assert.ThrowsException<ProjectFileConflictException>(() =>
                        manager.CloseProject(ProjectLeaveDecision.Save));
                    Assert.AreSame(old, manager.Current);
                    Assert.AreSame(current, old.Current);
                    Assert.AreSame(baseline, old.SavedBaseline);
                    Assert.IsTrue(old.IsDirty);
                    CollectionAssert.AreEqual(external, System.IO.File.ReadAllBytes(path));
                    // 3、显式放弃才允许关闭；不尝试修复或覆盖冲突文件。
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.CloseProject(ProjectLeaveDecision.Discard));
                    Assert.IsFalse(manager.HasProject);
                    Assert.IsNull(manager.Current);
                    CollectionAssert.AreEqual(external, System.IO.File.ReadAllBytes(path));
                }
            });
        }

        /// <summary>保存与打开同一路径时拒绝过期候选发布，独立保存后可安全重开。</summary>
        [TestMethod]
        public void ProjectSessionManager_SameTargetRequiresSeparateSaveAndReload()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "same.firefly");
                using (var manager = new ProjectSessionManager())
                {
                    manager.NewProject("原工程");
                    var old = manager.Current;
                    old.SaveAs(path);
                    var draft = old.BeginDraft();
                    draft.Info = new ProjectInfo(old.Current.Info.Id, "新名称");
                    Assert.IsTrue(old.TryApplyDraft(draft, out var report));
                    var before = System.IO.File.ReadAllBytes(path);
                    // 1、不能在读取同一文件候选后覆盖该文件，再发布过期候选。
                    Assert.ThrowsException<InvalidOperationException>(() =>
                        manager.OpenProject(path, ProjectLeaveDecision.Save));
                    Assert.AreSame(old, manager.Current);
                    Assert.IsTrue(old.IsDirty);
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                    // 2、先独立保存后重开，恢复新名称且释放旧会话。
                    old.Save();
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.OpenProject(path));
                    Assert.AreEqual("新名称", manager.Current.Current.Info.Name);
                    Assert.IsFalse(manager.RequiresLeaveDecision);
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = old.Current; });
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.CloseProject());
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.CloseProject());
                }
            });
        }

        /// <summary>宿主结束管理器时只释放独占会话，不隐式保存或创建文件。</summary>
        [TestMethod]
        public void ProjectSessionManager_DisposeIsIdempotentAndDoesNotSave()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "saved.firefly");
                using (var manager = new ProjectSessionManager())
                {
                    manager.NewProject("原工程");
                    var old = manager.Current;
                    old.SaveAs(path);
                    var before = System.IO.File.ReadAllBytes(path);
                    var draft = old.BeginDraft();
                    draft.Info = new ProjectInfo(old.Current.Info.Id, "未应用");
                    // 最终释放不是交互式关闭授权，不执行任何隐式保存。
                    manager.Dispose();
                    manager.Dispose();
                    Assert.IsTrue(draft.IsClosed);
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = old.Current; });
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = manager.Current; });
                    Assert.ThrowsException<ObjectDisposedException>(() => manager.NewProject("新工程"));
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }


        /// <summary>状态快照准确区分无工程、未保存工程、活动草稿、正式修改及关闭。</summary>
        [TestMethod]
        public void ProjectSessionManager_StatusSnapshotsRemainIndependentAcrossTransitions()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "status.firefly");
                using (var manager = new ProjectSessionManager())
                {
                    var none = manager.GetStatus();
                    Assert.IsFalse(none.HasProject);
                    Assert.IsFalse(none.ProjectId.HasValue);
                    Assert.IsNull(none.Name);
                    Assert.IsNull(none.FilePath);
                    Assert.IsFalse(none.RequiresLeaveDecision);
                    // 1、新建正式数据尚未保存，草稿状态单独报告。
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.NewProject("新工程"));
                    var created = manager.GetStatus();
                    Assert.IsTrue(created.HasProject);
                    Assert.IsTrue(created.IsDirty);
                    Assert.IsNull(created.FilePath);
                    Assert.IsFalse(created.HasActiveDraft);
                    Assert.IsTrue(created.RequiresLeaveDecision);
                    manager.Current.SaveAs(path);
                    var saved = manager.GetStatus();
                    Assert.AreEqual(path, saved.FilePath);
                    Assert.IsFalse(saved.IsDirty);
                    Assert.IsFalse(saved.RequiresLeaveDecision);
                    var draft = manager.Current.BeginDraft();
                    var opened = manager.GetStatus();
                    Assert.IsTrue(opened.HasActiveDraft);
                    Assert.IsFalse(opened.HasDraftChanges);
                    Assert.IsFalse(opened.IsDirty);
                    Assert.IsTrue(opened.RequiresLeaveDecision);
                    draft.Info = new ProjectInfo(manager.Current.Current.Info.Id, "编辑名称");
                    var changed = manager.GetStatus();
                    Assert.IsTrue(changed.HasDraftChanges);
                    Assert.AreEqual("新工程", changed.Name);
                    // 2、应用后正式名称更新，旧查询结果不随数据变化。
                    Assert.IsTrue(manager.Current.TryApplyDraft(draft, out var report));
                    var applied = manager.GetStatus();
                    Assert.AreEqual(created.ProjectId, applied.ProjectId);
                    Assert.AreEqual("编辑名称", applied.Name);
                    Assert.IsTrue(applied.IsDirty);
                    Assert.IsFalse(applied.HasActiveDraft);
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.CloseProject(ProjectLeaveDecision.Save));
                    Assert.IsFalse(manager.GetStatus().HasProject);
                    Assert.IsFalse(none.HasProject);
                    Assert.IsTrue(created.IsDirty);
                    Assert.IsNull(created.FilePath);
                    Assert.IsFalse(saved.IsDirty);
                    Assert.IsTrue(changed.HasDraftChanges);
                    Assert.IsTrue(applied.IsDirty);
                    manager.Dispose();
                    Assert.ThrowsException<ObjectDisposedException>(() => manager.GetStatus());
                    Assert.AreEqual("编辑名称", applied.Name);
                }
            });
        }

        /// <summary>图片与参考资料的完整会话生命周期，确保只保存正式资源及独立字节。</summary>
        [TestMethod]
        public void ProjectSessionManager_EndToEndDocumentAndResourceLifecycle()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "complete.firefly");
                var imageAsset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);
                var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "reference.stl");
                var imageDescriptor = new ProjectResourceDescriptor(imageAsset);
                var referenceDescriptor = new ProjectResourceDescriptor(reference);
                var extra = new ProjectResourceDescriptor(new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(),
                    "pending.png", ImageAssetFormat.Png));
                using (var manager = new ProjectSessionManager())
                {
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.NewProject("完整工程"));
                    var session = manager.Current;
                    var identity = session.Current.Info.Id;
                    // 1、原始字节先登记，正式清单及对象通过同一个草稿应用。
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, session.RegisterResource(imageDescriptor, new byte[] { 1, 2 }));
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, session.RegisterResource(referenceDescriptor, new byte[] { 3, 4 }));
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, session.RegisterResource(extra, new byte[] { 5 }));
                    var image = new ImageObject();
                    image.ReplaceAsset(imageAsset);
                    var draft = session.BeginDraft();
                    draft.Objects = new ProjectObjectDocument(new IGeometryObject[] { new TextObject(), image });
                    draft.Resources = new ProjectResourceManifest(new[] { imageAsset }, new[] { reference });
                    draft.Workpiece = new WorkpieceInfo(referenceModel: reference);
                    Assert.IsTrue(session.TryApplyDraft(draft, out var validation));
                    Assert.IsFalse(validation.HasErrors);
                    Assert.AreEqual(3, session.ResourceCount);
                    // 2、关闭前明确保存，随后重新打开正式文件；未登记清单的资料不恢复。
                    Assert.AreEqual(ProjectTransitionResult.Completed,
                        manager.CloseProject(ProjectLeaveDecision.Save, path));
                    Assert.IsFalse(manager.HasProject);
                    Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = session.Current; });
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.OpenProject(path));
                    var reopened = manager.Current;
                    Assert.AreEqual(identity, reopened.Current.Info.Id);
                    Assert.AreEqual(2, reopened.Current.Objects.Count);
                    Assert.AreEqual(image.Id, reopened.Current.Objects.GetSnapshot()[1].Id);
                    Assert.IsTrue(reference.HasSameReference(reopened.Current.Workpiece.ReferenceModel));
                    Assert.AreEqual(2, reopened.ResourceCount);
                    Assert.AreEqual(ProjectResourceStoreStatus.NotFound, reopened.TryOpenResource(extra, out var missing));
                    Assert.IsNull(missing);
                    Assert.IsFalse(manager.GetStatus().RequiresLeaveDecision);
                    // 3、切换后独立只读资源流仍可读取，磁盘文件不被关闭操作修改。
                    var before = System.IO.File.ReadAllBytes(path);
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, reopened.TryOpenResource(imageDescriptor, out var imageStream));
                    Assert.AreEqual(ProjectResourceStoreStatus.Ready, reopened.TryOpenResource(referenceDescriptor, out var referenceStream));
                    using (imageStream)
                    using (referenceStream)
                    {
                        Assert.AreEqual(ProjectTransitionResult.Completed, manager.NewProject("下一工程"));
                        Assert.AreNotEqual(identity, manager.Current.Current.Info.Id);
                        Assert.AreEqual(0, manager.Current.ResourceCount);
                        Assert.ThrowsException<ObjectDisposedException>(() => { var ignored = reopened.Current; });
                        Assert.AreEqual(1, imageStream.ReadByte());
                        Assert.AreEqual(2, imageStream.ReadByte());
                        Assert.AreEqual(3, referenceStream.ReadByte());
                        Assert.AreEqual(4, referenceStream.ReadByte());
                    }
                    CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(new[] { path }, System.IO.Directory.GetFiles(directory));
                }
            });
        }

        /// <summary>冲突失败后状态仍可供宿主显示，显式新路径恢复后才关闭旧工程。</summary>
        [TestMethod]
        public void ProjectSessionManager_ConflictRecoveryPreservesStatusAndSavedData()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "conflict.firefly");
                var recovery = System.IO.Path.Combine(directory, "recovered.firefly");
                using (var manager = new ProjectSessionManager())
                {
                    manager.NewProject("原工程");
                    var session = manager.Current;
                    session.SaveAs(path);
                    var draft = session.BeginDraft();
                    draft.Info = new ProjectInfo(session.Current.Info.Id, "恢复工程");
                    Assert.IsTrue(session.TryApplyDraft(draft, out var report));
                    var status = manager.GetStatus();
                    var external = System.IO.File.ReadAllBytes(path);
                    external[0] ^= 1;
                    System.IO.File.WriteAllBytes(path, external);
                    // 1、关闭保存发生冲突，保留会话和准确的正式未保存状态。
                    var ex = Assert.ThrowsException<ProjectFileConflictException>(() =>
                        manager.CloseProject(ProjectLeaveDecision.Save));
                    Assert.IsTrue(ProjectPackageFileSaver.TryGetFailure(ex, out var failure));
                    Assert.AreEqual(ProjectPackageFileSaveStage.ValidateTarget, failure.Stage);
                    var failed = manager.GetStatus();
                    Assert.AreSame(session, manager.Current);
                    Assert.AreEqual(status.ProjectId, failed.ProjectId);
                    Assert.AreEqual(status.Name, failed.Name);
                    Assert.AreEqual(status.FilePath, failed.FilePath);
                    Assert.IsTrue(failed.IsDirty);
                    Assert.IsTrue(failed.RequiresLeaveDecision);
                    // 2、使用明确的新路径恢复，不修改冲突目标；成功后释放旧会话。
                    Assert.AreEqual(ProjectTransitionResult.Completed,
                        manager.CloseProject(ProjectLeaveDecision.Save, recovery));
                    Assert.IsFalse(manager.GetStatus().HasProject);
                    CollectionAssert.AreEqual(external, System.IO.File.ReadAllBytes(path));
                    Assert.AreEqual(ProjectTransitionResult.Completed, manager.OpenProject(recovery));
                    Assert.AreEqual(status.ProjectId.Value, manager.Current.Current.Info.Id);
                    Assert.AreEqual("恢复工程", manager.GetStatus().Name);
                    Assert.IsFalse(manager.GetStatus().IsDirty);
                    Assert.AreEqual(2, System.IO.Directory.GetFiles(directory).Length);
                }
            });
        }


        /// <summary>工程 Presenter 的无界面测试视图，模拟加载和捕获，不依赖 WinForms。</summary>
        private sealed class EditorTestView : FireflyLite.Application.ProjectEditor.IProjectEditorView
        {
            /// <summary>模拟未应用的属性或画布输入。</summary>
            public bool HasPendingEdits { get; set; }
            /// <summary>模拟编辑区域的正式修改。</summary>
            public bool HasEditorChanges { get; set; }
            /// <summary>最近加载的正式快照。</summary>
            public FireflyProject Loaded { get; private set; }
            /// <summary>加载次数。</summary>
            public int LoadCount { get; private set; }
            /// <summary>捕获次数。</summary>
            public int CaptureCount { get; private set; }
            /// <summary>可选的加载异常。</summary>
            public Exception LoadFailure { get; set; }
            /// <summary>模拟视图将当前编辑数据写入活动草稿。</summary>
            public Action<ProjectEditDraft> Capture { get; set; }

            /// <summary>记录装载快照，按需模拟异常。</summary>
            /// <param name="project">正式工程快照。</param>
            public void LoadProject(FireflyProject project)
            {
                LoadCount++;
                if (LoadFailure != null) throw LoadFailure;
                Loaded = project;
            }

            /// <summary>模拟捕获工程数据。</summary>
            /// <param name="draft">活动工程草稿。</param>
            public void CaptureDraft(ProjectEditDraft draft)
            {
                CaptureCount++;
                Capture?.Invoke(draft);
            }
        }

        /// <summary>Presenter 加载正式快照，无改动应用不污染保存基线。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_UnchangedEditKeepsSavedBaseline()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "presenter.firefly");
                using (var session = ProjectSession.CreateNew("示例"))
                {
                    session.SaveAs(path);
                    var original = session.Current;
                    var view = new EditorTestView();
                    using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, view))
                    {
                        // 构造不改变会话；显式开启编辑才建立草稿和加载视图。
                        Assert.IsFalse(session.HasActiveDraft);
                        presenter.BeginEdit();
                        Assert.AreSame(original, view.Loaded);
                        Assert.AreEqual(1, view.LoadCount);
                        Assert.IsFalse(presenter.HasUnappliedWork);
                        Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.Applied,
                            presenter.Apply(out var validation));
                        Assert.IsFalse(validation.HasErrors);
                        Assert.AreEqual(0, view.CaptureCount);
                        Assert.AreSame(original, session.Current);
                        Assert.AreSame(original, session.SavedBaseline);
                        Assert.IsFalse(session.IsDirty);
                        Assert.IsFalse(session.HasActiveDraft);
                    }
                    Assert.AreSame(original, session.Current);
                }
            });
        }

        /// <summary>显示偏好单独修改、恢复及保存，不改变对象和资源模块。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_WorkspaceOptionsRoundTrip()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "workspace.firefly");
                using (var session = ProjectSession.CreateNew("示例"))
                {
                    session.SaveAs(path);
                    var original = session.Current;
                    var view = new EditorTestView();
                    using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, view))
                    {
                        presenter.BeginEdit();
                        presenter.UpdateWorkspaceDisplayOptions(false, true);
                        Assert.IsTrue(presenter.HasUnappliedWork);
                        Assert.AreSame(original, session.Current);
                        presenter.UpdateWorkspaceDisplayOptions(true, true);
                        Assert.IsFalse(presenter.HasUnappliedWork);
                        presenter.UpdateWorkspaceDisplayOptions(false, false);
                        Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.Applied,
                            presenter.Save(null, out var validation));
                        Assert.IsFalse(validation.HasErrors);
                        Assert.AreSame(original.Objects, session.Current.Objects);
                        Assert.AreSame(original.Resources, session.Current.Resources);
                        Assert.IsFalse(session.IsDirty);
                    }
                    using (var reopened = ProjectSession.OpenSaved(path))
                    {
                        Assert.IsFalse(reopened.Current.Workspace.ShowGrid);
                        Assert.IsFalse(reopened.Current.Workspace.ShowAxes);
                    }
                }
            });
        }

        /// <summary>基础信息修改、恢复及保存重开保持工程 ID 和其他模块。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_ProjectInfoRoundTrip()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "info.firefly");
                using (var session = ProjectSession.CreateNew("原工程"))
                {
                    session.SaveAs(path);
                    var original = session.Current;
                    var view = new EditorTestView();
                    using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, view))
                    {
                        presenter.BeginEdit();
                        presenter.UpdateProjectInfo("新名称", "说明");
                        Assert.IsTrue(presenter.HasUnappliedWork);
                        Assert.AreSame(original, session.Current);
                        Assert.ThrowsException<ArgumentException>(() => presenter.UpdateProjectInfo(" ", ""));
                        presenter.UpdateProjectInfo(" 原工程 ", "");
                        Assert.IsFalse(presenter.HasUnappliedWork);
                        presenter.UpdateProjectInfo(" 新名称 ", "说明");
                        Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.Applied,
                            presenter.Save(null, out var validation));
                        Assert.IsFalse(validation.HasErrors);
                        Assert.AreEqual(original.Info.Id, session.Current.Info.Id);
                        Assert.AreSame(original.Objects, session.Current.Objects);
                        Assert.AreSame(original.Resources, session.Current.Resources);
                        Assert.AreSame(original.Workspace, session.Current.Workspace);
                    }
                    using (var reopened = ProjectSession.OpenSaved(path))
                    {
                        Assert.AreEqual(original.Info.Id, reopened.Current.Info.Id);
                        Assert.AreEqual("新名称", reopened.Current.Info.Name);
                        Assert.AreEqual("说明", reopened.Current.Info.Description);
                    }
                }
            });
        }

        /// <summary>工件描述保存及恢复不影响其他文档模块；未知尺寸保持空值。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_WorkpieceDescriptionRoundTrip()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "workpiece.firefly");
                using (var session = ProjectSession.CreateNew("示例"))
                {
                    session.SaveAs(path);
                    var original = session.Current;
                    using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, new EditorTestView()))
                    {
                        presenter.BeginEdit();
                        presenter.UpdateWorkpieceDescription(new WorkpieceInfo(" 样品 ", "资料", "蓝色", 12.5));
                        Assert.IsTrue(presenter.HasUnappliedWork);
                        Assert.AreSame(original, session.Current);
                        presenter.UpdateWorkpieceDescription(new WorkpieceInfo());
                        Assert.IsFalse(presenter.HasUnappliedWork);
                        presenter.UpdateWorkpieceDescription(new WorkpieceInfo("样品", "资料", "蓝色", 12.5));
                        Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.Applied,
                            presenter.Save(null, out var validation));
                        Assert.IsFalse(validation.HasErrors);
                        Assert.AreSame(original.Objects, session.Current.Objects);
                        Assert.AreSame(original.Resources, session.Current.Resources);
                        Assert.AreSame(original.Info, session.Current.Info);
                    }
                    using (var reopened = ProjectSession.OpenSaved(path))
                    {
                        Assert.AreEqual("样品", reopened.Current.Workpiece.Name);
                        Assert.AreEqual("资料", reopened.Current.Workpiece.Material);
                        Assert.AreEqual("蓝色", reopened.Current.Workpiece.Color);
                        Assert.AreEqual(12.5, reopened.Current.Workpiece.LengthMm.Value);
                        Assert.IsNull(reopened.Current.Workpiece.WidthMm);
                    }
                }
            });
        }

        /// <summary>无效描述更新不改变已有草稿；修改描述不替换已登记参考资料。</summary>
        [TestMethod]
        public void WorkpieceDescriptionPreservesExistingReferenceAndInvalidDraft()
        {
            using (var session = ProjectSession.CreateNew("示例"))
            {
                var draft = session.BeginDraft();
                var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "reference.stl");
                // 仅检验引用身份，不注册或读入参考文件。
                draft.Workpiece = new WorkpieceInfo(referenceModel: reference);
                draft.SetWorkpieceDescription("样品", "", "", 12.5, null, null);
                var valid = draft.Workpiece;
                Assert.AreSame(reference, valid.ReferenceModel);
                Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                    draft.SetWorkpieceDescription("错误", "", "", 0, null, null));
                Assert.AreSame(valid, draft.Workpiece);
                Assert.IsTrue(session.DiscardDraft(draft));
                Assert.IsNull(session.Current.Workpiece.ReferenceModel);
            }
        }

        /// <summary>保存后建立下一份独占草稿，不重新装载编辑视图。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_SaveThenContinueWithoutReload()
        {
            WithSaveTestDirectory(directory =>
            {
                var path = System.IO.Path.Combine(directory, "continuation.firefly");
                using (var session = ProjectSession.CreateNew("初始"))
                {
                    session.SaveAs(path);
                    var view = new EditorTestView();
                    using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, view))
                    {
                        presenter.BeginEdit();
                        presenter.UpdateProjectInfo("第一次保存", "");
                        Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.Applied,
                            presenter.Save(null, out var validation));
                        presenter.BeginContinuation();
                        Assert.AreEqual(1, view.LoadCount);
                        Assert.IsTrue(session.HasActiveDraft);
                        Assert.IsFalse(presenter.HasUnappliedWork);
                        presenter.UpdateProjectInfo("第二次编辑", "");
                        Assert.IsTrue(presenter.HasUnappliedWork);
                        Assert.IsTrue(presenter.Discard());
                        Assert.AreEqual("第一次保存", session.Current.Info.Name);
                    }
                }
                using (var reopened = ProjectSession.OpenSaved(path))
                    Assert.AreEqual("第一次保存", reopened.Current.Info.Name);
            });
        }

        /// <summary>未应用视图输入阻止捕获，错误草稿可修正后应用。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_PendingAndInvalidDraftRemainEditable()
        {
            using (var session = ProjectSession.CreateNew("原工程"))
            {
                var original = session.Current;
                var view = new EditorTestView { HasPendingEdits = true, HasEditorChanges = true };
                using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, view))
                {
                    presenter.BeginEdit();
                    // 1、待应用输入存在时不读取或发布工程草稿。
                    Assert.IsTrue(presenter.HasUnappliedWork);
                    Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.PendingEdits,
                        presenter.Apply(out var pending));
                    Assert.IsNull(pending);
                    Assert.AreEqual(0, view.CaptureCount);
                    // 2、无效候选保持旧正式快照和活动草稿。
                    view.HasPendingEdits = false;
                    view.Capture = draft => draft.Workspace = null;
                    Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.ValidationRejected,
                        presenter.Apply(out var invalid));
                    Assert.IsTrue(invalid.HasErrors);
                    Assert.AreSame(original, session.Current);
                    Assert.IsTrue(presenter.IsEditing);
                    // 3、修正后发布正式快照，不自行写入磁盘。
                    var text = new TextObject();
                    view.Capture = draft =>
                    {
                        draft.Workspace = original.Workspace;
                        draft.Info = new ProjectInfo(original.Info.Id, "修改名称");
                        draft.Objects = new ProjectObjectDocument(new[] { text });
                    };
                    Assert.AreEqual(FireflyLite.Application.ProjectEditor.ProjectEditorApplyResult.Applied,
                        presenter.Apply(out var valid));
                    Assert.IsFalse(valid.HasErrors);
                    Assert.AreEqual("修改名称", session.Current.Info.Name);
                    Assert.AreEqual(text.Id, session.Current.Objects.GetSnapshot().Single().Id);
                    Assert.IsNull(session.FilePath);
                    Assert.IsFalse(presenter.IsEditing);
                }
            }
        }

        /// <summary>加载失败释放本次草稿，第二个 Presenter 不得抢占已有编辑。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_LoadFailureAndExclusiveOwnership()
        {
            using (var session = ProjectSession.CreateNew("原工程"))
            {
                var firstView = new EditorTestView { LoadFailure = new InvalidOperationException("模拟加载失败") };
                var secondView = new EditorTestView();
                using (var first = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, firstView))
                using (var second = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(session, secondView))
                {
                    // 1、加载异常保持原实例，且不遗留活动草稿。
                    var ex = Assert.ThrowsException<InvalidOperationException>(() => first.BeginEdit());
                    Assert.AreSame(firstView.LoadFailure, ex);
                    Assert.IsFalse(session.HasActiveDraft);
                    firstView.LoadFailure = null;
                    first.BeginEdit();
                    Assert.ThrowsException<InvalidOperationException>(() => second.BeginEdit());
                    Assert.AreEqual(0, secondView.LoadCount);
                    Assert.IsFalse(second.Discard());
                    // 2、未取得草稿的 Presenter 释放时不干扰当前编辑。
                    second.Dispose();
                    Assert.IsTrue(first.IsEditing);
                    Assert.IsTrue(session.HasActiveDraft);
                    Assert.IsTrue(first.Discard());
                    Assert.IsFalse(session.HasActiveDraft);
                    Assert.AreEqual("原工程", session.Current.Info.Name);
                }
            }
        }

        /// <summary>宿主切换并释放旧会话后，旧 Presenter 不得影响新工程。</summary>
        [TestMethod]
        public void ProjectEditorPresenter_OldPresenterDisposalDoesNotAffectNewSession()
        {
            using (var manager = new ProjectSessionManager())
            {
                manager.NewProject("旧工程");
                var old = manager.Current;
                var view = new EditorTestView { HasEditorChanges = true };
                using (var presenter = new FireflyLite.Application.ProjectEditor.ProjectEditorPresenter(old, view))
                {
                    presenter.BeginEdit();
                    // 管理器显式放弃并切换后，旧草稿已关闭。
                    Assert.AreEqual(ProjectTransitionResult.Completed,
                        manager.NewProject("新工程", ProjectLeaveDecision.Discard));
                    Assert.IsFalse(presenter.IsEditing);
                    var current = manager.Current;
                    var draft = current.BeginDraft();
                    presenter.Dispose();
                    Assert.IsTrue(current.HasActiveDraft);
                    Assert.IsFalse(draft.IsClosed);
                    Assert.AreEqual("新工程", current.Current.Info.Name);
                    Assert.IsTrue(current.DiscardDraft(draft));
                }
            }
        }

        /// <summary>正式对象加载不产生撤销记录，实际编辑后仅撤销本次操作。</summary>
        [TestMethod]
        public void ProjectEditor_LoadedCollectionDoesNotUndoFormalObjects()
        {
            var text = new TextObject();
            var rectangle = new RectangleObject();
            var document = new ProjectObjectDocument(new IGeometryObject[] { text, rectangle });
            var collection = new ObjectCollection(document.GetSnapshot());
            // 1、原稿身份、顺序和独立版本均保留，但加载不是可撤销命令。
            CollectionAssert.AreEqual(new[] { text.Id, rectangle.Id }, collection.GetSnapshot().Select(x => x.Id).ToArray());
            Assert.IsFalse(collection.CanUndo);
            Assert.IsFalse(collection.CanRedo);
            Assert.IsNull(collection.LastChange);
            Assert.IsFalse(collection.TryUndo());
            Assert.IsTrue(collection.TryGetVersion(text.Id, out var version));
            Assert.IsTrue(collection.IsCurrent(version));
            // 2、真正删除后可撤销，不会继续删除已经加载的其他正式对象。
            Assert.IsTrue(collection.Remove(text.Id));
            Assert.IsTrue(collection.TryUndo());
            Assert.AreEqual(2, collection.Count);
            Assert.IsFalse(collection.TryUndo());
            Assert.AreEqual(2, document.Count);
        }

        /// <summary>工程图片直接读取会话，临时导入仅在正式对象引用后纳入清单。</summary>
        [TestMethod]
        public void ProjectEditor_SessionImageBridgePreservesFormalAndPendingResources()
        {
            using (var session = ProjectSession.CreateNew("普通工程"))
            using (var pending = new FireflyLite.Application.UI.Controls.ImageAssetStore())
            {
                var a = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
                var b = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "b.png", ImageAssetFormat.Png);
                var c = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "c.png", ImageAssetFormat.Png);
                var reference = new ProjectReferenceModel(Guid.NewGuid(), Guid.NewGuid(), "reference.stl");
                session.RegisterResource(new ProjectResourceDescriptor(a), new byte[] { 1 });
                session.RegisterResource(new ProjectResourceDescriptor(reference), new byte[] { 2 });
                pending.Register(b, new byte[] { 3 });
                pending.Register(c, new byte[] { 4 });
                var bridge = new FireflyLite.Application.ProjectEditor.ProjectImageAssetAdapter(session, pending);
                // 1、正式及临时原稿均可预览，不复制正式图片到临时仓库。
                Assert.AreEqual(FireflyLite.Application.UI.Controls.ImagePreviewStatus.Ready, bridge.TryOpen(a, out var formal));
                using (formal) Assert.AreEqual(1, formal.ReadByte());
                Assert.AreEqual(FireflyLite.Application.UI.Controls.ImagePreviewStatus.Ready, bridge.TryOpen(b, out var local));
                using (local) Assert.AreEqual(3, local.ReadByte());
                Assert.AreEqual(2L, pending.TotalBytes);
                var baseline = new ProjectResourceManifest(new[] { a }, new[] { reference });
                var image = new ImageObject();
                image.ReplaceAsset(b);
                var objects = new ProjectObjectDocument(new[] { image });
                // 2、保留正式清单原有图片和参考资料，仅追加被引用的临时版本。
                var manifest = bridge.CaptureManifest(baseline, objects);
                Assert.IsTrue(manifest.Contains(a));
                Assert.IsTrue(manifest.Contains(b));
                Assert.IsFalse(manifest.Contains(c));
                Assert.IsTrue(manifest.ContainsReferenceModel(reference));
                Assert.AreEqual(3, session.ResourceCount);
                Assert.AreEqual(0L, session.Current.Resources.TotalResourceCount);
                // 3、重复采集不会覆盖已登记版本，原正式快照仍未改变。
                Assert.AreEqual(3L, bridge.CaptureManifest(baseline, objects).TotalResourceCount);
                Assert.AreEqual(3, session.ResourceCount);
            }
        }

        /// <summary>正式资源元数据不符时禁止从临时仓库降级读取。</summary>
        [TestMethod]
        public void ProjectEditor_SessionImageBridgeRejectsMetadataConflict()
        {
            using (var session = ProjectSession.CreateNew("普通工程"))
            using (var pending = new FireflyLite.Application.UI.Controls.ImageAssetStore())
            {
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "a.png", ImageAssetFormat.Png);
                var conflicting = new ImageAssetReference(asset.ResourceId, asset.ContentVersion, "other.png", asset.Format);
                session.RegisterResource(new ProjectResourceDescriptor(asset), new byte[] { 1 });
                pending.Register(conflicting, new byte[] { 9 });
                var bridge = new FireflyLite.Application.ProjectEditor.ProjectImageAssetAdapter(session, pending);
                // 即使旧仓库能按 ID 读取，也不能掩盖正式仓库的准确元数据冲突。
                Assert.AreEqual(FireflyLite.Application.UI.Controls.ImagePreviewStatus.FormatMismatch,
                    bridge.TryOpen(conflicting, out var stream));
                Assert.IsNull(stream);
                var image = new ImageObject();
                image.ReplaceAsset(conflicting);
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    bridge.CaptureManifest(new ProjectResourceManifest(new[] { asset }),
                        new ProjectObjectDocument(new[] { image })));
                Assert.AreEqual(1, session.ResourceCount);
                Assert.AreEqual(0L, session.Current.Resources.TotalResourceCount);
            }
        }

        /// <summary>检查磁盘候选的准确资源内容；只使用人工不透明测试字节。</summary>
        /// <param name="candidate">已经验证的独立文档候选。</param>
        /// <param name="descriptor">准确资源描述。</param>
        /// <param name="expected">预期原始测试字节。</param>
        private static void AssertCandidateBytes(ProjectPackageDocumentCandidate candidate,
            ProjectResourceDescriptor descriptor, byte[] expected)
        {
            Assert.AreEqual(ProjectResourceStoreStatus.Ready, candidate.TryOpen(descriptor, out var stream));
            using (stream)
            using (var buffer = new System.IO.MemoryStream())
            {
                Assert.IsFalse(stream.CanWrite);
                stream.CopyTo(buffer);
                CollectionAssert.AreEqual(expected, buffer.ToArray());
            }
        }

    }
}
