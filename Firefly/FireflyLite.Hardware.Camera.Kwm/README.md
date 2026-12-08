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
