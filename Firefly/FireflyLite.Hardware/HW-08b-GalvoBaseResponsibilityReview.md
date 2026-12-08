# HW-08b — Galvo.Base 静态职责与数据描述审查

## 前置验收
HW-08a 最终提交 22beb57 的 Hardware offline contract checks 47997696851、Settings offline page checks 47997696803 均 completed / success。

## 源码证据
按正式 Galvo.Base 项目声明的九个编译项逐一核对命名空间引用及限定名称文本，同时核对 Model/Devices/GalvoDeviceFile.cs 的类型说明。
- GalvoDeviceBase.cs 存在 Prism.Mvvm 与 BindableBase 声明，Prism.Core 有直接源码依赖证据。
- 其他八个编译项未发现 Prism 命名空间引用。在本次九个文件的文本检查范围内，未发现 System.Windows 或 Microsoft.Xaml.Behaviors 的直接引用，也未发现 Prism.Wpf 命名空间引用。
- 上述检查不是完整语义分析，不能排除间接类型、构建目标、反射和传递依赖。因此不删除 WPF、Prism.Wpf 或 XAML Behaviors 的现存声明，不改变依赖版本。

## 数据描述职责
| 类型 | 已有源码定位 | 审查结论 |
| --- | --- | --- |
| Model.Devices.GalvoDeviceFile | 设备文件描述 | 持久化资料边界，不是运行时状态 |
| Galvo.Base.GalvoConfig | 振镜配置 | 现有独立类型；名称相近不代表与设备文件重复 |
| Galvo.Base.GalvoSnapshot | 运行时快照 | 与持久化设备描述分离 |
| Galvo.Base 事件及事件服务 | 事件通知声明 | 不与持久化资料合并 |
本轮仅审查类型定位，不提供运行配置转换，不修改字段、序列化、设备接口或操作实现。完整调用点、所有权和语义重叠仍未审定，不能认定不存在重复字段。

## 本轮改动
AssemblyInfo.cs 将旧的特定厂家描述改为“振镜公共层：公共契约与数据描述”，并补充中文说明。只修改程序集说明及注释，保留程序集名称、版本、GUID、友元声明和其余属性；不宣称已经实现厂家中立或完成多厂家支持。保持原有 CI 的依赖审查规则，不扩大检查项目对实际硬件程序集的引用。
本次构建验收以当前 CI 为准。完整解决方案、隐式依赖及实际设备行为未验证。HW-09 后续限于已有厂家项目的静态项目依赖与文档审查；实际设备接入及验收需由合格专业人员负责。Settings 正式编辑基线接入仍未完成。
