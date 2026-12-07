# INT-06.3b — 离线联合回归验收

## 已确认的实际证据

- 候选提交：d17bc0c6314bfebd2672c4f7eeab9b05b07998ba
- 输入：工程 07be6b4efdccb3e4feb88baf578c78bc85f088fc；公共控件 c42f8af1294b8d8d9799e9b017d5116ca02a90cd。
- Windows CI 47771985318 / Job 146470346749，checkout SHA 一致，Build succeeded，0 Warning(s)，0 Error(s)，Expected project model tests: 283，Total tests: 283，Passed: 283，Project model regression passed: 283 / 283。
- 现有脚本按五份源码测试名称白名单核对实际 TRX 结果；未发现本次联合专项失败。仅对该候选及该测试范围作通过结论。

## 共同基线尚未正式变更

- 公共控件分支在候选创建后已前进至 d357c20d59643398510987a33c36b13154d700a9，新增 3 次提交，涉及 DrawingCanvasControl.cs、DrawingCanvasControl.Designer.cs、CanvasFoundationTests.cs。
- 已读源码：公共画布提供 ShowGrid、ShowAxes、SetDisplaySettings(bool,bool,bool notify=true)、DisplaySettingsChanged；存在 DisplaySettings_IndependentAndCoalesced 和 DisplaySettings_RenderFourIndependentCombinations 两个实际窗体/渲染测试方法。
- 公共控件最新 CI 47771887672 状态 success，但该离线工作流未编译 DrawingCanvasControl 或 CanvasFoundationTests，不能证明新增画布功能已验收。
- 工程已有 SetWorkspaceDisplayOptions；旧候选 ProjectEditorForm.LoadProject/CaptureDraft 尚未绑定工作区显示选项，W04 不得关闭。正式接入需检查静默加载、修改通知、恢复原值、应用和取消、保存再打开、释放订阅。
- 联合专项 csproj 未编译完整 ProjectEditorForm、MainPresenter、Shell、ObjectPropertyBinder、ObjectListCoordinator、DrawingCanvasControl，也未包含对应完整窗口测试。W01/W02/W03/W04/W06 及基础信息 UI 仍需处理或验收。
- INT-06.3c 前重新固定双方 HEAD，评估公共画布新增提交纳入候选并复核专项；完整离线窗体验收与专项验收分别记录。未经协调不更新原 integration 或 fix、feature、dev、master。

本次仅记录已通过的候选证据，不改生产源码、不更新其他分支、不声称正式统一基线或完整软件验收完成。
