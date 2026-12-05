using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Model.Vision;

namespace FireflyLite.Vision.Execution
{
    /// <summary>运行阶段的数据标记。第一版仅定义逻辑类型，不定义原生资源所有权。</summary>
    public sealed class VisionValue
    {
        /// <summary>创建运行值；提供者负责确保数据与声明类型匹配。</summary>
        public VisionValue(VisionDataType type, object data) { Type = type; Data = data; }
        /// <summary>声明的数据类型。</summary>
        public VisionDataType Type { get; }
        /// <summary>实际载荷；不得放入工程配置，也不应包含 UI 控件。</summary>
        public object Data { get; }
    }

    /// <summary>视觉算子执行契约。适配器只调用已封装算法，不在流程引擎中实现算法。</summary>
    public interface IVisionOperatorExecutor
    {
        /// <summary>与注册定义一致的类型标识。</summary>
        string TypeId { get; }
        /// <summary>通过已解析输入及参数执行一次；取消语义及资源生命周期由适配器进一步约定。</summary>
        Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
            IReadOnlyDictionary<string, VisionValue> inputs,
            IReadOnlyDictionary<string, string> parameters,
            CancellationToken cancellationToken);
    }
}
