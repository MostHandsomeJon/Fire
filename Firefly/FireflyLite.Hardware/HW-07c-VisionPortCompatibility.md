# HW-07c — 视觉端口声明与离线诊断

## 前置验收
HW-07b 最终提交 e0cdd47 的 Hardware offline contract checks 47996350788 与 Settings offline page checks 47996350895 均 completed / success。

## 源码审查与变更
VisionPortDefinition 构造时拒绝未知枚举，OperatorDefinition 冻结定义集合并按 Ordinal 检查重复键。WorkflowValidator 保留现有精确类型比较，仅在不兼容诊断追加源、目标节点 ID 和端口 Key，不修改接受规则。OfflineWorkflowRunner 仍仅支持 mock. 标量模拟，本轮没有修改或链接执行器，也不建立实际数据通路。

## 离线回归
独立检查项目链接现有 OperatorDefinition、OperatorRegistry、WorkflowValidator，源码模式同时链接 VisionWorkflow，正式模式使用正式 Model。VisionPortDeclarationBoundary 与 VisionPortDiagnosticIdentity 检查枚举、重复键、集合独立、静态诊断身份、未知端口和原文档保留。代码提交 bc2e485 的 CI 47996756249 以实际结果为准；正式 Vision、完整解决方案及真实数据载荷并未由此检查验收。

## 后续
HW-07d 处理离线样本及文件描述的浏览关联，区分未知、未匹配、唯一和重复声明，不进行实际视觉数据绑定。
