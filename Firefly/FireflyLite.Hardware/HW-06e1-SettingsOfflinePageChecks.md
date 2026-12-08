# HW-06e1 — 正式 Settings 离线构建与页面检查

## 前置验收
HW-06d3 最终提交 9704161 的双模式 CI 47993840868 已完成且 success。

## 构建范围
重新核对正式 Settings 的直接项目引用 Business、Core、Model、Application.UI，以及相关传递引用 Hardware、Hardware.Galvo.Base、Communication、Logger、Vision。复用已声明的 NuGet 包版本：Model、Core、Communication、Hardware.Galvo.Base、Logger、Application.UI 的 packages.config。Settings 没有独立 packages.config，其 Newtonsoft.Json HintPath 由现有 Model 等项目依赖还原。只编译正式 Settings 项目及其声明的依赖，不启动 Shell、不执行硬件测试、不改写项目引用、不复制生产源码。

## 本轮验收入口
新增 FireflyLite.Hardware.OfflineChecks/Run-SettingsPageChecks.ps1 和独立 settings-offline-page.yml。
- 分别构建正式 Settings Debug / Release x64，保留日志、DLL SHA256。
- 在 x64 STA Windows PowerShell 中，仅实例化真实 DeviceSettingsPage 及临时 WinForms 宿主，不实例化 Presenter、设备对象或业务流程。
- 使用无真实设备参数的人工视图模型，检查设备树配置禁用文案与选中行、只读多行摘要、主题色、滚动设置、窗口缩小时摘要可达及资源切换隐藏旧摘要。
- 记录 1280×800 与 1000×700 客户区的摘要渲染及空资源渲染；CI 检查指定日志、哈希、PNG 均存在且非空，并核对固定 PASS 标识。图片仍需视觉复核，不把非空文件等同于像素级验收。
- 原硬件离线双模式工作流保持不变。新增工作流使用路径过滤，文档单独提交可能不会触发页面检查；以实际触发的代码提交记录为准。

## 限制与后续
本轮只增加构建和测试入口，不修改生产 UI、Designer、主题、配置保存或运行逻辑。未验证 Presenter 基线接入、数组内未知字段、真实资源保存/取消、实际标定或设备操作，也不宣称完整解决方案通过。新工作流的构建、渲染和检查结果以实际 CI 为准。HW-06e2 根据首次正式构建和渲染证据修复缺陷，并补充离线编辑页生命周期验证。
