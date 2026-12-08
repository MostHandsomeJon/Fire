# UI-R06H-5 — 普通离线二维编辑自动化验收基线

## 1. 已核验的提交与证据

- 验收日期：2026-12-08。
- 分支：integration/firefly-project-ui-int063。
- 代码基线：d269b3b608523787deea129eecfd693b9bbbef63。
- CI #129：[运行记录](https://github.com/MostHandsomeJon/Fire/actions/runs/47998366862)，Job 147247189587，结论 success。
- 实际日志：模型及集成 323/323、公共 UI 187/187、工程编辑窗口 56/56、主界面离线选择 19/19，合计 585/585；相关构建错误 0。
- 工程编辑窗口 56 个 TestMethod 与 Run-ProjectEditorWindowChecks.ps1 的精确白名单一致。
- 脚本实际报告 Offline UI review PNG evidence: 12 / 12；验证文件名、PNG 签名、IHDR 与元数据记录。不是人工图像验收。

| CI 产物 | ID | 字节数 |
|---|---:|---:|
| project-editor-ui-review | 16140890151 | 581183 |
| main-project-view-trx | 16140890148 | 3670 |
| common-ui-trx | 16140825021 | 39940 |
| integration-project-model-trx | 16139064501 | 68185 |
| project-editor-window-trx | 16139064494 | 10059 |

产物元数据已核验，均未过期；未读取压缩包中的 PNG 像素或 TRX 原文件，测试数量来自实际 Job 日志。

## 2. 自动化验收范围

| 范围 | 结论 | 代表性证据 |
|---|---|---|
| A/B 三栏编辑及连续属性 | 通过 | Editor_UsesSharedWindowAndDesignerControls、Editor_StackedPropertiesPreserveOriginalEditorsAndDraft |
| C/E 公共几何参数及确认事务 | 通过 | Editor_ReferenceTransformPreviewNeverCommits、Editor_GeometricOriginalModeSubmitsFrozenParameters、Editor_GeometricCopyDialogCancelAndCommit、Editor_GeometricEntryCapabilitiesAndCandidateRender |
| D 普通二维鼠标编辑及候选保护 | 通过 | Editor_ZeroDragRestoresCanvasControlsAndDraftStatus、Editor_ViewAndToolChangesPreservePendingGesture、公共 UI 画布专项 |
| F-1~5 属性布局及滚动 | 通过 | Editor_CompactBasicAndPositionPreserveInputs、Editor_CompactPrimitiveEditorsPreserveControlsAndMeasure、Editor_CompactContentEditorsPreserveInputsAndTabs、Editor_StackedGroupsCollapseWithoutCommittingDraft、Editor_StackedResponsiveWidthAndTheme、Editor_NativeScrollPageKeepsWheelUntilBoundary |
| G-1~5 视图、状态及三方联动 | 通过 | Editor_CanvasViewToolbarSeparatesCommandsAndWraps、Editor_CanvasPanModePreservesSelectionAndDraft、Editor_CanvasViewportNarrowFitAndZoomLimits、Editor_CanvasGridLevelsAndLabelBounds、Editor_CanvasPointerCoordinatesClearOutsideView、Editor_CanvasEditStatusAndKeyboardGuard、Editor_CanvasListAndPropertiesMutualDraftGuard、Editor_CanvasListSelectionVisibilityAndHistory |
| H-1~4 证据、主题、尺寸、释放 | 通过 | Editor_RenderOfflineReviewEvidence、Editor_CanvasAndPreviewShareTheme、Editor_ResponsiveMatrixKeepsCanvasAndDraft、Editor_CanvasDisposeClearsLocalStateAndGuard |
| H-5 自动化基线归档 | 已记录 | 本文件，代码基线为上述 CI #129 |

通过仅指当前回归覆盖的普通离线二维功能，不等同于参考图全部功能齐备，也不等同于整套软件验收。

## 3. 尚未验收或尚未实现的事项

| 项目 | 当前状态 | 验收条件 |
|---|---|---|
| 顶部复制/粘贴/对齐/阵列 | Designer 中明确禁用，提示尚未接入完整编辑事务 | 独立后续普通二维编辑需求及回归；列表复制、变换副本与顶部剪贴板入口分别记录 |
| 曲线/多边形/文字/条码/图片 | 左侧入口创建默认对象，由专属属性编辑 | 不宣称支持各自完整鼠标绘制 |
| 几何变换 | 按对象能力及草稿状态开放；非所有对象均支持五类变换 | 不将未支持对象操作标为已实现 |
| 多对象同时选择及编辑 | 本基线无完成证据 | 单独定义普通二维交互及验收 |
| 全局应用/取消 | 保留现有各组独立草稿与确认机制 | 不宣称跨组原子提交 |
| 原始 950×879 参考图 | 仅 950 px 内部宽度压力测试通过；正式窗口 MinimumSize 1100×620 | 确认正式窗口尺寸目标后再作对照 |
| 人工视觉与真实鼠标/键盘 | 未验收 | 打开 12 张真实控件渲染证据，使用实际 Windows 窗口与参考图核对，记录差异 |
| 高 DPI、多显示器 | 未验收 | 在真实 Windows 环境检查实际 DPI、文本、图标、滚动与边界 |
| 注释完整性 | 已针对 H-4 范围补充，未完成逐文件覆盖率审计 | 检查关键类、方法、参数及内部复杂逻辑 |
| 完整解决方案生成 | 未验收；本 CI 仅构建相关模块 | 不将相关模块编译成功等同于全解决方案构建成功 |

## 4. 视觉复核记录

对 project-editor-ui-review 中 01~12 场景分别记录实际窗口尺寸、客户区、DPI、三栏边界、画布面积、差异描述、是否整改。DrawToBitmap 是控件树渲染，并非完整桌面截图。原始参考图未在本次读取，全部人工检查仍待验收。

## 5. 基线变更说明

H-5 本次只新增验收文档，不修改生产代码、测试、白名单或工作流，不增加新的测试数量。不将该文档提交本身尚未执行的 CI 记为已通过；以 #129 所对应的精确代码提交为自动化证据。保留历史阶段说明，不将早期阶段的限制当作当前功能状态。

本基线限于普通离线二维编辑；不包含设备操作或其他业务验收，不改变其他分支。

## 6. CI #130 后续回归确认

- 复核日期：2026-12-08。
- 文档提交：f4ae3365fb829d374abf37e1f1d4b2147a02c800。
- [CI #130](https://github.com/MostHandsomeJon/Fire/actions/runs/47998828073)，Job 147248674278，completed / success。
- 直接读取 Job 日志，模型及集成 323/323、公共 UI 187/187、工程编辑窗口 56/56、主界面离线选择 19/19，合计 585/585；相关构建错误 0；PNG 证据 12/12（不计入测试总数）。
- Editor_CanvasDisposeClearsLocalStateAndGuard、Editor_DisposeReleasesCoordinator 均在 #130 日志中明确通过。

| CI #130 产物 | ID | 字节数 |
|---|---:|---:|
| common-ui-trx | 16141100218 | 39936 |
| project-editor-ui-review | 16140471283 | 581183 |
| integration-project-model-trx | 16140376575 | 68404 |
| main-project-view-trx | 16139903266 | 3671 |
| project-editor-window-trx | 16139444351 | 10500 |

五份产物元数据均显示未过期；未直接解包核验 PNG 像素或 TRX 文件。保留 #129 原始代码验收基线，本节仅补录文档提交对应的 #130 回归证据，不增加功能完成范围。完整解决方案生成、人工参考图对照、真实高 DPI 及逐文件注释审计仍未验收。

下一阶段 UI-R07A 聚焦普通离线二维顶部复制、粘贴及独立对象剪贴板；不将列表复制或几何变换副本视为其完成证据。本次补录不修改生产代码或测试，UI-R07A 尚未实现和验收。
