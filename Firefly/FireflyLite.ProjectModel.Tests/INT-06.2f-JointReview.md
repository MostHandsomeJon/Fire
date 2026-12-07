# INT-06.2f — 双方修复成果联合审查

## 审查快照及实际 CI

- 共同候选：8e7ab546c5b67f74e9efa269f0ee4d95fd484571；工程修复：e2b3a24daa92cae01dde844988942a9dab838516；公共控件修复：c5ffec48f9aee76f8893af09db0f132679625aff。
- 相对共同候选，工程侧领先 5 次提交、10 个差异文件；公共控件侧领先 13 次提交、9 个差异文件。均无落后。唯一共同修改路径为 .github/workflows/integration-offline-project.yml。
- 工程侧 CI 47770661921 / Job 146466086068：实际 278/278，0 警告、0 错误；公共控件侧 CI 47771184657 / Job 146467785342：实际 276/276，0 警告、0 错误。
- 两次 CI 仅构建独立离线回归工程及其引用/链接源码，不包含完整 ProjectEditorForm、MainPresenter 和 Shell 宿主，也未编译完整 ObjectPropertyBinder。不得视为完整窗体验收或统一集成结果。

## 共同契约与未关闭问题

| 项目 | 源码证据与结论 | 后续责任 |
| --- | --- | --- |
| W03 生命周期 | ProjectEditorForm.CanReadEditorState 保护三个状态查询；释放后的真实窗体验收未完成。 | 工程侧、Windows 验收 |
| W01 关闭保护 | OnFormClosing 防重入且尊重取消；IWindowService.CloseProjectEditor 返回 void。Shell WindowService 在取消关闭时保留旧窗口，但 MainPresenter.Switch 无条件更换当前数据，可能产生旧窗口与新工程错配。 | 工程侧 |
| W02 宿主会话 | MainPresenter 仍使用 XDocument，ShowProjectEditor 只传名称，Shell 创建无会话窗口。新 ZIP 工程会话未接入宿主。 | 工程侧 |
| W04 工作区 | ProjectEditDraft.SetWorkspaceDisplayOptions 已有，实际 Form 的 CaptureDraft 只采集对象和资源，未见网格、坐标轴绑定。 | 公共 UI 提供交互，工程侧接入 |
| 基础信息 | SetProjectInfo 已有，LoadProject 仅用名称设置标题，CaptureDraft 未采集基础信息。 | 工程侧 |
| 公共属性与列表 | 公共分支修改数字输入、列表刷新及属性待应用状态；工程窗口通过现有协调器、HasPendingEdits、HasEditorChanges 和 CaptureDraft 交互。路径无直接重叠不等于行为兼容；需要真实窗口联测。 | 双方 |
| CI 配置 | 两分支修改同一 push.branches 行，分别加入自己的修复分支。统一候选应明确保留 integration 和双方修复分支，不能简单选一边。 | 联合处理 |

W06 仍按既有记录保留，未在本次审查中确认关闭。

## INT-06.3 进入条件（建议，非已完成）

1. 重新固定双方 HEAD；由双方确认候选集成操作，不直接改 dev/master 或冻结 feature 分支。
2. 在独立候选中保留双方成果及 CI 分支配置。独立测试脚本按源码测试名称计算预期并校验实际集合；若共同候选 272 项与双方新增独立测试无重叠，预计 282 项，以实际执行为准。
3. 使用 Windows 环境验证完整离线编辑窗口、公共控件与宿主；检查关闭取消、重复关闭、释放、未应用属性、对象选择、数字输入、显示配置和基础信息。
4. 统一基线与功能验收分别记录；尚未解决的宿主及界面绑定不能标记为完成。

本次只提交审查记录，没有修改生产代码、触发人工重跑、执行合并或完成联合编译。保持 WinForms + MVP、现有主题和职责隔离。
