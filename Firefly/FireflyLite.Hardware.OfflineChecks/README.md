# HW-01d — 公共设备契约离线回归

## 范围
- 独立项目 FireflyLite.Hardware.OfflineChecks，.NET Framework 4.8.1 / x64；默认编译显式白名单中的公共登记、事件、配置模型和离线清单投影源码与测试入口。HW-03c 增加可选正式 Model DLL 引用模式。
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

## HW-02c：离线资源清单投影

HW-02b 基线 CI 47980604831 已通过。新增 `OfflineDeviceInventory` 及 `OfflineDeviceInventoryItem` 到正式 Model 项目，并将其及六个现有配置 DTO 文件链接到独立检查项目。保留原 15 组固定入口，在 `ModelReportedValues` 内新增 `InventoryEmptyAndInvalid`、`InventoryIdentityAndDiagnostics`、`InventorySnapshotIsolation` 三组子检查。

清单按装配列表顺序保留原始 Key、文件 Key、配置描述、重复项、完整诊断和未归属诊断；重复 Key 的诊断仅按 Key 关联，不能唯一归到行。缺文件时 `ConfiguredEnabled` 为 null，现有振镜无 Brand 字段时不猜测品牌。只读集合与可变源配置隔离，不读取设备、不推断在线状态，不持有任何设备实例。

此模型尚未接入 Settings 或 Main 界面；不改变既有资源加载及登记服务。新增子检查需以本阶段实际 CI 结果为准，不代表完整 Model 项目或解决方案编译。HW-02a 两项 MSTest 仍不在此独立检查集中。


## HW-03c：双模式公共层验收

HW-03b 最终提交 cb4d7e9 的 CI 47982927436 已通过，覆盖原 15 组及其离线样本子检查。

### 实际项目引用关系（本轮静态复核）
| 项目 | 当前显式项目引用 |
|---|---|
| Model | 无；程序集引用为 Framework 基础库及 Newtonsoft.Json |
| Hardware | Communication |
| Vision | Model |
| Application.Main | Model、Application.UI |
| Application.Settings | Business、Core、Model、Application.UI |

公共配置描述、样本元数据和资源清单继续保留在 Model；暂不创建新的 Camera.Base 程序集。不得由 Model 反向引用界面、设备实现或视觉项目。本阶段不改动任何生产项目引用、设备行为、配置文件格式或界面。

### 两种构建方式
- 默认源码模式：保持已审核的源文件白名单。
- 正式 Model 模式：同一检查入口引用正式 Model 项目，排除链接的 Model 源文件；独立中间文件和输出目录，防止复用另一模式的二进制。

在具备 .NET Framework 4.8.1 Developer Pack 与 MSBuild 的 Windows 环境，仅构建和运行普通内存检查：
```powershell
nuget restore Firefly/FireflyLite.Model/packages.config -PackagesDirectory Firefly/packages -NonInteractive
msbuild Firefly/FireflyLite.Hardware.OfflineChecks/FireflyLite.Hardware.OfflineChecks.csproj /t:Rebuild /p:Configuration=Release /p:Platform=x64 /p:UseFormalModel=true
& ./Firefly/FireflyLite.Hardware.OfflineChecks/bin/x64/Release/FormalModel/FireflyLite.Hardware.OfflineChecks.exe
```

### CI 验收条件
- 两个独立矩阵作业分别检查 15 组固定入口的身份、数量及退出码；不宣称为 30 个不同测试。
- 核对 18 个公共配置与样本相关类型的程序集归属及公开可见性；正式模式输出 MODEL_ASSEMBLY: FireflyLite.Model，源码模式输出 MODEL_ASSEMBLY: FireflyLite.Hardware.OfflineChecks。
- 静态检查 Model 的直接项目引用为空、声明的程序集引用在现有白名单内，以及三个新增公共源码编译项各出现一次。此检查不是完整传递依赖或运行时安全证明。
- 两种模式分别上传日志。验收以实际 CI 为准，不能仅依据新增配置宣称通过。

真实厂家 SDK、采集、完整解决方案、UI 接入及 HW-02a 两个 MSTest 装配测试不属于此检查集。后续进入 HW-04 时先做旧 Kwm 代码静态接口清单及纯离线数据兼容性审查，实际设备操作与验收由具备相应资质的人员负责。
