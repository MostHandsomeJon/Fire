# HW-M03 — 相机公共资料与设备管理界面整合

## 前置验收
HW-M02 提交 ece2083 的 Hardware offline contract checks 48031169077、Settings offline page checks 48031168514 均 completed / success。

## 实际修改
Camera.Base 新增 OfflineCameraConfigurationText.cs，复用 Model.CameraConfigurationProfile 格式化离线资料中文文本，不重复定义厂家、成像类型或配置 DTO。显示原始品牌/类型、现有配置识别结果、已有内参结构描述及“实际设备支持未验证”。未知声明原样保留，缺失使用占位。Settings 正式项目只新增 Camera.Base 项目引用，原有 BuildCameraOfflineSummary 委托公共格式器，不引用 Kwm/Rvb 厂家项目。保持现有控件、主题、配置读写及导航。

## 回归
双模式检查加入公共资料文件，验证已有三个厂家/成像配置示例与 Settings 输出完全一致、未知文本、缺失语义及程序集身份。正式 Settings 工作流加入 Camera.Base 触发路径，页面检查明确装载该资料程序集并核对原始声明及未经实机验证提示。实际结果以最终 CI 为准。

## 边界
仅整合只读资料描述，不是实际相机设备基类、SDK、运行时注册或采集实现；不修改设备控制和配置写入。真实设备实现及安全验收由合格维护人员负责。此次选择在 Camera.Base 保留可独立复用的中文资料文本，不引入 UI 框架；正式页面布局仍待实际截图人工审查。
