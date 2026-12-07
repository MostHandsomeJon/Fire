using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Vision.Execution
{
    /// <summary>纯标量离线教学示例，与当前工程及设备完全隔离。</summary>
    public static class OfflineScalarExamples
    {
        #region 公共方法

        /// <summary>生成独立的数值输入、数值转文本示例流程及对应模拟运行器。</summary>
        /// <param name="workflow">返回独立示例流程。</param>
        /// <returns>示例专用运行器。</returns>
        public static OfflineWorkflowRunner Create(out VisionWorkflow workflow)
        {
            // 1、定义纯标量端口，不复用正式工程中的图像或点云定义。
            var definitions = new OperatorRegistry();
            definitions.Register(new OperatorDefinition("mock.demo.number", "示例数值", "离线测试", null,
                new[] { new VisionPortDefinition("value", "数值", VisionDataType.Number) },
                new[] { new VisionParameterDefinition("value", "数值", VisionParameterType.Number, "3.5") }));
            definitions.Register(new OperatorDefinition("mock.demo.text", "示例文本", "离线测试",
                new[] { new VisionPortDefinition("value", "数值", VisionDataType.Number) },
                new[] { new VisionPortDefinition("text", "文本", VisionDataType.Text) }));
            definitions.Seal();

            // 2、建立独立执行关系、数据绑定与命名输出。
            workflow = new VisionWorkflow { Name = "独立离线标量示例" };
            var editor = new WorkflowEditor(definitions);
            var source = editor.AddNode(workflow, "mock.demo.number", 0, 0);
            var target = editor.AddNode(workflow, "mock.demo.text", 0, 100);
            editor.Connect(workflow, source.Id, target.Id);
            editor.Bind(workflow, source.Id, "value", target.Id, "value");
            editor.SetOutput(workflow, "report", target.Id, "text");

            // 3、工厂每次创建独立模拟执行器。
            var factories = new OperatorExecutorRegistry();
            factories.Register("mock.demo.number", () => new ExampleExecutor("mock.demo.number"));
            factories.Register("mock.demo.text", () => new ExampleExecutor("mock.demo.text"));
            return factories.CreateRunner(definitions);
        }

        #endregion

        /// <summary>纯数值与文本转换，不包含视觉算法或设备接口。</summary>
        private sealed class ExampleExecutor : IVisionOperatorExecutor
        {
            #region 字段与属性

            /// <summary>稳定类型键。</summary>
            public string TypeId { get; }

            #endregion

            /// <summary>创建示例执行器。</summary>
            /// <param name="typeId">示例类型键。</param>
            public ExampleExecutor(string typeId)
            {
                TypeId = typeId;
            }

            /// <summary>返回固定示例标量或将输入数值转换为文本。</summary>
            /// <param name="inputs">本次输入快照。</param>
            /// <param name="parameters">本次参数快照。</param>
            /// <param name="cancellationToken">协作取消标记。</param>
            /// <returns>独立输出字典。</returns>
            public Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
                IReadOnlyDictionary<string, VisionValue> inputs,
                IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var output = new Dictionary<string, VisionValue>();
                if (TypeId == "mock.demo.number")
                {
                    output.Add("value", new VisionValue(VisionDataType.Number,
                        double.Parse(parameters["value"], CultureInfo.InvariantCulture)));
                }
                else
                {
                    output.Add("text", new VisionValue(VisionDataType.Text,
                        ((double)inputs["value"].Data).ToString("G", CultureInfo.InvariantCulture)));
                }
                return Task.FromResult<IReadOnlyDictionary<string, VisionValue>>(output);
            }
        }
    }
}
