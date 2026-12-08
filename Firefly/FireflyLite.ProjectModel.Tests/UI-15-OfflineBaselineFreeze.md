# UI-15 — 普通工程与界面专项离线联合回归基线冻结

## 1. 冻结范围与准入结论

- 分支：`integration/firefly-project-ui-int063`。
- 已验证源码基线：`14f54585294f52074e274670a65080ff0e13c0a9`（UI-14）。
- CI：47960552932 / Job 147121519266，2026-12-08 UTC，成功。
- 本阶段仅冻结已验证的普通离线工程与界面候选、回归证据及开发规范，不批准完整应用发布、合并到其他分支或真实设备运行。
- UI-15 为交接文档提交，不改变生产源码、测试代码、工程归档格式或 CI 清单；其新 SHA 的执行结论须另行核验。

## 2. 实际联合回归证据

| 测试模块 | 已通过/实际执行 | 真实 TRX artifact 名称及 ID |
| --- | ---: | --- |
| 工程模型及集成 | 317/317 | integration-project-model-trx / 16124110012 |
| 公共 UI | 167/167 | common-ui-trx / 16123881162 |
| 工程编辑窗口 | 29/29 | project-editor-window-trx / 16123247298 |
| 主界面工程管理 | 16/16 | main-project-view-trx / 16123716946 |
| 合计 | 529/529 | 四份产物已上传，核验时均未过期 |

- CI 日志显示相关模块构建错误均为 0；Main Debug 与 Release 各有六条既有 CS0067 警告，其他记录的构建警告为 0。六个未使用事件：ObjectSettingsRequested、ConnectRequested、TeachRequested、StartMarkRequested、StopMarkRequested、CancelSelectionRequested。保持现状，不删除契约、不屏蔽警告，不将其视为已接入的功能。
- 冻结模块字面引用审查：30 个标识、28 个命中文件、0 未分类文件、0 未分类行。该文本检查不等同反射、二进制或完整依赖隔离验收。
- 脚本：Run-ProjectModelChecks.ps1、Run-CommonUiChecks.ps1、Run-ProjectEditorWindowChecks.ps1、Run-MainProjectViewChecks.ps1。按当前审核范围及 TRX 实际测试身份校验，不以退出码或历史计数替代本次测试。
- CI 链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47960552932
- 核验源码：https://github.com/MostHandsomeJon/Fire/commit/14f54585294f52074e274670a65080ff0e13c0a9

### 实际构建指纹（仅对应上述已验证源码）

| 程序集 | SHA256 |
| --- | --- |
| 公共 UI Debug | E1C8DF33BBD7F4C6CA785366220CE510BEC0F9C83C857D9EE7F0F821CDAAE395 |
| 公共 UI Release | 2A3C73295E8D6999BCF48D65C453ECF82D766DFC7A6ABD31A70CE6C20524C608 |
| 工程编辑器 Debug | 5393C3A35D9CA02C42519C4169FADD40A34ACE0A520DA718DD0BAF8BCB1F0132 |
| 工程编辑器 Release | C95CAD13BA0BA0C27FABD44753EA367A5E3CDB98C4C6F1BD71749AEE12279E67 |
| Main Debug | 362E0CA60667867878A87F3C87FCFB3D296836FDB9615D219B24F295DCB6CF84 |
| Main Release | 2AE119C7C9B1404AA8AE047544511D963518B38C2125F66726F3BC93576C027D |
| Model（主界面测试核验引用） | 1178B0599B5D768828D8CC4E145B0D7F9D67068A8EC3B5F24BF6F455FE8B81E0 |

## 3. 冻结开发规范

| 层次 | 约束 |
| --- | --- |
| 表现层 | WinForms + MVP；Designer 可编辑静态布局，View 负责显示及用户意图，不操作正式归档 |
| 主题 | 复用 FireflyTheme、SectionPanel、IconButton 等公共样式；内容背景 RGB(42,44,70)，标题共享 11pt Bold 字体 |
| 布局 | 右栏以 436 逻辑像素（96 DPI）为当前候选基准；实际最小尺寸约束、布局重入保护、事件对称解除；低高度右栏可滚动，图像区最低预算 120 逻辑像素 |
| 工程管理 | 正式工程摘要与临时选择、活动草稿分离；以路径及会话身份为准；主界面不重复提供工程保存入口 |
| 保存 | 首次成功保存才接管新建候选；另存保留源归档；失败不发布正式快照；索引读失败保护原文件、写失败允许恢复 |
| 编辑窗口 | 非模态唯一活动编辑窗；同一窗口激活不重开草稿；回调身份与生命周期分离，旧回调失效 |
| 代码 | 新增及修改方法提供 XML 方法说明、参数及返回说明（适用时），方法内部按业务步骤补充中文逻辑注释；不重复已有机制 |
| 回归 | 新增测试需审核身份及覆盖范围；保留已有有效断言和白名单核验；基线计数可随经审核的新增测试增加，不将 529 当作永久上限 |

436 与 120 为已通过离线控件回归的实现参数，仍需实际视觉确认；不把当前设计参数当成已经批准的最终视觉规范。

## 4. 已验证与未验证的边界

- 已验证：普通离线工程归档及资源模型、公共控件限定回归、真实工程编辑窗与 MainView 联合测试、候选/正式会话/草稿隔离、保存与索引恢复、布局计算及低高度控件边界、合成位图预览。
- 未验证：完整 FireflyLite.sln Debug/Release x64 及完整 Tests.csproj；真实 Shell 启动和退出；Visual Studio Designer 打开及与 Windows 运行截图逐项对照；100%/125%/150%/200% 真实显示缩放及跨屏；低高度窗口人工滚动、焦点、键盘导航、实际文字裁切；相机大图对话框人工体验。
- 公共 UI 滚动宿主与 UI-14 标准 Panel 的滚动条外观一致性仍需视觉确认；不在冻结提交中引入控件替换。
- UI-11G 记录的全部专属输入即时通知覆盖仍非完整；不得将已验证输入范围扩展表述为所有属性编辑。
- 以上人工事项须在独立 Windows 离线环境补齐，注明构建 SHA、分辨率、DPI、窗口尺寸、截图及问题编号。未验证不等于失败，也不构成发布许可。

## 5. 下一阶段交接

按 J10.6b-EditorLayoutFix.md 的原始记录，J10.7 为主界面退出与资源释放，而不是立即开展新业务模块。
- 先核对 ShellForm、ShellPresenter（实际存在的宿主协调器）、WindowService 与 MainPresenter 的真实所有权、正常退出与取消关闭约束。
- 以普通离线窗口、会话、草稿及图片资源为范围，验证正常退出、取消、释放顺序、异常及重复通知；不修改设备操作逻辑。
- 保留上述四组 529 项离线回归，新增测试须实际执行；完整解决方案构建和人工验收另行记录。
- 待宿主生命周期闭环，再根据现有工程业务规划进入后续参考资料、视觉配置及工程管理专项。
