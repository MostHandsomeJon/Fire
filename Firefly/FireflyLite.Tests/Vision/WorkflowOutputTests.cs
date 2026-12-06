using System;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Vision
{
    /// <summary>命名输出编辑的离线回归测试。</summary>
    [TestClass]
    public sealed class WorkflowOutputTests
    {
        #region 测试方法

        /// <summary>输出显式绑定指定节点，重复设置不产生变化。</summary>
        [TestMethod]
        public void SetOutput_IsExplicitAndIdempotent()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            var editor = CreateSession(out workflow, out node);
            Assert.IsTrue(editor.SetOutput(workflow, "report", node.Id, "value"));
            Assert.IsFalse(editor.SetOutput(workflow, "report", node.Id, "value"));
            Assert.AreEqual(node.Id, workflow.Outputs["report"].NodeId);
        }

        /// <summary>非法替换时恢复原引用。</summary>
        [TestMethod]
        public void SetOutput_InvalidReplacement_RollsBack()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            var editor = CreateSession(out workflow, out node);
            editor.SetOutput(workflow, "report", node.Id, "value");
            var original = workflow.Outputs["report"];
            Assert.ThrowsException<InvalidOperationException>(() => editor.SetOutput(workflow, "report", node.Id, "missing"));
            Assert.AreSame(original, workflow.Outputs["report"]);
        }

        /// <summary>删除命名引用不删除节点。</summary>
        [TestMethod]
        public void RemoveOutput_LeavesNode()
        {
            VisionWorkflow workflow;
            VisionOperatorNode node;
            var editor = CreateSession(out workflow, out node);
            editor.SetOutput(workflow, "report", node.Id, "value");
            Assert.IsTrue(editor.RemoveOutput(workflow, "report"));
            Assert.IsFalse(editor.RemoveOutput(workflow, "report"));
            Assert.AreEqual(1, workflow.Nodes.Count);
        }

        #endregion

        #region 私有方法

        /// <summary>创建独立的模拟节点及编辑服务。</summary>
        /// <param name="workflow">返回流程。</param>
        /// <param name="node">返回节点。</param>
        /// <returns>对应编辑服务。</returns>
        private static WorkflowEditor CreateSession(out VisionWorkflow workflow, out VisionOperatorNode node)
        {
            var registry = new OperatorRegistry();
            registry.Register(new OperatorDefinition("mock.output", "示例输出", "测试", null,
                new[] { new VisionPortDefinition("value", "数值", VisionDataType.Number) }));
            registry.Seal();
            var editor = new WorkflowEditor(registry);
            workflow = new VisionWorkflow();
            node = editor.AddNode(workflow, "mock.output", 0, 0);
            return editor;
        }

        #endregion
    }
}
