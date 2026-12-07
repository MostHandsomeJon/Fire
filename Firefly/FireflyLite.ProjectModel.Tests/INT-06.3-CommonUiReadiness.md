# INT-06.3 — 双分支联合验收准备（公共 UI 侧）

## 1. 固定审查快照及实际证据

共同基线 integration/firefly-project-ui：8e7ab546c5b67f74e9efa269f0ee4d95fd484571，仍未移动。
B：fix/firefly-common-ui / 43b3190f4c0565f8e5ad5f2459a811b099b97e57（28 次领先提交，18 个差异文件，落后 0）。
A：fix/firefly-project / b155600f421e8cdd1407939978a24f05f7e4f58a（7 次领先提交，18 个差异文件，落后 0）。

| 侧别 | CI / Job | 实际结果 |
| --- | --- | --- |
| B | 47773809515 / 146476185637 | 独立 277/277；真实公共 UI DLL 限定 100/100；UI Debug/Release、独立及限定测试程序集构建均 0 警告、0 错误；冻结字面引用未分类 0 文件/0 行 |
| A | 47773342947 / 146474685784 | 独立 283/283，0 警告、0 错误；不等于完整工程窗口验证 |

B Debug DLL SHA256：CA2187F6619040BDB21B64C307CB18863B7B7401CC246BA7A0613C0AAD2843F2。
B Release DLL SHA256：F6BB9A1A458D1CD29C3E4A05B543CA4A5AB6B09EAC5ED400A4277EDC53010D35。
B TRX 产物 common-ui-trx 16038294322、integration-project-model-trx 16038443567；A 独立 TRX 16038388711，均已实际上传。
本次只新增交接记录，以上验证对应固定审查 SHA，不将历史结果冒充新增文档提交的 CI。

## 2. 联合测试基线的精确身份核对

分别读取双方 Run-ProjectModelChecks.ps1 所列测试源码，提取完整命名空间、类名、TestMethod 方法名，并核对属性数及唯一性。

| 独立测试类 | A | B | 联合预期 |
| --- | ---: | ---: | ---: |
| FireflyProjectTests | 199 | 193 | 199 |
| ProjectObjectRecordTests | 63 | 63 | 63 |
| ProjectImageAssetAdapterTests | 9 | 9 | 9 |
| IntegrationListPresentationTests | 3 | 4 | 4 |
| IntegrationPropertyInputTests | 4 | 8 | 8 |
| IntegrationMainProjectSwitchTests | 5 | 0 | 5 |
| 合计 | 283 | 277 | 288 |

实际测试标识交集 272、A 独有 11、B 独有 5、并集 288。B 的另外 100 项限定公共控件测试属于另一套测试程序集。若保持双方测试源码及清单且无新增，统一候选预期执行 288 + 100 = 388 项，不是已执行结果，也不包含完整工程窗口测试。
保留 A 的独立测试项目/脚本变更和 B 的新增测试源码；B 的 Run-CommonUiChecks.ps1 继续校验正式 UI DLL 摘要与逐项 TRX。

## 3. 真实接口联合检查

- B DrawingCanvasControl：ShowGrid、ShowAxes、SetDisplaySettings(bool,bool,bool notify=true)、DisplaySettingsChanged 已通过真实 UI 限定测试。
- A ProjectSession.cs:98–115：ProjectEditDraft.SetWorkspaceDisplayOptions 已存在，恢复基线复用引用。
- A ProjectEditorForm.cs:149–170：未订阅 DisplaySettingsChanged；174–180 装载对象及标题，未恢复 Workspace；184–191 只采集对象及资源；302–326 未登记显示事件解绑。
- A ProjectEditorForm.cs:99 的 HasEditorChanges 仅比较集合修订。ProjectEditorPresenter.cs:74–79 判断未应用工作依赖视图修改状态或草稿修改；119–120 仅在视图或草稿已修改时 CaptureDraft。因此仅在 CaptureDraft 增加 Workspace 采集仍不足以保证纯显示修改进入保存路径。
- W04 仍需 A 负责窗口层静默加载、显示修改检测（包括恢复原值）、采集与状态刷新、释放解绑，以及保存重开/放弃/关闭确认联合测试。公共 UI 无需新增重复接口。
- A INT-07.1-HostCloseGuard.md 明确关闭取消事务已修复并通过独立替身测试；旧 XML 到正式 ZIP 会话的宿主接入尚未完成，实际 Shell/窗口仍未验收。
- W03 生命周期已有源码保护，尚需真实窗口验证；W05 仍按既有专项边界管理。

## 4. 集成冲突与准入决定

双方基于共同基线的唯一共同修改路径仍为 .github/workflows/integration-offline-project.yml。保留三个分支触发条件、双方独立清单、B 的冻结审查、UI Debug/Release 构建与 100 项限定测试及两个 TRX 上传入口。
本轮不创建集成分支、不合并、不移动任何原有分支，不修改 A 的 Form、Presenter、文件格式或冻结业务源码。由统一集成负责人授权并固定新的候选后再执行真实联合验证。
冻结源码和测试编译项保留；完整解决方案及正式测试程序集、真实工程窗口、真实 DPI 环境仍待验收。当前记录仅确认 B 侧专项可提交联合审查，不批准最终统一基线或发布。
