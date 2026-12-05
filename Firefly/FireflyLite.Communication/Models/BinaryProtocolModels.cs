namespace FireflyLite.Communication.Models
{
    /// <summary>
    /// 校验类型枚举
    /// </summary>
    public enum ChecksumType
    {
        /// <summary>
        /// 无校验
        /// </summary>
        None,

        /// <summary>
        /// CRC16校验
        /// </summary>
        CRC16,

        /// <summary>
        /// CRC32校验
        /// </summary>
        CRC32,

        /// <summary>
        /// XOR校验
        /// </summary>
        XOR,

        /// <summary>
        /// 累加和校验
        /// </summary>
        Sum
    }

    /// <summary>
    /// 校验码位置枚举
    /// </summary>
    public enum ChecksumPosition
    {
        /// <summary>
        /// 数据之前
        /// </summary>
        BeforeData,

        /// <summary>
        /// 数据之后
        /// </summary>
        AfterData
    }

    /// <summary>
    /// 二进制协议设置
    /// <para>
    /// 用于配置二进制协议的编码/解码参数。
    /// </para>
    /// </summary>
    public class BinaryProtocolSettings
    {
        /// <summary>
        /// 起始标志
        /// <para>消息帧的起始标记字节数组</para>
        /// </summary>
        public byte[] StartMarker { get; set; }

        /// <summary>
        /// 结束标志
        /// <para>消息帧的结束标记字节数组</para>
        /// </summary>
        public byte[] EndMarker { get; set; }

        /// <summary>
        /// 是否包含长度字段
        /// <para>消息帧中是否包含数据长度字段</para>
        /// </summary>
        public bool IncludeLengthField { get; set; } = true;

        /// <summary>
        /// 长度字段大小
        /// <para>长度字段占用的字节数（1/2/4字节）</para>
        /// </summary>
        public int LengthFieldSize { get; set; } = 2;

        /// <summary>
        /// 长度字段是否大端序
        /// <para>true: 大端序（高位在前）, false: 小端序（低位在前）</para>
        /// </summary>
        public bool LengthFieldBigEndian { get; set; } = true;

        /// <summary>
        /// 校验类型
        /// <para>使用的校验算法</para>
        /// </summary>
        public ChecksumType ChecksumType { get; set; } = ChecksumType.CRC16;

        /// <summary>
        /// 校验码位置
        /// <para>校验码相对于数据的位置</para>
        /// </summary>
        public ChecksumPosition ChecksumPosition { get; set; } = ChecksumPosition.AfterData;

        /// <summary>
        /// 长度字段是否包含校验码
        /// <para>true: 长度字段包含校验码长度, false: 不包含</para>
        /// </summary>
        public bool LengthIncludesChecksum { get; set; } = false;

        /// <summary>
        /// 长度字段是否包含起始/结束标志
        /// <para>true: 长度字段包含起始/结束标志长度, false: 不包含</para>
        /// </summary>
        public bool LengthIncludesMarkers { get; set; } = false;

        /// <summary>
        /// 创建设置快照
        /// <para>
        /// 创建当前设置的深拷贝，防止外部修改影响内部状态。
        /// </para>
        /// </summary>
        /// <returns>设置的深拷贝</returns>
        internal BinaryProtocolSettings Snapshot()
        {
            // 1. 验证长度字段大小（必须是1、2或4字节）
            if (LengthFieldSize != 1 && LengthFieldSize != 2 && LengthFieldSize != 4)
            {
                 throw new System.ArgumentOutOfRangeException(nameof(LengthFieldSize));
            }   
            
            // 2. 验证校验类型和校验码位置是否为有效的枚举值
            if (!System.Enum.IsDefined(typeof(ChecksumType), ChecksumType) || !System.Enum.IsDefined(typeof(ChecksumPosition), ChecksumPosition))
            {
                throw new System.ArgumentException("无效的二进制协议校验配置");
            }

            // 3. 使用 MemberwiseClone 创建浅拷贝
            var copy = (BinaryProtocolSettings)MemberwiseClone();

            // 4. 深拷贝起始标志（如果存在）
            copy.StartMarker = StartMarker == null ? null : (byte[])StartMarker.Clone();

            // 5. 深拷贝结束标志（如果存在）
            copy.EndMarker = EndMarker == null ? null : (byte[])EndMarker.Clone();

            // 6. 返回深拷贝
            return copy;
        }
    }

    /// <summary>
    /// 二进制消息
    /// <para>
    /// 通用二进制协议的消息结构。
    /// </para>
    /// </summary>
    public class BinaryMessage
    {
        /// <summary>
        /// 消息ID
        /// <para>用于标识消息类型或序列号</para>
        /// </summary>
        public byte MessageId { get; set; }

        /// <summary>
        /// 数据
        /// <para>消息的实际数据内容</para>
        /// </summary>
        public byte[] Data { get; set; }

        /// <summary>
        /// 扩展属性
        /// <para>用于存储消息的自定义属性</para>
        /// </summary>
        public object ExtendedProperties { get; set; }
    }
}
