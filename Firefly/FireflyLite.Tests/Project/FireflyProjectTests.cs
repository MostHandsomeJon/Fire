using System;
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
    }
}
