# HW-S01 — 普通离线文档数组回读保护

## 缺陷与处理
现有 JsonDraftOverlay 对数组整体替换；普通文档的初始回读可能省略原始扩展字段或数组项。OfflineDocumentEditBaseline.BuildCandidate 在生成候选之前新增 RejectLossyArrayReplacement：沿对象递归覆盖边界，检查即将替换的已有数组属性，原始值与初始回读不一致时拒绝替换，不猜测数组项身份。未变化的数组原样保留；完整回读的数组及新增属性保持原有规则。异常不污染基线。这是保守的数组属性保护，不是通用 JSON 无损编辑保证。

## 回归
OfflineDocumentArrayReplacementBoundary 使用普通文本资料验证扩展备注、嵌套数组、显式清空、完整数组编辑、新增数组及失败后恢复初始候选。保留原有 15 组双模式回归，实际结果以 CI 为准。

## 边界
只修改尚未连接正式保存流程的内存文档工具及其测试。不修改 JsonDraftOverlay 的既有覆盖行为、Presenter、设备配置写入、SDK、真实设备、标定、加工或 UI。正式编辑事务和完整解决方案仍未验收；涉及设备运行的实现和安全验收须由合格维护人员负责。
