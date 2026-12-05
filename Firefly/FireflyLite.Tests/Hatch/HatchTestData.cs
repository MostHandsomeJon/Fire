using System;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 测试用的构造辅助。只生成配置，不包含断言。
    /// </summary>
    internal static class HatchTestData
    {
        /// <summary>
        /// 生成一份已启用、指定类型的配置。其余参数为默认值。
        /// </summary>
        public static HatchSettings Enabled(HatchType type)
        {
            HatchSettings settings = new HatchSettings();
            settings.Enabled = true;
            settings.Type = type;
            return settings;
        }

        /// <summary>
        /// 生成一个确定性的 ID，便于断言。
        /// </summary>
        public static Guid Id(int number)
        {
            return new Guid(number, 0, 0, new byte[8]);
        }
    }
}
