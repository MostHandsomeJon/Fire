# INT-03.3 — 工程窗口接口与生命周期源码审查

## 1. 验证基线

- 集成分支：integration/firefly-project-ui，源码基线 fb1553113c4e8366bd5035db2a334e357189f4ba。
- Windows CI [47767514676](https://github.com/MostHandsomeJon/Fire/actions/runs/47767514676)，model Job 146456014542：实际 272/272，0 Warning(s)，0 Error(s)。
- 专项覆盖 Model、文件持久化、会话、Presenter、公共列表和输入快照。Presenter 输入联合测试使用测试替身，不是 ProjectEditorForm。
- 本轮为源码审查及验收交接，不新增测试数量，不修改生产窗口、设备程序或原功能分支。完整程序集及真实窗体尚未验收。

## 2. 已确认的源码事实及风险分类

| 编号 | 证据位置 | 源码事实 | 后果或待核查项 | 归属 |
| --- | --- | --- | --- | --- |
| W01 | Application.Main/Services/IWindowService.cs CloseProjectEditor；Shell/Services/WindowService.cs CloseProjectEditor；Application.Main/Presenters/MainPresenter.cs Switch | CloseProjectEditor 返回 void；窗口取消关闭时保留实例；Switch 不读取关闭结果而继续修改当前路径与工程 | 用户取消关闭后旧窗口可能与当前工程不一致。源码级契约缺陷，尚未现场复现 | A |
| W02 | MainPresenter.OnNewProject、OnOpenProject、OnSaveProject、OnEditProject；WindowService.ShowProjectEditor | 仍以 XDocument 读写同扩展名文件；新建先写磁盘，再 Switch；窗口服务以名称比较并调用无会话构造函数 | 正式 ZIP 与旧 XML 尚无统一宿主入口；新建文件副作用发生在旧窗口离开确认之前；同名不同工程无法仅靠标题区分 | A |
| W03 | Application.ProjectEditor/ProjectEditorForm.cs HasUnsavedWork、ReleaseEditor；ProjectEditorPresenter.HasUnappliedWork、Dispose | 释放时 Presenter 已 Dispose，但会话窗口 HasUnsavedWork 未先检查 _released，未应用模式下仍可能查询已释放 Presenter | 如果宿主在关闭后查询该属性，可能抛出 ObjectDisposedException；是否存在该调用需结合宿主验收 | A |
| W04 | ProjectEditorForm.IProjectEditorView.LoadProject、CaptureDraft；Model/Project/FireflyProject.cs ProjectWorkspaceSettings；UI/Controls/Drawing/Canvas/DrawingCanvasControl.cs DrawGrid | 工程模型包含 ShowGrid、ShowAxes；窗口加载仅装载对象、修订及名称；采集仅更新 Objects/Resources；画布网格有自身复选状态，轴线直接绘制 | 当前代码没有工作区显示恢复与采集链路；非默认显示设置不会通过此窗口得到完整恢复。显示契约尚未接入 | A+B |
| W05 | ProjectEditorForm.ConfigureSessionToolbar | 正式会话模式明确禁用独立视觉示例入口 | 当前已声明的功能边界，不是本次合并造成的回归，不作为基础离线验收前置项 | A+B |
| W06 | ProjectEditorForm.InitializeEditorControls、CaptureDraft、ReleaseEditor；ProjectImageAssetAdapter | 已采用真实列表/画布协调器、输入汇总及资源读取适配，应用与释放走 Presenter | 源码接口存在，但尚未执行真实 Form 的初始化、选择、应用、取消关闭及图片生命周期测试，不认定运行通过 | A+B |

源码检查另确认：应用成功后窗口禁用编辑布局及应用按钮，再请求 Close；外部关闭事件取消时不会允许继续修改已经结束的草稿。这是已存在的保护措施，不重复建设。

## 3. 真实窗体测试及环境缺口

FireflyLite.Tests/ObjectProperties/ProjectEditorIntegrationTests.cs 已包含 15 个普通 TestMethod，其中两项专门针对会话窗口（Editor_SessionWindowLoadsAndAppliesFormalObjects、Editor_SessionWindowDisposalKeepsFormalDocument）。正式 FireflyLite.Tests.csproj 登记此源码，但当前独立 ProjectModel.Tests 未登记该类。Run-OfflineEditorChecks.ps1 的默认范围包含该类，前提是已有完整 x64 测试程序集。不能以脚本存在代替编译和 TRX 证据。

完整测试项目引用 Business、Vision、Core、Settings、ProjectEditor、Application.UI 等项目；ProjectEditor 也引用 Vision。完整应用及依赖验收与独立离线专项不同。实际 Windows 构建和应用运行验证须由具有相应环境的工程人员独立完成；本专项不启动主程序，不接入或执行设备及加工功能。

## 4. 后续验收顺序及职责

1. A：优先处理 W01/W02 的宿主工程离开及格式兼容性审查，先确认取消不会造成数据或磁盘副作用。旧文件不隐式迁移。
2. A：确认 W03 生命周期查询契约与实际宿主调用，区分源码风险与真实运行失败。
3. A+B：确认 W04 工作区显示数据边界及公共显示接口；B 负责公共控件，A 负责工程窗口，不并行修改同一个 Form。
4. A+B：由工程人员在实际 Windows 环境单独提供 Debug/Release 构建日志、真实窗体测试 TRX、失败复现与依赖问题分类。
5. W05 继续保持现有离线配置边界，不作为本次基础集成阻塞。

INT-03.3 只完成源码级审查，INT-04 的实际完整窗口业务闭环尚未验收。INT-05 可继续对冻结工具及正式编译依赖进行只读清查；不能将本文件或专项测试数量视为统一开发基线批准。
