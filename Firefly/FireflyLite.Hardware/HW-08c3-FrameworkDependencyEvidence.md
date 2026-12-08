# HW-08c3 — 整体框架一致性与静态依赖证据

## 前置验收
HW-08c2 最终提交 458d60b 的 Hardware offline contract checks 47998844871 与 Settings offline page checks 47998845052 均 completed / success。该证据不包含 Galvo.Ezcad3 独立正式构建。

## 本轮改动
复用既有 hardware-offline-contract.yml，不增加新的框架、生产类或测试项目。
- 全解决方案显式引用扫描生成 solution-dependency-inventory.csv，记录每个 C# 项目引用数、packages.config 是否存在、包声明数及遗留声明数。
- legacy-dependency-review.json 区分剩余已知例外、未经审查声明与零遗留声明，并保留项目路径、声明名称、声明来源和状态。
- 例外由项目文件名收紧至解决方案相对路径；重复项目条目拒绝。未知旧框架声明先记录后使 CI 失败，复用既有 always() 上传步骤保留检查证据。
- 当前源码静态基线为 19 个项目、13 份 packages.config，预期仅两个既有项目各保留一项 Prism 程序集引用和一项 Prism.Core 包声明（合计四条声明，而非四个不同依赖）。实际统计以本次 CI 产物为准。

## 统一架构约束与剩余事项
不再引入 Prism 或替代框架，沿用现有 Shell、Application、Business、Model、Core 组织及统一主题。依赖声明检查通过不等于零 Prism；现存 Core 例外不标记为完成。此检查不覆盖隐式、传递、反射及外部程序集依赖。未修改设备源码、通知行为、SDK、配置、工程文件或 UI。涉及真实设备行为的属性通知迁移及设备项目验证须由合格维护人员独立评审。完整解决方案及真实设备未验收。
