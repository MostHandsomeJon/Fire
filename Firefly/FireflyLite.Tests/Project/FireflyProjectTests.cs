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

    }
}
