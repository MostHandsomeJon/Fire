# Camera.Rvb — 模块职责与资料状态

## 当前实现
本项目为独立离线资料类库，采用 .NET Framework 4.8.1、x64、C# 7.3，仅引用 Camera.Base 与 Model。RvbOfflineModule.Describe() 复用 CameraConfigurationProfile 中 RVBUST / Mono、RVBUST / Stereo 的配置声明；不声明实际设备支持或可执行采集能力。Rvb 为现有软件配置命名，不是已核实的 SDK 名称。

## 配置职责
| 内容 | 现有归属 |
| --- | --- |
| 设备文件及共同配置结构 | Model.Devices |
| 单目与双目配置格式描述 | CameraConfigurationProfile |
| 只读内参资源清单 | OfflineIntrinsicInventory |
| 公共离线模块资料 | Camera.Base |
| 如本离线资料入口 | Camera.Rvb.RvbOfflineModule |
| 配置资源装配 | Business.Devices |
| 配置编辑和展示 | Application.Settings |
| 视觉算子及流程文档 | Vision |

单目和双目共用现有 RvbCaptureConfig，不另建重复 DTO 或拆分厂家程序集。成像单元显示位置不是已核实的物理身份。双目内部关系尚无独立字段，不能与设备间外参混同。本轮不增加标定计算、参数或转换。

## 历史审查
参见 [HW-05a](../FireflyLite.Hardware/HW-05a-RvbConfigurationReview.md) 和 [HW-05b](../FireflyLite.Hardware/HW-05b-IntrinsicInventoryReview.md)。本轮重新阅读当前模块、公共配置源码及上述报告，未重新核验厂家原始资料。

## 待核实
正式厂家资料、适用产品型号、SDK 名称及版本、许可与平台兼容性、单目和双目的实际差异、专业验收记录均尚未核实。不能将未确认的旧项目相机 SDK 认定为如本实现。

## 验收边界
HW-C03 提交 b460878 的公共契约 CI 48026653142 completed / success。HW-C04 仅完善现有模块文档，不新增框架、重复模型、设备驱动、运行行为或界面修改。真实设备和相关安全验收由合格维护人员负责，完整解决方案仍未验收。
