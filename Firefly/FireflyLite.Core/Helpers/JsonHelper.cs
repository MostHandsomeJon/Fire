using Newtonsoft.Json;
using System;

namespace FireflyLite.Core.Helpers
{
    /// <summary>
    /// JSON 序列化/反序列化辅助类
    /// </summary>
    public static class JsonHelper
    {
        private static readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
            DateTimeZoneHandling = DateTimeZoneHandling.Local
        };

        /// <summary>
        /// 序列化对象为 JSON 字符串
        /// </summary>
        public static string Serialize<T>(T obj)
        {
            if (obj == null)
                return string.Empty;

            return JsonConvert.SerializeObject(obj, _settings);
        }

        /// <summary>
        /// 从 JSON 字符串反序列化对象
        /// </summary>
        public static T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return default(T);

            return JsonConvert.DeserializeObject<T>(json, _settings);
        }

        /// <summary>
        /// 尝试从 JSON 字符串反序列化对象
        /// </summary>
        public static bool TryDeserialize<T>(string json, out T result)
        {
            try
            {
                result = Deserialize<T>(json);
                return true;
            }
            catch
            {
                result = default(T);
                return false;
            }
        }
    }
}
