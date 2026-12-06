using System;
using System.Collections.Generic;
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
    /// <summary>验证离线执行终态及本次结果隔离，不使用实际设备。</summary>
    [TestClass]
    public sealed class OfflineExecutionReportTests
    {
        #region 测试方法

        /// <summary>成功报告含节点记录和命名结果，重复运行使用新 ID。</summary>
        [TestMethod]
        public async Task RunDetailed_Success_IsolatedReports()
        {
            VisionWorkflow workflow;
            var runner = CreateRunner(out workflow, false);
            var first = await runner.RunDetailedAsync(workflow, CancellationToken.None);
            var second = await runner.RunDetailedAsync(workflow, CancellationToken.None);
            Assert.AreEqual(VisionRunState.Succeeded, first.State);
            Assert.AreEqual(3, first.Nodes.Count);
            Assert.IsTrue(first.Nodes.All(n => n.State == VisionRunState.Succeeded));
            Assert.AreEqual(2.0, (double)first.Outputs["result"].Data);
            Assert.AreNotEqual(first.RunId, second.RunId);
            Assert.AreNotSame(first.Outputs, second.Outputs);
        }

        /// <summary>失败节点之后的节点不执行，且不发布任何最终输出。</summary>
        [TestMethod]
        public async Task RunDetailed_Failure_SuppressesFinalOutput()
        {
            VisionWorkflow workflow;
            var runner = CreateRunner(out workflow, true);
            var report = await runner.RunDetailedAsync(workflow, CancellationToken.None);
            Assert.AreEqual(VisionRunState.Failed, report.State);
            CollectionAssert.AreEqual(new[] { VisionRunState.Succeeded, VisionRunState.Failed, VisionRunState.NotRun },
                report.Nodes.Select(n => n.State).ToArray());
            Assert.AreEqual(0, report.Outputs.Count);
            Assert.AreEqual(1, report.Nodes[0].Outputs.Count);
            Assert.AreEqual(0, report.Nodes[1].Outputs.Count);
        }

        /// <summary>协作取消不采纳已返回的值，并阻止剩余节点启动。</summary>
        [TestMethod]
        public async Task RunDetailed_Cancellation_DoesNotPublish()
        {
            using (var cts = new CancellationTokenSource())
            {
                VisionWorkflow workflow;
                var runner = CreateRunner(out workflow, false, cts.Cancel);
                var report = await runner.RunDetailedAsync(workflow, cts.Token);
                Assert.AreEqual(VisionRunState.Cancelled, report.State);
                Assert.AreEqual(VisionRunState.Cancelled, report.Nodes[0].State);
                Assert.AreEqual(VisionRunState.NotRun, report.Nodes[1].State);
                Assert.AreEqual(0, report.Outputs.Count);
                Assert.AreEqual(0, report.Nodes[0].Outputs.Count);
            }
        }

        /// <summary>旧接口仍抛出原有异常，不会把失败报告误当作成功。</summary>
        [TestMethod]
        public async Task RunAsync_Failure_StillThrows()
        {
            VisionWorkflow workflow;
            var runner = CreateRunner(out workflow, true);
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => runner.RunAsync(workflow, CancellationToken.None));
        }

        /// <summary>重复注册及非模拟类型被拒绝。</summary>
        [TestMethod]
        public void ExecutorRegistry_RejectsInvalidKeys()
        {
            var registry = new OperatorExecutorRegistry();
            registry.Register("mock.first", () => new MockExecutor("mock.first", false, null));
            Assert.ThrowsException<InvalidOperationException>(() =>
                registry.Register("mock.first", () => new MockExecutor("mock.first", false, null)));
            Assert.ThrowsException<ArgumentException>(() =>
                registry.Register("other", () => new MockExecutor("other", false, null)));
        }

        #endregion

        #region 私有方法

        /// <summary>创建三节点纯标量模拟流程。</summary>
        /// <param name="workflow">返回流程。</param>
        /// <param name="fail">是否使中间节点失败。</param>
        /// <param name="onFirst">首节点完成时的测试回调。</param>
        /// <returns>离线运行器。</returns>
        private static OfflineWorkflowRunner CreateRunner(out VisionWorkflow workflow, bool fail, Action onFirst = null)
        {
            // 1、创建独立定义及工厂，不注册任何真实算子。
            var definitions = new OperatorRegistry();
            var factories = new OperatorExecutorRegistry();
            foreach (string key in new[] { "mock.first", "mock.middle", "mock.last" })
            {
                definitions.Register(new OperatorDefinition(key, key, "测试", null,
                    new[] { new VisionPortDefinition("value", "数值", VisionDataType.Number) }));
                string captured = key;
                factories.Register(captured, () => new MockExecutor(captured,
                    fail && captured == "mock.middle", captured == "mock.first" ? onFirst : null));
            }
            definitions.Seal();

            // 2、构造确定的执行顺序与显式输出。
            workflow = new VisionWorkflow();
            var editor = new WorkflowEditor(definitions);
            var a = editor.AddNode(workflow, "mock.first", 0, 0);
            var b = editor.AddNode(workflow, "mock.middle", 0, 100);
            var c = editor.AddNode(workflow, "mock.last", 0, 200);
            editor.Connect(workflow, a.Id, b.Id);
            editor.Connect(workflow, b.Id, c.Id);
            editor.SetOutput(workflow, "result", c.Id, "value");
            return factories.CreateRunner(definitions);
        }

        /// <summary>只返回固定标量或指定测试异常的模拟算子。</summary>
        private sealed class MockExecutor : IVisionOperatorExecutor
        {
            #region 字段与属性

            /// <summary>是否模拟失败。</summary>
            private readonly bool _fail;

            /// <summary>测试使用的完成回调。</summary>
            private readonly Action _onRun;

            /// <summary>与定义对应的类型键。</summary>
            public string TypeId { get; }

            #endregion

            /// <summary>初始化模拟执行行为。</summary>
            /// <param name="typeId">类型键。</param>
            /// <param name="fail">是否失败。</param>
            /// <param name="onRun">完成回调。</param>
            public MockExecutor(string typeId, bool fail, Action onRun)
            {
                TypeId = typeId;
                _fail = fail;
                _onRun = onRun;
            }

            /// <summary>返回固定值，不接入真实视觉逻辑。</summary>
            /// <param name="inputs">模拟输入。</param>
            /// <param name="parameters">模拟参数。</param>
            /// <param name="cancellationToken">协作取消标记。</param>
            /// <returns>模拟输出任务。</returns>
            public Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
                IReadOnlyDictionary<string, VisionValue> inputs, IReadOnlyDictionary<string, string> parameters,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_fail) throw new InvalidOperationException("模拟失败。");
                _onRun?.Invoke();
                return Task.FromResult<IReadOnlyDictionary<string, VisionValue>>(
                    new Dictionary<string, VisionValue> { { "value", new VisionValue(VisionDataType.Number, 2.0) } });
            }
        }

        #endregion
    }
}
