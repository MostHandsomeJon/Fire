# HW-09a — 现有厂家项目静态架构与依赖边界

## 前置验收
HW-08c3 最终提交 563af17 的 Hardware offline contract checks 47999146040 与 Settings offline page checks 47999146055 均 completed / success。现存 Prism.Core 例外仍未解决。

## 静态审查证据
以 563af17 的 FireflyLite.sln、19 个 C# 项目文件、Galvo.Ezcad3 的程序集信息及 packages.config 为依据。该项目已独立存在，目标框架、平台和语言版本与当前解决方案一致。直接项目引用为 Hardware、Galvo.Base；当前解决方案其他项目没有直接 ProjectReference 指向 Galvo.Ezcad3。此观察仅限显式项目引用，不代表实际运行装配、外部加载或完整依赖图。
程序集标题、描述、项目名称一致，无需为旧项目重新创建框架或修改程序集身份。遗留 Prism.Core 仍保留，真实设备行为相关迁移及其验收须由合格维护人员负责。

## 本轮改动
复用现有静态审查工作流，增加 solution-project-reference-edges.csv，记录每条直接项目引用的源项目、声明目标以及项目项和所属 ItemGroup 的条件文本。已有项目清单增加 ProjectReferences 字段，JSON 审查摘要增加 ProjectReferenceDeclarations 统计。仅记录声明，不解析有效构建条件，不推断运行时调用，不修改项目引用或执行设备程序集。

## 边界与后续
本轮未修改生产源码、依赖包、SDK、设备配置、运行逻辑或 UI。Galvo.Ezcad3 独立正式构建及完整解决方案仍未验收，CI 结果以实际运行记录为准。HW-09b 可进行通用架构审查证据的完整性核查，后续厂家资料评估仅记录可验证的来源与缺口，不把文档或静态检查认定为实际设备支持。Settings 正式编辑基线接入等既有未完成事项不变。
