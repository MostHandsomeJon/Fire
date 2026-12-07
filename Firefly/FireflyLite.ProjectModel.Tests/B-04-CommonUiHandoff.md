# B-04 — 公共 UI 专项验收与集成交接

## 1. 基线、范围与状态

- 共同基线：integration/firefly-project-ui / 8e7ab546c5b67f74e9efa269f0ee4d95fd484571。
- B 分支：fix/firefly-common-ui；已验证 Release 候选 b9fcf952b51f79cb7aee35ffdc1e623a12d254de。
- A 分支只读对照快照：fix/firefly-project / b155600f421e8cdd1407939978a24f05f7e4f58a。
- Debug 构建入口提交：84753655423c833fa1aa8b836ce251ba456a9b9a；CI 47773664893 已启动，编写本记录时尚无最终结果。
- 本记录只交接普通离线 UI 修复，不批准合并、发布或启动完整应用，不改工程 Form、Presenter、工程文件格式，不涉及设备验证。

## 2. 实际测试证据

| 提交 | CI / Job | 实际结果 |
| --- | --- | --- |
| dc0b4ed | 47773049346 / 146473738517 | 独立 277/277；完整 UI Release 构建 0 警告、0 错误；限定正式 UI 97/99，两项旧标题测试失败 |
| 429ad1c | 47773374276 / 146474790368 | 277/277、100/100，两项失败及新增空选择测试均通过 |
| b9fcf95 | 47773402329 / 146474883128 | 277/277、100/100；正式 UI Release、限定测试程序集及独立专项构建均 0 警告、0 错误；冻结引用 0 未分类文件、0 未分类行 |

已验证 Release DLL SHA256：F6BB9A1A458D1CD29C3E4A05B543CA4A5AB6B09EAC5ED400A4277EDC53010D35。
实际 TRX 产物：common-ui-trx（16039202320）、integration-project-model-trx（16039527722），均由 CI 47773402329 成功上传。
回归脚本按源码方法身份逐项核对 TRX，不以测试进程退出码代替通过率。
独立专项链接部分真实生产源码；100 项限定测试使用完整实际公共 UI DLL，测试清单临时从正式 Tests.csproj 派生。不是完整 Tests.csproj、完整解决方案或真实工程窗口验收。

## 3. 修复成果与验收对应

| 任务 | 修复与证据 |
| --- | --- |
| B-01.1 | PropertyInputSnapshot 比较当前控件身份集合及原输入，新增/移除/替换输入不漏报 |
| B-01.2 | 活动表格读取不提交或取消编辑；真实 STA 表格验证取消数据与离开编辑会话 |
| B-01.3 | DarkNumericUpDown 空值与只读独立限制输入、焦点和步进 |
| B-01.4 | ObjectPropertyBinder.ErrorCleared 与 ObjectListCoordinator 的错误归属同步；PropertyFeedback_CancelClearsOnlyPropertyOwnedStatus 实际通过 |
| B-01.5 | 正式选中对象 ID 与原生列表焦点行同步，不发布程序化选择请求 |
| B-01.6 | 字体感知最小高度、禁用/空值/只读步进绘制一致；真实多 DPI 环境另验 |
| AB-01 / W04 | DrawingCanvasControl 的独立网格、坐标轴属性及批量恢复事件；DisplaySettings_IndependentAndCoalesced、DisplaySettings_RenderFourIndependentCombinations 实际通过 |
| B-02 | 11 个冻结源码、9 份冻结测试及共享依赖分类；30 标识文本扫描 28 命中文件，0 未分类；未隔离编译项 |
| B-03 | 正式 UI DLL Release 实际编译与 100 项限定回归通过；旧标题测试修正选中 Profile 前置条件，保留空选择提示及原断言 |

## 4. W04 公共接口交接

DrawingCanvasControl 提供 ShowGrid、ShowAxes（默认 true）、SetDisplaySettings(bool showGrid, bool showAxes, bool notify = true)、DisplaySettingsChanged。
批量同值不通知；实际变更一次通知；notify:false 静默恢复；仅修改参考层，不改变对象集合、选择、草稿或撤销历史。
A 侧已在 INT-06.2d 记录 ProjectEditDraft.SetWorkspaceDisplayOptions(bool,bool) 的数据侧入口。建议 A 侧使用该入口，而不是直接赋予新的 Workspace 引用，以保留其基线引用复用语义。

- 装载：canvas.SetDisplaySettings(workspace.ShowGrid, workspace.ShowAxes, notify: false)。
- 采集：draft.SetWorkspaceDisplayOptions(canvas.ShowGrid, canvas.ShowAxes)。
- 实际事件订阅、解绑、未保存状态与保存/重开往返由 A 侧及联合真实窗口测试确认。上述为接口建议，不表示已经在 A 的 Form 接入。

## 5. 变更清单及双分支交集

以已验证 b9fcf95 为比较终点，B 相对共同基线领先 26 次、落后 0 次，17 个变更文件（+1083/-70）：
- 公共 UI：DarkNumericUpDown.cs、DrawingCanvasControl.cs/.Designer.cs、ObjectListControl.cs、ObjectListCoordinator.cs、ObjectPropertiesPanel.cs（仅契约注释）、ObjectPropertyBinder.cs、ObjectPropertyEditState.cs。
- 独立专项：IntegrationListPresentationTests.cs、IntegrationPropertyInputTests.cs、Inspect-FrozenModuleReferences.ps1、Run-CommonUiChecks.ps1、B-02-FrozenDependencyReview.md。
- 正式测试：CanvasFoundationTests.cs、ObjectListCoordinatorTests.cs、ObjectPropertiesPanelTests.cs。
- CI：.github/workflows/integration-offline-project.yml。
本收尾阶段额外增加 Debug 构建步骤（修改同一 CI 文件）及本交接文档。

与 A 快照 b155600f 比较：A 领先 7 次、落后 0 次，18 个差异文件；唯一共同修改路径为 .github/workflows/integration-offline-project.yml。
建议统一候选保留 integration/firefly-project-ui、fix/firefly-project、fix/firefly-common-ui 三个触发分支，并保留 B 的冻结审查、正式 UI Debug/Release 构建和限定测试步骤及 A 的独立测试清单变更。路径无交集不等同于运行兼容。
不直接合并、不调整其他分支引用；集成时重新核对双方最新 SHA。

## 6. 尚未完成的准入事项

- 最新 Debug 构建结果及最新候选提交的两套专项结果需取得实际 CI 日志；不能以历史 Release 通过替代。
- W04 真实工程窗口配置往返及未保存状态联动、W01/W02/W03 宿主及窗口验收、完整 Tests.csproj 和 Windows 解决方案 Debug/Release 仍待联合验收。
- 实际 100%/125%/150%/200% DPI、窄窗口、跨显示器及人工显示检查尚未完成。
- 冻结文本扫描不能证明反射、生成源码及二进制引用不存在；11 个旧 UI 编译项和 9 个旧测试编译项保持原状，隔离另需批准及构建证据。
- 当前仅普通离线公共 UI 候选可交接，不构成 INT-06 最终统一基线批准或完整应用发布许可。

参考：INT-06.1-IntegrationHandoff.md、B-02-FrozenDependencyReview.md、A 分支 INT-06.2d-WorkspaceDisplay.md / INT-06.2f-JointReview.md。
