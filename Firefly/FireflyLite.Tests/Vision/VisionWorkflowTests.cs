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
    /// <summary>
    /// 不连接硬件、不调用算法库的视觉框架回归测试。
    /// </summary>
    [TestClass]
    public class VisionWorkflowTests
    {
        /// <summary>
        /// 构造独立测试注册器，包含模拟数值节点与仅用于类型检查的二维、三维定义。
        /// </summary>
        /// <returns>已冻结的注册器，不污染生产工具箱。</returns>
        private static OperatorRegistry CreateRegistry()
        {
            // 1、定义纯数值模拟算子，用于真实验证多输入数据流。
            var r = new OperatorRegistry();
            var number = new VisionPortDefinition("value", "数值", VisionDataType.Number);
            r.Register(new OperatorDefinition("mock.source", "模拟源", "测试", null, new[] { number },
                new[] { new VisionParameterDefinition("value", "数值", VisionParameterType.Number, "2", "", 0, 100) }));
            r.Register(new OperatorDefinition("mock.sum", "模拟组合", "测试", new[]
            {
                new VisionPortDefinition("a", "输入 A", VisionDataType.Number),
                new VisionPortDefinition("b", "输入 B", VisionDataType.Number)
            }, new[] { number }));
            // 2、注册二维和三维端口定义，专门验证不兼容类型。
            r.Register(new OperatorDefinition("test.image", "图像定义", "2D", null,
                new[] { new VisionPortDefinition("image", "图像", VisionDataType.Image2D) }));
            r.Register(new OperatorDefinition("test.mesh", "网格定义", "3D",
                new[] { new VisionPortDefinition("cloud", "有序点云", VisionDataType.OrganizedPointCloud) },
                new[] { new VisionPortDefinition("mesh", "网格", VisionDataType.Mesh3D) }));
            // 3、冻结测试注册器，使定义在执行期间保持稳定。
            r.Seal();
            return r;
        }

        /// <summary>
        /// 复制节点后，修改参数不会影响原节点。
        /// </summary>
        [TestMethod]
        public void CopyNode_HasIndependentParameters()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0);
            var b = editor.CopyNode(w, a.Id, 10, 20);
            b.Parameters["value"] = "3";
            // 验证预期结果及必要的回滚状态。
            Assert.AreNotEqual(a.Id, b.Id);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual("2", a.Parameters["value"]);
        }

        /// <summary>
        /// 移动节点只改变位置，不改变节点 ID、参数、执行关系和数据绑定。
        /// </summary>
        [TestMethod]
        public void MoveNode_PreservesWorkflowRelations()
        {
            // 1、构造包含执行线与数据引用的独立流程。
            OperatorRegistry registry = CreateRegistry();
            WorkflowEditor editor = new WorkflowEditor(registry);
            VisionWorkflow workflow = new VisionWorkflow();
            VisionOperatorNode source = editor.AddNode(workflow, "mock.source", 0, 0);
            VisionOperatorNode target = editor.AddNode(workflow, "mock.sum", 20, 30);
            editor.Connect(workflow, source.Id, target.Id);
            editor.Bind(workflow, source.Id, "value", target.Id, "a");

            // 2、移动源节点并确认只改变布局。
            Guid originalId = source.Id;
            editor.MoveNode(workflow, source.Id, 100, 200);
            Assert.AreEqual(100.0, source.X);
            Assert.AreEqual(200.0, source.Y);
            Assert.AreEqual(originalId, source.Id);
            Assert.AreEqual("2", source.Parameters["value"]);
            Assert.AreEqual(originalId, workflow.ExecutionConnections.Single().SourceNodeId);
            Assert.AreEqual(originalId, workflow.DataBindings.Single().Source.NodeId);
        }

        /// <summary>
        /// 拒绝非法坐标和不存在的节点，原坐标不应被部分修改。
        /// </summary>
        [TestMethod]
        public void MoveNode_InvalidRequestPreservesPosition()
        {
            // 1、建立一个位置已知的节点。
            OperatorRegistry registry = CreateRegistry();
            WorkflowEditor editor = new WorkflowEditor(registry);
            VisionWorkflow workflow = new VisionWorkflow();
            VisionOperatorNode node = editor.AddNode(workflow, "mock.source", 5, 10);

            // 2、非法坐标或未知 ID 必须抛出异常，保留之前的位置。
            Assert.ThrowsException<ArgumentException>(() => editor.MoveNode(workflow, node.Id, 20, double.NaN));
            Assert.ThrowsException<ArgumentException>(() => editor.MoveNode(workflow, Guid.Empty, 20, 30));
            Assert.AreEqual(5.0, node.X);
            Assert.AreEqual(10.0, node.Y);
        }

        /// <summary>
        /// 禁止循环，失败时回滚连线。
        /// </summary>
        [TestMethod]
        public void Connect_RejectsCycleAndRollsBack()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.source", 0, 1);
            editor.Connect(w, a.Id, b.Id);
            // 验证预期结果及必要的回滚状态。
            Assert.ThrowsException<InvalidOperationException>(() => editor.Connect(w, b.Id, a.Id));
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(1, w.ExecutionConnections.Count);
        }

        /// <summary>
        /// 类型不同的 2D、3D 端口不能直接连接。
        /// </summary>
        [TestMethod]
        public void Bind_RejectsIncompatibleTypes()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "test.image", 0, 0); var b = editor.AddNode(w, "test.mesh", 0, 1);
            editor.Connect(w, a.Id, b.Id);
            // 验证预期结果及必要的回滚状态。
            Assert.ThrowsException<InvalidOperationException>(() => editor.Bind(w, a.Id, "image", b.Id, "cloud"));
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(0, w.DataBindings.Count);
        }

        /// <summary>
        /// 数据连接不能代替执行依赖。
        /// </summary>
        [TestMethod]
        public void Bind_RequiresExecutionUpstream()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.sum", 0, 1);
            // 验证预期结果及必要的回滚状态。
            Assert.ThrowsException<InvalidOperationException>(() => editor.Bind(w, a.Id, "value", b.Id, "a"));
        }

        /// <summary>
        /// 一个输入只允许一个绑定，删除执行线时保护现有依赖。
        /// </summary>
        [TestMethod]
        public void Disconnect_ProtectsBinding()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.sum", 0, 1);
            editor.Connect(w, a.Id, b.Id); editor.Bind(w, a.Id, "value", b.Id, "a");
            // 验证预期结果及必要的回滚状态。
            Assert.ThrowsException<InvalidOperationException>(() => editor.Bind(w, a.Id, "value", b.Id, "a"));
            // 验证预期结果及必要的回滚状态。
            Assert.ThrowsException<InvalidOperationException>(() => editor.Disconnect(w, a.Id, b.Id));
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(1, w.ExecutionConnections.Count);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(1, w.DataBindings.Count);
            editor.Unbind(w, b.Id, "a"); editor.Disconnect(w, a.Id, b.Id);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(0, w.ExecutionConnections.Count);
        }

        /// <summary>
        /// 正式执行要求必需输入完整，而编辑草稿允许缺失。
        /// </summary>
        [TestMethod]
        public void Validate_SeparatesDraftAndRunnable()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            editor.AddNode(w, "mock.sum", 0, 0);
            var validator = new WorkflowValidator(r);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(0, validator.Validate(w, false).Count);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(2, validator.Validate(w).Count);
        }

        /// <summary>
        /// 禁止非有限数值以及超出定义范围的参数。
        /// </summary>
        [TestMethod]
        public void Validate_RejectsInvalidParameter()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var node = editor.AddNode(w, "mock.source", 0, 0);
            foreach (var invalid in new[] { "NaN", "Infinity", "101", "-1" })
            {
                node.Parameters["value"] = invalid;
                Assert.IsTrue(new WorkflowValidator(r).Validate(w).Any());
            }
        }

        /// <summary>
        /// 删除节点清理直接关联的连接、数据绑定及显式输出。
        /// </summary>
        [TestMethod]
        public void RemoveNode_CleansReferences()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var editor = new WorkflowEditor(r); var w = new VisionWorkflow();
            var a = editor.AddNode(w, "mock.source", 0, 0); var b = editor.AddNode(w, "mock.sum", 0, 1);
            editor.Connect(w, a.Id, b.Id); editor.Bind(w, a.Id, "value", b.Id, "a");
            w.Outputs["sample"] = new VisionPortReference { NodeId = a.Id, PortKey = "value" };
            editor.RemoveNode(w, a.Id);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(1, w.Nodes.Count);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(0, w.ExecutionConnections.Count);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(0, w.DataBindings.Count);
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(0, w.Outputs.Count);
        }

        /// <summary>
        /// 两个独立上游的输出可以绑定同一个算子的不同输入。
        /// </summary>
        [TestMethod]
        public async Task OfflineRun_ResolvesMultipleInputsAndNamedOutput()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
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
            // 验证预期结果及必要的回滚状态。
            Assert.AreEqual(7.0, (double)result["result"].Data, 0.0);
        }

        /// <summary>
        /// 已取消的执行不启动模拟算子。
        /// </summary>
        [TestMethod]
        public async Task OfflineRun_PreCancelled_Throws()
        {
            // 1、准备独立注册器与流程，避免不同测试共享配置状态。
            var r = CreateRegistry(); var w = new VisionWorkflow();
            var runner = new OfflineWorkflowRunner(r, new IVisionOperatorExecutor[] { new Source() });
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                try { await runner.RunAsync(w, cts.Token); Assert.Fail("应取消执行。"); }
                catch (OperationCanceledException) { }
            }
        }

        /// <summary>
        /// 测试专用模拟源，从参数文本产生数值，不读取任何硬件。
        /// </summary>
        private sealed class Source : IVisionOperatorExecutor
        {
            /// <summary>
            /// 与测试注册定义对应的稳定类型键。
            /// </summary>
            public string TypeId => "mock.source";
            /// <summary>
            /// 返回纯数值模拟结果，不调用视觉算法或硬件。
            /// </summary>
            /// <param name="inputs">测试输入。</param>
            /// <param name="parameters">测试参数。</param>
            /// <param name="token">由离线运行器检查的取消标记。</param>
            /// <returns>模拟数值输出任务。</returns>
            public Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
                IReadOnlyDictionary<string, VisionValue> inputs, IReadOnlyDictionary<string, string> parameters, CancellationToken token)
            { return Result(double.Parse(parameters["value"], CultureInfo.InvariantCulture)); }
        }
        /// <summary>
        /// 测试专用多输入模拟算子，用于验证上游数据解析。
        /// </summary>
        private sealed class Sum : IVisionOperatorExecutor
        {
            /// <summary>
            /// 与测试注册定义对应的稳定类型键。
            /// </summary>
            public string TypeId => "mock.sum";
            /// <summary>
            /// 返回纯数值模拟结果，不调用视觉算法或硬件。
            /// </summary>
            /// <param name="inputs">测试输入。</param>
            /// <param name="parameters">测试参数。</param>
            /// <param name="token">由离线运行器检查的取消标记。</param>
            /// <returns>模拟数值输出任务。</returns>
            public Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
                IReadOnlyDictionary<string, VisionValue> inputs, IReadOnlyDictionary<string, string> parameters, CancellationToken token)
            { return Result((double)inputs["a"].Data + (double)inputs["b"].Data); }
        }
        /// <summary>
        /// 构造一个已完成的测试任务，返回固定键 value 的数值结果。
        /// </summary>
        /// <param name="value">测试数值。</param>
        /// <returns>模拟执行结果任务。</returns>
        private static Task<IReadOnlyDictionary<string, VisionValue>> Result(double value)
        {
            return Task.FromResult<IReadOnlyDictionary<string, VisionValue>>(
                new Dictionary<string, VisionValue> { { "value", new VisionValue(VisionDataType.Number, value) } });
        }
    }
}
