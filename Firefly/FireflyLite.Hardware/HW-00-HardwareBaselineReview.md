# HW-00 — 硬件层基线审查与离线接入边界

## 1. 基线和范围

- 仓库：MostHandsomeJon/Fire。
- 来源：integration/firefly-project-ui-int063，固定提交 2f89de7d2f3bf9a09b4a86009c422a04b34f9c12。
- 专项分支：feature/hardware-integration。
- 原集成分支继续负责工程及 UI，本分支不得覆盖其未合并工作。
- 基线 push CI 47974766970 显示 success，范围为 Integration offline project regression；不是实机或完整解决方案验收。
- 本阶段为静态审查、配置契约、离线测试规划；不加入真实设备控制、厂家 SDK 二进制或真实设备操作。

## 2. 已核对的 Firefly 文件

| 文件（相对于 Firefly/） | 观察与处理决定 |
|---|---|
| FireflyLite.sln | 已有 Hardware、Galvo.Base、Galvo.Ezcad3、Settings、Vision；不另建解决方案 |
| FireflyLite.Hardware/Abstractions/IDevice.cs | 现有通用生命周期、设备状态、事件和信息契约；不建立重复公共接口 |
| FireflyLite.Hardware/Management/IDeviceRegistry.cs | 注册中心负责存储和检索，不管理实例生命周期 |
| FireflyLite.Hardware/Management/DeviceRegistry.cs | ConcurrentDictionary 保证集合并发操作；不保证设备实例本身线程安全 |
| FireflyLite.Hardware/Services/IDeviceManagerService.cs | 同样提供注册、获取、移除、存在性查询；需先审查实现及调用点，不能直接删掉任一服务 |
| FireflyLite.Model/Devices/CameraDeviceFile.cs | Key、Brand、CameraType、IP、Port、超时、Enabled；Enabled 是配置意愿，不是在线状态 |
| FireflyLite.Model/Devices/DeviceAssembly.cs | 离线装配结果；配置引用和读取后的数据分离；IsValid 仅表示无装配问题 |
| FireflyLite.Application.Settings/FireflyLite.Application.Settings.csproj | 已包含 Kwm/Rvb 采集及 HDR、单/双目内参、外参、振镜及资源装配控件 |
| FireflyLite.Vision/FireflyLite.Vision.csproj | 已有独立视觉框架项目；设备数据与算法职责保持隔离 |

现有硬件项目以 .NET Framework 4.8.1、x64 为基线。本轮不改变框架、UI 样式、工程文件结构或项目引用。

## 3. 旧 MartianTool 压缩包差异

来源：用户上传 MartianTool-曲面贴图-振镜-相机.zip；仅核查源码路径及相机接口，不执行任何程序或装载原生 DLL。

| 旧接口/文件 | 观察 | 离线审查方向 |
|---|---|---|
| IntelliCarve.Hardware/Devices/Camera/KwmCamera/IKwmCameraDevice.cs | 原始采集与 ApplyRoi、Downsample、FilterStatistical、GenerateStl 等混在同一接口 | 相机数据契约与视觉算法契约分离，旧接口不能原样作为新 Base |
| IntelliCarve.Hardware/Devices/Camera/TransferCamera/ITransferCameraDevice.cs | 图像、点云、深度和相机参数是不同输出 | 用离线样本核对数据语义、格式、坐标系、单位；不假定所有设备输出相同 |
| IntelliCarve.Hardware/Devices/Camera/TransferCamera/EpicEyeSdkProcessClient.cs | 存在旧进程客户端文件 | 仅记录现有封装位置；如本具体型号与 EpicEye 的对应关系待厂家资料确认 |
| IntelliCarve.Hardware/Devices/Camera/PointCloud/IPointCloudCameraDevice.cs | 存在多个采集结果接口 | 核查结果契约及样本兼容性，禁止将旧命令透传作为通用配置 |
| IntelliCarve.Hardware/Devices/Camera/HikMonitorCamera/IMonitorCameraDevice.cs | 监控预览、录像等独立用途 | 不强制普通监控相机提供三维数据 |
| IntelliCarve.Hardware/Devices/Galvo/IEzcad3DDevice.cs | 旧振镜接口文件存在 | 只做文件清单与厂商依赖审查；不移植设备动作实现 |

兴诚 SDK 未确认；不能将其标记为已支持。SDK 版本、许可证、实际型号、如本单/双目差异均须独立核实。

## 4. 模块边界与后续离线开发

- Model：保存配置、资源标识和厂商无关数据；不保存 SDK 句柄、连接状态或 UI 控件。
- Hardware：保留现有通用设备契约；本阶段只完善文档、离线模型和模拟数据。
- Business：资源装配与离线状态展示的协调；不重复已有资源解析逻辑。
- Settings：复用已有编辑控件及主题，能力不明时显示“未验证”，不把离线校验通过显示成在线。
- Vision：使用离线采集样本验证中性数据契约；不把视觉算法移入设备公共层。
- 厂商独立程序集是后续目标，不预建空项目、不提交第三方二进制。真实设备接入须由专业人员依据厂家文档与设备安全验收另行完成。

## 5. HW-01 待处理的静态问题

1. 注册中心的接口注释与实现异常不一致：空键是 ArgumentException，空实例是 ArgumentNullException，重复键实际是 InvalidOperationException。先修正文档，不改变已有调用行为。
2. GetAllDevices 返回数组快照，IReadOnlyList 仅限制接口级写入，不是深度不可变集合；注释应区分集合与实例所有权。
3. UnregisterDevice 仅移除注册项，不释放实例。不得在文档中暗示已关闭或释放设备。
4. IDevice.InitializeAsync 使用 object，需先统计调用和兼容性，再决定是否增加强类型离线配置契约；本阶段不修改签名。
5. CameraAssembly 的离线有效性、Enabled、设备实际运行状态必须保持不同语义。
6. 核查 DeviceManagerService 与 DeviceRegistry 的调用点及责任重叠；未完成前不修改注册策略。

## 6. 中文注释和提交要求

新增及修改的公开类型、属性、字段、方法使用准确中文 XML 文档；方法按需包含 summary、param、typeparam、returns、exception、remarks。
方法内按逻辑阶段解释为什么校验、数据来源、失败分支、副作用和所有权，不逐行复述语法。注释必须与实现一致，尤其不得用“已连接”“已释放”“已验证”描述未发生的行为。
不改变既有公共控件样式；修改 UI 时单独给出渲染验证记录。每次提交明确范围、测试证据和未验证项，禁止把规划写成已实现。

## 7. 验收记录

HW-00：已核对上述源码、旧相机接口、分支基线及基线 CI。仅静态审查；未运行本地编译或实机验证，未证明全部硬件调用点已审查。
HW-01：后续先做现有通用接口的注释一致性修正与离线回归审查。
不得将本文件视为厂商支持清单或设备投产许可。
