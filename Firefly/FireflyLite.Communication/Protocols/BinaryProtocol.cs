using System;
using System.Collections.Generic;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Protocols
{
    /// <summary>
    /// 通用二进制协议
    /// <para>
    /// 通用的二进制协议实现，支持自定义消息格式。
    /// </para>
    /// <para>
    /// 特点：
    /// - 支持自定义消息头格式
    /// - 支持长度字段
    /// - 支持校验码（CRC16/CRC32）
    /// - 高效紧凑，适合性能要求高的场景
    /// </para>
    /// <para>
    /// 消息格式（可配置）：
    /// [起始标志][长度][消息ID][数据][校验码][结束标志]
    /// </para>
    /// <para>
    /// 使用场景：
    /// - 自定义设备协议
    /// - 高性能通信
    /// - 嵌入式设备通信
    /// - 振镜TCP/IP通信（金橙子EZCAD3）
    /// </para>
    /// </summary>
    public class BinaryProtocol : IProtocol
    {
        /// <summary>
        /// 协议设置
        /// <para>包含消息格式、校验算法等配置信息</para>
        /// </summary>
        private readonly BinaryProtocolSettings _settings;

        /// <summary>
        /// 编解码器
        /// <para>提供统一的编解码接口</para>
        /// </summary>
        private readonly BinaryProtocolCodec _codec;

        /// <summary>
        /// 编码器
        /// <para>负责将消息编码为字节数组</para>
        /// </summary>
        private readonly BinaryProtocolEncoder _encoder;

        /// <summary>
        /// 解码器
        /// <para>负责将字节数组解码为消息</para>
        /// </summary>
        private readonly BinaryProtocolDecoder _decoder;

        /// <summary>
        /// 协议名称
        /// </summary>
        public string Name => "Binary";

        /// <summary>
        /// 编解码器
        /// </summary>
        public IMessageCodec Codec => _codec;

        /// <summary>
        /// 编码器
        /// </summary>
        public IMessageEncoder Encoder => _encoder;

        /// <summary>
        /// 解码器
        /// </summary>
        public IMessageDecoder Decoder => _decoder;

        /// <summary>
        /// 协议版本
        /// </summary>
        public Version Version => new Version(1, 0, 0);

        /// <summary>
        /// 默认构造函数
        /// <para>
        /// 使用默认设置：
        /// - 起始标志：0xAA, 0x55
        /// - 结束标志：0x55, 0xAA
        /// - 长度字段：2字节（大端）
        /// - 校验算法：CRC16
        /// </para>
        /// </summary>
        public BinaryProtocol()
            : this(new BinaryProtocolSettings())
        {
            // 调用自定义构造函数，传入默认设置
        }

        /// <summary>
        /// 自定义构造函数
        /// </summary>
        /// <param name="settings">协议设置</param>
        public BinaryProtocol(BinaryProtocolSettings settings)
        {
            // 1. 参数校验：确保设置不为空
            _settings = (settings ?? throw new ArgumentNullException(nameof(settings))).Snapshot();

            // 2. 初始化编解码器
            _codec = new BinaryProtocolCodec(_settings);
            _encoder = new BinaryProtocolEncoder(_settings);
            _decoder = new BinaryProtocolDecoder(_settings);
        }


    }

    /// <summary>
    /// 二进制协议编解码器
    /// </summary>
    public class BinaryProtocolCodec : IMessageCodec
    {
        /// <summary>
        /// 编码器
        /// <para>负责将消息编码为字节数组</para>
        /// </summary>
        private readonly BinaryProtocolEncoder _encoder;

        /// <summary>
        /// 解码器
        /// <para>负责将字节数组解码为消息</para>
        /// </summary>
        private readonly BinaryProtocolDecoder _decoder;

        public BinaryProtocolCodec(BinaryProtocolSettings settings)
        {
            // 1. 初始化编码器和解码器，共享相同的设置
            _encoder = new BinaryProtocolEncoder(settings);
            _decoder = new BinaryProtocolDecoder(settings);
        }

        /// <summary>
        /// 编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public byte[] Encode<T>(T message)
        {
            // 委托给编码器进行编码
            return _encoder.Encode(message);
        }

        public T Decode<T>(byte[] data)
        {
            // 委托给解码器进行解码
            return _decoder.Decode<T>(data);
        }

        public System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data)
        {
            // 异步版本，在线程池中执行解码
            return System.Threading.Tasks.Task.Run(() => Decode<T>(data));
        }
    }

    /// <summary>
    /// 二进制协议编码器
    /// </summary>
    public class BinaryProtocolEncoder : IMessageEncoder
    {
        /// <summary>
        /// 协议设置
        /// <para>包含消息格式、校验算法等配置信息</para>
        /// </summary>
        private readonly BinaryProtocolSettings _settings;

        public BinaryProtocolEncoder(BinaryProtocolSettings settings)
        {
            // 1. 参数校验：确保设置不为空
            // 2. 保存协议设置快照
            _settings = (settings ?? throw new ArgumentNullException(nameof(settings))).Snapshot();
        }

        /// <summary>
        /// 编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public byte[] Encode<T>(T message)
        {
            // 检查消息类型，只支持 BinaryMessage
            if (message is BinaryMessage binaryMessage)
            {
                return EncodeMessage(binaryMessage);
            }
            throw new ArgumentException("不支持的类型，请使用BinaryMessage");
        }

        /// <summary>
        /// 异步编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public System.Threading.Tasks.Task<byte[]> EncodeAsync<T>(T message)
        {
            // 异步版本，在线程池中执行编码
            return System.Threading.Tasks.Task.Run(() => Encode(message));
        }

        /// <summary>
        /// 编码消息
        /// </summary>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        private byte[] EncodeMessage(BinaryMessage message)
        {
            // 1. 验证消息非空
            if (message == null) throw new ArgumentNullException(nameof(message));

            // 2. 创建数据列表
            var data = new List<byte>();

            // 3. 获取起始和结束标记
            var start = _settings.StartMarker ?? new byte[0];
            var end = _settings.EndMarker ?? new byte[0];

            // 4. 添加起始标记
            data.AddRange(start);

            // 5. 获取校验码长度
            var checksumLength = GetChecksumLength();

            // 6. 如果配置了长度字段，添加长度字段
            if (_settings.IncludeLengthField)
            {
                // 6.1 计算长度：消息ID(1) + 数据长度 + 校验码（可选） + 标记（可选）
                var length = checked(1 + (message.Data?.Length ?? 0)
                    + (_settings.LengthIncludesChecksum ? checksumLength : 0)
                    + (_settings.LengthIncludesMarkers ? start.Length + end.Length : 0));

                // 6.2 验证长度不超过字段可表示范围
                if ((_settings.LengthFieldSize == 1 && length > byte.MaxValue) ||
                    (_settings.LengthFieldSize == 2 && length > ushort.MaxValue))
                    throw new ArgumentOutOfRangeException(nameof(message), "数据超过长度字段可表示范围");

                // 6.3 添加长度字段（大端序）
                data.AddRange(GetLengthBytes(length));
            }

            // 7. 记录校验码插入位置（用于后续插入校验码）
            var checksumOffset = data.Count;

            // 8. 添加消息ID
            data.Add(message.MessageId);

            // 9. 添加数据载荷
            if (message.Data != null) data.AddRange(message.Data);

            // 10. 计算校验码（覆盖头部 + 消息ID + 数据，不包括校验码和结束标记）
            var checksum = CalculateChecksum(data.ToArray());

            // 11. 根据配置插入校验码
            if (_settings.ChecksumPosition == ChecksumPosition.BeforeData)
            {
                // 11.1 在数据之前插入校验码
                data.InsertRange(checksumOffset, checksum);
            }
            else if (_settings.ChecksumPosition == ChecksumPosition.AfterData)
            {
                // 11.2 在数据之后追加校验码
                data.AddRange(checksum);
            }
            else
            {
                // 11.3 不支持的校验码位置
                throw new ArgumentOutOfRangeException(nameof(_settings.ChecksumPosition));
            }

            // 12. 如果没有长度字段且结束标记非空，检查结束标记冲突
            if (!_settings.IncludeLengthField && end.Length > 0)
            {
                // 12.1 无转义的分隔符协议无法承载包含分隔符的任意字节
                // 连校验码、MessageId 和帧尾重叠组成的伪分隔符也必须检查
                var candidate = new List<byte>(data);
                candidate.AddRange(end);

                // 12.2 检查是否存在与结束标记冲突的序列
                for (int i = checksumOffset +
                    (_settings.ChecksumPosition == ChecksumPosition.BeforeData ? checksumLength : 0); i < data.Count; i++)
                {
                    bool collision = true;

                    // 12.2.1 检查是否存在与结束标记完全匹配的序列
                    for (int j = 0; j < end.Length; j++)
                        if (candidate[i + j] != end[j]) { collision = false; break; }

                    // 12.2.2 如果存在冲突，抛出异常
                    if (collision)
                        throw new ArgumentException("无长度字段的帧包含结束标记，必须启用长度字段或使用明确的转义协议", nameof(message));
                }
            }

            // 13. 添加结束标记
            data.AddRange(end);

            // 14. 返回编码后的字节数组
            return data.ToArray();
        }

        /// <summary>
        /// 将长度值转换为字节数组
        /// </summary>
        /// <param name="length">长度值</param>
        /// <returns>字节数组</returns>
        private byte[] GetLengthBytes(int length)
        {
            // 根据长度字段大小和字节序将整数转换为字节数组
            switch (_settings.LengthFieldSize)
            {
                case 1:
                    // 1字节：直接转换
                    return new[] { (byte)length };
                case 2:
                    // 2字节：根据大端序或小端序转换
                    if (_settings.LengthFieldBigEndian)
                    {
                        return new[] { (byte)((length >> 8) & 0xFF), (byte)(length & 0xFF) };
                    }
                    else
                    {
                        return new[] { (byte)(length & 0xFF), (byte)((length >> 8) & 0xFF) };
                    }
                case 4:
                    // 4字节：根据大端序或小端序转换
                    if (_settings.LengthFieldBigEndian)
                    {
                        return new[] { (byte)((length >> 24) & 0xFF), (byte)((length >> 16) & 0xFF), (byte)((length >> 8) & 0xFF), (byte)(length & 0xFF) };
                    }
                    else
                    {
                        return new[] { (byte)(length & 0xFF), (byte)((length >> 8) & 0xFF), (byte)((length >> 16) & 0xFF), (byte)((length >> 24) & 0xFF) };
                    }
                default:
                    throw new NotSupportedException("不支持的长度字段大小");
            }
        }

        /// <summary>
        /// 获取校验码长度
        /// </summary>
        /// <returns>校验码字节数</returns>
        private int GetChecksumLength()
        {
            // 根据校验算法类型返回校验码字节数
            switch (_settings.ChecksumType)
            {
                case ChecksumType.None:
                    // 无校验码
                    {
                        return 0;
                    }
                case ChecksumType.CRC16:
                case ChecksumType.XOR:
                case ChecksumType.Sum:
                    // 2字节校验码
                    {
                        return 2;
                    }
                case ChecksumType.CRC32:
                    // 4字节校验码
                    {
                        return 4;
                    }
                default:
                    // 未知类型，无校验码
                    {
                        return 0;
                    }
            }
        }

        /// <summary>
        /// 计算校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>校验码字节数组</returns>
        private byte[] CalculateChecksum(byte[] data)
        {
            // 根据校验算法类型计算校验码
            switch (_settings.ChecksumType)
            {
                case ChecksumType.CRC16:
                    // 计算 CRC16 校验码（2字节）
                    {
                        var crc16 = CalculateCrc16(data);
                        return new[] { (byte)(crc16 & 0xFF), (byte)((crc16 >> 8) & 0xFF) };
                    }
                case ChecksumType.CRC32:
                    // 计算 CRC32 校验码（4字节）
                    {
                        var crc32 = CalculateCrc32(data);
                        return new[] { (byte)(crc32 & 0xFF), (byte)((crc32 >> 8) & 0xFF), (byte)((crc32 >> 16) & 0xFF), (byte)((crc32 >> 24) & 0xFF) };
                    }
                case ChecksumType.XOR:
                    // 计算 XOR 校验码（2字节）
                    {
                        var xor = CalculateXor(data);
                        return new[] { (byte)(xor & 0xFF), (byte)((xor >> 8) & 0xFF) };
                    }
                case ChecksumType.Sum:
                    // 计算累加和校验码（2字节）
                    {
                        var sum = CalculateSum(data);
                        return new[] { (byte)(sum & 0xFF), (byte)((sum >> 8) & 0xFF) };
                    }
                default:
                    // 无校验码
                    {
                        return new byte[0];
                    }
            }
        }

        /// <summary>
        /// 计算CRC16校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>CRC16校验码</returns>
        private ushort CalculateCrc16(byte[] data)
        {
            // CRC16标准算法（Modbus RTU使用）
            ushort crc = 0xFFFF;  // 初始化CRC寄存器为0xFFFF
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];  // 将当前字节与CRC寄存器异或
                for (int j = 0; j < 8; j++)  // 处理每个字节的8位
                {
                    if ((crc & 0x0001) != 0)  // 检查最低位是否为1
                    {
                        crc >>= 1;  // 右移一位
                        crc ^= 0xA001;  // 与多项式0xA001异或（Modbus多项式）
                    }
                    else
                    {
                        crc >>= 1;  // 仅右移一位
                    }
                }
            }
            return crc;
        }

        /// <summary>
        /// 计算CRC32校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>CRC32校验码</returns>
        private uint CalculateCrc32(byte[] data)
        {
            // CRC32标准算法
            uint crc = 0xFFFFFFFF;  // 初始化CRC寄存器为0xFFFFFFFF
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];  // 将当前字节与CRC寄存器异或
                for (int j = 0; j < 8; j++)  // 处理每个字节的8位
                {
                    if ((crc & 0x00000001) != 0)  // 检查最低位是否为1
                    {
                        crc >>= 1;  // 右移一位
                        crc ^= 0xEDB88320;  // 与多项式0xEDB88320异或（IEEE 802.3多项式）
                    }
                    else
                    {
                        crc >>= 1;  // 仅右移一位
                    }
                }
            }
            return ~crc;  // 对结果取反（最终CRC值）
        }

        /// <summary>
        /// 计算XOR校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>XOR校验码</returns>
        private ushort CalculateXor(byte[] data)
        {
            // XOR校验：所有字节异或
            ushort xor = 0;  // 初始化为0
            foreach (var b in data)
            {
                xor ^= b;  // 将每个字节与当前结果异或
            }
            return xor;  // 返回最终的异或结果
        }

        /// <summary>
        /// 计算累加和校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>累加和校验码</returns>
        private ushort CalculateSum(byte[] data)
        {
            // 累加和校验：所有字节相加
            ushort sum = 0;  // 初始化为0
            foreach (var b in data)
            {
                sum += b;  // 将每个字节累加到总和中
            }
            return sum;  // 返回最终的累加和
        }
    }

    /// <summary>
    /// 二进制协议解码器
    /// </summary>
    public class BinaryProtocolDecoder : IDetailedMessageDecoder
    {
        /// <summary>
        /// 协议设置
        /// <para>包含消息格式、校验算法等配置信息</para>
        /// </summary>
        private readonly BinaryProtocolSettings _settings;

        public BinaryProtocolDecoder(BinaryProtocolSettings settings)
        {
            // 保存协议设置
            _settings = (settings ?? throw new ArgumentNullException(nameof(settings))).Snapshot();
        }

        /// <summary>
        /// 解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public T Decode<T>(byte[] data)
        {
            // 检查消息类型，只支持 BinaryMessage
            if (typeof(T) == typeof(BinaryMessage))
            {
                return (T)(object)DecodeMessage(data);
            }
            throw new ArgumentException("不支持的类型，请使用BinaryMessage");
        }

        /// <summary>
        /// 异步解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data)
        {
            // 异步版本，在线程池中执行解码
            return System.Threading.Tasks.Task.Run(() => Decode<T>(data));
        }

        /// <summary>
        /// 尝试解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="offset">偏移量</param>
        /// <param name="length">数据长度</param>
        /// <param name="message">解码后的消息</param>
        /// <param name="bytesConsumed">消耗的字节数</param>
        /// <returns>是否解码成功</returns>
        public bool TryDecode<T>(byte[] buffer, int offset, int length, out T message, out int bytesConsumed)
        {
            // 1. 调用 DecodeFrame 解码帧
            var result = DecodeFrame<T>(buffer, offset, length);

            // 2. 提取解码结果
            message = result.Message;
            bytesConsumed = result.BytesConsumed;

            // 3. 返回是否解码成功
            return result.Status == DecodeStatus.Complete;
        }

        public DecodeResult<T> DecodeFrame<T>(byte[] buffer, int offset, int length)
        {
            // 1. 验证缓冲区参数
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset)
                return new DecodeResult<T>(DecodeStatus.InvalidArguments, error: "无效的缓冲区窗口");

            // 2. 验证消息类型
            if (typeof(T) != typeof(BinaryMessage))
                return new DecodeResult<T>(DecodeStatus.UnsupportedType, error: "请使用 BinaryMessage");

            try
            {
                // 3. 尝试解码消息
                int consumed;
                var decoded = DecodeMessage(buffer, offset, length, out consumed);

                // 4. 返回解码成功结果
                return new DecodeResult<T>(DecodeStatus.Complete, (T)(object)decoded, consumed);
            }
            catch (IncompleteFrameException)
            {
                // 5. 数据不完整，需要更多数据
                return new DecodeResult<T>(DecodeStatus.NeedMoreData);
            }
            catch (ArgumentException ex)
            {
                // 6. 帧结构非法
                return new DecodeResult<T>(DecodeStatus.InvalidFrame, error: ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                // 7. 帧结构非法（如校验码不匹配）
                return new DecodeResult<T>(DecodeStatus.InvalidFrame, error: ex.Message);
            }
        }

        /// <summary>
        /// 解码消息（简化版本）
        /// </summary>
        /// <param name="data">字节数组</param>
        /// <returns>解码后的消息</returns>
        private BinaryMessage DecodeMessage(byte[] data)
        {
            // 1. 验证数据非空
            if (data == null) throw new ArgumentNullException(nameof(data));

            // 2. 调用完整版本解码消息
            int consumed;
            var message = DecodeMessage(data, 0, data.Length, out consumed);

            // 3. 验证消耗的字节数等于数据长度（不允许尾随数据）
            if (consumed != data.Length) throw new ArgumentException("整包解码不允许尾随数据，请使用 DecodeFrame 处理字节流", nameof(data));

            // 4. 返回解码后的消息
            return message;
        }

        /// <summary>
        /// 解码消息（完整版本）
        /// </summary>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="offset">偏移量</param>
        /// <param name="length">数据长度</param>
        /// <param name="bytesConsumed">消耗的字节数</param>
        /// <returns>解码后的消息</returns>
        private BinaryMessage DecodeMessage(byte[] buffer, int offset, int length, out int bytesConsumed)
        {
            // 1. 初始化消耗字节数
            bytesConsumed = 0;

            // 2. 验证缓冲区非空
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));

            // 3. 验证偏移和长度参数
            if (offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset)
                throw new ArgumentOutOfRangeException(nameof(length));

            // 4. 计算结束位置
            var end = offset + length;

            // 5. 初始化当前索引
            var index = offset;

            // 6. 获取起始和结束标记
            var startMarker = _settings.StartMarker ?? new byte[0];
            var endMarker = _settings.EndMarker ?? new byte[0];

            // 7. 验证起始标志
            for (int i = 0; i < Math.Min(length, startMarker.Length); i++)
            {
                if (buffer[index + i] != startMarker[i])
                {
                    throw new ArgumentException("起始标志不匹配");
                }
            }

            // 8. 检查数据是否包含完整的起始标志
            if (end - index < startMarker.Length) throw new IncompleteFrameException();

            // 9. 跳过起始标志
            index += startMarker.Length;

            // 10. 获取校验码长度
            var checksumLength = GetChecksumLength();

            // 11. 初始化数据体长度
            int bodyLength = 0;

            // 12. 如果配置了长度字段，读取长度字段
            if (_settings.IncludeLengthField)
            {
                // 12.1 检查数据是否包含完整的长度字段
                if (end - index < _settings.LengthFieldSize) throw new IncompleteFrameException();

                // 12.2 读取长度字段
                var declared = ReadLength(buffer, index);

                // 12.3 跳过长度字段
                index += _settings.LengthFieldSize;

                // 12.4 计算调整值（校验码和标记是否包含在长度字段中）
                var adjustment = (_settings.LengthIncludesChecksum ? checksumLength : 0L)
                    + (_settings.LengthIncludesMarkers ? (long)startMarker.Length + endMarker.Length : 0L);

                // 12.5 计算数据体长度
                var body = (long)declared - adjustment;

                // 12.6 验证数据体长度有效性
                if (body < 1 || body > int.MaxValue) throw new ArgumentException("无效数据长度");

                // 12.7 保存数据体长度
                bodyLength = (int)body;
            }

            // 13. 记录前缀结束位置（用于校验码计算）
            var prefixEnd = index;

            // 14. 初始化校验码偏移
            int checksumOffset = -1;

            // 15. 如果校验码在数据之前，读取校验码
            if (_settings.ChecksumPosition == ChecksumPosition.BeforeData)
            {
                // 15.1 记录校验码位置
                checksumOffset = index;

                // 15.2 检查数据是否包含完整的校验码
                if (end - index < checksumLength) throw new IncompleteFrameException();

                // 15.3 跳过校验码
                index += checksumLength;
            }
            else if (_settings.ChecksumPosition != ChecksumPosition.AfterData)
            {
                // 15.4 不支持的校验码位置
                throw new ArgumentOutOfRangeException(nameof(_settings.ChecksumPosition));
            }

            // 16. 记录数据体起始位置
            var bodyStart = index;

            // 17. 如果没有长度字段，通过结束标志确定数据体长度
            if (!_settings.IncludeLengthField)
            {
                // 17.1 查找结束标志位置
                var markerAt = FindEndMarker(buffer, index, end);

                // 17.2 如果未找到结束标志，数据不完整
                if (markerAt < 0) throw new IncompleteFrameException();

                // 17.3 计算数据体长度（排除校验码）
                bodyLength = markerAt - index
                    - (_settings.ChecksumPosition == ChecksumPosition.AfterData ? checksumLength : 0);
            }

            // 18. 验证数据体长度有效性
            if (bodyLength < 1) throw new ArgumentException("无效数据长度");

            // 19. 检查数据是否包含完整的数据体、校验码和结束标志
            if ((long)bodyLength + (_settings.ChecksumPosition == ChecksumPosition.AfterData ? checksumLength : 0)
                + endMarker.Length > end - index) throw new IncompleteFrameException();

            // 20. 读取消息ID
            var messageId = buffer[index++];

            // 21. 读取数据载荷
            var messageData = new byte[bodyLength - 1];
            Array.Copy(buffer, index, messageData, 0, messageData.Length);
            index += messageData.Length;

            // 22. 记录数据体结束位置
            var bodyEnd = index;

            // 23. 如果校验码在数据之后，读取校验码
            if (_settings.ChecksumPosition == ChecksumPosition.AfterData)
            {
                // 23.1 记录校验码位置
                checksumOffset = index;

                // 23.2 检查数据是否包含完整的校验码
                if (end - index < checksumLength) throw new IncompleteFrameException();

                // 23.3 跳过校验码
                index += checksumLength;
            }

            // 24. 检查数据是否包含完整的结束标志
            if (end - index < endMarker.Length) throw new IncompleteFrameException();

            // 25. 验证结束标志
            for (int i = 0; i < endMarker.Length; i++)
            {
                if (buffer[index + i] != endMarker[i])
                {
                    throw new ArgumentException("结束标志不匹配");
                }
            }

            // 26. 跳过结束标志
            index += endMarker.Length;

            // 27. 如果配置了校验码，验证校验码
            if (checksumLength > 0)
            {
                // 27.1 提取用于计算校验码的数据（前缀 + 数据体）
                var covered = new byte[prefixEnd - offset + bodyLength];
                Array.Copy(buffer, offset, covered, 0, prefixEnd - offset);
                Array.Copy(buffer, bodyStart, covered, prefixEnd - offset, bodyEnd - bodyStart);

                // 27.2 提取期望的校验码
                var expected = new byte[checksumLength];
                Array.Copy(buffer, checksumOffset, expected, 0, checksumLength);

                // 27.3 计算实际校验码并比较
                if (!CompareChecksum(expected, CalculateChecksum(covered)))
                {
                    throw new InvalidOperationException("校验码不匹配");
                }
            }

            // 28. 计算消耗的字节数
            bytesConsumed = index - offset;

            // 29. 返回解码后的消息
            return new BinaryMessage { MessageId = messageId, Data = messageData };
        }

        /// <summary>
        /// 读取长度字段
        /// </summary>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="index">起始索引</param>
        /// <returns>长度值</returns>
        private int ReadLength(byte[] buffer, int index)
        {
            // 根据长度字段大小和字节序读取长度值
            switch (_settings.LengthFieldSize)
            {
                case 1:
                    // 1. 1字节：直接读取
                    return buffer[index];
                case 2:
                    // 2. 2字节：根据大端序或小端序读取
                    if (_settings.LengthFieldBigEndian)
                    {
                        // 2.1 大端序：高位在前
                        return (buffer[index] << 8) | buffer[index + 1];
                    }
                    else
                    {
                        // 2.2 小端序：低位在前
                        return buffer[index] | (buffer[index + 1] << 8);
                    }
                case 4:
                    // 3. 4字节：根据大端序或小端序读取
                    if (_settings.LengthFieldBigEndian)
                    {
                        // 3.1 大端序
                        return (buffer[index] << 24) | (buffer[index + 1] << 16) | (buffer[index + 2] << 8) | buffer[index + 3];
                    }
                    else
                    {
                        // 3.2 小端序
                        return buffer[index] | (buffer[index + 1] << 8) | (buffer[index + 2] << 16) | (buffer[index + 3] << 24);
                    }
                default:
                    // 4. 不支持的长度字段大小
                    throw new NotSupportedException("不支持的长度字段大小");
            }
        }

        /// <summary>
        /// 查找结束标志
        /// </summary>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="startIndex">起始索引</param>
        /// <param name="length">数据长度</param>
        /// <returns>结束标志的索引，未找到返回-1</returns>
        private int FindEndMarker(byte[] buffer, int startIndex, int length)
        {
            // 1. 如果没有配置结束标志，返回整个长度
            if (_settings.EndMarker == null || _settings.EndMarker.Length == 0)
            {
                return length;
            }

            // 2. 在缓冲区中搜索结束标志
            for (int i = startIndex; i <= length - _settings.EndMarker.Length; i++)
            {
                bool match = true;

                // 2.1 逐字节比较
                for (int j = 0; j < _settings.EndMarker.Length; j++)
                {
                    if (buffer[i + j] != _settings.EndMarker[j])
                    {
                        match = false;
                        break;
                    }
                }

                // 2.2 如果找到匹配，返回位置
                if (match)
                {
                    return i;
                }
            }

            // 3. 未找到结束标志
            return -1;
        }

        /// <summary>
        /// 获取用于计算校验码的数据
        /// </summary>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="offset">起始偏移</param>
        /// <param name="endIndex">结束索引</param>
        /// <returns>用于计算校验码的数据</returns>
        private byte[] GetDataForChecksum(byte[] buffer, int offset, int endIndex)
        {
            // 提取用于计算校验码的数据（不包括校验码本身）
            var length = endIndex - offset;
            var data = new byte[length];
            Array.Copy(buffer, offset, data, 0, length);
            return data;
        }

        /// <summary>
        /// 计算校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>校验码字节数组</returns>
        private byte[] CalculateChecksum(byte[] data)
        {
            // 根据校验算法类型计算校验码
            switch (_settings.ChecksumType)
            {
                case ChecksumType.CRC16:
                    // 计算 CRC16 校验码（2字节）
                    {
                        var crc16 = CalculateCrc16(data);
                        return new[] { (byte)(crc16 & 0xFF), (byte)((crc16 >> 8) & 0xFF) };
                    }
                case ChecksumType.CRC32:
                    // 计算 CRC32 校验码（4字节）
                    {
                        var crc32 = CalculateCrc32(data);
                        return new[] { (byte)(crc32 & 0xFF), (byte)((crc32 >> 8) & 0xFF), (byte)((crc32 >> 16) & 0xFF), (byte)((crc32 >> 24) & 0xFF) };
                    }
                case ChecksumType.XOR:
                    // 计算 XOR 校验码（2字节）
                    {
                        var xor = CalculateXor(data);
                        return new[] { (byte)(xor & 0xFF), (byte)((xor >> 8) & 0xFF) };
                    }
                case ChecksumType.Sum:
                    // 计算累加和校验码（2字节）
                    {
                        var sum = CalculateSum(data);
                        return new[] { (byte)(sum & 0xFF), (byte)((sum >> 8) & 0xFF) };
                    }
                default:
                    // 无校验码
                    {
                        return new byte[0];
                    }
            }
        }

        /// <summary>
        /// 比较校验码
        /// </summary>
        /// <param name="expected">期望的校验码</param>
        /// <param name="calculated">计算的校验码</param>
        /// <returns>是否相等</returns>
        private bool CompareChecksum(byte[] expected, byte[] calculated)
        {
            // 比较两个校验码是否相等
            if (expected.Length != calculated.Length)
            {
                return false;
            }

            for (int i = 0; i < expected.Length; i++)
            {
                if (expected[i] != calculated[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 获取校验码长度
        /// </summary>
        /// <returns>校验码字节数</returns>
        private int GetChecksumLength()
        {
            // 根据校验算法类型返回校验码字节数
            switch (_settings.ChecksumType)
            {
                case ChecksumType.None:
                    // 无校验码
                    {
                        return 0;
                    }
                case ChecksumType.CRC16:
                case ChecksumType.XOR:
                case ChecksumType.Sum:
                    // 2字节校验码
                    {
                        return 2;
                    }
                case ChecksumType.CRC32:
                    // 4字节校验码
                    {
                        return 4;
                    }
                default:
                    // 未知类型，无校验码
                    {
                        return 0;
                    }
            }
        }

        /// <summary>
        /// 计算CRC16校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>CRC16校验码</returns>
        private ushort CalculateCrc16(byte[] data)
        {
            // CRC16标准算法（Modbus RTU使用）
            ushort crc = 0xFFFF;  // 初始化CRC寄存器为0xFFFF
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];  // 将当前字节与CRC寄存器异或
                for (int j = 0; j < 8; j++)  // 处理每个字节的8位
                {
                    if ((crc & 0x0001) != 0)  // 检查最低位是否为1
                    {
                        crc >>= 1;  // 右移一位
                        crc ^= 0xA001;  // 与多项式0xA001异或（Modbus多项式）
                    }
                    else
                    {
                        crc >>= 1;  // 仅右移一位
                    }
                }
            }
            return crc;
        }

        /// <summary>
        /// 计算CRC32校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>CRC32校验码</returns>
        private uint CalculateCrc32(byte[] data)
        {
            // CRC32标准算法
            uint crc = 0xFFFFFFFF;  // 初始化CRC寄存器为0xFFFFFFFF
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];  // 将当前字节与CRC寄存器异或
                for (int j = 0; j < 8; j++)  // 处理每个字节的8位
                {
                    if ((crc & 0x00000001) != 0)  // 检查最低位是否为1
                    {
                        crc >>= 1;  // 右移一位
                        crc ^= 0xEDB88320;  // 与多项式0xEDB88320异或（IEEE 802.3多项式）
                    }
                    else
                    {
                        crc >>= 1;  // 仅右移一位
                    }
                }
            }
            return ~crc;  // 对结果取反（最终CRC值）
        }

        /// <summary>
        /// 计算XOR校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>XOR校验码</returns>
        private ushort CalculateXor(byte[] data)
        {
            // XOR校验：所有字节异或
            ushort xor = 0;  // 初始化为0
            foreach (var b in data)
            {
                xor ^= b;  // 将每个字节与当前结果异或
            }
            return xor;  // 返回最终的异或结果
        }

        /// <summary>
        /// 计算累加和校验码
        /// </summary>
        /// <param name="data">数据</param>
        /// <returns>累加和校验码</returns>
        private ushort CalculateSum(byte[] data)
        {
            // 累加和校验：所有字节相加
            ushort sum = 0;  // 初始化为0
            foreach (var b in data)
            {
                sum += b;  // 将每个字节累加到总和中
            }
            return sum;  // 返回最终的累加和
        }
    }
}
