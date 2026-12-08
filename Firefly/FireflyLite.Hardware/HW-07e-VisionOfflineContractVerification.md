# HW-07e — 离线数据契约联合回归

## 前置验收
HW-07d 最终提交 2b2f23a 的 Hardware offline contract checks 47997022577 与 Settings offline page checks 47997022603 均 completed / success。

## 正式程序集检查
既有两种检查模式都链接 Vision 的静态检查源码；此前的正式模式只验证实际 Model DLL。本轮将 Vision 三个静态源码链接移入 linked-source 条件，formal-model 模式引用正式 Model 和 Vision 项目，保留原有模式名称和独立输出目录。
CI 检查 Vision 项目唯一 ProjectReference 指向 Model，显式程序集引用仍为 System 与 System.Core，三个审查源码编译项各出现一次；正式模式必须存在两个 DLL，检查输出必须分别报告正确的 MODEL_ASSEMBLY 与 VISION_ASSEMBLY。仅构建项目及调用现有静态文档检查，不实例化执行器、不执行视觉算法或设备操作。

## 联合回归
VerifyModelAssemblyBoundary 扩展为 32 个公开 Model 类型；新增 VerifyVisionAssemblyBoundary 检查七个公开 Vision 类型实际程序集归属。
OfflineResourceDeclarationIsolation 使用人工元数据验证样本、文件描述和逻辑文本端口保持独立：唯一文本关联不代表类别相同、文件存在或形成数据连接。沿用原有 15 个固定检查入口，新增检查归入 ModelReportedValues。实际结果以本轮 CI 为准。

## 阶段结论及限制
HW-07a 至 HW-07d 已有离线回归通过证据。本轮只完善构建及离线检查，不修改生产模型、视觉执行器、工程文件、UI 或设备控制。正式模式只检查 Release x64，不等同于完整解决方案、真实载荷、厂家 SDK、实际界面集成或设备验收。Settings 的正式编辑基线接入仍未完成。下一阶段 HW-08 仅审查公共层静态依赖、职责及文档边界。
