# HW-05a — 如本单目与双目配置兼容性审查

## 前置证据
HW-04b 最终提交 3fad315 的双模式 CI 47986911665 已完成且 success。本轮依据该分支现有源码，不将未知旧相机 SDK 视作如本 SDK，不声称已验证厂家硬件。

## 现有模型及控件
| 源码 | 审查结论 |
|---|---|
| Model/Devices/CameraCaptureConfig.cs | RvbCaptureConfig 共用 CaptureParameters 与 Hdr；单目、双目不另建采集 DTO。现有曝光字段声明使用毫秒。 |
| Model/Devices/CameraCalibrationConfig.cs | 单目一组成像单元，双目两组；现有 CameraIntrinsicUnit 仅有 Name、Matrix、Distortion。未发现明确的双目相对位姿字段；后续需单独审查，不把设备间外参当作左右成像单元关系。 |
| Business/Devices/ResourceValidator.cs | 检查资源身份、品牌、相机类型和内参单元数量；采集内容委托 CaptureContentValidator。 |
| Business/Devices/CaptureContentValidator.cs | 按 DTO 类型进行离线内容检查，现有如本 HDR 列表结构为三行；不证明硬件兼容性。 |
| Application.Settings/DeviceSettings/Controls/Capture/RvbCaptureControl.cs | 绑定既有 RvbCaptureConfig，提供显示及编辑读取。 |
| Application.Settings/DeviceSettings/Controls/Capture/RvbHdrControl.cs | 既有 HDR 独立控件。 |
| Application.Settings/DeviceSettings/Controls/Calibration/MonoIntrinsicControl.cs | 从列表索引 0 显示单目内参。 |
| Application.Settings/DeviceSettings/Controls/Calibration/StereoIntrinsicControl.cs | 从列表索引 0、1 显示左右内参；角色身份及缺失资源保存行为需在后续审查。 |
| Application.Settings/DeviceSettings/Presenters/DeviceSettingsPresenter.cs | 通过离线装配服务获取资源，并按具体 DTO 建立设置内容。 |

## 缺陷修复
原 BandwidthPercent 大小比较未显式排除 NaN，新增有限数值检查。仅修复离线配置诊断，保留原有区间与字段名，不增加实际设备参数建议、写入、SDK 操作或运行控制。

## 回归
独立检查项目链接现有纯内存 CaptureContentValidator，不引用整个 Business 项目。RvbSharedConfigurationSchema 验证两个成像组织共享格式、内参数量独立及缺失资源块的诊断；RvbInvalidConfigurationDiagnostics 验证非有限百分比、空 HDR 项、缺失列表项、原始诊断路径及输入不被改写。样本均为无效或不完整的内存 DTO，不能作为设备配置。两项纳入固定 15 组中的 ModelReportedValues，保持双模式验收。新 CI 以实际结果为准。

## 后续与限制
HW-05b 继续审查内参资源结构、左右角色身份、缺失项和外参语义。当前未获得可核实的如本厂家 SDK 与具体型号文档，未新增厂家项目或设备操作，未修改现有 UI 和 JSON 结构，未执行整个解决方案构建；实际硬件适配和专业验收仍未完成。
