# INT-03.2 公共属性输入状态联合回归

基线 fb7c0e8，CI 47767178187 / Job 146454935472：268/268，0 警告、0 错误。

- 复核真实 PropertyInputSnapshot、DarkNumericUpDown、ObjectPropertyBinder、ProjectEditorForm 与 ProjectEditorPresenter 的调用边界。
- 新增四项测试：嵌套文本及只读/禁用状态、无效数字输入、选择和普通表格变化、普通文档名称输入与 Presenter 草稿拦截。
- 前三项使用真实 WinForms 输入控件及生产快照类；第四项使用真实 Presenter 和快照，但 View 是明确标识的测试替身，不代表实际 ProjectEditorForm 通过。
- 集成专项执行脚本改为从两份明确列出的测试源码获取方法清单，继续逐项匹配 TRX。
- 预期累计 272 项，实际结果以 CI 为准。没有修改生产源码或其他分支。
- 未覆盖真实属性绑定器、活动表格单元格编辑、动态页切换、完整窗口和解决方案；仍需分开验收。本轮不执行主程序、设备或加工相关测试。
