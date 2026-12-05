namespace FireflyLite.Hardware.DataAccess
{
    /// <summary>
    /// 寄存器数据字节序。只描述设备线上四个字节的排列，与 MBAP/长度字段的大小端无关。
    /// 名称按线上先后顺序：A=最高字节，D=最低字节。
    /// </summary>
    public enum RegisterByteOrder
    {
        /// <summary>
        /// 大端：A B C D。
        /// </summary>
        ABCD,

        /// <summary>
        /// 字交换：C D A B。
        /// </summary>
        CDAB,

        /// <summary>
        /// 字节交换：B A D C。
        /// </summary>
        BADC,

        /// <summary>
        /// 小端：D C B A。
        /// </summary>
        DCBA
    }
}
