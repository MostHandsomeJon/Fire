using System;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.DeviceSettings.Services
{
    /// <summary>
    /// 普通离线文档的单页编辑基线生命周期。
    /// 仅管理内存快照和回读身份，不访问文件、不绑定设备或正式保存流程。
    /// 由调用方在同一线程串行使用。
    /// </summary>
    internal sealed class OfflineDocumentEditBaseline
    {
        /// <summary>当前绑定的不可复用身份；清理后为空。</summary>
        private Binding _active;

        /// <summary>表示一次文档回读绑定的身份；即使资源名相同，重新绑定也产生不同实例。</summary>
        internal sealed class Binding
        {
            /// <summary>调用方提供的原始资源标识，按 Ordinal 比较。</summary>
            internal string ResourceId { get; }

            /// <summary>创建一次绑定身份；不保存实际文档内容。</summary>
            internal Binding(string resourceId)
            {
                ResourceId = resourceId;
            }
        }

        /// <summary>独立的原始文档快照。</summary>
        private JObject _original;

        /// <summary>独立的首次回读快照。</summary>
        private JObject _baseline;

        /// <summary>当前是否存在已建立的回读基线。</summary>
        internal bool IsBound => _active != null;

        /// <summary>
        /// 建立一次新绑定；仅在所有输入有效并完成拷贝后替换旧绑定。
        /// </summary>
        /// <param name="resourceId">普通文档标识，不进行大小写或空格归一化。</param>
        /// <param name="original">编辑前原始文档。</param>
        /// <param name="baseline">初始化完成后的首次回读值。</param>
        /// <returns>本次绑定身份，后续回读必须提供同一实例。</returns>
        internal Binding Begin(string resourceId, JObject original, JObject baseline)
        {
            if (string.IsNullOrWhiteSpace(resourceId)) throw new ArgumentException("缺少资源标识。", nameof(resourceId));
            if (original == null) throw new ArgumentNullException(nameof(original));
            if (baseline == null) throw new ArgumentNullException(nameof(baseline));

            // 1、先完成两个独立快照，失败时不覆盖既有绑定。
            var originalCopy = (JObject)original.DeepClone();
            var baselineCopy = (JObject)baseline.DeepClone();
            var binding = new Binding(resourceId);

            // 2、每次进入都使用新身份，避免相同名称的旧回读被接受。
            _original = originalCopy;
            _baseline = baselineCopy;
            _active = binding;
            return binding;
        }

        /// <summary>
        /// 从本次初始快照重新计算候选文档；无累积写回，失败不修改内部状态。
        /// </summary>
        /// <param name="binding">本次 Begin 返回的绑定身份。</param>
        /// <param name="resourceId">当前回读资源标识。</param>
        /// <param name="current">当前普通文档回读值。</param>
        /// <returns>独立候选文档，不是已保存的文档。</returns>
        internal JObject BuildCandidate(Binding binding, string resourceId, JObject current)
        {
            // 1、统一核对当前绑定身份，过期或跨文档回读均拒绝。
            RequireBinding(binding, resourceId);
            if (current == null) throw new ArgumentNullException(nameof(current));

            // 2、始终相对初始基线计算，不把上次候选当作新的原稿。
            // 恢复初始值时，未变化的默认属性不会残留在候选中。
            JObject patch = JsonDraftOverlay.BuildValuePatch(_baseline, current);
            // 3、普通文档的有损数组回读不得整体覆盖原文档中的不同数据。
            RejectLossyArrayReplacement(_original, _baseline, patch);
            return JsonDraftOverlay.Apply(_original, patch);
        }

        /// <summary>判断当前回读生成的候选文档是否与原始文档存在实际值差异。</summary>
        /// <param name="binding">当前有效绑定。</param>
        /// <param name="resourceId">原始文档标识。</param>
        /// <param name="current">当前回读快照。</param>
        /// <returns>候选文档与原始文档不相同时为 true；不表示文件已保存。</returns>
        /// <exception cref="InvalidOperationException">身份失效或无法生成符合现有覆盖规则的候选。</exception>
        /// <exception cref="ArgumentNullException">当前回读为空。</exception>
        internal bool HasDocumentChanges(Binding binding, string resourceId, JObject current)
        {
            // 复用完整候选计算及其保护规则；不把无效回读默认为无修改。
            var candidate = BuildCandidate(binding, resourceId, current);
            return !JToken.DeepEquals(_original, candidate);
        }

        /// <summary>取得原始文档的独立副本，用于普通离线文档的恢复展示。</summary>
        /// <param name="binding">当前有效绑定。</param>
        /// <param name="resourceId">原始文档标识。</param>
        /// <returns>原始文档快照副本；不写文件，不结束当前绑定。</returns>
        /// <exception cref="InvalidOperationException">绑定身份与当前文档不一致。</exception>
        internal JObject GetOriginalSnapshot(Binding binding, string resourceId)
        {
            RequireBinding(binding, resourceId);
            // 返回独立副本，防止恢复展示时外部修改污染原始文档。
            return (JObject)_original.DeepClone();
        }

        /// <summary>取得初始回读副本，用于恢复普通离线编辑器的初始展示值。</summary>
        /// <param name="binding">当前有效绑定。</param>
        /// <param name="resourceId">原始文档标识。</param>
        /// <returns>初始回读快照副本，不包含编辑后的候选变化。</returns>
        /// <exception cref="InvalidOperationException">绑定身份与当前文档不一致。</exception>
        internal JObject GetInitialReadbackSnapshot(Binding binding, string resourceId)
        {
            RequireBinding(binding, resourceId);
            // 回读基线可能包含原始文档缺失的默认字段，不能拿原稿替代初始回读。
            return (JObject)_baseline.DeepClone();
        }

        /// <summary>统一校验本次编辑绑定及文档标识。</summary>
        /// <param name="binding">调用方持有的绑定实例。</param>
        /// <param name="resourceId">调用方提供的原始标识。</param>
        /// <exception cref="InvalidOperationException">绑定为空、已失效或与文档标识不匹配。</exception>
        private void RequireBinding(Binding binding, string resourceId)
        {
            // 必须同时满足实例相同与 Ordinal 标识相同，禁止同名重开时复用旧身份。
            if (_active == null || !ReferenceEquals(_active, binding)
                || !string.Equals(_active.ResourceId, resourceId, StringComparison.Ordinal))
                throw new InvalidOperationException("回读身份与当前离线文档基线不一致。");
        }

        /// <summary>
        /// 检查普通离线文档中将被整体覆盖的数组属性。
        /// 原始值与初始回读不同则拒绝，不按索引或名称推测数组项身份。
        /// 这是保守的数组属性保护，不是通用 JSON 无损编辑保证。
        /// </summary>
        /// <param name="original">当前层原始对象。</param>
        /// <param name="baseline">当前层初始回读对象，可能为空。</param>
        /// <param name="patch">当前层变化补丁。</param>
        /// <exception cref="InvalidOperationException">发生无法确认无损的数组属性整体替换。</exception>
        private static void RejectLossyArrayReplacement(JObject original, JObject baseline, JObject patch)
        {
            foreach (JProperty property in patch.Properties())
            {
                JProperty source = original.Property(property.Name, StringComparison.Ordinal);
                if (source == null) continue;
                JToken initial = baseline?.Property(property.Name, StringComparison.Ordinal)?.Value;

                // 1、只检查已有原文档属性；新增属性不存在可被覆盖的原始数组数据。
                // 原值或初值为数组且二者不同，说明初始回读不足以证明整体替换无损。
                if ((source.Value is JArray || initial is JArray) &&
                    !JToken.DeepEquals(source.Value, initial))
                    throw new InvalidOperationException("数组属性与原始文档不一致，不能整体覆盖：" + source.Path);

                // 2、沿 Apply 的对象递归边界检查嵌套数组；其他类型的替换语义保持不变。
                if (source.Value is JObject sourceObject && property.Value is JObject patchObject)
                    RejectLossyArrayReplacement(sourceObject, initial as JObject, patchObject);
            }
        }

        /// <summary>清除当前绑定及两个快照，使此前所有回读身份失效。</summary>
        internal void Reset()
        {
            _active = null;
            _original = null;
            _baseline = null;
        }
    }
}
