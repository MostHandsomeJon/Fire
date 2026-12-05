using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Vision;

namespace FireflyLite.Vision.Operators
{
    /// <summary>
    /// 实例级算子注册器；在应用启动阶段注册，编辑与运行期间只读。
    /// </summary>
    public sealed class OperatorRegistry
    {
        #region 字段与属性

        /// <summary>
        /// 按稳定类型键保存不可变算子定义；使用序号比较，避免语言环境影响。
        /// </summary>
        private readonly Dictionary<string, OperatorDefinition> definitions =
            new Dictionary<string, OperatorDefinition>(StringComparer.Ordinal);
        /// <summary>
        /// 注册冻结标记，冻结后不再接受新定义。
        /// </summary>
        private bool sealedRegistry;

        #endregion

        /// <summary>
        /// 注册算子定义；相同类型不得覆盖，避免旧工程被静默解释为其他算子。
        /// </summary>
        /// <param name="definition">待注册的算子定义。</param>
        /// <exception cref="ArgumentNullException">定义为空。</exception>
        /// <exception cref="InvalidOperationException">注册器已冻结或类型重复。</exception>
        public void Register(OperatorDefinition definition)
        {
            // 1、先校验注册阶段、定义和类型键，不允许静默覆盖。
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (sealedRegistry) throw new InvalidOperationException("算子注册已冻结。");
            if (definitions.ContainsKey(definition.TypeId)) throw new InvalidOperationException("算子重复注册：" + definition.TypeId);
            // 2、通过校验后写入注册表。
            definitions.Add(definition.TypeId, definition);
        }

        /// <summary>
        /// 完成启动注册后冻结，后续可以安全地并发读取。
        /// </summary>
        public void Seal() { sealedRegistry = true; }

        /// <summary>
        /// 按稳定类型键查找定义，未知类型不能执行。
        /// </summary>
        /// <param name="typeId">稳定算子类型键。</param>
        /// <param name="definition">成功时返回定义，否则为 null。</param>
        /// <returns>是否存在该类型。</returns>
        public bool TryGet(string typeId, out OperatorDefinition definition)
        {
            // 1、查找失败明确返回 null，不自动创建未知类型。
            definition = null;
            return typeId != null && definitions.TryGetValue(typeId, out definition);
        }

        /// <summary>
        /// 返回供工具箱使用的定义快照。
        /// </summary>
        /// <returns>按分类、名称排序的只读定义列表。</returns>
        public IReadOnlyList<OperatorDefinition> GetAll()
        {
            // 1、使用确定的排序方式生成工具箱快照，不暴露内部字典。
            return definitions.Values.OrderBy(d => d.Category, StringComparer.Ordinal)
                .ThenBy(d => d.Name, StringComparer.Ordinal).ToList().AsReadOnly();
        }

        /// <summary>
        /// 创建独立节点及参数字典，不共享任何可变参数。
        /// </summary>
        /// <param name="typeId">工具箱算子类型键。</param>
        /// <param name="x">逻辑画布横坐标。</param>
        /// <param name="y">逻辑画布纵坐标。</param>
        /// <returns>带独立 ID、默认参数及位置的新节点。</returns>
        /// <exception cref="ArgumentException">类型未注册或坐标不是有限数值。</exception>
        public VisionOperatorNode CreateNode(string typeId, double x, double y)
        {
            // 1、解析类型定义并检查画布坐标。
            OperatorDefinition definition;
            if (!TryGet(typeId, out definition)) throw new ArgumentException("未注册算子：" + typeId, nameof(typeId));
            if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y))
                throw new ArgumentException("画布坐标必须为有限数值。");
            // 2、创建独立节点，复制默认参数；同一算子的多个实例互不影响。
            return new VisionOperatorNode
            {
                OperatorTypeId = typeId, Name = definition.Name, X = x, Y = y,
                Parameters = definition.Parameters.ToDictionary(p => p.Key, p => p.DefaultValue, StringComparer.Ordinal)
            };
        }
    }
}
