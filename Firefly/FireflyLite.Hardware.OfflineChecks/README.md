# HW-01d — 公共设备契约离线回归

## 范围
- 独立项目 FireflyLite.Hardware.OfflineChecks，.NET Framework 4.8.1 / x64；仅编译白名单中的九个生产源码文件与测试入口。
- 不加入主解决方案，不引用 Hardware 整体、Communication、SDK 或 Shell，不构建设备实例，不访问外部设备或网络。
- 目的为记录当前软件容器行为，而非确认设备状态、设备兼容性或实机安全。

## 固定 15 项
| 分组 | 检查 |
|---|---|
| Registry | RegistryRejectsDuplicates、RegistryRejectsInvalidArguments、RegistryQueriesAndSnapshot、RegistryConcurrentDuplicate |
| Manager | ManagerReplacement、ManagerKeyAndNullRules、ManagerRemoval、IndependentStores |
| Events | EventDeduplication、EventExceptionIsolation、EventUnsubscribeSnapshot、EventArguments、EventPublisherThread |
| Models | ModelDefaults、ModelReportedValues |

旧服务允许覆盖及空白键、两套字典独立等行为属于兼容性基线，不是新架构推荐契约；后续调整应单独提交并说明调用方迁移策略。事件异常隔离检查仅针对普通进程内通知，不证明可靠交付。

## 执行与证据
在安装 .NET Framework 4.8.1 Developer Pack 的 Windows MSBuild 环境构建：
```powershell
msbuild Firefly/FireflyLite.Hardware.OfflineChecks/FireflyLite.Hardware.OfflineChecks.csproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
& ./Firefly/FireflyLite.Hardware.OfflineChecks/bin/x64/Release/FireflyLite.Hardware.OfflineChecks.exe
```
退出码 0 且输出 HW-01d: 15/15 才表示本检查集通过。独立 workflow hardware-offline-contract.yml 仅在专项分支 push 或手动触发时执行，保留日志。首次提交时尚未取得执行证据；不得把预期数量写成已通过数量。

## HW-02 前置
需核查组合根、现有业务服务、设置模块的实际登记调用点，明确两套服务的实例所有权和依赖关系；此处未修改任何公共生产逻辑或原 UI 分支。完整解决方案编译、厂商 SDK、实际设备均不属于本检查集。
