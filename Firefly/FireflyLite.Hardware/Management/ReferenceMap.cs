using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Hardware.Management
{
    /// <summary>
    /// 通用内存引用集合。统一字典操作实现，不解释业务键、对象状态或生命周期。
    /// 每个集合实例独立持有数据；调用者负责参数校验及重复键策略。
    /// </summary>
    internal sealed class ReferenceMap
    {
        /// <summary>按原始字符串进行精确匹配的并发集合。</summary>
        private readonly ConcurrentDictionary<string, object> _entries =
            new ConcurrentDictionary<string, object>(StringComparer.Ordinal);

        /// <summary>尝试增加新键及引用，不覆盖已有条目。</summary>
        /// <param name="key">已由调用方校验的键。</param>
        /// <param name="value">非空引用。</param>
        /// <returns>新增成功时返回 true。</returns>
        public bool TryAdd(string key, object value)
        {
            // 使用单次原子操作，不拆分为查询和新增。
            return _entries.TryAdd(key, value);
        }

        /// <summary>按原始键保存引用；同键覆盖，不释放原引用。</summary>
        /// <param name="key">已由调用方校验的键。</param>
        /// <param name="value">非空引用。</param>
        public void Set(string key, object value)
        {
            _entries[key] = value;
        }

        /// <summary>按键及引用类型查询；未命中或类型不符时返回 null。</summary>
        /// <typeparam name="T">查询的引用类型。</typeparam>
        /// <param name="key">已由调用方校验的键。</param>
        /// <returns>原引用或 null。</returns>
        public T Get<T>(string key) where T : class
        {
            // 使用一次查询，避免额外的存在性检查。
            object value;
            return _entries.TryGetValue(key, out value) ? value as T : null;
        }

        /// <summary>生成指定类型的独立引用数组；不承诺元素本身不可变。</summary>
        /// <typeparam name="T">筛选的引用类型。</typeparam>
        /// <returns>本次查询的匹配引用数组，不保留集合枚举器。</returns>
        public IReadOnlyList<T> Snapshot<T>() where T : class
        {
            // 保留原有数组快照契约及重复引用，不按对象身份去重。
            return _entries.Values.OfType<T>().ToArray();
        }

        /// <summary>解除键与引用的关联，不释放引用对象。</summary>
        /// <param name="key">已由调用方校验的键。</param>
        /// <returns>移除成功时返回 true。</returns>
        public bool Remove(string key)
        {
            return _entries.TryRemove(key, out _);
        }

        /// <summary>查询当前集合是否含有对应键，不作为后续操作的原子保证。</summary>
        /// <param name="key">已由调用方校验的键。</param>
        /// <returns>查询时存在对应键则为 true。</returns>
        public bool Contains(string key)
        {
            return _entries.ContainsKey(key);
        }
    }
}
