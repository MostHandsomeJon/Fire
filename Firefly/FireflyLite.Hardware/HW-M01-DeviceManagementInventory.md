# HW-M01 — 设备管理公共层职责与统一配置清单

## 基线
HW-S02 最终提交 4a89f50 的 Hardware offline contract checks 48030211580、Settings offline page checks 48030211769 均 completed / success。根据用户要求停止普通文档编辑专项，回归设备管理主线；不擅自回退既有提交。

## 公共职责
IDeviceRegistry、IDeviceManagerService 当前均登记和查询实例引用，规则不同；Shell 注册 IDeviceManagerService、IHardwareEventService 与 IDeviceAssemblyService，未发现 IDeviceRegistry 注册。IDeviceAssemblyService 负责离线配置装配，OfflineDeviceInventory 负责只读配置清单。此次不改变实例登记、替换、所有权或生命周期行为，不新建第三套服务。

## 本轮实现
统一 Settings 的相机和振镜同名、重复 Key 展示；原始 Key 不变，重复条目的 C/G 行号仅用于展示。全局装配概览复用 OfflineDeviceInventory，统计相机/振镜条目、配置启用/禁用、缺失、未知、重复 Key 条目及原始诊断数量。不将配置意愿或零诊断表示为实际在线或正常状态。新增 UnifiedDeviceInventoryOverview 人工资料回归，实际结果以 CI 为准。

## 限制
本轮仅修改离线配置展示及其检查，不修改真实设备操作、服务注册、设备状态、SDK、配置写入或主题。未完成正式页面的人工布局检查，长概览文案是否完整显示仍须验收。真实设备实现及安全验收应由合格维护人员负责。下一阶段 HW-M02 核对公共服务职责与兼容性，不重复建设管理服务。
