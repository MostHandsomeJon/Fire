# HW-06a — 设置界面数据绑定审查及诊断定位修复

## 前置验收
HW-05b 最终提交 b6978d9 的双模式 CI 47990836842 已完成且 success。

## 现有调用链
- DeviceSettingsPresenter.Reload 通过 IDeviceAssemblyService.Load 获取离线装配，再调用 DeviceSettingsViewModelBuilder 构建设备列表和诊断。
- DeviceSettingsViewModelBuilder 为纯数据转换层，设备导航使用 C/G + 装配列表索引；详情按索引查找，不能以业务 Key 替代行标识。
- DeviceSettingsPage.ShowIssues 逐条展示 IssueRow；OnIssueDoubleClick 仅当 DeviceId 非空时发出跳转事件。
- DeviceEditSession 管理资源草稿和保存，未纳入本次执行验证。
- 控件及页面已使用 FireflyTheme、FlatScrollHost 等既有样式；本轮不修改 Designer、颜色、布局或控件。

## 本轮修复
原 BuildIssues 使用 FindDeviceId 按 Key 找第一台相机或振镜。重复 Key 时诊断可能错误定位。改为从 OfflineDeviceInventory 的只读快照构建 Ordinal 候选索引，只有唯一匹配才生成导航 ID；跨类别或同类别重复时显示“重复 Key，无法唯一定位”，不触发错误跳转。缺失、空白、未匹配 Key 亦不产生导航 ID。保留全部原始诊断、顺序、资源类型、字段、消息与路径，不修改装配或设备配置。

## 测试
独立检查项目链接两个现有 Settings ViewModels 源文件，不引用 Settings 整体、WinForms 或设备实例。SettingsIssueNavigationIdentity 使用空配置的人工装配，覆盖重复、唯一、大小写、空白、全局与未知 Key，以及诊断信息保留。纳入既有 ModelReportedValues 检查组；双模式实际验收以 CI 结果为准。未执行正式 Settings 编译或实际窗体渲染。

## 后续
- HW-06b：设备列表统一复用 OfflineDeviceInventory，保留 C/G 行索引与现有显示风格。
- HW-06c：相机配置描述及内参清单的离线展示接入。
- HW-06d：审查编辑会话的大小写规则与装配检查差异、固定长度控件收集可能丢失额外条目的问题。当前不改变保存逻辑。
- HW-06e：正式设置界面样式、交互与离线回归证据。

本轮仅修改离线诊断导航与测试，不改真实设备操作、标定数据、工程文件格式或设备运行控制。
