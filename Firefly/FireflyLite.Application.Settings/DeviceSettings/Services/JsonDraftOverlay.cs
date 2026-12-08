using System;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.DeviceSettings.Services
{
    /// <summary>
    /// 普通离线 JSON 草稿的对象字段覆盖工具。
    /// 保留未出现在补丁中的对象字段，明确区分缺失属性与显式 null。
    /// 不读取或写入文件，不处理设备、不执行配置转换。
    /// </summary>
    internal static class JsonDraftOverlay
    {
        /// <summary>
        /// 根据原始对象和补丁生成独立草稿副本。
        /// 对象递归合并，数组作为整体值替换，其他值按补丁覆盖。
        /// </summary>
        /// <param name="original">原始草稿对象，不能为 null。</param>
        /// <param name="patch">要覆盖的属性集合，不能为 null。</param>
        /// <returns>独立的新对象；不会改变任何输入对象。</returns>
        /// <exception cref="ArgumentNullException">任一输入为空引用。</exception>
        internal static JObject Apply(JObject original, JObject patch)
        {
            if (original == null) throw new ArgumentNullException(nameof(original));
            if (patch == null) throw new ArgumentNullException(nameof(patch));

            // 1、先深拷贝原始对象，再修改副本；失败时原始草稿仍保持不变。
            var result = (JObject)original.DeepClone();
            OverlayObject(result, patch);
            return result;
        }

        /// <summary>
        /// 比较两个普通离线文档的回读快照，生成与 Apply 覆盖规则一致的值变化补丁。
        /// 不推断用户操作意图，不访问文件或设备，也不修改输入。
        /// </summary>
        /// <param name="baseline">初始回读快照。</param>
        /// <param name="current">当前回读快照。</param>
        /// <returns>仅包含新增或值变化的属性；完全相同时为空对象。</returns>
        /// <exception cref="ArgumentNullException">任一快照为空引用。</exception>
        /// <exception cref="InvalidOperationException">存在不能由覆盖补丁表达的属性删除。</exception>
        internal static JObject BuildValuePatch(JObject baseline, JObject current)
        {
            if (baseline == null) throw new ArgumentNullException(nameof(baseline));
            if (current == null) throw new ArgumentNullException(nameof(current));
            return CompareObjects(baseline, current);
        }

        /// <summary>逐层比较对象属性，保持精确名称和明确值语义。</summary>
        /// <param name="baseline">本层初始对象。</param>
        /// <param name="current">本层当前对象。</param>
        /// <returns>本层值变化的独立补丁对象。</returns>
        private static JObject CompareObjects(JObject baseline, JObject current)
        {
            // 1、覆盖补丁不支持删除属性；缺失不能解释成显式 null。
            // 发现删除时拒绝生成不完整补丁，由调用方另行处理。
            foreach (JProperty oldProperty in baseline.Properties())
            {
                if (current.Property(oldProperty.Name, StringComparison.Ordinal) == null)
                    throw new InvalidOperationException("属性删除不能由覆盖补丁表达：" + oldProperty.Path);
            }

            // 2、逐项比较当前快照。相同 Token 不提交，避免未变化的默认值覆盖原文档。
            var patch = new JObject();
            foreach (JProperty property in current.Properties())
            {
                JProperty previous = baseline.Property(property.Name, StringComparison.Ordinal);
                if (previous != null && JToken.DeepEquals(previous.Value, property.Value))
                    continue;

                // 3、同为对象时递归，只提交变化叶节点；不重复提交完整对象。
                if (previous?.Value is JObject oldObject && property.Value is JObject newObject)
                {
                    JObject nested = CompareObjects(oldObject, newObject);
                    if (nested.HasValues)
                        patch.Add(property.Name, nested);
                    continue;
                }

                // 4、新属性、显式 null、类型变化及已变化数组均复制为独立 Token。
                // 数组不做索引匹配；此补丁不能保证保留数组元素的未知扩展字段。
                patch.Add(property.Name, property.Value.DeepClone());
            }
            return patch;
        }

        /// <summary>在目标副本中逐层覆盖补丁显式包含的属性。</summary>
        /// <param name="target">待修改的独立对象副本。</param>
        /// <param name="patch">只读使用的补丁对象。</param>
        private static void OverlayObject(JObject target, JObject patch)
        {
            foreach (JProperty property in patch.Properties())
            {
                // 2、精确比较属性名，不归一化大小写，不删除未声明的字段。
                JProperty existing = target.Property(property.Name, StringComparison.Ordinal);
                var oldObject = existing?.Value as JObject;
                var newObject = property.Value as JObject;

                // 3、仅双方都是对象时递归。未知嵌套属性因此能保留原值。
                if (oldObject != null && newObject != null)
                {
                    OverlayObject(oldObject, newObject);
                    continue;
                }

                // 4、数组维持整体替换语义：不按索引或名称猜测条目身份。
                // 显式 null、空数组、标量与类型变化均按补丁原样覆盖。
                // 深拷贝输入 Token，避免草稿和回读对象共享可变子树。
                target[property.Name] = property.Value.DeepClone();
            }
        }
    }
}
