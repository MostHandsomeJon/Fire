# HW-06e4 — 普通离线文档编辑基线生命周期

## 前置验收
HW-06e3 最终提交 cab1ea5 的 Settings offline page checks 47995124947、Hardware offline contract checks 47995124950 均 completed / success。

## 实现
新增 OfflineDocumentEditBaseline，复用 JsonDraftOverlay.BuildValuePatch 与 Apply，处理与设备无关的内存 JSON 文档。每次 Begin 深拷贝原始文档及初始化回读值，产生独立 Binding 实例；同名重新打开、跨文档或跨编辑器回读均不得使用旧身份。Reset 使旧身份失效。BuildCandidate 不累积写回，不修改输入或内部快照；候选每次从原始快照与本次初值重新计算。属性删除仍明确拒绝，数组变化仍采用整体替换。本类按同一线程串行使用。

## 回归
正式 Settings 项目纳入该源码，独立检查项目链接相同源码。OfflineDocumentBindingIdentity 与 OfflineDocumentCandidateIsolation 纳入固定 15 组中的 ModelReportedValues，使用无设备含义的人工文档验证身份一致性、重开、清理、跨实例、快照独立、默认值恢复及失败隔离。实际运行结果以 CI 为准。

## 阶段边界
HW-06a 至 HW-06e3 已取得各阶段离线回归证据，其中正式 Settings Debug/Release 及离线页面检查已通过。HW-06e4 新增的是独立文档工具，未接入 Presenter、DeviceEditSession 或正式保存链路，不能宣称真实草稿事务、取消、绑定失败恢复或数组内未知字段均已解决。未调整 Designer、主题、标定资源、设备操作或真实设备控制。未完整构建解决方案，未逐张审阅渲染图片。

下一阶段 HW-07a 可开展相机与视觉模块的离线样本描述、资源身份及数据边界审查；正式编辑基线接入仍是 Settings 未完成事项，不因阶段转换而标记完成。
