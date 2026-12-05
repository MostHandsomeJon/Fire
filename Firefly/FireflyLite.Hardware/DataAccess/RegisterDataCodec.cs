using System;

namespace FireflyLite.Hardware.DataAccess
{
    /// <summary>
    /// 两个保持寄存器到 Int32 / Single 的编解码。
    /// 输入是设备返回的两个 ushort（每个寄存器高字节在前），再按 <see cref="RegisterByteOrder"/> 重排。
    /// </summary>
    public static class RegisterDataCodec
    {
        /// <summary>
        /// 把两个寄存器拼成有符号 32 位整数。
        /// </summary>
        /// <param name="first">起始地址上的寄存器。</param>
        /// <param name="second">下一地址上的寄存器。</param>
        /// <param name="order">设备线上字节序。</param>
        public static int ToInt32(ushort first, ushort second, RegisterByteOrder order)
        {
            // 先按每个寄存器内部的高字节在前展开成四字节。
            byte[] bytes =
            {
                (byte)(first >> 8),
                (byte)first,
                (byte)(second >> 8),
                (byte)second
            };

            switch (order)
            {
                case RegisterByteOrder.ABCD:
                    break;
                case RegisterByteOrder.CDAB:
                    bytes = new[] { bytes[2], bytes[3], bytes[0], bytes[1] };
                    break;
                case RegisterByteOrder.BADC:
                    bytes = new[] { bytes[1], bytes[0], bytes[3], bytes[2] };
                    break;
                case RegisterByteOrder.DCBA:
                    Array.Reverse(bytes);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(order));
            }

            return unchecked((bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3]);
        }

        /// <summary>
        /// 把两个寄存器按同一字节序解成 IEEE754 单精度浮点。
        /// </summary>
        public static float ToSingle(ushort first, ushort second, RegisterByteOrder order)
        {
            return BitConverter.ToSingle(BitConverter.GetBytes(ToInt32(first, second, order)), 0);
        }
    }
}
