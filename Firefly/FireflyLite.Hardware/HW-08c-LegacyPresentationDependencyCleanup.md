# HW-08c — 与当前框架一致的旧表现层依赖清理

## 需求与前置证据
用户明确当前框架不需要 Prism 等旧内容，应与整体框架一致。HW-08b 最终提交 cc3d7ef 的 Hardware offline contract checks 47998025411、Settings offline page checks 47998025298 均 completed / success。
核对 FireflyLite.sln 内全部 19 个 C# 项目的显式 Reference / PackageReference：旧 Prism、WPF、XAML Behaviors 声明只出现在 Galvo.Base 和 Galvo.Ezcad3。Shell、Core、Model、Business、Application.UI、Settings、ProjectEditor 等项目均未发现这些显式声明。此结论不覆盖隐式依赖或外部程序集。

## 当前框架约束
延续现有项目划分、UI 控件、主题及事件/服务组织方式；不另建 Prism 替代框架，不将表现层引用扩散至公共层。
Galvo.Base 九个编译项的静态审查发现 Prism.Core 有直接源码引用，其余旧表现层引用未发现直接命名空间使用；此为清理候选证据，不等同于语义验证。

## 本轮已提交
- Galvo.Base.csproj 删除 Microsoft.Xaml.Behaviors、PresentationCore、PresentationFramework、Prism.Wpf、System.Xaml、WindowsBase 六项显式引用。
- Galvo.Base/packages.config 删除 Microsoft.Xaml.Behaviors.Wpf 与 Prism.Wpf 两项包声明，保留现有 Prism.Core 版本。
- 公共契约 CI 缩小 Galvo.Base 已审查引用清单，并增加解决方案范围静态旧框架显式引用检查。Galvo.Base 仅保留 Prism.Core 相关例外；Galvo.Ezcad3 仍为待专业审查的既有例外。
- 不修改生产类、设备状态通知、设备控制、厂家 SDK、界面或工程文件。

## 验收及未完成项
正式 Settings 构建经过 Galvo.Base 传递依赖，待本次 CI 验证清理是否编译成功。完整解决方案未构建，未检查全部隐式依赖、运行时绑定或真实设备。
Prism.Core 尚未移除，现有设备基类的属性通知仍有直接依赖；相关替换及厂家项目清理需合格维护人员独立验证现有行为和安全边界。Galvo.Ezcad3 未修改。本次不是全解决方案零 Prism 验收，不将已知例外标记为完成。
