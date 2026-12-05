using System;

namespace FireflyLite.Hardware.DataAccess
{
    /// <summary>
    /// 工程量映射结果。保留原值、倍率、偏移和单位，避免页面各自换算。
    /// 不提供缓存或新鲜度承诺；时间是本机收到并完成换算的时刻。
    /// </summary>
    public sealed class RegisterEngineeringValue
    {
        /// <summary>
        /// 设备原始整数值（换算前）。
        /// </summary>
        public int RawValue { get; }

        /// <summary>
        /// 工程量：RawValue * Scale + Offset。
        /// </summary>
        public double Value { get; }

        /// <summary>
        /// 倍率。
        /// </summary>
        public double Scale { get; }

        /// <summary>
        /// 偏移。
        /// </summary>
        public double Offset { get; }

        /// <summary>
        /// 工程单位，例如 ℃、mm。可为空字符串。
        /// </summary>
        public string Unit { get; }

        /// <summary>
        /// 本机收到并完成换算的 UTC 时间。
        /// </summary>
        public DateTime ReceivedAtUtc { get; }

        /// <summary>
        /// 由寄存器客户端在读取成功后构造。非法映射会在提交设备前拒绝。
        /// </summary>
        internal RegisterEngineeringValue(int raw, double scale, double offset, string unit, DateTime received)
        {
            RawValue = raw;
            Scale = scale;
            Offset = offset;
            Unit = unit ?? string.Empty;
            ReceivedAtUtc = received;
            Value = raw * scale + offset;
            if (double.IsNaN(Value) || double.IsInfinity(Value))
            {
                throw new ArithmeticException("工程量换算超出有限数值范围");
            }
        }
    }
}
