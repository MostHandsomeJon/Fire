# HW-06e2 — 正式 Settings 页面编辑结构回归

## 首次正式验收结果
HW-06e1 最终提交 be787c8 对应 Settings offline page checks 47994299576 和 Hardware offline contract checks 47994299620 均 completed / success。读取实际 Settings job 147233783033 的日志，Debug 和 Release 均出现 Build succeeded；传递项目存在既有两条 CS0067 未使用事件警告，没有将其当作功能故障。日志确认 settings-offline-page-results artifact 16137203972 上传成功；未直接审阅 PNG 像素，不宣称视觉细节通过。

## 扩充正式页面测试
沿用 Run-SettingsPageChecks.ps1 的正式程序集、STA 宿主和人工视图模型。新增 SettingsPageOfflineEditorRestriction 检查：
- 初始编辑态的保存、取消及设备树命令状态。
- 使用仅有名称的人工内参 DTO 验证未知布局与额外条目显示；不设置标定数值。
- TryCollectActiveResource 在受限编辑态不得产生替代模型，原始条目和名称保持不变。
- 只读摘要的文本变化不得触发 DraftChanged。
- 退出编辑并切换空资源时恢复浏览状态，不执行保存或业务事件。
新增三张渲染证据与独立 PASS 日志，并更新工作流必需文件和标识检查。原有公共数据回归不变。

## 未解决的接入风险
静态核对 OnResourceSelectionChanged 发现视图先 SelectResource(row) 再通知 Presenter；当前 Presenter.OnResourceSelected 随后 FlushActiveToDraft。活动资源标识和仍可见旧控件可能不同步，不能直接将 HW-06d3 的差异算法接入这一时序。正式 Presenter 的基线身份、切换及回读失败处理仍需独立验证。当前测试没有构造 Presenter、编辑会话、真实文件、厂家 SDK 或设备实例，不验证真实保存/取消事务，不执行完整解决方案和设备操作。无生产源码或主题变更。本轮新增检查的执行结果以 CI 为准。

下一阶段优先验证上述资源切换时序及离线基线生命周期，再进入 HW-07；不将编译通过或只读展示测试等同于硬件接入完成。
