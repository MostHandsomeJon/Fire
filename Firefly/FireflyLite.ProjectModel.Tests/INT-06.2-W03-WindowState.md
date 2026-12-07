# INT-06.2 — W03 窗口生命周期状态查询

共同候选基线 8e7ab54，CI 47768575547 / Job 146459336370：272/272，0 警告、0 错误。

本修复仅涉及普通离线窗口生命周期状态。ProjectEditorForm 增加 CanReadEditorState 检查，释放开始后 HasUnsavedWork / HasPendingEdits / HasEditorChanges 返回 false，不访问已释放的 Presenter 或子控件。保留窗口有效期间的既有状态逻辑及 Presenter 自身释放契约。不修改正式工程内容、磁盘写入、设备功能或公共控件。

在现有 Editor_SessionWindowDisposalKeepsFormalDocument 和 Editor_DisposeReleasesCoordinator 中补充关闭后的三个状态查询断言，保留重复释放和协调器拒绝编辑检查。现有真实窗体测试仍为 15 项；未新增测试方法。当前独立 272 项专项不编译实际 Form，两个测试未执行，需相应 Windows 环境的工程人员验收。W03 源码已修正，运行验收未完成；W01/W02/W04/W06 未在此提交处理。

两个修复分支以同一候选 SHA 为起点，原 feature 分支、integration、dev、master 不变。本修复提交暂不合并候选基线。
