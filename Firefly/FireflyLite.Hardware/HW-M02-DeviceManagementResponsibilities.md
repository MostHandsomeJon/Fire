# HW-M02 — 设备管理服务职责重叠与兼容性缺口

## 已确认的源码证据
基线 8c8e1c3；Hardware offline contract checks 48030750332 与 Settings offline page checks 48030750182 均 success。本轮重新读取 Hardware/Management/IDeviceRegistry.cs、DeviceRegistry.cs、Hardware/Services/IDeviceManagerService.cs、DeviceManagerService.cs、Shell/CompositionRoot.cs。

| 项目 | DeviceRegistry | DeviceManagerService |
| --- | --- | --- |
| 存储 | 独立 ConcurrentDictionary | 独立 ConcurrentDictionary |
| 同名登记 | 拒绝 | 覆盖 |
| 纯空白 Key | 拒绝 | 允许 |
| 类型集合查询 | 有 | 无 |
| 移除返回值 | bool | void |
| Shell 注册 | 未发现 | Singleton |

现有两者都不承诺登记即连接或移除即释放。不能将 IDeviceAssemblyService 的配置装配结果解释为运行时设备实例列表。

## 架构决策建议（未实施）
保留单一业务管理入口与底层登记职责的区分；避免独立存储重复维护同一批实例。配置清单仍复用 Model 的 OfflineDeviceInventory，Business 的 IDeviceAssemblyService 负责离线资源装配，Settings 负责配置展示。不得增加第三套管理服务或将配置启用意愿解释为在线状态。

## 未解决事项
当前连接器代码搜索仅覆盖默认分支；全量项目源码调用点检查未完成（批量请求达到工具调用限制）。因此不能证明 Registry 无生产调用者，也不能宣称可直接删除、替换或合并现有服务。真实实例登记、所有权、运行状态和设备安全相关实现需由合格维护人员审查及验收。本轮仅记录实际契约差异，不修改接口、实现、Shell 注册或运行逻辑。后续离线设备管理工作集中于明确可见的配置清单与页面缺陷，不再重复审查已有文档。
