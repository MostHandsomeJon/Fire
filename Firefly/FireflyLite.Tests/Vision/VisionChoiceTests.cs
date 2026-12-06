using System;
using System.Collections.Generic;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Vision
{
    /// <summary>验证选择型参数契约及独立草稿，不依赖任何实际视觉接口。</summary>
    [TestClass]
    public sealed class VisionChoiceTests
    {
        #region 测试方法

        /// <summary>稳定值合法，显示名称及未知值不得作为工程配置。</summary>
        [TestMethod]
        public void Choice_ValidatesStableValue()
        {
            var parameter = CreateChoice();
            Assert.IsTrue(parameter.IsValid("basic"));
            Assert.IsTrue(parameter.IsValid("extended"));
            Assert.IsFalse(parameter.IsValid("基础"));
            Assert.IsFalse(parameter.IsValid("BASIC"));
            Assert.IsFalse(parameter.IsValid(null));
        }

        /// <summary>选项集合为独立副本，提供者后续修改原列表不影响定义。</summary>
        [TestMethod]
        public void Choice_CopiesOptions()
        {
            var options = new List<VisionParameterChoice> { new VisionParameterChoice("a", "A") };
            var parameter = new VisionParameterDefinition("mode", "模式", VisionParameterType.Choice, "a", choices: options);
            options.Clear();
            Assert.AreEqual(1, parameter.Choices.Count);
            Assert.IsTrue(parameter.IsValid("a"));
        }

        /// <summary>拒绝空列表、重复稳定值及非法默认值。</summary>
        [TestMethod]
        public void Choice_RejectsInvalidDefinition()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                new VisionParameterDefinition("mode", "模式", VisionParameterType.Choice, "a"));
            Assert.ThrowsException<ArgumentException>(() =>
                new VisionParameterDefinition("mode", "模式", VisionParameterType.Choice, "a",
                    choices: new[] { new VisionParameterChoice("a", "A"), new VisionParameterChoice("a", "B") }));
            Assert.ThrowsException<ArgumentException>(() =>
                new VisionParameterDefinition("mode", "模式", VisionParameterType.Choice, "missing",
                    choices: new[] { new VisionParameterChoice("a", "A") }));
        }

        /// <summary>合法选择通过统一草稿提交，非法选项不覆盖原值。</summary>
        [TestMethod]
        public void Choice_UsesParameterApplyService()
        {
            // 1、注册示例元数据并创建独立编辑草稿。
            var registry = new OperatorRegistry();
            registry.Register(new OperatorDefinition("mock.choice", "选择示例", "测试",
                null, null, new[] { CreateChoice() }));
            registry.Seal();
            var workflow = new VisionWorkflow();
            var node = new WorkflowEditor(registry).AddNode(workflow, "mock.choice", 0, 0);
            var service = new ParameterApplyService(registry);
            var draft = service.CreateDraft(workflow, node.Id);

            // 2、先提交稳定值，再验证未知值不会覆盖已应用结果。
            draft.SetValue("mode", "extended");
            Assert.IsTrue(service.Apply(workflow, draft));
            draft.SetValue("mode", "不存在");
            Assert.ThrowsException<InvalidOperationException>(() => service.Apply(workflow, draft));
            Assert.AreEqual("extended", node.Parameters["mode"]);
        }

        #endregion

        #region 私有方法

        /// <summary>创建包含两个固定选项的示例定义。</summary>
        /// <returns>选择型参数元数据。</returns>
        private static VisionParameterDefinition CreateChoice()
        {
            return new VisionParameterDefinition("mode", "模式", VisionParameterType.Choice, "basic",
                choices: new[] { new VisionParameterChoice("basic", "基础"), new VisionParameterChoice("extended", "扩展") });
        }

        #endregion
    }
}
