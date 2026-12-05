# 萤火通信层说明

更新日期：2026-10-24。本文件为通信核心目录唯一的维护说明，统一架构、使用约定、兼容变化、验证方式和剩余边界。

## 1. 定位与当前状态

通信层负责传输、拆帧、协议校验、请求关联、调度、连接生命周期和诊断，不负责设备业务状态、运动控制、出光、生产流程或动作恢复。

所有活动通信项目保持传统、非 SDK 风格的 **.NET Framework 4.8.1 / Windows x64**，使用 Visual Studio MSBuild、Microsoft.CSharp.targets。传统项目允许 PackageReference，但不使用 Project Sdk。

当前属于 `0.3.0-preview.1` 内部预览阶段。AssemblyVersion 保持 `1.0.0.0`；当前源码 FileVersion 为 `0.3.0.8`，InformationalVersion 为 `0.3.0-preview.1+hardening.20261024.8`。验证脚本使用带时间戳的唯一 check 包版本，不等同正式发布版本。

文档合并前最近一轮验证为 78 项单元测试、8 项本机网络/TLS 测试以及独立包消费全部通过，记录位于仓库的 `artifacts/test-results/framework-20261023155036633`。这只是该次构建的验证记录，不代表本库无缺陷或已通过现场认证。后续结果以对应 TRX 和 verification-manifest.json 为准。

## 2. 工程与职责

以下目录在仓库根目录中并列，解决方案内统一归入 Communication 分组：

- `FireflyLite.Communication`：核心运行库，包含传输、协议、会话、调度、重试、帧管线和 RS485 轮询。Hardware 直接引用该项目。

测试、性能基准、遥测附加库和 NuGet 打包工程已从本解决方案移除，备份在仓库外。

设备管理及硬件事件的四个服务已迁移至 `FireflyLite.Hardware/Services`，命名空间为 `FireflyLite.Hardware.Services`。通信核心与其 NuGet 包不依赖 Hardware。旧消费者需更新引用并重新编译。

## 3. 运行路径与选择

- `ITransport / ITimedTransport`：TCP、TLS 或串口字节传输；期限与取消能力取决于具体驱动。
- `CommunicationSession + RequestDispatcher`：串行请求响应。会话负责缓冲、拆帧、接线与协议隔离；调度器负责优先级、公平性、容量、期限与请求终结；协议层负责校验及响应关联。
- `FramedMessageSession + FramePipeline`：无需活动请求的主动帧/推送，可独立发送已编码帧。
- `MultiplexedTcpSession`：按事务号关联并发 Modbus TCP 请求，不用于 RTU。
- `Rs485MultiSlaveManager`：同一串行总线的多从站轮询、通信状态和故障计数，不执行设备复位或动作恢复。
- `ConnectionSupervisor`：按健康检查结果恢复连接，不自动恢复设备动作或重放命令。

不要让多个并行会话共享同一 Transport/Dispatcher。CommunicationSession 不处理无活动请求的主动消息；有此需求时选 FramedMessageSession 或并发 TCP 的明确扩展入口。

`IChannel`、`IChannelPipeline`、`IChannelHandler`、`IChannelHandlerContext` 是历史预留契约，没有默认运行实现。实际可执行的帧管线是 FramePipeline，不应混淆。

## 4. 基本接入

### 串行 Modbus TCP

以下片段放在异步方法中；host、port、token 由宿主提供。

```csharp
using System;
using FireflyLite.Communication.Dispatching;
using FireflyLite.Communication.Models;
using FireflyLite.Communication.Protocols;
using FireflyLite.Communication.Sessions;
using FireflyLite.Communication.Transports;

var transport = new TcpTransport(host, port);
var dispatcher = new RequestDispatcher("plc", maxPendingRequests: 256);
using (var session = new CommunicationSession(transport, dispatcher,
    frameExtractor: ModbusTcpRequests.TryExtractResponseFrame,
    options: CommunicationSessionOptions.ForModbusTcp()))
{
    await session.ConnectAsync(token);
    var encoder = new ModbusTcpEncoder(); // 在此连接的请求间复用编码器。
    var payload = encoder.Encode(new ModbusTcpRequest
    {
        UnitId = 1,
        FunctionCode = ModbusFunctionCode.ReadHoldingRegisters,
        Data = new byte[] { 0, 0, 0, 1 }
    });
    var result = await session.SendAsync(ModbusTcpRequests.Create(
        payload, Guid.NewGuid().ToString("N"), TimeSpan.FromSeconds(2)), token);
    // IsSuccess 只说明配置的校验/匹配路径接受响应，不代表设备动作完成。
}
```

TransactionId=0 表示编码器自动分配，编码器不修改请求对象，实际事务号在报文前两字节。标准串行 TCP 拆帧入口禁止同连接复用任何已用事务号；更换 RequestId、无操作 ConnectAsync 都不会清除记录，成功断开才重置。编码器回绕也不获得复用许可，耗尽前必须排空并显式重建连接。包装自己的拆帧委托或单独使用编解码器时，调用方仍须落实事务生命周期管理。

### RTU 与自定义协议

RTU 使用 SerialPortTransport 和默认 CommunicationSession 拆帧器，以 `ModbusRtuProtocol.CreateReadHoldingRegisters(...)` 等方法生成请求，ResponseMatcher 使用 ValidateResponse，ResponseErrorMatcher 使用 GetExceptionResponse。

CommunicationSessionOptions 在创建时复制验证，主要配置为 MaxReceiveBufferBytes、FrameAssemblyTimeout、TimeoutQuietPeriod、LogQueueCapacity、RequireExplicitResynchronization、LeaveTransportOpen 和 LeaveDispatcherOpen。RTU 默认静默窗口 100ms、半帧期限 5s；应按具体设备调整，但静默等待不能证明恢复完成。

自定义 ResponseFrameExtractor 必须消费一帧对应的数据；不足时返回 false；异常明确结束请求。不能把一次 TCP/串口接收当成完整消息。ResponseMatcher 负责请求关联和响应有效性，ResponseErrorMatcher 识别有效协议异常。

推荐 RS485 入口：`new Rs485MultiSlaveManager(transport, dispatcher, session)`，三者必须绑定同一总线。隔离/连接转换时暂停后续提交，避免把本地不可用累计为其他从站离线；真实请求超时仍记录该从站失败。GetBusStatus、IsBusPaused、BusStateChanged 提供总线状态，LocalRejections 单独记录本地拒绝。旧两参数入口仅为低层兼容，不能完整感知协议恢复。

## 5. 期限、结果和显式恢复

请求总期限从提交计算，覆盖排队、等待与发送；RemainingTimeout 传递剩余写入预算。排队过期不提交写入。半帧由独立计时器限制，不依赖下一批字节到达；半帧超期、缓冲溢出或配置要求的拆帧错误会使请求失败并要求恢复，而非静默丢数据后继续解释。

- `CommunicationResponse.MayHaveBeenSent`：进入发送阶段的保守证据，不代表字节写完或设备执行。
- `HasValidatedResponse`：配置的响应校验路径接受了有效正常/异常响应，不是业务成功证明。
- `RequestCanceledException.MayHaveBeenSent / OutcomeKnown`：区分未发送、发送结果不明和已验证终态；取消调用方等待不等于撤销远端动作。
- `RequestQueueFullException`：本地背压，应限流，不等于设备离线，不能直接无限重试。
- `SessionUnavailableException`：本地状态不允许提交；已释放调用保留 ObjectDisposedException 兼容语义。

结果对象可变是兼容性保留，调用方不可改写字段后再把它当作权威证据。第三方同步驱动不遵守期限时，库不能强制中断；SerialPort.Open/Close 和已开始的 Write 也不承诺被令牌撤销。

RTU 及无事务身份的自定义协议默认 RequireExplicitResynchronization=true。未知结果后 RequiresResynchronization 阻止后续请求；确定未发送的排队取消不影响其他活动请求，已验证终态后的取消不重新隔离。

RTU 没有事务号，读响应也不回显寄存器起始地址。清缓冲、等待 100ms 或普通重连都不能证明迟到响应已消失，且不会清除协议隔离。恢复必须由设备层确认：

1. 暂停业务提交/轮询，确认未知命令是否已经执行，尤其是写入、运动、出光命令。
2. 成功执行 `await session.DisconnectAsync()`，结束旧接收上下文。
3. 按设备要求终止旧操作、复位或依据已验证响应存活上界清理通道。
4. 设备层确认无旧响应后，调用 `session.ConfirmProtocolResynchronized()`，再连接并发起新请求。

ConfirmProtocolResynchronized 是调用方的明确承诺，不是库自动证明安全。不得仅为恢复自动重试而关闭隔离。ForModbusTcp 关闭该无事务隔离，但仍须保持事务号不复用；RequiresReconnect 时先重建失效字节流，再由业务层决定新的操作。

## 6. 重试与连接主管

SendWithRetryAsync / RequestRetryExecutor 是显式入口，默认 AllowReplay=false，不从功能码推断动作安全。只对调用方确认可重放的操作启用重试，禁止把查询示例直接套到动作命令上。

```csharp
// 需引用 Policies、Models、Protocols；session、token 由上层提供。
var retryEncoder = new ModbusTcpEncoder();
var result = await session.SendWithRetryAsync(attempt =>
{
    var payload = retryEncoder.Encode(new ModbusTcpRequest
    {
        UnitId = 1, FunctionCode = ModbusFunctionCode.ReadHoldingRegisters,
        Data = new byte[] { 0, 0, 0, 1 }
    });
    return ModbusTcpRequests.Create(payload, Guid.NewGuid().ToString("N"), TimeSpan.FromSeconds(2));
}, new FireflyLite.Communication.Policies.ExponentialBackoffRetryPolicy(
    2, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(1), 2, 1),
    new RequestRetryOptions
    {
        AllowReplay = true, AttemptTimeout = TimeSpan.FromSeconds(2),
        TotalTimeout = TimeSpan.FromSeconds(6)
    }, token);
```

总预算覆盖工厂、尝试、排队和退避；每次期限取原请求期限、AttemptTimeout 和剩余预算的最小值。最多初次加 MaxRetryCount 次重试，上限为 1000 次重试。只对允许的暂态超时/IO/Socket 失败且策略批准的情况重试；协议拒绝、解码错误、关闭、取消和编程错误不重试。

每次生成新的 RequestId 和 TCP 事务号，不复用旧编码帧。执行器不自动重连，不绕过恢复门，也不擅自 Reset 有状态策略；工厂/策略须有界，策略应无状态或独占。指数退避先限幅再转换，拒绝非法非有限参数；抖动为有上限的均匀下抖动，不是 Polly 的特定抖动算法。

ConnectionSupervisor 只维护连接：提供健康检查和连接委托，Start 后执行有界退避，达到上限进入 Faulted；认证/配置失败不无限重试，停止可取消等待。它应是唯一的连接生命周期协调者，不与 UI/后台任务同时手工重连。它不发送业务心跳，不确认设备健康，不恢复生产动作。StopAsync 不关闭借用的会话；自定义连接器必须合作取消，不在其回调内同步 Dispose。

## 7. 解码与序列化契约

BinaryProtocolDecoder、ModbusTcpDecoder、ModbusRtuDecoder 和 CustomDecoderBase 支持 IDetailedMessageDecoder，同时保留 IMessageDecoder。状态为 Complete、NeedMoreData、InvalidFrame、UnsupportedType、InvalidArguments、Indeterminate、UnsupportedFrame。

只有 Complete 消费正数字节，且不得超出输入窗口；失败不自动跳帧、清缓冲或重发。RTU 通过 `new ModbusRtuDecoder(request).DecodeFrame<byte[]>(buffer, offset, length)` 或静态 DecodeResponseFrame 解析，覆盖 01/02/03/04/05/06/0F/10，保存请求副本。有效异常响应也是 Complete，业务结果仍须检查 GetExceptionResponse；新旧入口统一拒绝异常码 0。

自定义实现覆盖 protected DoDecodeFrame<T> 并返回公开 DecodeResult<T>；旧 DoTryDecode=false 只能归为 Indeterminate，不能猜成半包或坏帧。实现违反消费窗口契约时抛异常，不伪装成 NeedMoreData。

Binary、Modbus TCP 与新增 RTU 的整包 Decode/DecodeAsync 要求单个完整消息；Binary 严格拒绝首帧后的垃圾或第二帧。字节流应使用 DecodeFrame/TryDecode，按 BytesConsumed 保留并继续处理剩余部分。

Binary 长度不包含长度字段自身，按 LengthIncludesChecksum / LengthIncludesMarkers 调整；校验覆盖头部和消息，不包含校验字节与结束标记，两端须协商这些语义。无长度的分隔模式不能表示任意二进制载荷；编码发现提前结束标记、校验或尾部重叠歧义时明确拒绝，不自动增加转义。无长度且无结束标记时必须由外部提供消息边界。

BinarySerializer 已废弃，读写入口抛 NotSupportedException，不执行 BinaryFormatter 或自动转换旧数据。JsonSerializer 限制类型元数据、默认深度 64 和载荷 4MiB，可显式调整载荷上限；流接口应接收已拆好的有限文档，不关闭调用方流。DTO/Converter 回调仍是调用方代码，需要自行审核。

## 8. TLS、帧管线与并发会话

### TLS 客户端

`new TcpTransport(host, port, new TcpTlsOptions { TargetHost = "plc.example.internal" })` 默认使用 TLS 1.2、系统证书链/名称与吊销检查，认证成功后才连接，不回退明文，不提供忽略全部证书错误的开关。EnabledProtocols=None 显式使用系统策略，不承诺 TLS 1.3。

PinnedServerCertificateSha256 是叶证书 DER 的 SHA256。默认固定模式以固定证书代替系统链信任，仍检查名称、有效期及用途，不检查证书链吊销。RequireSystemTrustWithPin=true 时同时要求系统验证通过。NextPinnedServerCertificateSha256 支持换证过渡期双 pin；证书更新须重新配置并创建 Transport，不支持自动轮换。ClientCertificates 集合创建时复制，证书/私钥由调用方保管，不得提前释放；双向 TLS 仍需部署验证。本机证书测试不写入受信任根。

### FramePipeline 与推送

FramePipeline 按顺序激活、失败逆序回滚；入站正序、出站逆序。处理器可变换/拦截帧，next 最多一次且应 await；遗漏 await 的实际下游任务仍纳入排空，处理器结束后再调用 next 会被拒绝。运行期间冻结配置，StopAsync 拒绝新工作、排空后逆序停止；停用后才可改配置。扩展必须合作取消，不得等待自己所在管线停止。

FramedMessageSession 的入站队列与推送通知队列独立有界：入站溢出使流失效，通知队列满只丢通知并增加 DroppedPushNotifications。推送是尽力交付，不是可靠消息队列，不能直接作为不允许丢失的安全确认通道。每个订阅者获得独立数组，异常隔离；每个订阅者前复查代龄，已开始的旧回调不能撤销。半帧超期/拆帧/入站管线失败要求重连，旧代龄工作不得进入新连接。

### 并发 Modbus TCP

`new MultiplexedTcpSession(transport, maxConcurrentRequests: 32)` 允许按事务号关联乱序响应，容量满立即拒绝，不提供此路径的优先级队列。事务号 0 保留给厂商主动帧扩展，1..65535 同连接不复用；扩展推送不代表标准 Modbus 定义了可靠推送。

耗尽前应停止准入、排空并重建连接。此会话 ConnectAsync 明确重建连接并结束旧在途请求，不等同串行会话的无操作 Connect。超时/取消后的迟到与重复响应只丢弃并计入 DiscardedStaleResponses。请求在准入时绑定连接代龄，底层交接检查原代龄，不在重连后重新绑定旧请求；管线下游也检查代龄和取消。

Frames 仅为只读诊断，不能绕过所有者发送、重连或释放；生命周期由外层管理。此路径禁止管线修改请求/响应字节，只允许观察或拦截，以防改写事务关联。不能用于 RTU，也不能与其他会话共享同一传输。

## 9. 状态、诊断与遥测

三类会话通过 GetStatus 返回 SessionStatus：Disconnected、Connecting、Ready、Disconnecting、RecoveryRequired、ReconnectRequired、Closing、Closed、Faulted。Ready/CanSubmitRequest 只代表观察时通信准入，不代表设备就绪或容量预留，提交时仍须重新校验。

GetDiagnostics().Requests 为内置串行调度器与并发 TCP 的共同请求统计：接纳、完成、在途、容量拒绝、容量占用/上限/高水位、各完成原因及耗时。计数直接来自实际终结路径，不从可能丢失的完成通知推算。

- Accepted = Completed + InFlight；完成原因计数之和与耗时桶计数之和分别等于 Completed。
- 统计为组件生命周期累计，重连不清零，快照不可变。
- 串行容量包括未出队取消节点，可能大于在途数；并发容量是待处理注册数，二者不能当作相同物理工作。
- 耗时为单调时钟的入队/接纳到终结，含排队，不是设备执行时间或严格线上 RTT。
- 互斥桶上界为 1/5/10/50/100/500/1000/+∞ ms，边界归较小桶；不是累计桶或精确百分位。
- 纯帧会话、无统计能力的第三方调度器请求统计为 null，表示不适用/未统计，不是零故障。
- 各组件内部计数一致，但状态、帧层和请求层不是同一瞬间的跨组件原子事务，诊断不能代替准入和恢复确认。

可选遥测附加库已从本解决方案移除。通信核心仍保留自身诊断计数，不向 Modbus 报文写入 traceparent。

## 10. 资源、关闭与自定义驱动

CommunicationSession 默认拥有 Transport/Dispatcher；LeaveTransportOpen/LeaveDispatcherOpen 仅用于明确借用。FramedMessageSession 默认拥有 Transport/Pipeline，借用传输也不允许共享管线。RS485 管理器只拥有轮询任务。

使用 `DisposeAsync(timeout, token)`、调度器/管线的 `StopAsync(timeout, token)`、轮询的 `StopPollingAsync(timeout, token)` 限制关闭等待。超期抛 CommunicationShutdownTimeoutException，携带 Shutdown 的 Stage/PendingOperations/StartedAtUtc；GetShutdownStatus 可继续观察。

超期或取消只结束调用方等待，后台清理继续，不提前释放仍被驱动、回调或管线使用的资源。预取消/非法预算不启动清理；失败被观察并保留。部分待完成数是进入阶段时的计数，不是全局实时工作数。同步旧 Dispose/using 仍可能等待不合作代码，不能把关闭超期解释成已安全关闭。

内部清理先于请求 Task 完成，公开 RequestCompleted 是有界、按序异步观察通知；满队列只丢通知并增加 DroppedCompletionNotifications，不丢请求结果。日志独立有界，DroppedLogEntries 记录丢弃。TCP 状态通知保留最近 256 条，超限计 DroppedStateNotifications；当前状态查询而非历史通知用于判断。回调须有界，不在内部同步等待自己的停止过程。

CustomTransportBase 保留旧受保护方法，并提供期限/令牌重载。排队消耗同一预算，迟到返回不会报告成功，但不证明操作没发生。一个实例只允许一个驱动操作，并发/回调重入立即拒绝；这不是全双工基类。先取消并等待读写，再断开。操作异常通过调用栈/Task 返回，观察事件不能替换操作结果。超期连接已分配的资源仍需驱动清理。

串口每连接使用独立实例和队列，事件按序交付，不在原生接收线程执行用户代码；事件/Receive 模式连接时确定，不运行中切换。错误风暴每连接最多一个未完成通知，其余合并到 CoalescedErrorNotifications，不等同逐条交付每次物理故障。

## 11. 构建

通信库随解决方案用 Visual Studio MSBuild 编译，目标为 .NET Framework 4.8.1 / Windows x64。Hardware 直接项目引用该库，当前解决方案不再打包 NuGet，也不再包含测试、基准和遥测工程。历史验证记录仍在 `artifacts/test-results`，只说明对应旧源码快照。

## 12. 性能与现场验收

性能基准工程已从本解决方案移除。历史回环基准只覆盖明文 TCP，不代表 TLS、串口、真实网络或设备性能。

尚未完成：8h/24h 稳态及故障注入老化、真实串口拔插与驱动阻塞、设备恢复与未知动作确认、现场整机联调、双向 TLS 部署及证书更新验收。长期报告至少记录成功/失败、超时分类、延迟、内存/句柄/线程趋势、事务空间重建和关闭耗时。性能优化应依据这些数据，不凭短测推断。

## 13. 设计参考与明确不提供的能力

原对齐记录是设计参考，不是第三方最新版本评测或兼容认证：

- Polly：借鉴明确的重试条件、预算和退避边界；本库没有完整策略组合、熔断、半开探测及通用限速体系，不引入 Polly 依赖，也不应两层同时重试导致次数相乘。
- NModbus：参考协议与传输失败处理；保留本库调度/背压与协议链路，不宣称覆盖其全部协议能力，尤其不默认重放动作。
- DotNetty：参考传输/拆帧分离、有界缓冲与生命周期；FramePipeline 不等于完整 ChannelPipeline 生态，不提供事件循环、池化 ByteBuffer、高并发服务器、连接池或完整兼容 API。TLS 已由独立 TcpTransport 实现，不能把旧“没有 TLS”的阶段记录当现状。
- OpenTelemetry：已有可选 ActivitySource/Meter 与请求耗时桶，但 exporter、采样/收集器部署由宿主负责，不提供跨进程 Modbus 追踪传播。

参考入口：[Polly retry](https://www.pollydocs.org/strategies/retry.html)、[NModbus transport](https://nmodbus.github.io/api/NModbus.IO.ModbusTransport.html)、[DotNetty](https://github.com/Azure/DotNetty)、[Microsoft SslStream](https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslstream?view=netframework-4.8.1)、[OpenTelemetry .NET](https://github.com/open-telemetry/opentelemetry-dotnet)。这些链接用于继续查阅，不构成本轮重新核对第三方版本的声明。

当前不提供服务端、UDP、可靠消息投递、自动证书轮换、TLS 1.3 保证、自动设备安全恢复、任意协议自动生成或跨目标框架适配。不能宣称可无条件复用于其他项目。

## 14. 重要兼容变化摘要

- 原 0.2 版本建立 TCP/串口、有界调度、协议校验、显式重试和诊断；0.3 增加 TLS、连接主管、实际帧管线、推送、并发 TCP 和可选遥测。
- RTU 未知结果默认隔离；已有业务需接入显式设备级恢复，不能只靠重试或重连。
- 同连接事务号不复用；并发 Frames 改为只读诊断，生命周期迁移到外层会话。
- Binary 长度/校验对称性修正、分隔歧义拒绝、整包尾随拒绝，通信两端需确认格式；RTU 合法 10 字节多线圈写请求已修复，异常码 0 不再识别为有效异常响应。
- 自定义传输异常不再被吞；期限/取消需要驱动合作，同实例并发操作明确拒绝。
- BinarySerializer 停用；ModbusTcpEncoder 不再修改请求事务号；TCP 状态通知异步交付；完成通知不可作为请求结果的唯一依据。
- 新增统一状态、有界关闭等待、会话感知 RS485、详细解码和请求统计；取消与连接恢复都不意味着远端动作被撤销。
- 测试已集中到现有 MSTests，旧重复测试/打包入口退出活动工程；硬件服务已迁出通信程序集。

结论：当前适合内部集成与受控设备联调。已实现、已测试和已通过现场验收是三种不同结论，不能用编译通过或测试数量代替长期与现场交付闭环。


## 15. 2026-10-24 安全接入补充

- ConsoleCommunicationLogger 默认不记录原始帧、请求 ID 或调用方自由文本。LogRawFrames 与 LogSensitiveDetails 是两个独立的受控诊断开关，生产默认保持关闭；自定义日志器仍须自行脱敏。开启诊断前确认文件访问权限和保留期限，不把密码、令牌放入 RequestId。
- 要求 TLS 的设备使用 `TcpTransport.CreateSecure(host, port, tlsOptions)`，配置为空立即拒绝，握手失败不回退明文。旧两参数构造仍为兼容明文设备保留；宿主设备工厂必须集中选择入口，不允许远程输入随意决定降级。IsTlsEnabled 仅代表配置，Connected 仍不代表设备业务就绪。
- NextPinnedServerCertificateSha256 支持当前/下一张叶证书的过渡期双 pin，必须同时配置当前 pin。配置在创建时快照；更新配置后由唯一连接协调者停止准入、排空并重建 Transport。换证验收后移除旧 pin，紧急撤销时立即更新配置并关闭旧连接。没有自动证书获取、续期或热轮换。
- RequireSystemTrustWithPin=true 要求 pin 匹配且系统证书验证通过，并按 CheckCertificateRevocation 执行吊销检查。默认 false 保持私有 PKI 固定证书信任语义，此时链吊销不检查。不能通过关闭校验来应付证书过期。
- 客户端私钥由宿主管理，优先使用有访问控制的 Windows 证书存储；不将 PFX 密码、私钥或业务令牌写入配置仓库/日志。集合快照不复制私钥所有权，宿主不能提前释放仍在使用的证书。
- MultiplexedTcpSession.RemainingTransactionIds 与 IsTransactionSpaceLow 提供连接内事务余量快照；余量不超过最大并发数时提示低余量，不是准入预留。宿主应留出余量主动停止提交、等待在途终结、显式重连；库不自动重连或重放。断开不清除历史，成功新建连接才重置。串行 CommunicationSession 仍执行原有事务不复用规则。
- TLS 是连接身份认证，RequestId/TransactionId 只是请求关联，CancellationToken 只是取消。业务读写范围、危险命令授权和操作员审计在上层设备服务集中执行；不得绕过设备联锁。通信核心不签发 JWT 或管理用户密码。

验收仍需分别完成：8h/24h 稳态及断线注入、真实串口拔插和驱动阻塞、设备已执行但响应丢失、证书更换/到期/撤销和双向 TLS。每个驱动应注明能否合作取消；关闭超时后仍需观察清理状态，不视为设备操作已经撤销。


## 16. 2026-10-24 实施补充：来源隔离、字节预算与设备数据访问

### 连接来源隔离

内置 TCP/串口实现 IConnectionScopedTransport。每次成功连接拥有唯一 ConnectionId；接收事件带原始身份，每位订阅者拥有独立数组。会话优先订阅 ConnectionDataReceived，在拆帧之前核对来源；旧回调即使延迟到新连接才进入，也不能重新贴上新会话代龄。旧 DataReceived 为兼容和诊断保留，不能绕过会话作为权威结果来源。

第三方只实现旧 ITransport 时仍走兼容事件，必须自行排空旧回调；如需同等保证，应实现来源身份契约，不能复用旧 ConnectionId。身份检查保护字节来源，不代表设备认证或动作授权。新网络回归覆盖真实旧请求、慢诊断观察者、新连接不响应的串单场景。

### 字节预算

RequestDispatcher 旧构造保持可用，默认单请求载荷 1MiB、调度器持有请求副本总量 16MiB。可使用四参数构造显式调整：`new RequestDispatcher("plc", 256, 1024 * 1024, 16L * 1024 * 1024)`。这些是资源策略，不是设备协议上限；Modbus 自身仍有更小帧限制。

条数/字节检查和复制在同锁内进行；队列满不先复制大载荷。PayloadBudgetExceededException 表示本地未准入，不应计为设备离线。RetainedPayloadBytes 和 PayloadBudgetRejections 提供观察；取消但尚未出队的节点以及仍未退出的驱动继续占用额度。该预算不计算调用方原始数组、第三方代码保留的引用、响应/日志副本或直接绕过调度器的低层 Transport 调用，不等于整个进程内存硬上限。

FramedMessageSession 发送帧及管线输出也不允许超过其 MaxBufferBytes。改变既有大载荷消费者的默认接受范围是有意的兼容变化；需要大帧时须明确配置与压力验证，不能关闭长度保护。

### 轮询配置与时钟

PollInterval、CommunicationTimeout、OfflineRecoveryInterval、MaxErrorCount 热更新只接受正数并在锁内读写；新的值在后续读取时生效，不取消已经开始的设备操作。离线恢复间隔由 Stopwatch 时间戳计算，LastPollTime 仅记录 UTC 显示。非法参数不会变成 -1 无限等待或 0 忙循环。单项热更新不承诺多属性事务更新。

### 事务空间协调

串行标准 Modbus TCP/内置调度器与 MultiplexedTcpSession 实现 ITransactionSpaceSession；GetTransactionSpace 在锁内返回只读快照。串行可表示事务号 0，容量 65536；并发保留 0，容量 65535。RTU 与包装后的非标准拆帧路径不提供此能力。

唯一连接所有者可显式执行 `await TransactionSpaceCoordinator.RotateAsync(session, TimeSpan.FromSeconds(5), token)`：暂停新提交，等待已有队列和真实发送管线退出，再断开并连接。暂停状态显示 Draining；失败/超时仍保持暂停，可在条件恢复后重新显式调用。成功连接才重开提交。不要与 UI/ConnectionSupervisor 并发手动重连。此入口绝不重放请求，不自动确认 RTU 恢复，不恢复运动或出光。

### 设备数据访问层

FireflyLite.Hardware/DataAccess/ModbusRegisterClient 使用现有会话，通信核心仍不依赖 Hardware。支持 RTU 与 TCP、保持寄存器分块读、Int32/Single、ABCD/CDAB/BADC/DCBA、带原值/倍率/偏移/单位/接收时间的工程量映射，以及显式发送一次的单寄存器写。

同一 TCP 会话的所有访问器和其他提交者须共享 ModbusTcpEncoder；不能各自从事务号 1 开始。批量读最多 4096 个寄存器，每块最多 125，共享总期限；失败保留已完成块并停止后续提交。分块读取不是设备原子快照，ReceivedAtUtc 是本机校验后时间，不是设备采样时间，也不承诺数据新鲜度。取消/异常仍按会话契约传播，调用方不能把取消当写入撤销。

示例：先由宿主连接会话，再创建 `ModbusRegisterClient.ForTcp(session, sharedEncoder)`；调用 `ReadEngineeringInt32Async(1, 100, RegisterByteOrder.CDAB, 0.01, 0, "mm", TimeSpan.FromSeconds(2))` 表示原值乘 0.01，偏移 0，单位 mm。设备类型、地址、字序和倍率必须由实际寄存器表确认。访问器不自动重试、缓存、创建连接或执行动作恢复。

### 老化与现场验收

老化脚本已随测试和基准工程移除。短测通过不等于 8h/24h 或真实 TLS/串口验收。

现场仍需分别记录：设备型号/固件、串口芯片/驱动、真实拔插和阻塞关闭、已执行但丢响应、RTU 显式恢复、双向 TLS/换证、内存/线程/句柄趋势，以及设备联锁和当前工件处理状态。没有真实设备时不自动执行这些动作。


断线注入补充：并发会话按所有者真实释放状态区分 DispatcherClosed/ConnectionLost。底层流或 socket 的 ObjectDisposedException 仍可能只是链路断开，不能仅凭异常类型把它记成调度器关闭；已有专门回归覆盖真实释放与底层关闭两种情况。

## 17. 0.3.0.9：错误来源、主动发送预算、读取证据与互操作

内置 TCP/串口的 `TransportErrorEventArgs.SourceConnectionId` 在出错操作持有连接时捕获，只读且逐观察者复制元数据。`null` 保留旧第三方事件语义，`Guid.Empty` 表示尚无成功连接的操作错误（连接任务自身仍抛出异常）。会话绑定成功连接的身份，当前驱动断开清空 ConnectionId 后仍可处理该连接的首个故障；旧错误不能影响后续连接。帧会话另外校验失效代龄，串行会话在同一状态锁内校验归属并终结请求，再调用错误日志。宿主应继续坚持唯一生命周期所有者；第三方驱动必须实现来源身份契约并在错误产生时提供身份，不能在交付时查询当前连接冒充来源。异常对象引用不深复制。

`FramedSessionOptions.MaxPendingSends` 默认 128，`MaxPendingSendBytes` 默认 16MiB。每次发送在复制和进入管线前，按 `2 × 输入长度 + 2 × MaxBufferBytes` 保守预留输入副本、管线输出及驱动副本空间；即使暂未扩帧也预留输出上限。条数或字节不足立即抛出 `PayloadBudgetExceededException`，不等待、不发送。`ReservedSendBytes` 是保守保留量而非进程实占字节，`SendBudgetRejections` 记录总准入拒绝次数。取消、断开和连接重建不提前归还仍被管线/驱动持有的额度，实际 await 链退出才释放。管线输出仍受单帧 MaxBufferBytes 限制；调用方数组、第三方处理器内部额外分配及直接 Transport 调用不计入此预算。配置大单帧时也须同步给足总预算。

批量读取的局部准入失败、取消、总期限和解析异常均原样抛出，已完成块通过 `RegisterReadBatch.GetPartialResult(error)` 取得只读快照。证据以弱关联保留至原异常被回收，仅供当前进程读取，不保证异常跨进程序列化后仍可取回。`RequestCanceledException.MayHaveBeenSent/OutcomeKnown` 保持原值。新增六参数重载可传 `Action<RegisterReadChunk> progress`，每块入库后同步回调；回调耗时计入整批总期限，回调异常也保留快照。回调不得同步重入会话生命周期。普通失败响应仍返回非完整批次；Int32/Single/工程量辅助接口抛出失败异常时也附上该批证据。没有自动重试或补发。

时间字段的兼容变化：`RegisterReadChunk.ReceivedAtUtc` 由 DateTime 改为 **DateTime?**，未收到有效响应时为 null；`CompletedAtUtc` 对成功、协议异常和超时均记录本机操作终态。有效 Modbus 异常响应虽然 IsSuccess=false，仍有接收时间。这里的接收时间沿用会话完成校验的本机 UTC 时刻，不表示网卡到达、设备采样或数据新鲜度。工程量仅从成功读取产生，因此其 ReceivedAtUtc 仍非空。使用该硬件层 API 的消费者需重新编译，并处理可空字段；通信程序集 AssemblyVersion 仍固定 1.0.0.0。

JSON 输出改为 JsonTextWriter → 固定大小字符/UTF8 编码缓冲 → 有界暂存流，生成过程中按 UTF8 实际字节数拒绝超限，暂存容量不倍增越过限制；成功后才向调用方流写入完整字节。限制包含 JSON 引号、转义和多字节字符。失败会保留原异常，调用方目标流保持打开且序列化失败不写入半份文档。返回数组与暂存可能短暂各占一份上限，固定编码缓冲也有额外开销；对象图、预先存在的大字符串、自定义转换器分配及其不合作执行不受此额度控制。使用显式设置创建 Newtonsoft 序列化器，输出不再合并进程级 JsonConvert.DefaultSettings；安全设置与输出行为由本实例控制。

独立实现互操作使用测试项目固定的 [NModbus 3.0.83](https://www.nuget.org/packages/NModbus/3.0.83)（PrivateAssets=all），通信核心和设备正式依赖不新增该包。服务端创建遵循 [NModbus 官方示例](https://github.com/NModbus/NModbus/blob/master/Samples/Program.cs)，通过独立服务端的寄存器存储核对 125+1 读取、FC06 写入及 CDAB 字序；串行请求会话和多路复用会话均覆盖。对端仅绑定 127.0.0.1 随机端口，不代表真实串口、RTU 时序、TLS、特定 PLC 固件或全部 Modbus 功能码已经互操作验收。

## 18. 0.3.0.10：协议能力、准入证据与最终交付边界

`CommunicationSession.ProtocolKind` 是创建时由实际拆帧委托确定的只读能力：标准 ModbusRtu、标准 ModbusTcp 或 Custom。寄存器访问器的 ForRtu/ForTcp 工厂现在校验该能力；不匹配或未知自定义包装器在创建时抛 ArgumentException，提交数为零。RTU 会话可使用 TcpTransport 隧道，不能按传输介质猜测协议。自定义包装器需要自行提供对应访问逻辑，不能凭名称声明为标准协议绕过校验。

多路复用请求注册不再立即设置 SendTimeUtc，必须在底层帧预算准入成功、进入自定义管线之前才记录许可。预算拒绝且未获得该许可时，返回新增的 `RequestCompletionReason.AdmissionRejected`、MayHaveBeenSent=false、SendTimeUtc=null；错误对象仍保留 PayloadBudgetExceededException。AdmissionRejected 追加于枚举末尾，既有数值不变；诊断及遥测计数包含此类别，不进入自动重试。已经注册的事务号仍保留到新连接，不能因本地拒绝复用。若管线先转发再抛出同类异常，则仍是 SendError/MayHaveBeenSent=true。准入许可仍是保守证据，不证明物理字节已发出。会话未就绪现在抛具体的 SessionUnavailableException，重复事务号/请求 ID 等逻辑错误不冒充此类型。

批量读取每次 progress 回调返回后及最终成功交付前检查取消/整批期限。最后一块回调超时也抛 TimeoutException；最后交付前观察到取消则抛 OperationCanceledException。异常仍由 GetPartialResult 关联已完成块；如果所有块均已校验，异常附带的快照可以 IsComplete=true，表示数据完整，不表示交付及时或取消不存在。普通通信失败响应维持非完整批次返回契约；未提供回调的超时失败响应不额外改成另一层异常。进度回调须合作返回，库不能抢占阻塞回调；同步回调超期只能在它返回后报告，不能保证严格墙钟时间内返回。

JSON 写入现在也在进入对象/数组/构造器容器之前检查实例 MaxDepth，默认 64，与输入限制对应。65 层以上在生成阶段拒绝；UTF8 字节上限继续独立生效。原始 JSON 片段会绕过容器计数，因此 WriteRaw/WriteRawValue（包括 JRaw 或依赖这些方法的自定义转换器）现在明确拒绝；这属于有意的兼容变化。转换器应通过标准 WriteStartObject/WriteStartArray/WriteValue 等接口输出。已有对象图、自定义转换器额外分配或不合作执行仍不受此资源额度约束。序列化失败仍不向调用方流写入半份文档，不关闭调用方流。

TransactionSpaceCoordinator 按会话弱关联整个轮换操作的互斥门。第二个重入调用立即抛 InvalidOperationException，不排队执行额外断开，不影响首个调用，也不阻塞其他会话。取消/失败/超时释放操作门；排空失败仍保留会话的准入暂停。后续可显式重试。此门不能协调绕过入口的手工 Connect/Disconnect，宿主仍须有唯一连接所有者，不自动重放请求或恢复设备动作。

压测不再按 InvalidOperationException/Timeout 等宽泛类型一概放行。只有具体 SessionUnavailableException 的断线快照，或已断线状态下匹配的链路异常/完成原因，才归入本回环注入场景的预期失败；预算拒绝、重复事务号等逻辑异常、未知超时继续计入 unexpectedFailures。报告同时提供 expectedInjectedFailures 及有界 failureSamples：最多 128 条、每类最多 16 条，保存截断后的消息/堆栈、请求 ID、连接代龄、状态和发送证据。样本不是全量审计，计数不能由样本数量倒推。带采样的性能结果不宜直接与旧无采样版本比较。`--verify-classifier` 提供不访问网络的 12 项分类/计数检查，生态验证的 RunBenchmark 路径会先执行该检查。

驱动可在会话检查之后、取得写入锁之前断线。内置 TCP/串口发送入口使用 TransportUnavailableException 标识这种未开始本次写入的状态，仍继承 InvalidOperationException 兼容原捕获逻辑。它不撤销上层已取得的帧许可，也不能证明自定义管线从未转发；压测只在同时具有断线快照时将此具体类型视为注入链路故障，不放行其他 InvalidOperationException。

## 19. 0.3.0.11：继承协议即可接入的请求应答客户端

新增 `Protocols/RequestResponseProtocolBase<TRequest,TResponse>` 和 `Sessions/RequestResponseClient<TRequest,TResponse>`。旧 IProtocol、CustomProtocolBase、CustomEncoderBase、CustomDecoderBase 及原会话入口保持兼容；其纯编解码函数可以在新钩子里复用。新基类把请求组包、帧边界、关联、设备异常与类型转换统一起来，不要求用户组装一组调度器委托，也不要求继承会话改写安全流程。

### 用户覆盖哪些方法

- `EncodeCore`：把请求对象组为完整报文。协议最大帧长、名称和版本在构造时固定。
- `ExtractFrameCore`：返回现有 DecodeResult<byte[]>，明确 Complete、NeedMoreData 或 InvalidFrame 等状态，以及消费字节数。窗口是完整的尚未消费缓冲，不是每次新增的分片；外部接收缓存由库持有。
- `MatchesCore`：完整验证响应与请求的关联及校验码/长度。单纯检查功能码不足以建立关联。
- `DecodeCore`：把已校验响应转换成用户类型。
- 可选 `GetResponseErrorCore`：确认属于本请求且已校验的设备异常应答，默认 null。此方法在正常匹配之前调用，必须自行校验异常应答归属。
- 可选 `OnConnectionReset`：在已排空的新连接上重置协议辅助状态，默认无操作；无操作 Connect 不重复重置，不得在这里发送设备命令。

公共入口不可虚拟覆盖，统一复制边界数组、验证长度/消费进度并串行调用钩子。Complete 不得返回空帧、零消费或超出输入/单帧上限；达到最大帧长仍 NeedMoreData 立即作为协议错误处理。坏帧不自动跳字节、重发或确认恢复。回调同步重入协议/客户端会快速拒绝，避免与接收锁互等。每个协议实例仅绑定一个客户端，即使旧客户端已经关闭，也应为新客户端创建新实例；配置和辅助状态不要跨所有者共享。

### 最短可运行示例

核心包内提供 `Examples/CustomProtocolExample.cs`，包含完整的派生协议、请求/应答类型和纯内存模拟传输。可以直接执行：

```csharp
var reply = await CustomProtocolExample.RunSimulatedAsync();
if (reply.IsSuccess)
{
    byte command = reply.Value.Command;
    byte[] data = reply.Value.Data;
}
```

接自己的设备时，由宿主创建尚未连接的 Transport，然后使用同样的客户端入口：

```csharp
var client = new RequestResponseClient<ExampleCommand, ExampleReply>(
    transport, new ExampleRequestResponseProtocol());
try
{
    await client.ConnectAsync();
    var reply = await client.SendAsync(
        new ExampleCommand(1, new byte[] { 10, 20 }),
        TimeSpan.FromSeconds(1), cancellationToken);
    if (reply.TryGetValue(out ExampleReply value))
    {
        // 使用 value；失败时检查 reply.Error 和 reply.WireResponse。
    }
}
finally
{
    await client.DisposeAsync();
}
```

Example 协议仅用于教学：A5 + 命令 + 两字节大端长度 + 数据 + XOR，最大数据 1024 字节，没有事务号，也不提供认证或加密。真实设备必须按厂商文档实现自己的派生类，不能把示例字节当作真实设备指令发送。上面 transport 和 cancellationToken 由宿主提供；纯内存 RunSimulatedAsync 不打开任何端口。独立 NuGet 包消费者也实际运行该示例，避免只有源码引用才能接入。

### 生命周期、预算与证据

客户端独占 Transport 与内部调度器。创建时拒绝已连接的 Transport，不关闭创建失败时由调用方持有的活动连接；先关闭/排空旧所有者，再交给新客户端。默认 DisposeAsync 会释放 Transport；LeaveTransportOpen 仅移交资源清理责任，不允许共享连接，新客户端仍须从未连接状态开始。

默认一次上线路一个请求，允许有界并行提交排队，不提供任意私有协议的多路复用。RequestCapacity 默认 256，在编码前限制客户端操作数量；编码/解码回调未返回继续占用该层名额。LocalAdmissionRejections 统计该层拒绝；调度器统计仍只描述其实际准入的请求。IsDrained 同时检查客户端操作和实际调度器排空，取消调用方等待不表示驱动已经退出。

MaxRequestPayloadBytes 默认 1MiB、MaxPendingPayloadBytes 默认 16MiB，约束已有调度器持有的载荷副本。MaxReceiveBufferBytes 默认 4096，各项配置必须容纳协议单帧上限。协议快照、回调临时数组、业务对象及调用方保留的结果不计入调度器载荷额度，整个进程不是一个统一字节硬上限。钩子必须快速、有界、无 I/O；库不能阻止任意用户代码自己分配额外内存或阻塞。

整次调用期限覆盖编码、排队、线应答和业务解码；同步钩子不可抢占，超期只能在回调返回后报告。已成功编码但跨越断开/重连边界的旧调用不会重新绑定新连接。活动协议操作未排空时 Connect 快速拒绝；如需终止旧操作，先显式 Disconnect 并等待 IsDrained。

ProtocolReply.IsSuccess/HasValue 同时要求线请求成功和类型解码成功；失败时 Value 抛异常，可用 TryGetValue。WireResponse 始终保留线终态快照，每次读取返回独立数据副本。业务解码失败记录 DecodeError，不把已经确认的线应答改成设备未响应，也不自动要求设备复位。最终交付超时/取消时抛出异常，通过 ProtocolExchangeEvidence.GetResponse(error) 取回已经确认的应答；发送中取消仍沿用 RequestCanceledException 的 MayHaveBeenSent/OutcomeKnown 语义。弱关联仅在原异常当前进程生命周期内有效。

自定义协议及 RTU 默认对已发送但结果未知的请求执行显式恢复隔离。Disconnect/Connect 不自动确认设备恢复，不重放命令；宿主取得设备级恢复依据后才调用 ConfirmProtocolResynchronized。底层数据来源保证继承原会话：内置带连接身份的驱动能拒绝迟到旧回调，旧第三方驱动仍须自行排空回调。

Dispose() 发起关闭；需要确认完成请 await DisposeAsync()。带期限的 DisposeAsync 只限制等待，不撤销后台清理。关闭任务同时等待会话和已进入的协议操作，阻塞钩子未退出时状态不报告 Completed，可查询 GetShutdownStatus。

### 内置 Modbus 与扩展边界

`ModbusRtuRequestResponseProtocol` 接受现有 RTU helper 生成的 byte[]，返回完整响应 byte[]；`ModbusTcpRequestResponseProtocol` 接受 ModbusTcpRequest，返回 ModbusTcpResponse。标准适配器封闭并复用已有校验，TCP PDU 形状在编码阶段验证；校验副本不改变线上 UnitId。客户端以实际封闭类型选择标准拆帧器，保留 TCP 事务号不复用与 TransactionSpaceCoordinator 支持，不能以 Name="Modbus-TCP" 绕过自定义协议的恢复策略。

既有 Hardware/ModbusRegisterClient 保持原入口和行为；不要把新旧客户端同时接到同一 Transport。新客户端不暴露可写的底层会话。自定义日志沿用旧接口时，未知地址/功能字段为 0，不把自定义帧前两个字节猜成 Modbus 地址/功能码。

本轮实现参考了 [TouchSocket 的抽象筛选与状态结果](https://github.com/RRQM/TouchSocket/blob/master/src/TouchSocket.Core/DataAdapter/Custom/CustomDataHandlingAdapter.cs)、[其 Gitee 公开源码](https://gitee.com/RRQM_Home/TouchSocket/blob/master/src/TouchSocket.Core/DataAdapter/Custom/CustomDataHandlingAdapter.cs)、[SuperSocket 的过滤/解码职责分离](https://github.com/kerryjiang/SuperSocket/blob/master/src/SuperSocket.ProtoBase/PipelineFilterBase.cs) 与 [DotNetty 的消费进度检查](https://github.com/Azure/DotNetty/blob/dev/src/DotNetty.Codecs/ByteToMessageDecoder.cs)。采用扩展边界思路，没有引入这些库依赖或照搬坏帧自动跳过策略。证据、Gitee 访问结果及验证记录放在 artifacts/communication-protocol-extension-20261026。

诊断工具另外给非预期错误保留采样名额：128 条总样本中，预期断线最多占用 64 条；同一结果类型的预期/非预期分别限制为 16 条，避免大量正常断线掩盖稀有错误。该调整只保留证据，不放宽故障判定。实际准入时重新扣除等待接收锁的时间；此时取消以尚未发送的 RequestCanceledException 报告，不将本地取消误当成设备未知执行。

## 20. 0.3.0.12：断线故障通知的代龄隔离

强化断线注入复现了两类先前未留全证据的异常：旧请求在帧准入前因代龄变化被拒绝，却记成普通 SendError；帧会话失效后，故障通知可能延迟到重连完成，原先无来源的 FailAll 会误终结新连接请求。

帧会话现在在失效锁内捕获故障所属的原代龄，再随内部通知交付。多路请求会话只终结属于该代龄的请求；显式断开、重建和释放仍按所有者意图清理全部旧请求。即使旧通知到达时新连接已经 Ready，也不能结束新请求。确定性回归暂停旧故障通知，完成重连及新请求发送后再释放通知，验证新请求仍能接收自己的响应。

帧准入代龄不匹配改抛 `ConnectionEpochExpiredException : IOException`，保留 ExpectedEpoch/ActualEpoch。多路请求终态改为 ConnectionLost，未取得发送许可时 MayHaveBeenSent 仍为 false、SendTimeUtc 仍为 null。异常继续派生自 IOException；原来按 SendError 枚举统计此情况的消费者需接受更准确的 ConnectionLost 分类。测试的预期故障判定没有放宽，逻辑异常、超时、预算拒绝和健康连接上的链路错误仍不作为预期断线。

这次复现给出了具体缺陷及修复证据，但无法补回早期那一条已丢失的异常详情，因此不声称它与本次任一条记录逐条对应。复现、回归、修复前后压力运行及最终指纹保存在 artifacts/communication-disconnect-fix-20261026。
