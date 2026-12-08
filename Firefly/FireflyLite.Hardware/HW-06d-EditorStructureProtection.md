# HW-06d — 内参编辑结构保护（第一部分）

## 前置验收
HW-06c 最终提交 b0fa14c 的双模式 CI 47992396976 已完成且 success。

## 现有代码审查
- DeviceEditSession.ResourceDraft.MergeValue 按顶层属性覆盖，未展示的顶层字段保留，但嵌套对象、列表会整体替换。未知嵌套字段、未操作字段与显式清空语义仍需专项验证。
- MonoIntrinsicControl.GetData 固定创建一项，StereoIntrinsicControl.GetData 固定创建两项。旧草稿显示分流将未知类型交给单目控件。若原始结构不匹配，回读可能丢失额外条目或生成非原始条目。
- Presenter.FlushActiveToDraft 在切换、保存或 dirty 状态计算时收集活动控件。即使并非显式修改该资源，也可能发生完整 DTO 回读。
- DeviceEditSession.ValidateKeys 按 Ordinal 检查引用 Key，部分类型及诊断筛选采用 OrdinalIgnoreCase；本轮未修改这些比较规则。

## 本轮修复
新增 GetIntrinsicEditorRestriction，使用 OfflineIntrinsicInventory 检查列表的展示形状。未知布局、列表缺失、数量不符及空条目不能进入固定长度编辑器；只展示原因与完整只读清单。正常形状继续使用既有控件。受限资源不绑定可回读的内参控件，既有 TryCollectActiveResource 只收集可见控件，因此不会从隐藏控件生成固定长度列表。只读摘要从草稿变化监听中排除。此限制仅保护展示结构，不代表标定有效、实际设备兼容或允许真实设备操作。
原有资源头、保存事务、导入及 JSON DTO 不变；本次未验证实际保存和取消编辑的端到端行为。尚未解决正常形状的嵌套未知字段覆盖及完整 DTO 回读问题，不宣称已实现无损编辑。保留现有 Designer 和主题。

## 回归
SettingsIntrinsicEditorStructureRestriction 纳入固定 15 组 ModelReportedValues 双模式检查，以无标定数值的人工 DTO 验证未知类型、空列表、空条目、额外条目、原始名称以及单目/双目结构表达限制。正式 Settings 页面编译、实际窗体交互和完整解决方案仍待验证。
后续 HW-06d2 专项处理通用 JSON 草稿的未变更字段和未知嵌套字段保留证据，并在 HW-06e 验证正式离线界面。实际硬件操作不属于本轮范围。
