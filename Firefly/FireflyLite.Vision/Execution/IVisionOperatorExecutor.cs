using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Model.Vision;

namespace FireflyLite.Vision.Execution
{
    /// <summary>
    /// 运行阶段的数据标记。第一版仅定义逻辑类型，不定义原生资源所有权。
    /// </summary>
    public sealed class VisionValue
    {
        /// <summary>
        /// 声明的数据类型。
        /// </summary>
        public VisionDataType Type { get; }
        /// <summary>
        /// 实际载荷；不得放入工程配置，也不应包含 UI 控件。
        /// </summary>
        public object Data { get; }

        /// <summary>
        /// 创建运行值；提供者负责确保数据与声明类型匹配。
        /// </summary>
        /// <param name="type">运行值的逻辑数据类型。</param>
        /// <param name="data">实际载荷，由提供者保证类型契约。</param>
        public VisionValue(VisionDataType type, object data) { Type = type; Data = data; }

    }

    /// <summary>
    /// 视觉算子执行契约。适配器只调用已封装算法，不在流程引擎中实现算法。
    /// </summary>
    public interface IVisionOperatorExecutor
    {
        /// <summary>
        /// 与注册定义一致的类型标识。
        /// </summary>
        string TypeId { get; }
        /// <summary>
        /// 通过已解析输入及参数执行一次；取消语义及资源生命周期由适配器进一步约定。
        /// </summary>
        /// <param name="inputs">按端口键组织的已解析输入。</param>
        /// <param name="parameters">本次执行的参数快照。</param>
        /// <param name="cancellationToken">请求取消的标记，是否能中断底层调用由适配器约定。</param>
        /// <returns>按输出端口键组织的结果；不得将算法异常伪装成成功。</returns>
        Task<IReadOnlyDictionary<string, VisionValue>> ExecuteAsync(
            IReadOnlyDictionary<string, VisionValue> inputs,
            IReadOnlyDictionary<string, string> parameters,
            CancellationToken cancellationToken);
    }
}
