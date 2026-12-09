# Camera.Kwm — 模块职责与资料状态

## 当前实现
本项目是独立离线配置资料类库（.NET Framework 4.8.1、x64、C# 7.3），仅引用 Camera.Base 与 Model，未引入 Prism 或其他表现层框架。KwmOfflineModule.Describe() 复用现有 CameraConfigurationProfile 的 KWM / Mono 配置声明；这不是厂家设备支持清单。

## 已有配置及职责归属
| 内容 | 现有归属 |
| --- | --- |
| 相机设备文件、采集配置结构 | Model.Devices |
| 配置格式描述 | Model.Devices.CameraConfigurationProfile |
| 公共离线资料 | Camera.Base |
| Kwm 离线资料入口 | Camera.Kwm.KwmOfflineModule |
| 配置读取及资源装配 | Business.Devices |
| 配置编辑及显示 | Application.Settings |
| 视觉算子及流程文档 | Vision |

## 历史审查证据
参见 [HW-04a](../FireflyLite.Hardware/HW-04a-KwmLegacyReview.md) 与 [HW-04b](../FireflyLite.Hardware/HW-04b-KwmConfigurationGapReview.md)。这两份仓库报告记录了旧项目的职责混杂与配置结构差异。本轮重新阅读的是报告及当前源码，未重新验证原始压缩包，也没有将旧代码或配置直接复制到本项目。旧版配置与新版格式的等价性尚未确认。

## 新提供资料的静态核查（2026-12-09）
范围限定为相机与振镜；不迁移旧工程的机器人、输送带、传感器及其专用依赖。已直接检查 IntelliCarve.Hardware.zip（398 个文件）及 camera_server_GPU.zip（36 个文件），读取旧相机模块类型声明、工程配置及本次上传的接口文件。未执行任何 EXE、加载原生库或访问设备。

| 核查对象 | 实际证据 |
| --- | --- |
| 旧 KwmVision.dll | 484864 字节；三个归档副本 SHA-256 均为 a1f14a4ca9b1290e12d4a128370d422c7082287c4f243060251941365fb9788a |
| 本次 KwmVision.dll | x64 PE DLL；575488 字节；SHA-256 eb7be2e39815d02345dd354a70429d6e86e2402f1bc769c7d5f15351407dc4db |
| 接口名称一致性 | 静态导出表 55 项 Kwm 命名导出；头文件声明 55 项，C# 声明 54 项，均有同名导出；数量差异为头文件已标记废弃的接口 |
| 原相机服务包 | x64 EXE、26 个 DLL 及配套资源；不能仅凭目录名断定视觉库支持 GPU |
| 原设备源码 | KwmCameraDevice、KwmVisionWrapper、KwmCameraServerHost 等；旧工程中另有 EpicEye 相关类，未证实与如本对应 |

旧 DLL 与本次 DLL 哈希不同，不能认定旧互操作层与新库等价。新库的直接导入包含厂家相机库、PCL、OpenCV 与 Windows 运行时；仅核对名称，不证明版本、传递依赖或授权兼容。SDK 正式版本、结构体 ABI、编码、依赖完整性及厂家专业验收仍待确认。没有将上传的源码、二进制、标定数据或日志复制到仓库。本次仅更新资料核查记录，不修改运行时实现。

## 待核实资料
| 资料 | 状态 |
| --- | --- |
| 正式厂家名称与产品型号清单 | 未核实 |
| SDK 正式版本及授权条款 | 未核实 |
| 厂家文档发布日期及适用型号 | 未核实 |
| 适用的软件平台声明 | 未核实 |
| 实际设备专业验收记录 | 尚无已验证证据 |

已有配置示例不可替代上述资料。不得据此声称实际设备已接入。

## 验收与边界
HW-C02 提交 b9f7b34 的公共契约 CI 48026151293、Settings CI 48026151231 均 success。正式模式已核对三相机资料程序集。HW-C03 不新增重复 DTO、服务或测试框架，仅明确 Kwm 模块资料及职责。实际 SDK、设备基类及驱动、运行行为与相关安全验收应由合格维护人员负责。未修改设备控制、配置数值、工程格式或界面。完整解决方案尚未验收。
