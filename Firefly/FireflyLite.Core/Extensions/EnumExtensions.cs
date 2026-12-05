using System;
using System.ComponentModel;

namespace FireflyLite.Core.Extensions
{
    /// <summary>
    /// 枚举扩展方法
    /// </summary>
    public static class EnumExtensions
    {
        /// <summary>
        /// 获取枚举值的描述特性
        /// </summary>
        public static string GetDescription(this Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            if (field == null)
                return value.ToString();

            var attribute = (DescriptionAttribute)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));
            return attribute?.Description ?? value.ToString();
        }

        /// <summary>
        /// 尝试从描述文本获取枚举值
        /// </summary>
        public static bool TryParseFromDescription<T>(string description, out T result) where T : struct
        {
            foreach (var field in typeof(T).GetFields())
            {
                var attribute = (DescriptionAttribute)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));
                if (attribute?.Description == description)
                {
                    result = (T)field.GetValue(null);
                    return true;
                }
            }

            result = default(T);
            return false;
        }
    }
}
