using System;
using System.Collections.Generic;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Protocols
{
    /// <summary>
    /// 串行Modbus TCP请求适配
    /// <para>
    /// 与CommunicationSession的frameExtractor参数配合使用。
    /// </para>
    /// <para>
    /// 标准 CommunicationSession 适配会拒绝同连接内已使用事务号，成功断开后重置。
    /// 编码器本身不管理连接；单独使用编解码器或自定义拆帧接线时须自行管理事务生命周期。
    /// </para>
    /// <para>
    /// 职责：
    /// - 创建Modbus TCP请求对象
    /// - 从接收缓冲区提取完整响应帧
    /// - 验证请求和响应的事务ID匹配
    /// - 识别异常响应
    /// </para>
    /// </summary>
    public static class ModbusTcpRequests
    {
        /// <summary>
        /// 创建Modbus TCP通信请求
        /// </summary>
        /// <param name="encodedRequest">已编码的Modbus TCP请求帧</param>
        /// <param name="requestId">请求唯一标识</param>
        /// <param name="timeout">超时时间</param>
        /// <param name="priority">优先级（数值越小优先级越高）</param>
        /// <returns>通信请求对象</returns>
        public static CommunicationRequest Create(byte[] encodedRequest, string requestId, TimeSpan timeout, int priority = 0)
        {
            // 1. 验证请求帧头
            ValidateHeader(encodedRequest);

            // 2. 克隆请求帧（避免修改调用方数据）
            var request = (byte[])encodedRequest.Clone();

            // 3. 创建通信请求对象
            return new CommunicationRequest
            {
                RequestId = requestId,
                Payload = request,
                Timeout = timeout,
                Priority = priority,
                TargetAddress = request[6].ToString(),
                ResponseMatcher = response => Matches(request, response),
                ResponseErrorMatcher = response => ExceptionResponse(request, response)
            };
        }

        /// <summary>
        /// 从接收缓冲区提取完整Modbus TCP响应帧
        /// </summary>
        /// <param name="buffer">接收缓冲区（会修改）</param>
        /// <param name="request">对应的请求帧（可为null，用于主动消息）</param>
        /// <param name="frame">提取出的完整帧</param>
        /// <returns>成功提取返回 true，否则返回 false</returns>
        public static bool TryExtractResponseFrame(List<byte> buffer, byte[] request, out byte[] frame)
        {
            // 1. 验证缓冲区非空
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            // 2. 初始化输出参数
            frame = null;

            // 3. 检查最小帧长度（MBAP头6字节）
            if (buffer.Count < 6)
            {
                return false;
            }

            // 4. 读取MBAP长度字段（大端序）
            var length = (buffer[4] << 8) | buffer[5];

            // 5. 验证MBAP头有效性
            if (buffer[2] != 0 || buffer[3] != 0 || length < 2 || length > 254)
            {
                throw new ArgumentException("无效MBAP头，无法确认TCP帧边界");
            }

            // 6. 计算总帧长度
            var total = 6 + length;

            // 7. 检查数据是否完整
            if (buffer.Count < total)
            {
                return false;
            }

            // 8. 提取完整帧
            frame = buffer.GetRange(0, total).ToArray();

            // 9. 完整但结构非法的响应应报告DecodeError，而不是无限等待
            new ModbusTcpDecoder().Decode<ModbusTcpResponse>(frame);

            // 10. 从缓冲区中移除已提取的帧
            buffer.RemoveRange(0, total);

            // 11. 返回成功
            return true;
        }

        /// <summary>
        /// 验证Modbus TCP帧头是否有效
        /// </summary>
        /// <param name="frame">待验证的帧</param>
        /// <exception cref="ArgumentNullException">frame 为 null</exception>
        /// <exception cref="ArgumentException">帧头无效</exception>
        private static void ValidateHeader(byte[] frame)
        {
            if (frame == null)
            {
                throw new ArgumentNullException(nameof(frame));
            }
            if (frame.Length < 8 || frame.Length > 260 || frame[2] != 0 || frame[3] != 0 ||
                ((frame[4] << 8) | frame[5]) != frame.Length - 6)
            {
                throw new ArgumentException("无效Modbus TCP帧头或长度");
            }
        }

        /// <summary>
        /// 检查请求和响应是否属于同一事务
        /// </summary>
        /// <param name="request">请求帧</param>
        /// <param name="response">响应帧</param>
        /// <returns>属于同一事务返回 true，否则返回 false</returns>
        private static bool SameTransaction(byte[] request, byte[] response)
        {
            if (response == null)
            {
                return false;
            }
            try
            {
                ValidateHeader(response);
            }
            catch (ArgumentException)
            {
                return false;
            }
            return request[0] == response[0] && request[1] == response[1] && request[6] == response[6];
        }

        /// <summary>
        /// 将Modbus TCP帧转换为RTU格式进行校验
        /// <para>
        /// 常用功能码的PDU语义与RTU相同，复用完整校验，避免维护两套寄存器数量/写入回显规则。
        /// </para>
        /// </summary>
        /// <param name="tcp">Modbus TCP帧</param>
        /// <returns>RTU格式帧（带CRC）</returns>
        private static byte[] AsRtu(byte[] tcp)
        {
            // 1. 创建RTU格式数组（去掉MBAP头6字节，保留PDU）
            var rtu = new byte[tcp.Length - 4];

            // 2. 复制PDU数据（从偏移6开始）
            Array.Copy(tcp, 6, rtu, 0, tcp.Length - 6);

            // 3. 计算并追加CRC校验码
            ModbusRtuProtocol.AppendCrc(rtu);

            // 4. 返回RTU格式帧
            return rtu;
        }
        public static bool Matches(byte[] request, byte[] response)
        {
            // 1. 验证请求帧头
            ValidateHeader(request);

            // 2. 验证事务匹配和响应合法性
            return SameTransaction(request, response) && ModbusRtuProtocol.ValidateResponse(AsRtu(request), AsRtu(response));
        }
        public static Exception ExceptionResponse(byte[] request, byte[] response)
        {
            // 1. 验证请求帧头
            ValidateHeader(request);

            // 2. 如果事务匹配，返回异常响应；否则返回null
            return SameTransaction(request, response)
                ? ModbusRtuProtocol.GetExceptionResponse(AsRtu(request), AsRtu(response)) : null;
        }
    }

    /// <summary>
    /// Modbus TCP协议实现
    /// <para>
    /// 实现Modbus TCP协议，用于以太网通信。
    /// </para>
    /// <para>
    /// 特点：
    /// - 基于TCP/IP，可靠性高
    /// - 使用MBAP头代替设备地址
    /// - 不需要CRC校验（TCP保证可靠性）
    /// - 支持常用功能码
    /// </para>
    /// <para>
    /// 消息格式：
    /// [事务ID(2)][协议ID(2)][长度(2)][单元ID(1)][功能码(1)][数据...]
    /// </para>
    /// <para>
    /// MBAP头说明：
    /// - 事务ID(2字节)：请求/响应配对标识
    /// - 协议ID(2字节)：Modbus协议固定为0
    /// - 长度(2字节)：后续字节数（单元ID+功能码+数据）
    /// - 单元ID(1字节)：从站地址
    /// </para>
    /// <para>
    /// 支持的功能码：
    /// - 0x01: 读取线圈
    /// - 0x02: 读取离散输入
    /// - 0x03: 读取保持寄存器
    /// - 0x04: 读取输入寄存器
    /// - 0x05: 写入单个线圈
    /// - 0x06: 写入单个寄存器
    /// - 0x0F: 写入多个线圈
    /// - 0x10: 写入多个寄存器
    /// </para>
    /// <para>
    /// 使用场景：
    /// - PLC以太网通信
    /// - 工业以太网设备
    /// - TCP/IP Modbus设备
    /// </para>
    /// </summary>
    public class ModbusTcpProtocol : IProtocol
    {
        /// <summary>
        /// 编解码器
        /// <para>提供统一的编解码接口</para>
        /// </summary>
        private readonly ModbusTcpCodec _codec;

        /// <summary>
        /// 编码器
        /// <para>负责将请求编码为Modbus TCP格式</para>
        /// </summary>
        private readonly ModbusTcpEncoder _encoder;

        /// <summary>
        /// 解码器
        /// <para>负责将Modbus TCP响应解码为对象</para>
        /// </summary>
        private readonly ModbusTcpDecoder _decoder;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ModbusTcpProtocol()
        {
            // 1. 初始化编解码器
            _codec = new ModbusTcpCodec();
            _encoder = new ModbusTcpEncoder();
            _decoder = new ModbusTcpDecoder();
        }

        /// <summary>
        /// 协议名称
        /// </summary>
        public string Name => "Modbus-TCP";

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
    }

    /// <summary>
    /// Modbus TCP编解码器
    /// </summary>
    public class ModbusTcpCodec : IMessageCodec
    {
        /// <summary>
        /// 编码器
        /// <para>负责将请求编码为Modbus TCP格式</para>
        /// </summary>
        private readonly ModbusTcpEncoder _encoder;

        /// <summary>
        /// 解码器
        /// <para>负责将Modbus TCP响应解码为对象</para>
        /// </summary>
        private readonly ModbusTcpDecoder _decoder;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ModbusTcpCodec()
        {
            // 1. 初始化编码器和解码器
            _encoder = new ModbusTcpEncoder();
            _decoder = new ModbusTcpDecoder();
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

        /// <summary>
        /// 解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public T Decode<T>(byte[] data)
        {
            // 委托给解码器进行解码
            return _decoder.Decode<T>(data);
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
    }

    /// <summary>
    /// Modbus TCP编码器
    /// </summary>
    public class ModbusTcpEncoder : IMessageEncoder
    {
        /// <summary>
        /// 事务ID计数器
        /// <para>用于自动分配事务ID，每次编码后递增</para>
        /// </summary>
        private ushort _transactionId = 0;

        /// <summary>
        /// 事务ID同步锁
        /// <para>用于保护事务ID的并发访问</para>
        /// </summary>
        private readonly object _transactionGate = new object();

        /// <summary>
        /// 编码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="message">要编码的消息</param>
        /// <returns>编码后的字节数组</returns>
        public byte[] Encode<T>(T message)
        {
            // 检查消息类型，只支持 ModbusTcpRequest
            if (message is ModbusTcpRequest request)
            {
                return EncodeRequest(request);
            }
            throw new ArgumentException("不支持的类型");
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
        /// 编码Modbus TCP请求
        /// </summary>
        /// <param name="request">Modbus TCP请求</param>
        /// <returns>编码后的字节数组</returns>
        private byte[] EncodeRequest(ModbusTcpRequest request)
        {
            // 1. 验证请求非空
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            // 2. 克隆数据载荷
            var payload = request.Data == null ? new byte[0] : (byte[])request.Data.Clone();

            // 3. 验证数据长度不超过252字节
            if (payload.Length > 252)
            {
                throw new ArgumentException("Modbus PDU不能超过253字节", nameof(request));
            }

            // 4. 获取事务ID
            var transactionId = request.TransactionId;

            // 5. 兼容旧约定：0表示自动分配；不修改调用方请求。自动ID在1..65535间回绕
            if (transactionId == 0)
            {
                lock (_transactionGate)
                {
                    _transactionId = _transactionId == ushort.MaxValue ? (ushort)1 : (ushort)(_transactionId + 1);
                    transactionId = _transactionId;
                }
            }

            // 6. 创建数据列表
            var data = new List<byte>();

            // 7. 构建MBAP头（7字节）
            data.Add((byte)(transactionId >> 8));
            data.Add((byte)transactionId);
            data.Add(0x00); // 协议ID高字节（Modbus协议固定为0）
            data.Add(0x00); // 协议ID低字节

            // 8. PDU长度 = 单元ID(1) + 功能码(1) + 数据长度
            var pduLength = 2 + payload.Length;
            data.Add((byte)((pduLength >> 8) & 0xFF)); // 长度高字节
            data.Add((byte)(pduLength & 0xFF));        // 长度低字节

            // 9. 单元ID（从站地址）
            data.Add(request.UnitId);

            // 10. 功能码
            data.Add((byte)request.FunctionCode);

            // 11. 数据
            if (payload.Length > 0)
            {
                data.AddRange(payload);
            }

            // 12. 返回编码后的字节数组
            return data.ToArray();
        }
    }

    /// <summary>
    /// Modbus TCP解码器
    /// </summary>
    public class ModbusTcpDecoder : IDetailedMessageDecoder
    {
        public DecodeResult<T> DecodeFrame<T>(byte[] buffer, int offset, int length)
        {
            // 1. 验证缓冲区参数
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset)
                return new DecodeResult<T>(DecodeStatus.InvalidArguments, error: "无效的缓冲区窗口");

            // 2. 验证消息类型
            if (typeof(T) != typeof(ModbusTcpResponse))
                return new DecodeResult<T>(DecodeStatus.UnsupportedType, error: "请使用 ModbusTcpResponse");

            // 3. 验证协议ID（Modbus协议固定为0）
            if ((length > 2 && buffer[offset + 2] != 0) || (length > 3 && buffer[offset + 3] != 0))
                return new DecodeResult<T>(DecodeStatus.InvalidFrame, error: "协议 ID 必须为 0");

            // 4. 检查最小帧长度（MBAP头6字节）
            if (length < 6) return new DecodeResult<T>(DecodeStatus.NeedMoreData);

            // 5. 读取MBAP长度字段（大端序）
            int declared = (buffer[offset + 4] << 8) | buffer[offset + 5];

            // 6. 验证长度字段有效性（2-254字节）
            if (declared < 2 || declared > 254)
                return new DecodeResult<T>(DecodeStatus.InvalidFrame, error: "无效 MBAP 长度");

            // 7. 检查数据是否完整
            if (length < 6 + declared) return new DecodeResult<T>(DecodeStatus.NeedMoreData);

            // 8. 复制完整帧数据
            var frame = new byte[6 + declared];
            Array.Copy(buffer, offset, frame, 0, frame.Length);

            // 9. 尝试解码响应帧
            try
            {
                return new DecodeResult<T>(DecodeStatus.Complete, (T)(object)DecodeResponse(frame), frame.Length);
            }
            catch (ArgumentException ex)
            {
                // 9.1 帧结构非法，返回无效帧状态
                return new DecodeResult<T>(DecodeStatus.InvalidFrame, error: ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                // 9.2 帧结构非法，返回无效帧状态
                return new DecodeResult<T>(DecodeStatus.InvalidFrame, error: ex.Message);
            }
        }

        /// <summary>
        /// 解码消息
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">要解码的字节数组</param>
        /// <returns>解码后的消息</returns>
        public T Decode<T>(byte[] data)
        {
            // 检查消息类型，只支持 ModbusTcpResponse
            if (typeof(T) == typeof(ModbusTcpResponse))
            {
                return (T)(object)DecodeResponse(data);
            }
            throw new ArgumentException("不支持的类型");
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
            // 1. 初始化输出参数
            message = default(T);
            bytesConsumed = 0;

            // 2. 验证缓冲区参数和消息类型
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length ||
                length > buffer.Length - offset || typeof(T) != typeof(ModbusTcpResponse)) 
            {
                return false;
            }

            try
            {
                // 3. 检查最小帧长度：MBAP头(7字节) + 功能码(1字节)
                if (length < 8)
                {
                    message = default(T);
                    bytesConsumed = 0;
                    return false;
                }

                // 4. 检查协议ID（Modbus协议固定为0）
                if (buffer[offset + 2] != 0x00 || buffer[offset + 3] != 0x00)
                {
                    message = default(T);
                    bytesConsumed = 0;
                    return false;
                }

                // 5. 获取PDU长度（大端序）
                var pduLength = (ushort)((buffer[offset + 4] << 8) | buffer[offset + 5]);
                if (pduLength < 2 || pduLength > 254)
                {
                    return false;
                }

                // 6. Length字段已经包含UnitId；其前方只有6字节
                var totalLength = 6 + pduLength;

                // 7. 检查数据是否完整
                if (length < totalLength)
                {
                    message = default(T);
                    bytesConsumed = 0;
                    return false;
                }

                // 8. 复制完整帧数据
                var data = new byte[totalLength];
                Array.Copy(buffer, offset, data, 0, totalLength);

                // 9. 解码响应
                var response = DecodeResponse(data);
                message = (T)(object)response;
                bytesConsumed = totalLength;

                // 10. 返回解码成功
                return true;
            }
            catch
            {
                // 11. 解码失败，返回默认值
                message = default(T);
                bytesConsumed = 0;
                return false;
            }
        }

        /// <summary>
        /// 解码Modbus TCP响应
        /// </summary>
        /// <param name="data">字节数组</param>
        /// <returns>Modbus TCP响应对象</returns>
        private ModbusTcpResponse DecodeResponse(byte[] data)
        {
            // 1. 验证数据非空
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // 2. 检查最小帧长度
            if (data.Length < 8)
            {
                throw new ArgumentException("数据长度不足");
            }

            // 3. 提取并验证MBAP长度字段
            var declaredLength = (data[4] << 8) | data[5];
            if (data[2] != 0 || data[3] != 0 || declaredLength < 2 || declaredLength > 254 ||
                data.Length != 6 + declaredLength)
            {
                throw new ArgumentException("无效的Modbus TCP头或长度", nameof(data));
            }

            // 4. 验证响应PDU格式
            ValidateResponsePdu(data);

            // 5. 解析MBAP头
            var response = new ModbusTcpResponse
            {
                TransactionId = (ushort)((data[0] << 8) | data[1]), // 事务ID（大端序）
                UnitId = data[6],  // 单元ID
                FunctionCode = (ModbusFunctionCode)data[7] // 功能码
            };

            // 6. 检查异常码（功能码最高位为1表示异常）
            if (((byte)response.FunctionCode & 0x80) != 0)
            {
                // 6.1 提取异常码
                response.ExceptionCode = (ModbusExceptionCode)data[8];
            }
            else
            {
                // 6.2 提取数据（去除MBAP头7字节和功能码1字节）
                var dataLength = data.Length - 8;
                if (dataLength > 0)
                {
                    response.Data = new byte[dataLength];
                    Array.Copy(data, 8, response.Data, 0, dataLength);
                }
            }

            // 7. 返回响应对象
            return response;
        }

        private static void ValidateResponsePdu(byte[] frame)
        {
            // 1. 获取功能码
            var function = frame[7];

            // 2. 检查是否为异常响应（功能码最高位为1）
            if ((function & 0x80) != 0)
            {
                // 2.1 异常响应必须包含一个非零异常码
                if (frame.Length != 9 || frame[8] == 0)
                    throw new ArgumentException("异常响应必须包含一个非零异常码");
                return;
            }

            // 3. 根据功能码验证响应格式
            switch (function)
            {
                // 3.1 读取功能码（0x01-0x04）：验证字节数和帧长度
                case 1: case 2: case 3: case 4:
                    if (frame.Length < 9 || frame[8] == 0 || frame[8] > 250 || frame.Length != 9 + frame[8] ||
                        ((function == 3 || function == 4) && frame[8] % 2 != 0))
                        throw new ArgumentException("读取响应的字节数或帧长度无效");
                    break;

                // 3.2 写入功能码（0x05, 0x06, 0x0F, 0x10）：验证响应长度为12字节
                case 5: case 6: case 15: case 16:
                    if (frame.Length != 12)
                    {
                        throw new ArgumentException("写入响应长度必须为12字节");
                    }

                    // 3.2.1 写线圈（0x05）验证响应值
                    if (function == 5 && !((frame[10] == 0 && frame[11] == 0) || (frame[10] == 255 && frame[11] == 0)))
                    {
                        throw new ArgumentException("写线圈响应值无效");
                    }
                    break;

                // 3.3 未知扩展功能码：保留原始数据，交由专用协议适配验证
                default:
                    // 3.3.1 功能码不能为0
                    if (function == 0)
                    {
                        throw new ArgumentException("功能码不能为0");
                    }
                    break;
            }
        }
    }
}
