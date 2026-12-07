using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Execution
{
    /// <summary>
    /// 离线模拟执行器工厂注册器。每次创建运行器时产生独立执行器实例。
    /// 仅接受 mock. 类型和标量端口，不加载 SDK 或实际设备接口。
    /// 注册及创建由同一宿主线程管理；类型前缀不是安全沙箱。
    /// </summary>
    public sealed class OperatorExecutorRegistry
    {
        #region 字段与属性

        /// <summary>稳定类型键到执行器工厂的索引。</summary>
        private readonly Dictionary<string, Func<IVisionOperatorExecutor>> _factories =
            new Dictionary<string, Func<IVisionOperatorExecutor>>(StringComparer.Ordinal);

        #endregion

        #region 公共方法

        /// <summary>登记模拟执行器工厂，禁止重复注册和未知前缀。</summary>
        /// <param name="typeId">模拟算子类型键。</param>
        /// <param name="factory">每次返回独立模拟执行器的工厂。</param>
        public void Register(string typeId, Func<IVisionOperatorExecutor> factory)
        {
            // 1、限制本阶段的注册范围并检查工厂。
            if (string.IsNullOrWhiteSpace(typeId) || !typeId.StartsWith("mock.", StringComparison.Ordinal))
            {
                throw new ArgumentException("仅允许注册 mock. 模拟算子。", nameof(typeId));
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            // 2、禁止覆盖，保证类型与执行实现的映射稳定。
            if (_factories.ContainsKey(typeId))
            {
                throw new InvalidOperationException("模拟执行器重复注册：" + typeId);
            }

            _factories.Add(typeId, factory);
        }

        /// <summary>创建一次独立离线运行器，定义与执行器必须一致。</summary>
        /// <param name="definitions">当前算子元数据注册器。</param>
        /// <returns>具有独立模拟执行器集合的运行器。</returns>
        public OfflineWorkflowRunner CreateRunner(OperatorRegistry definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            // 1、按稳定顺序创建执行器，并核对定义中的类型和端口。
            var executors = new List<IVisionOperatorExecutor>();
            foreach (var pair in _factories.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                OperatorDefinition definition;
                if (!definitions.TryGet(pair.Key, out definition) ||
                    definition.Inputs.Concat(definition.Outputs).Any(p => !OfflineWorkflowRunner.IsScalarType(p.DataType)))
                {
                    throw new InvalidOperationException("模拟算子缺少标量定义：" + pair.Key);
                }

                IVisionOperatorExecutor executor = pair.Value();
                if (executor == null || executor.TypeId != pair.Key)
                {
                    throw new InvalidOperationException("模拟执行器类型与注册键不一致：" + pair.Key);
                }

                executors.Add(executor);
            }

            // 2、复用现有运行引擎，不另写一套调度逻辑。
            return new OfflineWorkflowRunner(definitions, executors);
        }

        #endregion
    }
}
