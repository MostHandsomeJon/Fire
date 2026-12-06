using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Vision.Workflow
{
    /// <summary>
    /// 单个算子的参数编辑草稿。保存打开时的基线与当前输入，避免界面直接修改工程。
    /// 只负责参数，不包含节点布局、执行连接、输入绑定或运行结果。
    /// 本类不持有原生资源，只允许在所属编辑会话的 UI 线程使用。
    /// </summary>
    public sealed class OperatorEditDraft
    {
        #region 字段与属性

        /// <summary>草稿所属的流程实例；不同工程不得互相提交。</summary>
        internal VisionWorkflow Workflow { get; }

        /// <summary>草稿打开时所对应的节点实例，用于拒绝已删除或被替换的节点。</summary>
        internal VisionOperatorNode Node { get; }

        /// <summary>当前算子的不可变元数据，参数类型和范围均以此为准。</summary>
        public OperatorDefinition Definition { get; }

        /// <summary>上一次成功提交时的参数副本，不与工程共享字典。</summary>
        private Dictionary<string, string> _baseline;

        /// <summary>当前界面输入，包括尚不合法的临时文本。</summary>
        private readonly Dictionary<string, string> _values;

        /// <summary>目标节点的稳定标识。</summary>
        public Guid NodeId { get { return Node.Id; } }

        /// <summary>当前值是否与基线不同；非法输入也属于待提交修改。</summary>
        public bool HasChanges { get { return !SameValues(_baseline, _values); } }

        /// <summary>当前参数的只读独立快照；外部不可通过返回值修改草稿。</summary>
        public IReadOnlyDictionary<string, string> Values
        {
            get
            {
                return new ReadOnlyDictionary<string, string>(
                    new Dictionary<string, string>(_values, StringComparer.Ordinal));
            }
        }

        #endregion

        #region 构造函数

        /// <summary>从已经校验的节点配置建立独立编辑基线。</summary>
        /// <param name="workflow">原流程实例。</param>
        /// <param name="node">被编辑节点。</param>
        /// <param name="definition">与节点类型对应的算子定义。</param>
        internal OperatorEditDraft(VisionWorkflow workflow, VisionOperatorNode node, OperatorDefinition definition)
        {
            Workflow = workflow;
            Node = node;
            Definition = definition;
            _baseline = new Dictionary<string, string>(node.Parameters, StringComparer.Ordinal);
            _values = new Dictionary<string, string>(_baseline, StringComparer.Ordinal);
        }

        #endregion

        #region 公共方法

        /// <summary>写入一个已声明的参数；允许暂时非法的文本，应用时统一校验。</summary>
        /// <param name="key">稳定参数键。</param>
        /// <param name="value">当前输入，数值使用不变区域语言格式。</param>
        /// <exception cref="ArgumentException">参数键未在算子定义中声明。</exception>
        public void SetValue(string key, string value)
        {
            // 1、参数键由算子定义决定，禁止通过 UI 增加未声明字段。
            if (!Definition.Parameters.Any(p => p.Key == key))
            {
                throw new ArgumentException("未知参数：" + key, nameof(key));
            }

            // 2、只修改草稿；不在输入每个字符时修改工程或调用执行器。
            _values[key] = value;
        }

        /// <summary>将草稿恢复为算子定义中的默认值，不立即提交。</summary>
        public void RestoreDefaults()
        {
            foreach (VisionParameterDefinition parameter in Definition.Parameters)
            {
                _values[parameter.Key] = parameter.DefaultValue;
            }
        }

        /// <summary>放弃未提交的修改，恢复上一次成功应用的基线。</summary>
        public void Revert()
        {
            _values.Clear();
            foreach (var pair in _baseline)
            {
                _values.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>检查当前输入是否满足全部参数定义，不改变草稿或工程。</summary>
        /// <returns>只读问题列表；空列表表示参数合法。</returns>
        public IReadOnlyList<string> Validate()
        {
            var issues = new List<string>();
            foreach (VisionParameterDefinition parameter in Definition.Parameters)
            {
                string value;
                if (!_values.TryGetValue(parameter.Key, out value) || !parameter.IsValid(value))
                {
                    issues.Add(parameter.Name + "（" + parameter.Key + "）：参数类型或范围不合法。");
                }
            }

            return issues.AsReadOnly();
        }

        #endregion

        #region 内部方法

        /// <summary>判断节点参数是否仍与打开草稿时的基线一致。</summary>
        /// <returns>原参数未被其他编辑操作修改时返回 true。</returns>
        internal bool MatchesCurrent()
        {
            return Node.Parameters != null && SameValues(_baseline, Node.Parameters);
        }

        /// <summary>生成待提交的独立字典，避免后续输入影响已应用配置。</summary>
        /// <returns>参数快照。</returns>
        internal Dictionary<string, string> CreateCandidate()
        {
            return new Dictionary<string, string>(_values, StringComparer.Ordinal);
        }

        /// <summary>提交成功后更新基线，使下一次取消只撤销新的未应用修改。</summary>
        internal void Accept()
        {
            _baseline = CreateCandidate();
        }

        #endregion

        #region 私有方法

        /// <summary>按稳定键和值比较两份参数，不依赖字典的枚举顺序。</summary>
        /// <param name="left">左侧参数。</param>
        /// <param name="right">右侧参数。</param>
        /// <returns>两份参数完全一致时返回 true。</returns>
        private static bool SameValues(IDictionary<string, string> left, IDictionary<string, string> right)
        {
            return left.Count == right.Count && left.All(pair =>
            {
                string value;
                return right.TryGetValue(pair.Key, out value) && string.Equals(pair.Value, value, StringComparison.Ordinal);
            });
        }

        #endregion
    }
}
