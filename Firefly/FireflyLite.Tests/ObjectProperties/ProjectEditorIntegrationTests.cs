using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.ProjectEditor;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线工程窗口的组件整合及草稿保护契约测试。</summary>
    [TestClass]
    public sealed class ProjectEditorIntegrationTests
    {
        #region 测试方法

        /// <summary>三个独立控件位于同一三栏布局，初始集合为空。</summary>
        [TestMethod]
        public void Editor_InitialLayoutAndSession()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                var layout = Field<TableLayoutPanel>(form, "editorLayout");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                Assert.AreEqual(3, layout.ColumnCount);
                Assert.AreEqual(0, layout.GetColumn(list));
                Assert.AreEqual(1, layout.GetColumn(canvas));
                Assert.AreEqual(2, layout.GetColumn(panel));
                Assert.AreEqual(0, list.ObjectCount);
                Assert.AreEqual(0L, canvas.SceneRevision.Value);
                Assert.IsFalse(form.HasUnsavedWork);
            }
        }

        /// <summary>对象添加及属性应用同步三个区域，正式修改保留未保存状态。</summary>
        [TestMethod]
        public void Editor_AddAndApplyUpdatesViews()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                var c = Field<ObjectListCoordinator>(form, "_objects");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                Assert.AreEqual(c.SelectedId, canvas.SelectedId);
                Assert.AreEqual(c.SelectedId, list.SelectedId);
                panel.ObjectName = "新对象名称";
                Invoke(c.Properties, "OnBasicApply", null, EventArgs.Empty);
                Assert.AreEqual("新对象名称", list.GetRows()[0].Name);
                Assert.AreEqual(2L, canvas.SceneRevision.Value);
                Assert.IsTrue(form.HasUnsavedWork);
            }
        }

        [TestMethod]
        public void Editor_AbandonedImportReleasedAndCommittedVersionRetained()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var c=Field<ObjectListCoordinator>(form,"_objects");
                var store=Field<ImageAssetStore>(form,"_imageAssets");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Image));
                var collection=Field<ObjectCollection>(form,"_collection");

                // 直接模拟已导入资源和一次性宿主请求，不打开系统对话框。
                Func<ImageAssetReference> stage=()=>
                {
                    var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"a.png",ImageAssetFormat.Png);
                    Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,new byte[]{1,2,3}));
                    var request=new ImageAssetRequestEventArgs(
                        Field<ObjectEditSession>(c.Properties,"_session").BaseVersion);
                    c.Properties.GetType().GetField("_pendingAssetRequest",BindingFlags.Instance|BindingFlags.NonPublic)
                        .SetValue(c.Properties,request);
                    var method=form.GetType().GetMethod("StageImportedImage",BindingFlags.Instance|BindingFlags.NonPublic);
                    Assert.IsTrue((bool)method.Invoke(form,new object[]{request,asset}));
                    return asset;
                };
                var abandoned=stage();
                Invoke(c.Properties,"OnSpecificCancel",null,EventArgs.Empty);
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound,store.TryOpen(abandoned,out var missing));
                Assert.IsNull(missing);
                Assert.AreEqual(0L,store.TotalBytes);

                var committed=stage();
                Invoke(c.Properties,"OnImageApply",null,EventArgs.Empty);
                Assert.AreEqual(committed.ResourceId,((ImageObject)collection.GetSnapshot()[0]).Asset.ResourceId);
                var replacement=stage();
                Invoke(c.Properties,"OnSpecificCancel",null,EventArgs.Empty);
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound,store.TryOpen(replacement,out missing));
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(committed,out var stream));
                stream.Dispose();
                Assert.AreEqual(3L,store.TotalBytes);
            }
        }

        /// <summary>显式放弃属性输入需要确认，取消确认时保留草稿。</summary>
        [TestMethod]
        public void Editor_DiscardRequiresConfirmation()
        {
            bool allow = false;
            int calls = 0;
            using (var form = new ProjectEditorForm(message => { calls++; return allow; }))
            {
                var c = Field<ObjectListCoordinator>(form, "_objects");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                string original = panel.ObjectName;
                panel.ObjectName = "未应用";
                Invoke(form, "OnDiscardDraft", null, EventArgs.Empty);
                Assert.AreEqual(1, calls);
                Assert.AreEqual("未应用", panel.ObjectName);
                Assert.IsTrue(c.Properties.HasPendingEdits);
                allow = true;
                Invoke(form, "OnDiscardDraft", null, EventArgs.Empty);
                Assert.AreEqual(2, calls);
                Assert.AreEqual(original, panel.ObjectName);
                Assert.IsFalse(c.Properties.HasPendingEdits);
                Assert.IsTrue(form.HasUnsavedWork);
                Assert.AreEqual(1L, c.CaptureCanvasScene().Revision);
            }
        }

        /// <summary>工具栏删除通过实际宿主确认，拒绝时不修改集合。</summary>
        [TestMethod]
        public void Editor_DeleteConfirmation()
        {
            bool allow = false;
            using (var form = new ProjectEditorForm(message => allow))
            {
                var c = Field<ObjectListCoordinator>(form, "_objects");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                var args = new ObjectListActionEventArgs(ObjectListAction.Remove, c.SelectedId);
                Invoke(c, "OnActionRequested", list, args);
                Assert.AreEqual(1, list.ObjectCount);
                allow = true;
                Invoke(c, "OnActionRequested", list, args);
                Assert.AreEqual(0, list.ObjectCount);
                Assert.IsNull(c.SelectedId);
                Assert.IsNull(canvas.SelectedId);
                Assert.IsTrue(form.HasUnsavedWork);
            }
        }

        /// <summary>关闭空会话不询问；有修改时拒绝和接受确认分别生效。</summary>
        [TestMethod]
        public void Editor_CloseGuard()
        {
            bool allow = false;
            int calls = 0;
            using (var form = new ProjectEditorForm(message => { calls++; return allow; }))
            {
                var empty = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", empty);
                Assert.IsFalse(empty.Cancel);
                Assert.AreEqual(0, calls);
                var c = Field<ObjectListCoordinator>(form, "_objects");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                var denied = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", denied);
                Assert.IsTrue(denied.Cancel);
                Assert.AreEqual(1, calls);
                Assert.IsTrue(form.HasUnsavedWork);
                allow = true;
                var accepted = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", accepted);
                Assert.IsFalse(accepted.Cancel);
                Assert.AreEqual(2, calls);
            }
        }

        /// <summary>关闭保护也包含尚未应用的输入与保守视觉草稿标记。</summary>
        [TestMethod]
        public void Editor_ConservativeUnsavedState()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                // 标记仅模拟现有视觉示例窗口曾打开，不启动子窗或真实流程。
                form.GetType().GetField("_visionOpened", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(form, true);
                Assert.IsTrue(form.HasUnsavedWork);
                var e = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", e);
                Assert.IsTrue(e.Cancel);
            }
        }

        /// <summary>释放窗口先解绑协调器，重复释放不再接受编辑。</summary>
        [TestMethod]
        public void Editor_DisposeReleasesCoordinator()
        {
            var form = new ProjectEditorForm(message => true);
            var c = Field<ObjectListCoordinator>(form, "_objects");
            form.Dispose();
            form.Dispose();
            Assert.ThrowsException<ObjectDisposedException>(() => c.TrySelect(null));
        }

        #endregion

        #region 私有方法

        /// <summary>读取设计器及协调器字段，避免扩大宿主公开可写接口。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>模拟窗体和控件事件；不替代真实消息循环测试。</summary>
        private static void Invoke(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args);

        #endregion
    }
}
