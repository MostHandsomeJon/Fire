# HW-09b — 架构审查证据一致性验收

## 前置验收
HW-09a 最终提交 6ab06a9 的 Hardware offline contract checks 48000218884 与 Settings offline page checks 48000218925 均 completed / success。

## 本轮改动
复用 hardware-offline-contract.yml，在已有静态审查摘要记录本次 GitHub 提交身份，新增 Verify architecture evidence consistency 步骤。从实际输出重新读取 solution-dependency-inventory.csv、solution-project-reference-edges.csv 和 legacy-dependency-review.json，独立核对解决方案项目身份、提交来源、各行项目引用数量、各行旧框架声明数量、声明来源和状态、包配置存在状态、汇总数量与 ZeroLegacyDeclarations 语义。
一致时生成 architecture-evidence-check.log，包含 PASS ArchitectureEvidenceConsistency。复用既有双模式与 always() 证据上传步骤；未审查依赖仍使 CI 失败。新增检查仅处理静态项目及报告文件，不加载设备程序集，不执行设备操作。

## 边界
报告一致性不等同于实际构建依赖图、传递依赖、文件内容或设备行为已验证。此次没有修改生产代码、项目依赖、界面或厂家 SDK，也没有完成 Prism.Core 移除、厂家项目独立构建和完整解决方案验收。实际检查结果以当前 CI 为准。后续 HW-10 仅进行厂家资料来源及缺口登记，不宣称实际厂家支持完成。
