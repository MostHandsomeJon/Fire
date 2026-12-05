using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;
using FireflyLite.Communication.Sessions;

namespace FireflyLite.Hardware.DataAccess
{
    /// <summary>
    /// 设备层的薄适配：复用已有会话准入、校验和未知结果隔离，不创建连接、不缓存、不重试。
    /// 多个客户端共享 TCP 会话时必须共享同一个 <see cref="ModbusTcpEncoder"/>，避免各自从事务号 1 开始。
    /// </summary>
    public sealed class ModbusRegisterClient
    {
        /// <summary>
        /// 提交请求的委托。RTU / 单路 TCP / 多路 TCP 都落到会话的 SendAsync。
        /// </summary>
        private readonly Func<CommunicationRequest, CancellationToken, Task<CommunicationResponse>> _send;

        /// <summary>
        /// TCP 编码器。RTU 为 null，走 <see cref="ModbusRtuProtocol"/> 组帧。
        /// </summary>
        private readonly ModbusTcpEncoder _encoder;

        /// <summary>
        /// 内部构造。对外用 <see cref="ForRtu"/> / <see cref="ForTcp(CommunicationSession, ModbusTcpEncoder)"/>。
        /// </summary>
        private ModbusRegisterClient(
            Func<CommunicationRequest, CancellationToken, Task<CommunicationResponse>> send,
            ModbusTcpEncoder encoder)
        {
            if (send == null)
            {
                throw new ArgumentNullException(nameof(send));
            }

            _send = send;
            _encoder = encoder;
        }

        /// <summary>
        /// 绑定 RTU 会话。会话协议必须是 Modbus RTU。
        /// </summary>
        public static ModbusRegisterClient ForRtu(CommunicationSession session)
        {
            ValidateProtocol(session, SessionProtocolKind.ModbusRtu);
            return new ModbusRegisterClient(session.SendAsync, null);
        }

        /// <summary>
        /// 绑定单路 TCP 会话。编码器由调用方共享，保证事务号全局递增。
        /// </summary>
        public static ModbusRegisterClient ForTcp(CommunicationSession session, ModbusTcpEncoder sharedEncoder)
        {
            ValidateProtocol(session, SessionProtocolKind.ModbusTcp);
            if (sharedEncoder == null)
            {
                throw new ArgumentNullException(nameof(sharedEncoder));
            }

            return new ModbusRegisterClient(session.SendAsync, sharedEncoder);
        }

        /// <summary>
        /// 绑定多路复用 TCP 会话。同样要求共享编码器。
        /// </summary>
        public static ModbusRegisterClient ForTcp(MultiplexedTcpSession session, ModbusTcpEncoder sharedEncoder)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (sharedEncoder == null)
            {
                throw new ArgumentNullException(nameof(sharedEncoder));
            }

            return new ModbusRegisterClient(session.SendAsync, sharedEncoder);
        }

        /// <summary>
        /// 会话拆帧协议必须与访问器一致，禁止把 RTU 报文丢进 TCP 会话。
        /// </summary>
        private static void ValidateProtocol(CommunicationSession session, SessionProtocolKind expected)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (session.ProtocolKind != expected)
            {
                throw new ArgumentException("寄存器访问器与会话拆帧协议不匹配，禁止提交错误格式报文", nameof(session));
            }
        }

        /// <summary>
        /// 组装一次功能码请求。TCP 走 MBAP；RTU 目前支持读保持寄存器(03)和写单寄存器(06)。
        /// </summary>
        private CommunicationRequest Create(byte unit, byte function, byte[] data, TimeSpan timeout)
        {
            if (unit < 1 || unit > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(unit));
            }

            var id = Guid.NewGuid().ToString("N");
            if (_encoder != null)
            {
                var payload = _encoder.Encode(new ModbusTcpRequest
                {
                    UnitId = unit,
                    FunctionCode = (ModbusFunctionCode)function,
                    Data = data
                });
                return ModbusTcpRequests.Create(payload, id, timeout);
            }

            var address = (ushort)((data[0] << 8) | data[1]);
            var value = (ushort)((data[2] << 8) | data[3]);
            byte[] rtu = function == 3
                ? ModbusRtuProtocol.CreateReadHoldingRegisters(unit, address, value)
                : ModbusRtuProtocol.CreateWriteSingleRegister(unit, address, value);

            return new CommunicationRequest
            {
                RequestId = id,
                TargetAddress = unit.ToString(),
                Payload = rtu,
                Timeout = timeout,
                ResponseMatcher = bytes => ModbusRtuProtocol.ValidateResponse(rtu, bytes),
                ResponseErrorMatcher = bytes => ModbusRtuProtocol.GetExceptionResponse(rtu, bytes)
            };
        }

        /// <summary>
        /// 读保持寄存器。总预算覆盖全部块，单块最多 125 个；总数上限 4096，防止一次读取无限占用总线。
        /// </summary>
        public Task<RegisterReadBatch> ReadHoldingRegistersAsync(
            byte unit,
            ushort start,
            int count,
            TimeSpan timeout,
            CancellationToken token = default(CancellationToken))
        {
            return ReadHoldingRegistersAsync(unit, start, count, timeout, token, null);
        }

        /// <summary>
        /// 分块读取保持寄存器。每块证据入库后同步交付进度；回调异常同样附上已完成快照，不重试设备操作。
        /// </summary>
        /// <param name="progress">每块完成后回调。可为 null。</param>
        public async Task<RegisterReadBatch> ReadHoldingRegistersAsync(
            byte unit,
            ushort start,
            int count,
            TimeSpan timeout,
            CancellationToken token,
            Action<RegisterReadChunk> progress)
        {
            if (count < 1 || count > 4096 || (long)start + count > 65536)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout));
            }

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var chunks = new List<RegisterReadChunk>();
            try
            {
                for (int offset = 0; offset < count;)
                {
                    token.ThrowIfCancellationRequested();
                    var remaining = timeout - watch.Elapsed;
                    if (remaining.TotalMilliseconds < 1)
                    {
                        throw new TimeoutException("批量读取总预算已耗尽；已读取块不构成原子快照");
                    }

                    int length = Math.Min(125, count - offset);
                    ushort address = (ushort)(start + offset);
                    byte[] data =
                    {
                        (byte)(address >> 8),
                        (byte)address,
                        (byte)(length >> 8),
                        (byte)length
                    };

                    var response = await _send(Create(unit, 3, data, remaining), token).ConfigureAwait(false);
                    var values = new ushort[response.IsSuccess ? length : 0];
                    if (response.IsSuccess)
                    {
                        // RTU 数据从偏移 3 开始；TCP 带 MBAP，数据从偏移 9 开始。
                        int first = _encoder == null ? 3 : 9;
                        if (response.Data == null || response.Data.Length < first + length * 2)
                        {
                            throw new InvalidOperationException("已校验响应不包含预期寄存器，检查会话协议接线");
                        }

                        for (int i = 0; i < length; i++)
                        {
                            values[i] = (ushort)((response.Data[first + 2 * i] << 8) | response.Data[first + 2 * i + 1]);
                        }
                    }

                    chunks.Add(new RegisterReadChunk(address, length, values, response));
                    progress?.Invoke(chunks[chunks.Count - 1]);

                    // 最后一块没有下一次循环，回调后的取消/期限必须在这里检查；已经校验的块仍由 catch 保留。
                    token.ThrowIfCancellationRequested();
                    if ((progress != null || response.IsSuccess) && watch.Elapsed >= timeout)
                    {
                        throw new TimeoutException("批量读取总预算已耗尽，已校验的数据证据仍予保留");
                    }

                    if (!response.IsSuccess)
                    {
                        break;
                    }

                    offset += length;
                }

                token.ThrowIfCancellationRequested();

                // 普通失败响应保持原返回契约；成功结果交付不能越过整批期限。
                if (chunks.All(chunk => chunk.IsSuccess) && watch.Elapsed >= timeout)
                {
                    throw new TimeoutException("批量读取交付超期，已校验的数据证据仍予保留");
                }

                return new RegisterReadBatch(count, chunks);
            }
            catch (Exception error)
            {
                // 不包裹异常，不吞取消，不自动重发；局部准入失败/总超时同样携带前面已完成的证据。
                RegisterReadBatch.Preserve(error, new RegisterReadBatch(count, chunks));
                throw;
            }
        }

        /// <summary>
        /// 读两个寄存器并按字节序解成 Int32。不完整时抛异常，并在异常上保留部分证据。
        /// </summary>
        public async Task<int> ReadInt32Async(
            byte unit,
            ushort address,
            RegisterByteOrder order,
            TimeSpan timeout,
            CancellationToken token = default(CancellationToken))
        {
            ValidateOrder(order);
            var batch = await ReadHoldingRegistersAsync(unit, address, 2, timeout, token).ConfigureAwait(false);
            ThrowIfIncomplete(batch);
            return RegisterDataCodec.ToInt32(batch.Chunks[0].Registers[0], batch.Chunks[0].Registers[1], order);
        }

        /// <summary>
        /// 读两个寄存器并按字节序解成 Single。
        /// </summary>
        public async Task<float> ReadSingleAsync(
            byte unit,
            ushort address,
            RegisterByteOrder order,
            TimeSpan timeout,
            CancellationToken token = default(CancellationToken))
        {
            ValidateOrder(order);
            var batch = await ReadHoldingRegistersAsync(unit, address, 2, timeout, token).ConfigureAwait(false);
            ThrowIfIncomplete(batch);
            return RegisterDataCodec.ToSingle(batch.Chunks[0].Registers[0], batch.Chunks[0].Registers[1], order);
        }

        /// <summary>
        /// 读 Int32 后再按倍率、偏移换算成工程量。无效映射在提交设备前拒绝。
        /// </summary>
        public async Task<RegisterEngineeringValue> ReadEngineeringInt32Async(
            byte unit,
            ushort address,
            RegisterByteOrder order,
            double scale,
            double offset,
            string engineeringUnit,
            TimeSpan timeout,
            CancellationToken token = default(CancellationToken))
        {
            ValidateOrder(order);

            // 无效映射在提交前拒绝；不能读完设备后才发现配置不合法。
            if (double.IsNaN(scale) || double.IsInfinity(scale) || double.IsNaN(offset) || double.IsInfinity(offset))
            {
                throw new ArgumentOutOfRangeException(nameof(scale));
            }

            var batch = await ReadHoldingRegistersAsync(unit, address, 2, timeout, token).ConfigureAwait(false);
            ThrowIfIncomplete(batch);
            var chunk = batch.Chunks[0];
            return new RegisterEngineeringValue(
                RegisterDataCodec.ToInt32(chunk.Registers[0], chunk.Registers[1], order),
                scale,
                offset,
                engineeringUnit,
                chunk.ReceivedAtUtc.Value);
        }

        /// <summary>
        /// 显式写单个寄存器一次。不会重试、合并写入，也不会把取消解释为设备动作撤销。
        /// </summary>
        public Task<CommunicationResponse> WriteSingleRegisterAsync(
            byte unit,
            ushort address,
            ushort value,
            TimeSpan timeout,
            CancellationToken token = default(CancellationToken))
        {
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout));
            }

            token.ThrowIfCancellationRequested();
            return _send(
                Create(
                    unit,
                    6,
                    new[]
                    {
                        (byte)(address >> 8),
                        (byte)address,
                        (byte)(value >> 8),
                        (byte)value
                    },
                    timeout),
                token);
        }

        /// <summary>
        /// 批量未完整成功时抛异常，并把已完成块挂到异常上。
        /// </summary>
        private static void ThrowIfIncomplete(RegisterReadBatch batch)
        {
            if (batch.IsComplete)
            {
                return;
            }

            var error = new InvalidOperationException("寄存器读取失败", batch.Chunks.LastOrDefault()?.Error);
            RegisterReadBatch.Preserve(error, batch);
            throw error;
        }

        /// <summary>
        /// 字节序必须是已定义的枚举值。
        /// </summary>
        private static void ValidateOrder(RegisterByteOrder order)
        {
            if (!Enum.IsDefined(typeof(RegisterByteOrder), order))
            {
                throw new ArgumentOutOfRangeException(nameof(order));
            }
        }
    }
}
