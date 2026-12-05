using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Execution;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Vision
{
    /// <summary>不连接硬件、不调用算法库的视觉框架回归测试。</summary>
    [TestClass]
    public class VisionWorkflowTests
    {
        private static OperatorRegistry CreateRegistry()
        {
            var r = new OperatorRegistry();
            var number = new VisionPortDefinition("value", "数值", VisionDataType.Number);
            r.Register(new OperatorDefinition("mock.source", "模拟源", "测试", null, new[] { number },
                new[] { new VisionParameterDefinition("value", "数值", VisionParameterType.Number, "2", "", 0, 100) }));
            r.Register(new OperatorDefinition("mock.sum", "模拟组合", "测试", new[]
            {
                new VisionPortDefinition("a", "输入 A", VisionDataType.Number),
                new VisionPortDefinition("b", "输入 B", VisionDataType.Number)
            }, new[] { number }));
            r.Register(new OperatorDefinition("test.image", "图像定义", "2D", null,
                new[] { new VisionPortDefinition("image", "图像", VisionDataType.Image2D) }));
            r.Register(new OperatorDefinition("test.mesh", "网格定义", "3D",
                new[] { new VisionPortDefinition("cloud", "有序点云", VisionDataType.OrganizedPointCloud) },
                new[] { new VisionPortDefinition("mesh", "网格", VisionDataType.Mesh3D) }));
            r.Seal();
            return r;
        }

        /// <summary>复制节点后，修改参数不会影响原节点。</summary>
        [TestMethod]
        public void CopyNode_HasIndependentParameters()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0);
            var b = editor.CopyNode(w, a.Id, 10, 20);
            b.Parameters["value"] = "3";
            Assert.AreNotEqual(a.Id, b.Id);
            Assert.AreEqual("2", a.Parameters["value"]);
        }

        /// <summary>禁止循环，失败时回滚连线。</summary>
        [TestMethod]
        public void Connect_RejectsCycleAndRollsBack()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.source", 0, 1);
            editor.Connect(w, a.Id, b.Id);
            Assert.ThrowsException<InvalidOperationException>(() => editor.Connect(w, b.Id, a.Id));
            Assert.AreEqual(1, w.ExecutionConnections.Count);
        }

        /// <summary>类型不同的 2D、3D 端口不能直接连接。</summary>
        [TestMethod]
        public void Bind_RejectsIncompatibleTypes()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "test.image", 0, 0); var b = editor.AddNode(w, "test.mesh", 0, 1);
            editor.Connect(w, a.Id, b.Id);
            Assert.ThrowsException<InvalidOperationException>(() => editor.Bind(w, a.Id, "image", b.Id, "cloud"));
            Assert.AreEqual(0, w.DataBindings.Count);
        }

        /// <summary>数据连接不能代替执行依赖。</summary>
        [TestMethod]
        public void Bind_RequiresExecutionUpstream()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.sum", 0, 1);
            Assert.ThrowsException<InvalidOperationException>(() => editor.Bind(w, a.Id, "value", b.Id, "a"));
        }

        /// <summary>一个输入只允许一个绑定，删除执行线时保护现有依赖。</summary>
        [TestMethod]
        public void Disconnect_ProtectsBinding()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.sum", 0, 1);
            editor.Connect(w, a.Id, b.Id); editor.Bind(w, a.Id, "value", b.Id, "a");
            Assert.ThrowsException<InvalidOperationException>(() => editor.Bind(w, a.Id, "value", b.Id, "a"));
            Assert.ThrowsException<InvalidOperationException>(() => editor.Disconnect(w, a.Id, b.Id));
            Assert.AreEqual(1, w.ExecutionConnections.Count);
            Assert.AreEqual(1, w.DataBindings.Count);
            editor.Unbind(w, b.Id, "a"); editor.Disconnect(w, a.Id, b.Id);
            Assert.AreEqual(0, w.ExecutionConnections.Count);
        }

        /// <summary>正式执行要求必需输入完整，而编辑草稿允许缺失。</summary>
        [TestMethod]
        public void Validate_SeparatesDraftAndRunnable()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            editor.AddNode(w, "mock.sum", 0, 0);
            var validator = new WorkflowValidator(r);
            Assert.AreEqual(0, validator.Validate(w, false).Count);
            Assert.AreEqual(2, validator.Validate(w).Count);
        }

        /// <summary>禁止非有限数值以及超出定义范围的参数。</summary>
        [TestMethod]
        public void Validate_RejectsInvalidParameter()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var node = editor.AddNode(w, "mock.source", 0, 0);
            foreach (var invalid in new[] { "NaN", "Infinity", "101", "-1" })
            {
                node.Parameters["value"] = invalid;
                Assert.IsTrue(new WorkflowValidator(r).Validate(w).Any());
            }
        }

        /// <summary>删除节点清理直接关联的连接、数据绑定及显式输出。</summary>
        [TestMethod]
        public void RemoveNode_CleansReferences()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.sum", 0, 1);
            editor.Connect(w, a.Id, b.Id); editor.Bind(w, a.Id, "value", b.Id, "a");
            w.Outputs["sample"] = new VisionPortReference { NodeId = a.Id, PortKey = "value" };
            editor.RemoveNode(w, a.Id);
            Assert.AreEqual(1, w.Nodes.Count);
            Assert.AreEqual(0, w.ExecutionConnections.Count);
            Assert.AreEqual(0, w.DataBindings.Count);
            Assert.AreEqual(0, w.Outputs.Count);
        }

        /// <summary>两个独立上游的输出可以绑定同一个算子的不同输入。</summary>
        [TestMethod]
        public async Task OfflineRun_ResolvesMultipleInputsAndNamedOutput()
        {
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var sum = editor.AddNode(w, "mock.sum", 0, 2);
            var a = editor.AddNode(w, "mock.source", 0, 0);
            var b = editor.AddNode(w, "mock.source", 0, 1);
            b.Parameters["value"] = "5";
            editor.Connect(w, a.Id, sum.Id); editor.Connect(w, b.Id, sum.Id);
            editor.Bind(w, a.Id, "value", sum.Id, "a"); editor.Bind(w, b.Id, "value", sum.Id, "b");
            w.Outputs["result"] = new VisionPortReference { NodeId = sum.Id, PortKey = "value" };
            var runner = new OfflineWorkflowRunner(r, new IVisionOperatorExecutor[] { new Source(), new Sum() });
            var result = await runner.RunAsync(w, CancellationToken.None);
            Assert.AreEqual(7.0, (double)result["result"].Data, 0.0);
        }

        /// <summary>已取消的执行不启动模拟算子。</summary>
        [TestMethod]
        public async Task OfflineRun_PreCancelled_Throws()
        {
            var r = CreateRegistry(); var w = new VisionWorkflow();
            var runner = new OfflineWorkflowRunner(r, new IVisionOperatorExecutor[] { new Source() });
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                try { await runner.RunAsync(w, cts.Token); Assert.Fail("应取消执行。"); }
                catch (OperationCanceledException) { }
            }
        }

        private sealed class Source : IVisionOperatorExecutor
        {
            public string TypeId => "mock.source";
            public Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
                IReadOnlyDictionary<string, VisionValue> inputs, IReadOnlyDictionary<string, string> parameters, CancellationToken token)
            { return Result(double.Parse(parameters["value"], CultureInfo.InvariantCulture)); }
        }
        private sealed class Sum : IVisionOperatorExecutor
        {
            public string TypeId => "mock.sum";
            public Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
                IReadOnlyDictionary<string, VisionValue> inputs, IReadOnlyDictionary<string, string> parameters, CancellationToken token)
            { return Result((double)inputs["a"].Data + (double)inputs["b"].Data); }
        }
        private static Task<IReadOnlyDictionary<string, VisionValue>> Result(double value)
        {
            return Task.FromResult<IReadOnlyDictionary<string, VisionValue>>(
                new Dictionary<string, VisionValue> { { "value", new VisionValue(VisionDataType.Number, value) } });
        }
    }
}
