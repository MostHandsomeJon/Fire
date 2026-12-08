# HW-02a — 设备资源、登记服务与身份边界

## 1. 前置验收

HW-01d 提交 597067f 的 GitHub Actions 47978867328 已完成且为 success；该工作流明确要求 15/15 和退出码 0。此结果只覆盖普通内存契约检查。

## 2. 已读取的调用边界（本轮静态检查）

| 位置 | 实际行为 |
|---|---|
| Shell/CompositionRoot.cs | 注册 IDeviceAssemblyService/DeviceAssemblyService、IDeviceManagerService/DeviceManagerService、IHardwareEventService/HardwareEventService；未发现 IDeviceRegistry 注册。 |
| Business/Devices/DeviceAssemblyService.cs | Load 读取配置和资源；相机、振镜共用 Ordinal HashSet 检查重复设备 Key；重复项仍保留以展示问题。 |
| Business/Devices/ResourceValidator.cs | 装配引用 Key 与文件 Key 按大小写敏感规则核对；文件缺失、引用不一致分别记录。 |
| Application.Settings/DeviceSettings/Presenters/DeviceSettingsPresenter.cs | 通过 IDeviceAssemblyService 获取离线装配；使用列表索引生成的导航 ID 区分条目，不能用导航 ID 代替资源 Key。 |
| Application.Settings/DeviceSettings/Services/DeviceEditSession.cs | ValidateKeys 使用 StringComparison.Ordinal 检查草稿引用和资源文件 Key。另有按 OrdinalIgnoreCase 过滤问题的代码，需单独核查其作用域及测试，不直接修改。 |
| Hardware/Management/DeviceRegistry.cs | 独立字典，拒绝重复和空白键。 |
| Hardware/Services/DeviceManagerService.cs | 独立字典，允许覆盖并接受非空的空白键。 |

此次未完成全仓所有调用点、运行时实例所有权或依赖注入行为的动态验证，不宣称两个服务已统一。

## 3. 数据语义

- 资源 Key：配置中的逻辑标识；保留原始大小写。现有比较规则为 Ordinal，不自动 Trim、改大小写或用显示名称代替。
- 资源路径：文件引用位置，不是设备身份。
- 导航 ID：设置界面行身份，用于区分重复配置项，不应作为持久化身份。
- DeviceId 和 SerialNumber：实现方提供的信息，不能自动视为资源 Key。
- Enabled：配置意愿，不表示设备已连接。
- DeviceAssembly.IsValid：没有离线装配问题，不表示设备在线、实际标定有效或允许真实设备操作。
- 两套登记服务：登记、覆盖、移除与对象所有权是不同概念；当前不改变任何生产调用和行为。

## 4. 后续设计决定

当前保留两套服务的既有签名及行为。在完成调用点统计和兼容性验证前不切换组合根、不合并字典、不迁移真实设备。后续离线设计可考虑统一只读库存视图；不将资源装配结果直接解释为可运行设备。

## 5. 本轮新增回归

现有 DeviceAssemblyIssueTests 已覆盖跨类别重复 Key、共享外参、缺失或错误资源等场景。本轮新增两项普通临时 JSON 测试：
- Load_CameraDeviceKeyCaseMismatch_IsReported：仅改变文件 Key 的大小写，确认诊断和原始数据保留。
- Load_DisabledCamera_RemainsInOfflineInventory：禁用配置仍可展示相机及离线资源。

新增测试位于既有 MSTest 项目；未声称进入 HW-01d 的 15 项独立检查，也未取得这两项测试的执行证据。未修改生产代码、设备连接、UI 样式或工程文件格式。
