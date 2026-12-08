# HW-03a — 相机公共配置描述与 Camera.Base 边界

## 前置验收

HW-02c 最终提交 dc63a16 的 workflow 47982045941 已完成且 success；固定 15 组检查及新增清单子检查已纳入该运行。该证据不是完整解决方案或实机验收。

## 源码依据

- Model/Devices/CameraDeviceFile.cs：保留 Brand、CameraType 原始字符串。
- Model/Devices/CameraCaptureConfig.cs：KwmCaptureConfig 与 RvbCaptureConfig 分离；前者曝光单位微秒，后者毫秒。如本配置模型有分别的 2D/3D 参数字段。
- Business/Devices/ResourceLoader.cs：仅识别精确字符串 KWM、RVBUST，并读取各自 DTO。
- Business/Devices/ResourceValidator.cs：Mono 与 Stereo 对应内参成像单元数量 1 与 2，未知类型不接受。
- CameraCalibrationConfig.cs：现有内参及外参模型保持不变。双目相对位姿等未确认字段不在本次变更范围。

## 实现

新增 Model/Devices/CameraConfigurationProfile.cs，包含 CameraImagingLayout、CameraCaptureSchema、CameraExposureUnit 和只读 CameraConfigurationProfile。该描述反映软件已识别的配置格式，不是厂商硬件能力清单。

- 原始字符串保留；识别采用大小写敏感的现有规则。
- 成像组织与配置品牌独立判断；不推断品牌与具体硬件型号的支持组合。
- 未知格式的 HDR/独立 2D/3D 字段标记为 null，而不是 false。
- MatchesCaptureSchema 仅匹配品牌及 DTO 类型，不代替资源 Key、字段内容、标定或硬件兼容性校验。
- 无 SDK、设备实例、通信、真实采集或设备控制依赖；无 JSON 格式变更。

本阶段将描述类型放在现有 Model 项目，暂不新建只有空接口的 Camera.Base 程序集。后续如需独立相机公共项目，应在明确厂商边界后由其依赖 Model，不让 Model 依赖厂商 SDK。视觉算法、处理结果和 UI 保持独立职责。当前未将描述接入现有资源加载器或 Settings，避免改变既有行为。

## 回归检查

独立检查项目加入新源码白名单。在 ModelReportedValues 内执行 CameraProfileKnownSchemas、CameraProfileUnknownDeclarations、CameraProfileCaptureMatching 三项子检查。固定 15 组 CI 入口不变；本阶段新检查结果以实际 CI 为准。

真实设备能力、SDK 支持及完整解决方案编译未验证。后续 HW-03b 可完善厂商无关的离线图像样本及元数据描述，并在离线预览中验证。
