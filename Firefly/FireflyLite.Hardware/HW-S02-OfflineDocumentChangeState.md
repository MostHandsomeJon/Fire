# HW-S02 — 普通离线文档实际变化及恢复快照

## 实现
OfflineDocumentEditBaseline 新增 HasDocumentChanges、GetOriginalSnapshot、GetInitialReadbackSnapshot，并统一 RequireBinding 校验。变化状态比较完整候选与原始文档，而非直接比较初始回读与当前回读；复用既有覆盖及数组保护，拒绝无法形成候选的回读。两类恢复快照均深拷贝，不结束绑定、不修改内部状态、不写文件。初始回读可能含默认字段，不以原始文档替代。Reset 后原有身份失效。

## 回归
OfflineDocumentChangeStateAndRecovery 检查默认值、实际编辑、恢复、等价候选、原始与初始回读副本隔离、非法回读、跨标识、取消及同名重开。沿用现有双模式检查，结果以 CI 为准。

## 边界
仅处理普通内存 JSON 文档工具及人工测试。未接入正式 Presenter、保存事务、设备配置、运行时行为或 UI；实际设备实现及安全验收由合格维护人员负责。后续 HW-S03 可验证多份普通文档的独立草稿隔离，不新增设备管理框架。
