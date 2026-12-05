using System;
using System.Collections.Generic;
using FireflyLite.Communication.Core;

namespace FireflyLite.Communication.Protocols
{
    /// <summary>
    /// Modbus RTU ADU 编码和完整响应校验
    /// <para>
    /// 提供完整的 Modbus RTU 协议实现，包括：
    /// - 请求帧生成（带 CRC）
    /// - 响应帧验证（CRC、长度、功能码、回显）
    /// - 异常响应识别
    /// - 从接收缓冲区提取完整帧
    /// </para>
    /// <para>
    /// 注意：调用方必须先从串口字节流拆出完整帧。
    /// 串口接收事件不能把一次读取直接当作完整帧。
    /// </para>
    /// </summary>
    public static class ModbusRtuProtocol
    {
        /// <summary>
        /// 从指定窗口解析首个响应，不扫描跳帧、不修改缓冲。
        /// Complete 包括有效协议异常响应，调用方仍须用 GetExceptionResponse 区分业务结果。
        /// </summary>
        public static DecodeResult<byte[]> DecodeResponseFrame(byte[] buffer, int offset, int length, byte[] request)
        {
            // 1. 验证缓冲区参数和请求帧有效性
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset
                || request == null || request.Length < 8 || request.Length > 256 || !HasValidCrc(request)
                || request[0] < 1 || request[0] > 247)
            {
                return new DecodeResult<byte[]>(DecodeStatus.InvalidArguments, error: "无效窗口或 RTU 请求");
            }    

            // 2. 获取请求功能码
            byte function = request[1];

            // 3. 验证功能码是否为支持的类型
            if (function != 1 && function != 2 && function != 3 && function != 4 && function != 5 && function != 6
                && function != 15 && function != 16)
            {
                return new DecodeResult<byte[]>(DecodeStatus.UnsupportedFrame, error: "未支持的 RTU 功能码");
            }

            // 4. 提取请求中的数量字段
            int quantity = (request[4] << 8) | request[5];

            // 5. 根据功能码验证请求帧结构
            bool validRequest;
            if (function <= 4)
            {
                // 5.1 读取功能码：帧长度8字节，数量范围验证
                validRequest = request.Length == 8 && quantity >= 1 && quantity <= (function <= 2 ? 2000 : 125);
            }
            else if (function == 5)
            {
                // 5.2 写单个线圈：帧长度8字节，值必须为0或0xFF00
                validRequest = request.Length == 8 && (quantity == 0 || quantity == 0xFF00);
            }
            else if (function == 6)
            {
                // 5.3 写单个寄存器：帧长度8字节
                validRequest = request.Length == 8;
            }
            else
            {
                // 5.4 写多个线圈/寄存器：验证数量范围和字节数字段
                int expected = function == 15 ? (quantity + 7) / 8 : quantity * 2;
                validRequest = quantity >= 1 && quantity <= (function == 15 ? 1968 : 123)
                    && request.Length >= (function == 15 ? 10 : 11) && request[6] == expected && request.Length == 9 + expected;
            }

            // 6. 如果请求帧结构无效，返回错误
            if (!validRequest) 
            {
                return new DecodeResult<byte[]>(DecodeStatus.InvalidArguments, error: "RTU 请求结构无效");
            }
            // 7. 如果长度为0，需要更多数据
            if (length == 0) 
            {
                return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
            }

            // 8. 验证从站地址是否匹配
            if (buffer[offset] != request[0])
            {
                return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "从站地址不匹配");
            }   

            // 9. 检查最小帧长度（至少包含从站地址和功能码）
            if (length < 2) 
            {
                return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
            }
            // 10. 检查是否为异常响应（功能码最高位为1）
            bool exception = buffer[offset + 1] == (byte)(function | 0x80);

            // 11. 验证功能码是否匹配（正常响应或异常响应）
            if (!exception && buffer[offset + 1] != function)
            {
                return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "功能码不匹配");
            }    
            // 12. 根据功能码和异常状态计算帧长度
            int size;
            if (exception)
            {
                // 12.1 异常响应：固定5字节（从站地址+异常功能码+异常码+CRC）
                size = 5;
            }
            else if (function <= 4)
            {
                // 12.2 读取功能码：需要字节数字段确定长度
                if (length < 3) 
                {
                    return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
                }
                int count = buffer[offset + 2];

                // 12.2.1 验证字节数有效性
                if (count < 1 || count > 250 || (function >= 3 && count % 2 != 0))
                {
                    return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "响应字节数无效");
                }

                // 12.2.2 验证字节数与请求数量是否匹配
                if (count != (function <= 2 ? (quantity + 7) / 8 : quantity * 2))
                {
                    return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "响应字节数与请求数量不匹配");
                }    

                // 12.2.3 计算总帧长度（字节数+5字节头）
                size = count + 5;
            }
            else
            {
                // 12.3 写功能码：固定8字节（回显请求）
                size = 8;
            }

            // 13. 检查数据是否完整
            if (length < size) 
            {
                return new DecodeResult<byte[]>(DecodeStatus.NeedMoreData);
            }

            // 14. 提取完整帧
            var frame = new byte[size];
            Array.Copy(buffer, offset, frame, 0, size);

            // 15. 验证CRC校验码
            if (!HasValidCrc(frame)) 
            {
                return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "CRC 不匹配");
            }

            // 16. 验证响应内容与请求是否匹配
            if (exception ? GetExceptionResponse(request, frame) == null : !ValidateResponse(request, frame))
            {
                return new DecodeResult<byte[]>(DecodeStatus.InvalidFrame, error: "响应内容与请求不匹配");
            }

            // 17. 返回解码成功结果
            return new DecodeResult<byte[]>(DecodeStatus.Complete, frame, size);
        }

        /// <summary>
        /// 创建读取保持寄存器请求帧
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量（1-125）</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateReadHoldingRegisters(byte slaveId, ushort startAddress, ushort quantity)
        {
            // 参数验证：从站地址必须在 1-247 范围内
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }
            // 参数验证：读取数量必须在 1-125 范围内
            if (quantity == 0 || quantity > 125)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "读取数量必须在 1-125 范围内");
            }

            // 构建请求帧：从站地址 + 功能码(0x03) + 起始地址(2字节，大端序) + 数量(2字节，大端序) + CRC(2字节)
            var frame = new byte[] { slaveId, 0x03, (byte)(startAddress >> 8), (byte)startAddress,
                (byte)(quantity >> 8), (byte)quantity, 0, 0 };
            // 计算并追加 CRC 校验码
            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建读取输入寄存器请求帧 (功能码 0x04)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量（1-125）</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateReadInputRegisters(byte slaveId, ushort startAddress, ushort quantity)
        {
            // 1. 验证从站地址
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }

            // 2. 验证读取数量
            if (quantity == 0 || quantity > 125)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "读取数量必须在 1-125 范围内");
            }

            // 3. 构建请求帧
            var frame = new byte[] { slaveId, 0x04, (byte)(startAddress >> 8), (byte)startAddress,
                (byte)(quantity >> 8), (byte)quantity, 0, 0 };

            // 4. 计算并追加 CRC 校验码
            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建读取线圈状态请求帧 (功能码 0x01)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量（1-2000）</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateReadCoils(byte slaveId, ushort startAddress, ushort quantity)
        {
            // 1. 验证从站地址
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }

            // 2. 验证读取数量
            if (quantity == 0 || quantity > 2000)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "读取数量必须在 1-2000 范围内");
            }

            // 3. 构建请求帧
            var frame = new byte[] { slaveId, 0x01, (byte)(startAddress >> 8), (byte)startAddress,
                (byte)(quantity >> 8), (byte)quantity, 0, 0 };

            // 4. 计算并追加 CRC 校验码
            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建读取离散输入请求帧 (功能码 0x02)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量（1-2000）</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateReadDiscreteInputs(byte slaveId, ushort startAddress, ushort quantity)
        {
            // 1. 验证从站地址
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }

            // 2. 验证读取数量
            if (quantity == 0 || quantity > 2000)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "读取数量必须在 1-2000 范围内");
            }

            // 3. 构建请求帧
            var frame = new byte[] { slaveId, 0x02, (byte)(startAddress >> 8), (byte)startAddress,
                (byte)(quantity >> 8), (byte)quantity, 0, 0 };

            // 4. 计算并追加 CRC 校验码
            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建写单个线圈请求帧 (功能码 0x05)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="address">线圈地址</param>
        /// <param name="value">写入值（true=0xFF00, false=0x0000）</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateWriteSingleCoil(byte slaveId, ushort address, bool value)
        {
            // 1. 验证从站地址
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }

            // 2. Modbus 规范：ON = 0xFF00, OFF = 0x0000
            ushort coilValue = value ? (ushort)0xFF00 : (ushort)0x0000;

            // 3. 构建请求帧
            var frame = new byte[] { slaveId, 0x05, (byte)(address >> 8), (byte)address,
                (byte)(coilValue >> 8), (byte)coilValue, 0, 0 };

            // 4. 计算并追加 CRC 校验码
            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建写单个寄存器请求帧 (功能码 0x06)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">写入值</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateWriteSingleRegister(byte slaveId, ushort address, ushort value)
        {
            // 1. 验证从站地址
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }

            // 2. 构建请求帧
            var frame = new byte[] { slaveId, 0x06, (byte)(address >> 8), (byte)address,
                (byte)(value >> 8), (byte)value, 0, 0 };

            // 3. 计算并追加 CRC 校验码
            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建写多个寄存器请求帧 (功能码 0x10)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="startAddress">起始地址</param>
        /// <param name="values">写入值数组</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateWriteMultipleRegisters(byte slaveId, ushort startAddress, ushort[] values)
        {
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }
            if (values == null || values.Length == 0 || values.Length > 123)
            {
                throw new ArgumentOutOfRangeException(nameof(values), "写入数量必须在 1-123 范围内");
            }

            // 计算数据字节数：每个寄存器占 2 字节
            int byteCount = values.Length * 2;
            // 计算帧长度：从站地址(1) + 功能码(1) + 起始地址(2) + 数量(2) + 字节数(1) + 数据(N) + CRC(2)
            var frame = new byte[9 + byteCount];

            // 填充帧头
            frame[0] = slaveId;
            frame[1] = 0x10;
            frame[2] = (byte)(startAddress >> 8);
            frame[3] = (byte)startAddress;
            frame[4] = (byte)(values.Length >> 8);
            frame[5] = (byte)values.Length;
            frame[6] = (byte)byteCount;

            // 填充数据（大端序：高位在前）
            for (int i = 0; i < values.Length; i++)
            {
                frame[7 + i * 2] = (byte)(values[i] >> 8);
                frame[8 + i * 2] = (byte)values[i];
            }

            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 创建写多个线圈请求帧 (功能码 0x0F)
        /// </summary>
        /// <param name="slaveId">从站地址（1-247）</param>
        /// <param name="startAddress">起始地址</param>
        /// <param name="values">写入值数组</param>
        /// <returns>完整的 Modbus RTU 帧（包含 CRC）</returns>
        public static byte[] CreateWriteMultipleCoils(byte slaveId, ushort startAddress, bool[] values)
        {
            if (slaveId == 0 || slaveId > 247)
            {
                throw new ArgumentOutOfRangeException(nameof(slaveId), "从站地址必须在 1-247 范围内");
            }
            if (values == null || values.Length == 0 || values.Length > 1968)
            {
                throw new ArgumentOutOfRangeException(nameof(values), "写入数量必须在 1-1968 范围内");
            }

            // 计算需要的字节数：每 8 个线圈占用 1 字节
            int byteCount = (values.Length + 7) / 8;
            // 计算帧长度：从站地址(1) + 功能码(1) + 起始地址(2) + 数量(2) + 字节数(1) + 数据(N) + CRC(2)
            var frame = new byte[9 + byteCount];

            // 填充帧头
            frame[0] = slaveId;
            frame[1] = 0x0F;
            frame[2] = (byte)(startAddress >> 8);
            frame[3] = (byte)startAddress;
            frame[4] = (byte)(values.Length >> 8);
            frame[5] = (byte)values.Length;
            frame[6] = (byte)byteCount;

            // 填充数据（按位填充：每个字节包含 8 个线圈状态）
            for (int i = 0; i < values.Length; i++)
            {
                int byteIndex = i / 8;
                int bitIndex = i % 8;
                if (values[i])
                {
                    frame[7 + byteIndex] |= (byte)(1 << bitIndex);
                }
            }

            AppendCrc(frame);
            return frame;
        }

        /// <summary>
        /// 验证响应帧是否匹配请求
        /// </summary>
        /// <param name="request">请求帧</param>
        /// <param name="response">响应帧</param>
        /// <returns>验证通过返回 true，否则返回 false</returns>
        public static bool ValidateResponse(byte[] request, byte[] response)
        {
            // 基本验证：参数不能为空
            if (request == null || response == null)
            {
                return false;
            }
            // 验证请求帧：长度至少 8 字节且 CRC 正确
            if (request.Length < 8 || !HasValidCrc(request))
            {
                return false;
            }
            // 验证响应帧：长度至少 5 字节且 CRC 正确
            if (response.Length < 5 || !HasValidCrc(response))
            {
                return false;
            }
            // 验证从站地址必须匹配
            if (request[0] != response[0])
            {
                return false;
            }

            // 获取功能码
            var function = request[1];
            // 验证功能码必须匹配
            if (response[1] != function)
            {
                return false;
            }

            // 根据功能码验证响应结构
            switch (function)
            {
                case 0x01: // 读取线圈状态
                case 0x02: // 读取离散输入
                case 0x03: // 读取保持寄存器
                case 0x04: // 读取输入寄存器
                    // 请求帧长度必须为 8 字节
                    if (request.Length != 8)
                    {
                        return false;
                    }

                    // 提取读取数量
                    int quantity = (request[4] << 8) | request[5];
                    if (quantity < 1)
                    {
                        return false;
                    }

                    // 计算响应数据字节数
                    // 0x01/0x02: 读取的是位，按字节计算
                    // 0x03/0x04: 读取的是寄存器，每个寄存器 2 字节
                    int count = function <= 0x02 ? (quantity + 7) / 8 : quantity * 2;

                    // 验证响应长度：字节数字段 + 数据(N) + CRC(2) + 从站地址(1) + 功能码(1)
                    return response[2] == count && response.Length == count + 5;

                case 0x05: // 写单个线圈
                case 0x06: // 写单个寄存器
                    // 请求帧长度必须为 8 字节
                    if (request.Length != 8)
                    {
                        return false;
                    }
                    // 响应帧长度必须为 8 字节（回显请求）
                    if (response.Length != 8)
                    {
                        return false;
                    }
                    // 验证回显：前 6 字节必须与请求相同
                    for (int i = 0; i < 6; i++)
                    {
                        if (response[i] != request[i])
                        {
                            return false;
                        }
                    }
                    return true;

                case 0x0F: // 写多个线圈
                case 0x10: // 写多个寄存器
                    // 请求帧长度验证：必须为 9 + 字节数
                    int writeQuantity = (request[4] << 8) | request[5];
                    int writeByteCount = function == 0x0F ? (writeQuantity + 7) / 8 : writeQuantity * 2;
                    if (writeQuantity < 1 || writeQuantity > (function == 0x0F ? 1968 : 123)
                        || request.Length < (function == 0x0F ? 10 : 11)
                        || request[6] != writeByteCount || request.Length != 9 + writeByteCount)
                    {
                        return false;
                    }
                    // 响应帧长度必须为 8 字节（回显请求）
                    if (response.Length != 8)
                    {
                        return false;
                    }
                    // 验证回显：前 6 字节必须与请求相同
                    for (int i = 0; i < 6; i++)
                    {
                        if (response[i] != request[i])
                        {
                            return false;
                        }
                    }
                    return true;

                default:
                    // 不支持的功能码
                    return false;
            }
        }

        /// <summary>
        /// 识别 Modbus 异常响应
        /// </summary>
        /// <param name="request">请求帧</param>
        /// <param name="response">响应帧</param>
        /// <returns>如果是异常响应返回异常对象，否则返回 null</returns>
        public static Exception GetExceptionResponse(byte[] request, byte[] response)
        {
            // 基本验证：参数不能为空
            if (request == null || response == null)
            {
                return null;
            }
            // 验证请求帧：长度至少 8 字节
            if (request.Length < 8 || response.Length != 5 || response[2] == 0)
            {
                return null;
            }
            // 验证 CRC 正确性
            if (!HasValidCrc(request) || !HasValidCrc(response))
            {
                return null;
            }
            // 验证从站地址必须匹配
            if (response[0] != request[0])
            {
                return null;
            }

            // 异常响应：功能码最高位为 1（功能码 | 0x80）
            if (response[1] != (byte)(request[1] | 0x80))
            {
                return null;
            }

            // 返回异常信息
            return new InvalidOperationException($"Modbus 从站 {response[0]} 异常码 0x{response[2]:X2}");
        }

        /// <summary>
        /// 从持续累积的接收缓冲区提取一帧
        /// <para>
        /// 串口接收事件不能把一次读取直接当作完整帧。
        /// 串口接收的数据可能分包、半包，需要持续累积到缓冲区。
        /// </para>
        /// <para>
        /// 返回的帧仍须调用 ValidateResponse 或 GetExceptionResponse 校验请求相关字段。
        /// </para>
        /// </summary>
        /// <param name="buffer">接收缓冲区（会修改）</param>
        /// <param name="request">对应的请求帧</param>
        /// <param name="frame">提取出的完整帧</param>
        /// <returns>成功提取返回 true，否则返回 false</returns>
        public static bool TryExtractResponseFrame(List<byte> buffer, byte[] request, out byte[] frame)
        {
            frame = null;
            // 参数验证：缓冲区不能为空
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }
            // 参数验证：请求帧必须有效
            if (request == null || request.Length < 8 || !HasValidCrc(request))
            {
                throw new ArgumentException("请求帧无效", nameof(request));
            }

            // 循环处理缓冲区，直到提取出完整帧或缓冲区数据不足
            while (buffer.Count >= 5)
            {
                // 检查从站地址和功能码是否匹配
                // 功能码可能匹配正常响应或异常响应（最高位为 1）
                if (buffer[0] != request[0] ||
                    (buffer[1] != request[1] && buffer[1] != (byte)(request[1] | 0x80)))
                {
                    // 不匹配，丢弃第一个字节，继续检查
                    buffer.RemoveAt(0);
                    continue;
                }

                // 根据功能码计算帧长度
                int length;
                if ((buffer[1] & 0x80) != 0)
                {
                    // 异常响应：固定 5 字节
                    length = 5;
                }
                else if (request[1] >= 0x01 && request[1] <= 0x04)
                {
                    // 读取功能码：需要第 3 字节（字节数）来确定长度
                    if (buffer.Count < 3)
                    {
                        return false; // 数据不足
                    }
                    length = buffer[2] + 5; // 字节数 + 5 字节头
                }
                else if (request[1] == 0x05 || request[1] == 0x06 ||
                    request[1] == 0x0F || request[1] == 0x10)
                {
                    // 写功能码：固定 8 字节
                    length = 8;
                }
                else
                {
                    throw new NotSupportedException($"未支持的功能码 0x{request[1]:X2}");
                }

                // 长度验证：必须在合理范围内
                if (length < 5 || length > 256)
                {
                    buffer.RemoveAt(0);
                    continue;
                }

                // 数据不足，等待更多数据
                if (buffer.Count < length)
                {
                    return false;
                }

                // 提取候选帧
                var candidate = buffer.GetRange(0, length).ToArray();

                // CRC 校验
                if (!HasValidCrc(candidate))
                {
                    buffer.RemoveAt(0);
                    continue;
                }

                // CRC 校验通过，移除已提取的数据
                buffer.RemoveRange(0, length);
                frame = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 验证帧的 CRC 是否正确
        /// </summary>
        /// <param name="frame">待验证的帧</param>
        /// <returns>CRC 正确返回 true，否则返回 false</returns>
        public static bool HasValidCrc(byte[] frame)
        {
            if (frame == null || frame.Length < 4 || frame.Length > 256)
            {
                return false;
            }
            ushort crc = Crc16(frame, frame.Length - 2);
            return frame[frame.Length - 2] == (byte)crc && frame[frame.Length - 1] == (byte)(crc >> 8);
        }

        /// <summary>
        /// 为帧追加 CRC（假设帧已预留 2 字节空间）
        /// </summary>
        /// <param name="frame">待追加 CRC 的帧</param>
        public static void AppendCrc(byte[] frame)
        {
            if (frame == null || frame.Length < 4)
            {
                throw new ArgumentException("帧长度不足", nameof(frame));
            }
            ushort crc = Crc16(frame, frame.Length - 2);
            frame[frame.Length - 2] = (byte)crc;
            frame[frame.Length - 1] = (byte)(crc >> 8);
        }

        /// <summary>
        /// 计算 Modbus CRC-16 (CRC-16-IBM)
        /// </summary>
        /// <param name="bytes">数据</param>
        /// <param name="length">计算长度</param>
        /// <returns>CRC 值</returns>
        private static ushort Crc16(byte[] bytes, int length)
        {
            ushort crc = 0xFFFF;
            for (int i = 0; i < length; i++)
            {
                crc ^= bytes[i];
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (ushort)((crc & 1) != 0 ? (crc >> 1) ^ 0xA001 : crc >> 1);
                }
            }
            return crc;
        }
    }

    /// <summary>
    /// 绑定一个请求快照的 RTU 响应解码器；T 为 byte[]，Complete 不等于协议成功。
    /// </summary>
    public sealed class ModbusRtuDecoder : IDetailedMessageDecoder
    {
        /// <summary>
        /// 请求帧快照
        /// <para>用于响应匹配和验证</para>
        /// </summary>
        private readonly byte[] _request;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="request">请求帧</param>
        public ModbusRtuDecoder(byte[] request)
        {
            // 1. 验证请求帧非空
            if (request == null) 
            {
                throw new ArgumentNullException(nameof(request));
            }

            // 2. 克隆请求帧（避免外部修改）
            _request = (byte[])request.Clone();

            // 3. 验证请求帧结构有效性
            var validation = ModbusRtuProtocol.DecodeResponseFrame(new byte[0], 0, 0, _request);

            // 4. 如果验证状态不是 NeedMoreData，说明请求帧结构无效
            if (validation.Status != DecodeStatus.NeedMoreData)
            {
                throw new ArgumentException(validation.Error, nameof(request));
            }
        }

        /// <summary>
        /// 解码帧
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="buffer">数据缓冲区</param>
        /// <param name="offset">偏移量</param>
        /// <param name="length">数据长度</param>
        /// <returns>解码结果</returns>
        public DecodeResult<T> DecodeFrame<T>(byte[] buffer, int offset, int length)
        {
            // 1. 验证缓冲区参数
            if (buffer == null || offset < 0 || length < 0 || offset > buffer.Length || length > buffer.Length - offset)
                return new DecodeResult<T>(DecodeStatus.InvalidArguments, error: "无效的缓冲区窗口");

            // 2. 验证消息类型
            if (typeof(T) != typeof(byte[])) return new DecodeResult<T>(DecodeStatus.UnsupportedType, error: "请使用 byte[]");

            // 3. 调用 ModbusRtuProtocol 解码响应帧
            var result = ModbusRtuProtocol.DecodeResponseFrame(buffer, offset, length, _request);

            // 4. 返回解码结果
            return new DecodeResult<T>(result.Status, result.Status == DecodeStatus.Complete ? (T)(object)result.Message : default(T),
                result.BytesConsumed, result.Error);
        }

        /// <summary>
        /// 尝试解码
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
            // 1. 调用 DecodeFrame 解码
            var result = DecodeFrame<T>(buffer, offset, length);

            // 2. 提取解码结果
            message = result.Message;
            bytesConsumed = result.BytesConsumed;

            // 3. 返回是否解码成功
            return result.Status == DecodeStatus.Complete;
        }

        /// <summary>
        /// 解码完整数据
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>解码后的消息</returns>
        public T Decode<T>(byte[] data)
        {
            // 1. 调用 DecodeFrame 解码
            var result = DecodeFrame<T>(data, 0, data?.Length ?? 0);

            // 2. 验证解码结果
            if (result.Status != DecodeStatus.Complete || result.BytesConsumed != data.Length)
                throw new ArgumentException(result.Error ?? "需要单个完整且有效的 RTU 响应", nameof(data));

            // 3. 返回解码后的消息
            return result.Message;
        }

        /// <summary>
        /// 异步解码
        /// </summary>
        /// <typeparam name="T">消息类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>解码后的消息</returns>
        public System.Threading.Tasks.Task<T> DecodeAsync<T>(byte[] data) => System.Threading.Tasks.Task.Run(() => Decode<T>(data));
    }
}
