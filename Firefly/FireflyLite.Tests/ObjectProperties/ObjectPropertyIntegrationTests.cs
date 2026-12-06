using System;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>统一属性栏宿主契约回归测试，不启动设备或真实窗体消息循环。</summary>
    [TestClass]
    public sealed class ObjectPropertyIntegrationTests
    {
        #region 测试方法

        /// <summary>十一类默认对象装入后不误报草稿。</summary>
        [TestMethod]
        public void Bind_AllDefaultsAreClean()
        {
            var items = new ObjectCollection();
            foreach (var type in ObjectFactory.SupportedTypes) items.Add(ObjectFactory.Create(type));
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                foreach (var item in items.GetSnapshot())
                {
                    Assert.IsTrue(binder.TryBind(item.Id));
                    Assert.AreEqual(ObjectPropertySections.None, binder.PendingSections, item.Name);
                }
            }
        }

        /// <summary>未应用名称阻止切换；同一对象重复选择保留草稿。</summary>
        [TestMethod]
        public void Selection_ProtectsBasicDraft()
        {
            var items = new ObjectCollection();
            var a = new TextObject();
            var b = new RectangleObject();
            items.Add(a);
            items.Add(b);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                panel.ObjectName = "草稿";
                Assert.AreEqual(ObjectPropertySections.Basic, binder.PendingSections);
                Assert.IsTrue(binder.TryBind(a.Id));
                Assert.AreEqual("草稿", panel.ObjectName);
                Assert.IsFalse(binder.TryBind(b.Id));
                Assert.AreEqual(a.Id, binder.ObjectId.Value);
                Assert.AreEqual("草稿", panel.ObjectName);
                Assert.AreEqual(binder.LastError, Field<Label>(panel, "_offlineStatus").Text);
                Assert.IsTrue(binder.TryBind(b.Id, true));
                Assert.AreEqual(b.Id, binder.ObjectId.Value);
                Assert.IsFalse(binder.HasPendingEdits);
                Assert.IsNull(binder.LastError);
                Assert.AreEqual(2L, items.Revision);
            }
        }

        /// <summary>非法专属输入亦受保护；取消后可切换。</summary>
        [TestMethod]
        public void Selection_ProtectsInvalidSpecificDraft()
        {
            var items = new ObjectCollection();
            var a = new TextObject();
            items.Add(a);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                Field<TextBox>(panel.TextPanel, "_height").Text = "非法";
                Assert.AreEqual(ObjectPropertySections.Specific, binder.PendingSections);
                Assert.IsFalse(binder.TryBind(null));
                Assert.AreEqual("非法", Field<TextBox>(panel.TextPanel, "_height").Text);
                Invoke(binder, "OnSpecificCancel");
                Assert.IsFalse(binder.HasPendingEdits);
                Assert.IsTrue(binder.TryBind(null));
                Assert.IsNull(binder.ObjectId);
            }
        }

        /// <summary>公共位置及专属草稿分别记录；正常提交不清除另一页。</summary>
        [TestMethod]
        public void Pending_IndependentSections()
        {
            var items = new ObjectCollection();
            var a = new TextObject();
            items.Add(a);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(a.Id);
                Field<TextBox>(panel.TextPanel, "_content").Text = "内容草稿";
                var x = Field<object>(panel.PositionPanel, "_x");
                x.GetType().GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(x, new object[] { 12m, true });
                Assert.AreEqual(ObjectPropertySections.PositionAndSize | ObjectPropertySections.Specific, binder.PendingSections);
                Invoke(binder, "OnPositionApply");
                Assert.AreEqual(ObjectPropertySections.Specific, binder.PendingSections);
                Invoke(binder, "OnTextApply");
                Assert.IsFalse(binder.HasPendingEdits);
            }
        }

        /// <summary>正式通知包含前后对象凭据、集合记录及属性分组，无变化不发布。</summary>
        [TestMethod]
        public void Commit_PublishesTypedNoticeOnce()
        {
            var items = new ObjectCollection();
            var item = new TextObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                ObjectPropertyCommittedEventArgs notice = null;
                int count = 0, oldCount = 0;
                binder.ObjectEditCommitted += (sender, args) => { notice = args; count++; };
                binder.ObjectChanged += (sender, args) => oldCount++;
                Invoke(binder, "OnBasicApply");
                Assert.AreEqual(0, count);
                panel.ObjectName = "新名称";
                Invoke(binder, "OnBasicApply");
                Assert.AreEqual(1, count);
                Assert.AreEqual(1, oldCount);
                Assert.AreEqual(item.Id, notice.After.ObjectId);
                Assert.AreEqual(1L, notice.Before.Version);
                Assert.AreEqual(2L, notice.After.Version);
                Assert.AreEqual(ObjectPropertySections.Basic, notice.Section);
                Assert.AreSame(items.LastChange, notice.Change);
                Assert.IsFalse(binder.HasPendingEdits);
            }
        }

        /// <summary>同版本多次资源请求只接受最新一次，消费后不可重复使用。</summary>
        [TestMethod]
        public void Resource_LatestRequestOnly()
        {
            var items = new ObjectCollection();
            var item = new ImageObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                ImageAssetRequestEventArgs current = null;
                binder.ImageAssetRequested += (sender, args) => current = args;
                Invoke(binder, "OnImageAssetRequested");
                var first = current;
                Invoke(binder, "OnImageAssetRequested");
                Assert.AreSame(first.Version, current.Version);
                Assert.IsFalse(binder.TryStageImageAsset(first, Asset()));
                Assert.IsTrue(binder.TryStageImageAsset(current, Asset()));
                Assert.IsTrue(binder.HasPendingEdits);
                Assert.IsFalse(binder.TryStageImageAsset(current, Asset()));
                Invoke(binder, "OnSpecificCancel");
                Assert.IsFalse(binder.HasPendingEdits);
                Assert.AreEqual(1L, items.Revision);
            }
        }

        /// <summary>取消及重新选择使未消费请求失效，即使模型版本不变。</summary>
        [TestMethod]
        public void Resource_CancelAndRebindInvalidate()
        {
            var items = new ObjectCollection();
            var item = new ImageObject();
            items.Add(item);
            using (var panel = new ObjectPropertiesPanel())
            using (var binder = new ObjectPropertyBinder(panel, items))
            {
                binder.Bind(item.Id);
                ImageAssetRequestEventArgs current = null;
                binder.ImageAssetRequested += (sender, args) => current = args;
                Invoke(binder, "OnImageAssetRequested");
                Invoke(binder, "OnSpecificCancel");
                Assert.IsFalse(binder.TryStageImageAsset(current, Asset()));
                Invoke(binder, "OnImageAssetRequested");
                binder.Bind(item.Id);
                Assert.IsFalse(binder.TryStageImageAsset(current, Asset()));
                Assert.AreEqual(1L, items.Revision);
            }
        }

        /// <summary>面板同一时刻只能有一个绑定器，释放后可重新绑定。</summary>
        [TestMethod]
        public void Lifetime_ExclusiveBinding()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                var items = new ObjectCollection();
                using (var first = new ObjectPropertyBinder(panel, items))
                {
                    Assert.ThrowsException<InvalidOperationException>(() => new ObjectPropertyBinder(panel, items));
                    Assert.ThrowsException<InvalidOperationException>(() => new PointPropertiesBinder(panel));
                }
                using (var old = new PointPropertiesBinder(panel))
                    Assert.ThrowsException<InvalidOperationException>(() => new ObjectPropertyBinder(panel, items));
                using (var next = new ObjectPropertyBinder(panel, items))
                    Assert.IsTrue(next.TryBind(null));
            }
        }

        /// <summary>面板先销毁时自动解绑，重复释放不再访问已销毁界面。</summary>
        [TestMethod]
        public void Lifetime_PanelFirstDisposal()
        {
            var panel = new ObjectPropertiesPanel();
            var binder = new ObjectPropertyBinder(panel, new ObjectCollection());
            panel.Dispose();
            binder.Dispose();
            Assert.ThrowsException<ObjectDisposedException>(() => binder.TryBind(null));
            Assert.IsFalse(binder.HasPendingEdits);
        }

        #endregion

        #region 私有方法

        /// <summary>仅建立模拟资源引用，不创建真实文件。</summary>
        private static ImageAssetReference Asset() =>
            new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "sample.png", ImageAssetFormat.Png);

        /// <summary>读取已有设计器字段以验证输入保留。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>直接调用提交事件处理器。</summary>
        private static void Invoke(ObjectPropertyBinder binder, string name) =>
            binder.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(binder, new object[] { null, EventArgs.Empty });

        #endregion
    }
}
