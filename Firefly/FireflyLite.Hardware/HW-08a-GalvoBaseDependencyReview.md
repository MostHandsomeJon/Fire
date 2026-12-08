# HW-08a — Galvo.Base 静态架构及依赖审查

## 前置验收
HW-07e 最终提交 fe8ad91 的 Hardware offline contract checks 47997367819、Settings offline page checks 47997367922 均 completed / success。前者正式模式已使用 Model 与 Vision 的正式程序集。

## 当前项目声明
本轮以 fe8ad91 的实际解决方案、Galvo.Base、Hardware、Business、Model、Galvo.Ezcad3、Settings 项目文件，以及 Galvo.Base 的 packages.config 和 AssemblyInfo.cs 为依据。项目基线仍为 .NET Framework 4.8.1 / x64 / C# 7.3。
- Model 无直接 ProjectReference；Hardware 直接引用 Communication；Galvo.Base 直接引用 Hardware；Business 直接引用 Hardware、Galvo.Base、Core、Model；Settings 直接引用 Business、Core、Model、Application.UI。已有 Galvo.Ezcad3 项目依赖 Hardware、Galvo.Base。
- Galvo.Base 声明 16 项程序集引用，其中包含 WPF、Prism、XAML Behaviors。packages.config 声明 Microsoft.Xaml.Behaviors.Wpf 1.1.31、Prism.Core 8.1.97、Prism.Wpf 8.1.97。此为已观察到的表现层技术依赖，不等同于已证明具体源码使用或可安全删除。
- AssemblyInfo 的描述仍包含具体厂家名称，且声明面向现有厂家项目的 InternalsVisibleTo。这说明公共层的命名、元数据与边界仍需审查；不据此推断其实际运行行为。
- 项目列出的九个编译项包括接口、配置与快照、基类、事件及事件服务和程序集信息。仅据文件名分组，未审查运行控制实现，不能据此判断公共数据模型重复程度或厂商支持范围。

## 本轮变更
在现有 hardware-offline-contract.yml 中增加 Galvo Base 项目静态依赖检查：确认唯一直接项目引用仍为 Hardware，对显式程序集名称及 packages.config 包身份进行已审查清单比较。允许删除既有显式程序集或包引用，不将当前依赖数量作为理想架构。新增未审查声明时 CI 要求复核。检查只读取 XML 文档，不装载或执行设备程序集，不修改生产项目、依赖版本、UI、接口、设备运行逻辑或安全机制。
该检查不覆盖全部隐式或传递依赖、包版本变化、程序集内容、原生库加载、真实设备或完整解决方案，不构成设备安全认证。现有 WPF/Prism 引用未删除，程序集描述及友元声明保持不变。本轮结果以实际 CI 为准。

## 后续
HW-08b 继续整理静态职责、公共数据描述与厂家中立命名的审查清单，明确证据及待专业人员确认的事项。HW-09/HW-10 仅核对架构边界和厂家资料完备性，不移植实际设备操作。Settings 正式编辑基线接入、真实资源载荷与界面绑定仍未完成。
