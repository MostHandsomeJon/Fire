using System;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using FireflyLite.Communication.Dispatching;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;
using FireflyLite.Communication.Services;
using FireflyLite.Communication.Sessions;
using FireflyLite.Communication.Transports;

namespace FireflyLite.Communication.Examples
{
    /// <summary>
    /// RS485 通信示例
    /// <para>
    /// 展示如何连接 RequestDispatcher、SerialPortTransport 和 Rs485MultiSlaveManager，
    /// 实现完整的 RS485 Modbus RTU 通信链路。
    /// </para>
    /// </summary>
    public class Rs485CommunicationExample : IDisposable
    {
        /// <summary>
        /// 串口传输层
        /// </summary>
        private readonly SerialPortTransport _transport;

        /// <summary>
        /// 请求调度器
        /// </summary>
        private readonly RequestDispatcher _dispatcher;

        /// <summary>
        /// 通信会话
        /// </summary>
        private readonly CommunicationSession _session;

        /// <summary>
        /// RS485 多从站管理器
        /// </summary>
        private readonly Rs485MultiSlaveManager _rs485Manager;

        /// <summary>
        /// 是否已释放资源
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 构造函数 - 初始化通信组件
        /// </summary>
        /// <param name="portName">串口名称（如 COM6）</param>
        /// <param name="baudRate">波特率（默认 9600）</param>
        public Rs485CommunicationExample(string portName, int baudRate = 9600)
        {
            // 1. 创建串口传输层
            _transport = new SerialPortTransport(portName, baudRate, Parity.None, 8, StopBits.One);

            // 2. 创建请求调度器
            _dispatcher = new RequestDispatcher("Rs485Dispatcher");

            // 3. 创建通信会话（连接传输层和调度器）
            _session = new CommunicationSession(_transport, _dispatcher);

            // 4. 创建 RS485 多从站管理器
            _rs485Manager = new Rs485MultiSlaveManager(_transport, _dispatcher, _session);

            // 5. 配置轮询参数
            _rs485Manager.PollInterval = 100; // 轮询间隔 100ms
            _rs485Manager.CommunicationTimeout = 500; // 通信超时 500ms
            _rs485Manager.OfflineRecoveryInterval = 10000; // 离线恢复探测间隔 10s
            _rs485Manager.MaxErrorCount = 3; // 最大错误次数 3 次

            // 6. 配置轮询命令工厂（根据实际设备寄存器表）
            _rs485Manager.PollCommandFactory = slaveAddress =>
            {
                // 6.1 示例：读取从站 1、2、3 的保持寄存器
                //     实际应根据设备寄存器表配置
                switch (slaveAddress)
                {
                    case 1: // 传送带 1
                        return ModbusRtuProtocol.CreateReadHoldingRegisters(1, 0, 10);
                    case 2: // 传送带 2
                        return ModbusRtuProtocol.CreateReadHoldingRegisters(2, 0, 10);
                    case 3: // 风速传感器
                        return ModbusRtuProtocol.CreateReadHoldingRegisters(3, 0, 2);
                    default:
                        throw new InvalidOperationException($"未知的从站地址: {slaveAddress}");
                }
            };

            // 7. 订阅从站响应和错误事件
            _rs485Manager.SlaveResponse += OnSlaveResponse;
            _rs485Manager.SlaveError += OnSlaveError;
        }

        /// <summary>
        /// 启动通信 - 连接串口并开始轮询
        /// </summary>
        public async Task StartAsync()
        {
            try
            {
                // 1. 连接串口
                await _session.ConnectAsync().ConfigureAwait(false);
                Console.WriteLine($"串口 {_transport.LocalAddress} 已连接");

                // 2. 注册从站
                _rs485Manager.AddSlave(1, "传送带1", priority: 1);
                _rs485Manager.AddSlave(2, "传送带2", priority: 1);
                _rs485Manager.AddSlave(3, "风速传感器", priority: 2);

                // 3. 开始轮询
                _rs485Manager.StartPolling();
                Console.WriteLine("RS485 轮询已启动");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"启动通信失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 停止通信 - 停止轮询并断开串口
        /// </summary>
        public async Task StopAsync()
        {
            try
            {
                // 1. 停止轮询
                await _rs485Manager.StopPollingAsync().ConfigureAwait(false);
                Console.WriteLine("RS485 轮询已停止");

                // 2. 断开串口
                await _session.DisconnectAsync().ConfigureAwait(false);
                Console.WriteLine($"串口 {_transport.LocalAddress} 已断开");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"停止通信失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 发送主动命令（示例：读取保持寄存器）
        /// </summary>
        /// <param name="slaveAddress">从站地址</param>
        /// <param name="registerAddress">寄存器地址</param>
        /// <param name="count">寄存器数量</param>
        /// <param name="timeout">超时时间</param>
        /// <returns>响应</returns>
        public async Task<CommunicationResponse> ReadHoldingRegistersAsync(
            byte slaveAddress,
            ushort registerAddress,
            ushort count,
            TimeSpan? timeout = null)
        {
            // 1. 构造读取保持寄存器请求
            var requestFrame = ModbusRtuProtocol.CreateReadHoldingRegisters(slaveAddress, registerAddress, count);

            // 2. 创建通信请求对象
            var request = new CommunicationRequest
            {
                RequestId = Guid.NewGuid().ToString(),
                Payload = requestFrame,
                Timeout = timeout ?? TimeSpan.FromMilliseconds(500),
                ResponseMatcher = response => ModbusRtuProtocol.ValidateResponse(requestFrame, response),
                ResponseErrorMatcher = response => ModbusRtuProtocol.GetExceptionResponse(requestFrame, response)
            };

            // 3. 通过会话发送请求
            return await _session.SendAsync(request).ConfigureAwait(false);
        }

        /// <summary>
        /// 从站响应事件处理
        /// </summary>
        private void OnSlaveResponse(object sender, SlaveResponseEventArgs e)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] 从站响应: 地址={e.SlaveId}, " +
                            $"命令={BitConverter.ToString(e.Command)}, 响应={BitConverter.ToString(e.Response)}, " +
                            $"成功={e.Success}");
        }

        /// <summary>
        /// 从站错误事件处理
        /// </summary>
        private void OnSlaveError(object sender, SlaveErrorEventArgs e)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] 从站错误: 地址={e.SlaveId}, 名称={e.SlaveName}, " +
                            $"错误={e.Exception?.Message}, 错误计数={e.ErrorCount}");
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            // 1. 检查是否已释放
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            // 2. 停止轮询
            try
            {
                _rs485Manager.StopPollingAsync().GetAwaiter().GetResult();
            }
            catch { }

            // 3. 解绑事件
            _rs485Manager.SlaveResponse -= OnSlaveResponse;
            _rs485Manager.SlaveError -= OnSlaveError;

            // 4. 释放资源
            _rs485Manager.Dispose();
            _session.Dispose();
            _dispatcher.Dispose();
            _transport.Dispose();
        }

        /// <summary>
        /// 示例入口
        /// </summary>
        public static async Task Main()
        {
            Console.WriteLine("RS485 通信示例");
            Console.WriteLine("================");

            // 1. 创建通信实例（使用模拟串口 COM6）
            using (var example = new Rs485CommunicationExample("COM6", 9600))
            {
                try
                {
                    // 2. 启动通信
                    await example.StartAsync().ConfigureAwait(false);

                    // 3. 运行 10 秒
                    Console.WriteLine("运行 10 秒...");
                    await Task.Delay(10000).ConfigureAwait(false);

                    // 4. 发送主动命令示例
                    Console.WriteLine("发送主动命令...");
                    var response = await example.ReadHoldingRegistersAsync(1, 0, 10).ConfigureAwait(false);
                    Console.WriteLine($"主动命令响应: {response.IsSuccess}, 原因={response.CompletionReason}");

                    // 5. 停止通信
                    await example.StopAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"示例运行失败: {ex.Message}");
                }
            }

            Console.WriteLine("示例结束");
            Console.ReadKey();
        }
    }
}
