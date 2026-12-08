# HW-08c2 — 旧表现层声明统一清理

## 前置验收
HW-08c 最终提交 4c40d55 的 Hardware offline contract checks 47998395033、Settings offline page checks 47998395021 均 completed / success。Galvo.Base 第一批旧表现层依赖清理已取得正式 Settings Debug/Release 构建证据。

## 本轮静态核对及变更
核对 Galvo.Ezcad3 项目声明的三个 C# 编译项的命名空间引用和旧表现层限定名称文本，未发现直接 WPF、Prism.Wpf 或 XAML Behaviors 引用。该检查不是完整语义分析。
仅修改项目及包元数据，删除六项旧表现层显式程序集引用（Microsoft.Xaml.Behaviors、PresentationCore、PresentationFramework、Prism.Wpf、System.Xaml、WindowsBase）及两项包声明（Microsoft.Xaml.Behaviors.Wpf、Prism.Wpf）。保留 Prism.Core 8.1.97，因为既有公共基类尚有源码依赖，不能据此证明下游编译不再需要该程序集。不修改 C# 生产源码、厂家 SDK、内容文件、设备逻辑、配置或 UI。
核对解决方案 19 个项目及其中实际存在的 13 份 packages.config；现存旧框架显式引用只余 Galvo.Base 和 Galvo.Ezcad3 的 Prism.Core。公共契约 CI 同时扫描项目 Reference、PackageReference 与 packages.config 包身份，两个项目仅保留 Core 例外，记录剩余例外，不允许旧表现层声明重新进入其他项目。

## 验收限制及剩余工作
本轮 CI 检查只核对静态声明；Settings 构建不覆盖 Galvo.Ezcad3 的正式独立构建，不能宣称该项目已编译通过。尚未验证完整解决方案、隐式引用、运行时行为或设备。Prism.Core 仍未移除，现有设备基类通知行为的迁移需由具备相应资质的维护人员进行独立评审和验收。不将框架依赖清理等同于实际设备支持或安全认证。
