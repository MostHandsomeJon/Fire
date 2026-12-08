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
