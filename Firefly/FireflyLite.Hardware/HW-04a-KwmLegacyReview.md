# HW-04a — Kwm 旧代码静态审查及离线数据兼容性

## 前置证据
HW-03c 最终提交 d147259 的双模式 CI 47983364901 已完成且 success。本轮重新读取用户提供的 MartianTool-曲面贴图-振镜-相机.zip；未加载或运行其中任何二进制文件。

## 源码核对
| 原始文件（ZIP 内相对路径） | 静态观察 |
|---|---|
| IntelliCarve.Hardware/Devices/Camera/KwmCamera/IKwmCameraDevice.cs | 接口混合相机与视觉处理职责，依赖具体 ProcessingContext 及厂家类型。 |
| IntelliCarve.Hardware/Devices/Camera/KwmCamera/KwmCameraDevice.cs | 1666 行；27–53 行 PreviewCapture 保存 Width、Height、Intensity（byte[]）、Depth（float[]）及 PlyPath；亮度缺失为 null，深度注释说明无效点为 NaN。 |
| IntelliCarve.Hardware/Devices/Camera/KwmCamera/KwmCameraServerHost.cs | 独立的厂家进程管理职责；不迁入 Model。 |
| IntelliCarve.Hardware/Devices/Camera/KwmCamera/KwmVisionWrapper.cs | 原生接口、互操作结构体及视觉相关声明；不迁入公共数据模型。 |
| IntelliCarve.Hardware/Contracts/Camera/Kwm/ConnectParam.cs | 连接描述和输出路径混在同一类型；新项目已有独立设备文件和装配资源结构。 |
| IntelliCarve.DebugTools/Config/Camera/KwmCameraProfile.json | ProfileKey、CameraKey、Capture、Roi、Processing、Calibration、Output、Preview 分区；含注释，未作为严格 JSON 直接反序列化。 |
| IntelliCarve.DebugTools/Services/IKwmCameraSessionHost.cs | 旧调试工具专用会话接口，预览结果直接依赖旧设备及厂家类型。 |

## 配置结构差异（仅静态描述）
旧 ProfileKey 与新资源 Key 均用于标识配置，但是否可直接映射尚未验证；旧 CameraKey 与资源自身身份需区分。旧文件 Capture 使用平铺字段与 HDR 分组，Firefly KwmCaptureConfig 使用 NamedOption、KwmExposureMode、KwmHdrExposure 等嵌套 DTO；不直接复制旧 JSON。两边均声明曝光时间以微秒保存。旧文件中的视觉处理、输出和预览分区与新工程职责不同，不直接合并。旧配置还有亮度生成及多个过滤字段，不能假设 Firefly 已覆盖它们。未验证 SDK 版本、数值范围、厂家许可或实际硬件能力。

## 本轮可复用的离线数据契约
旧 PreviewCapture 的单通道数组语义为本轮数量检查提供依据。OfflineCameraSample 新增 RasterPixelCount（Int64，点云为空）及 MatchesSingleChannelElementCount，仅比较人工或导入样本元数据的逻辑元素数；不解释字节长度、行步长、多通道格式、实际深度值或有效性。未建立从旧设备实例到新模型的运行时适配器。没有实际文件读取、原生句柄、设备通信、坐标变换或加工路径。
OfflineRasterElementCount 子检查验证正常数量、数量不匹配、负值、极大尺寸整数边界及点云/图像数量区分。纳入固定 15 组检查的 ModelReportedValues，源码与正式 Model 双模式均应执行。

## 后续边界
保留现有 Firefly 配置结构；旧版 SDK 和操作逻辑不直接复制。HW-04 后续可继续完善离线配置差异报告和人工样本展示，HW-05 对如本进行相同的源码与资料核查。真实设备接入与专业验收不在本阶段范围；本轮新代码的 CI 状态以实际运行证据为准。
