# HW-06d3 — 离线编辑基线的值变化识别

## 前置验收
HW-06d2 最终提交 11f338e 的双模式 CI 47993390625 已完成且 success。

## 本轮实现
在既有 JsonDraftOverlay 增加 BuildValuePatch，以两个普通 JSON 回读快照为输入，使用精确属性名和 JToken.DeepEquals 逐层比较：
- 相同值不进入补丁；相同对象、数组及默认值均保留原始文档。
- 两侧均为对象时递归比较，补丁只包含新增或变化属性。
- 明确变化为 null、0、false 或其他类型时保留真实值；新增 null 与缺失不同。
- 数组变化按整体值表达，不推断元素身份，不保证已变化数组内未知字段保留。
- 顶层或嵌套属性删除不能由既有覆盖语义表示，明确抛出异常，不将删除解释为 null。
- 输入与输出独立，不读写文件，不进行设备配置转换或控制。

测试使用与设备无关的普通内存文档，验证未变化的回读默认值、原始未知字段、未变化数组、明确值变化、快照独立性及删除边界。新增 JsonDraftBaselineUnchangedFields、JsonDraftBaselineExplicitChanges、JsonDraftBaselineDeletionBoundary 三项子检查，纳入现有 15 组双模式检查入口。

## 接入边界和剩余工作
本轮核对 DeviceSettingsPresenter 的 OnResourceSelected、OnEditRequested、OnSaveRequested、OnCancelRequested、OnResourceFileBrowseRequested 和 ShowDraftResource。活动控件收集、资源头标识以及资源切换的时序需要独立验证，特别是首次回读失败、跨页签基线身份和基线重置。当前没有将差异补丁接入 Presenter 或 DeviceEditSession 的保存路径；原草稿更新语义未改变。不得将本次纯数据检查解释为已实现实际界面无损编辑、端到端取消或保存事务。未修改 Designer、设备运行逻辑或真实设备操作。

下一阶段 HW-06e：建立正式 Settings 的离线编译和界面验证证据，优先验证资源绑定、只读展示及编辑基线的身份与生命周期；实际硬件操作和专业验收不属于此范围。
