using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Vision;

namespace FireflyLite.Vision.Operators
{
    /// <summary>实例级算子注册器；在应用启动阶段注册，编辑与运行期间只读。</summary>
    public sealed class OperatorRegistry
    {
        private readonly Dictionary<string, OperatorDefinition> definitions =
            new Dictionary<string, OperatorDefinition>(StringComparer.Ordinal);
        private bool sealedRegistry;

        /// <summary>注册算子定义；相同类型不得覆盖，避免旧工程被静默解释为其他算子。</summary>
        public void Register(OperatorDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (sealedRegistry) throw new InvalidOperationException("算子注册已冻结。");
            if (definitions.ContainsKey(definition.TypeId)) throw new InvalidOperationException("算子重复注册：" + definition.TypeId);
            definitions.Add(definition.TypeId, definition);
        }

        /// <summary>完成启动注册后冻结，后续可以安全地并发读取。</summary>
        public void Seal() { sealedRegistry = true; }

        /// <summary>按稳定类型键查找定义，未知类型不能执行。</summary>
        public bool TryGet(string typeId, out OperatorDefinition definition)
        {
            definition = null;
            return typeId != null && definitions.TryGetValue(typeId, out definition);
        }

        /// <summary>返回供工具箱使用的定义快照。</summary>
        public IReadOnlyList<OperatorDefinition> GetAll()
        {
            return definitions.Values.OrderBy(d => d.Category, StringComparer.Ordinal)
                .ThenBy(d => d.Name, StringComparer.Ordinal).ToList().AsReadOnly();
        }

        /// <summary>创建独立节点及参数字典，不共享任何可变参数。</summary>
        public VisionOperatorNode CreateNode(string typeId, double x, double y)
        {
            OperatorDefinition definition;
            if (!TryGet(typeId, out definition)) throw new ArgumentException("未注册算子：" + typeId, nameof(typeId));
            if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y))
                throw new ArgumentException("画布坐标必须为有限数值。");
            return new VisionOperatorNode
            {
                OperatorTypeId = typeId, Name = definition.Name, X = x, Y = y,
                Parameters = definition.Parameters.ToDictionary(p => p.Key, p => p.DefaultValue, StringComparer.Ordinal)
            };
        }
    }
}
