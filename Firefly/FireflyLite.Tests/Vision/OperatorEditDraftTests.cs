using System;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Vision
{
    /// <summary>验证参数草稿、应用与冲突处理，全部使用离线纯数值参数。</summary>
    [TestClass]
    public sealed class OperatorEditDraftTests
    {
        #region 测试方法

        /// <summary>编辑和取消草稿不会修改原始参数字典。</summary>
        [TestMethod]
        public void EditAndRevert_KeepOriginal()
        {
            // 1、建立独立编辑会话。
            VisionWorkflow workflow;
            VisionOperatorNode node;
            ParameterApplyService service = CreateSession(out workflow, out node);
            OperatorEditDraft draft = service.CreateDraft(workflow, node.Id);

            // 2、修改草稿后验证工程仍保留原值。
            draft.SetValue("count", "8");
            Assert.IsTrue(draft.HasChanges);
            Assert.AreEqual("3", node.Parameters["count"]);

            // 3、取消只恢复草稿基线。
            draft.Revert();
            Assert.IsFalse(draft.HasChanges);
            Assert.AreEqual("3", draft.Values["count"]);
        }

        /// <summary>应用后更新基线，后续取消不会撤销已提交内容。</summary>
        [TestMethod]
        public void Apply_RefreshesBaseline()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            ParameterApplyService service = CreateSession(out workflow, out node);
            OperatorEditDraft draft = service.CreateDraft(workflow, node.Id);

            // 1、提交合法值，第二次应用没有变化。
            draft.SetValue("count", "8");
            Assert.IsTrue(service.Apply(workflow, draft));
            Assert.AreEqual("8", node.Parameters["count"]);
            Assert.IsFalse(service.Apply(workflow, draft));

            // 2、再次编辑并取消，保留上次成功应用的值。
            draft.SetValue("count", "9");
            draft.Revert();
            Assert.AreEqual("8", draft.Values["count"]);
            Assert.AreEqual("8", node.Parameters["count"]);
        }

        /// <summary>参数校验失败时不替换原字典，也不提交其他合法输入。</summary>
        [TestMethod]
        public void Apply_InvalidValue_LeavesOriginalDictionary()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            ParameterApplyService service = CreateSession(out workflow, out node);
            OperatorEditDraft draft = service.CreateDraft(workflow, node.Id);
            var original = node.Parameters;

            // 1、同时输入一个非法整数和一个合法布尔值。
            draft.SetValue("count", "100");
            draft.SetValue("enabled", "False");
            Assert.IsTrue(draft.Validate().Count > 0);

            // 2、整组提交失败，两个参数均保持原值。
            Assert.ThrowsException<InvalidOperationException>(() => service.Apply(workflow, draft));
            Assert.AreSame(original, node.Parameters);
            Assert.AreEqual("3", node.Parameters["count"]);
            Assert.AreEqual("True", node.Parameters["enabled"]);
        }

        /// <summary>恢复默认值仅作用于草稿，应用后才改变工程参数。</summary>
        [TestMethod]
        public void RestoreDefaults_RequiresApply()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            ParameterApplyService service = CreateSession(out workflow, out node);
            OperatorEditDraft draft = service.CreateDraft(workflow, node.Id);
            draft.SetValue("count", "8");
            service.Apply(workflow, draft);

            // 恢复默认不直接写工程。
            draft.RestoreDefaults();
            Assert.AreEqual("3", draft.Values["count"]);
            Assert.AreEqual("8", node.Parameters["count"]);
            Assert.IsTrue(service.Apply(workflow, draft));
            Assert.AreEqual("3", node.Parameters["count"]);
        }

        /// <summary>旧草稿不能覆盖另一编辑会话已经成功应用的参数。</summary>
        [TestMethod]
        public void Apply_RejectsStaleDraft()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            ParameterApplyService service = CreateSession(out workflow, out node);
            OperatorEditDraft first = service.CreateDraft(workflow, node.Id);
            OperatorEditDraft second = service.CreateDraft(workflow, node.Id);

            // 1、先应用第一份草稿。
            first.SetValue("count", "4");
            service.Apply(workflow, first);

            // 2、第二份草稿的基线过期，禁止覆盖。
            second.SetValue("count", "5");
            Assert.ThrowsException<InvalidOperationException>(() => service.Apply(workflow, second));
            Assert.AreEqual("4", node.Parameters["count"]);
        }

        /// <summary>节点已删除时拒绝提交；不会重新插入旧节点。</summary>
        [TestMethod]
        public void Apply_RejectsRemovedNode()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            ParameterApplyService service = CreateSession(out workflow, out node);
            OperatorEditDraft draft = service.CreateDraft(workflow, node.Id);
            workflow.Nodes.Clear();

            draft.SetValue("count", "4");
            Assert.ThrowsException<InvalidOperationException>(() => service.Apply(workflow, draft));
            Assert.AreEqual(0, workflow.Nodes.Count);
        }

        #endregion

        #region 私有方法

        /// <summary>创建独立的模拟参数定义与编辑会话。</summary>
        /// <param name="workflow">返回新流程。</param>
        /// <param name="node">返回模拟节点。</param>
        /// <returns>与新流程匹配的参数应用服务。</returns>
        private static ParameterApplyService CreateSession(out VisionWorkflow workflow, out VisionOperatorNode node)
        {
            // 1、提供整数和布尔元数据，不加载算法实现。
            OperatorRegistry registry = new OperatorRegistry();
            registry.Register(new OperatorDefinition("mock.parameters", "示例参数", "测试",
                null, null, new[]
                {
                    new VisionParameterDefinition("count", "数量", VisionParameterType.Integer, "3", "", 1, 10),
                    new VisionParameterDefinition("enabled", "选项", VisionParameterType.Boolean, "True")
                }));
            registry.Seal();

            // 2、每个测试使用自己的流程及节点。
            workflow = new VisionWorkflow();
            node = new WorkflowEditor(registry).AddNode(workflow, "mock.parameters", 0, 0);
            return new ParameterApplyService(registry);
        }

        #endregion
    }
}
