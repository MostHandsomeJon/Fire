# HW-02b — 设备登记服务兼容性评估

## 已确认的前置结果
- HW-02a 提交 cd58446 的独立检查 workflow 47979996052 已完成，结论 success；仅覆盖当时的 15 组公共契约，不包含新增 MSTest 装配测试。

## 静态调用点复核
- Shell/CompositionRoot.cs：现有 IDeviceManagerService 单例登记；未发现 IDeviceRegistry 登记。
- Application.Main/Presenters/MainPresenter.cs：构造参数为 IMainView、IWindowService，未发现登记服务字段或直接调用。
- Shell/Presenters/ShellPresenter.cs：构造参数为 IShellView、IReadOnlyList<IAppPage>、ILanguageService，未发现登记服务字段或直接调用。
- 已读取 DeviceRegistry 与 DeviceManagerService 实现：独立存储、重复键策略不同、空白键校验不同；均按原始字符串查找，均不拥有引用对象。
- GitHub 默认分支代码搜索未返回 IDeviceRegistry 或 IDeviceManagerService 匹配；搜索范围不覆盖指定功能分支，不能据此断言全仓无引用。尚未完成全量调用图。

## 兼容性比较和决定
| 项目 | Registry | Manager |
|---|---|---|
| 键比较 | 区分大小写 | 区分大小写 |
| 非空且带首尾空格的键 | 原样保留 | 原样保留 |
| 纯空白键 | 拒绝 | 接受 |
| 同名键 | 拒绝 | 替换 |
| 同一对象的不同键 | 可分别登记 | 可分别登记 |
| 移除 | 解除键关联 | 解除键关联 |
| 对象释放 | 不负责 | 不负责 |

在调用点与迁移契约尚未完整验证前，保留生产服务不变。后续先实现独立的只读离线资源库存视图，避免把配置状态和实例状态合并解释。不把旧服务允许覆盖、空白键或别名视为新设计推荐规则。

## 本轮回归扩展
保留 15 组固定入口，扩展其中四组的断言：
- RegistryQueriesAndSnapshot：新增 RegistryIdentityAndOwnership 子检查，验证大小写、首尾空格、别名、移除后的引用所有权。
- ManagerReplacement：验证覆盖不影响不同键，不释放旧、新引用。
- ManagerKeyAndNullRules：验证原始键不被自动归一化。
- IndependentStores：增加反向写入、同名不同引用、删除隔离检查。

所有检查均使用普通内存标记对象，不创建任何设备实例。CI 除检查退出码、数量及汇总外，逐一比对固定的 15 个检查名称并拒绝重复名称。未改变生产接口、主解决方案、UI 或原集成分支。新 CI 结果应以实际运行证据为准。

## HW-02c 入口
基于现有 DeviceAssembly 设计只读离线库存投影；保留重复项和诊断，不隐式改写资源 Key，不推断在线状态。生产服务统一与实际设备接入不属于本次静态评估的完成范围。
