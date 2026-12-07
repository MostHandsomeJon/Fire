# INT-09.2 — 联合离线基线验收及 W04 工程窗口接入

- 已验证固定基线 5c09b0a225d5435191d669a5a2367256b2bdae3b；Windows CI 47775982206 / Job 146483238876，295/295 独立专项及 100/100 正式公共 UI 专项，全部成功，四次构建日志均为 0 警告、0 错误。
- 冻结字面引用审查未分类 0 文件/0 行；公共 UI Debug SHA256 CA2187F6619040BDB21B64C307CB18863B7B7401CC246BA7A0613C0AAD2843F2，Release F6BB9A1A458D1CD29C3E4A05B543CA4A5AB6B09EAC5ED400A4277EDC53010D35。
- 实际 TRX 上传：工程 16040502583、公共 UI 16040846521。以上仅为已验证 SHA 的实际结果。
- 后续普通离线工程界面开发统一在 integration/firefly-project-ui-int063；原两个修复分支及原 integration、dev、master 不移动，不视为完整软件发布验收。
- 本次 W04 复用现有公共画布 ShowGrid、ShowAxes、SetDisplaySettings 和 DisplaySettingsChanged，静默加载，独立比较显示基线，事件更新活动草稿，保存采集，释放解绑。显示修改不重建对象及图片资源模块，不写入对象历史。
- 新增一项独立 Presenter 回归及两项真实工程窗体测试；预计联合专项 296+100=396，真实工程窗体测试不属于该 CI 白名单，仍须独立验收。尚未验证本次新提交的 CI 或实际窗体。
- 仅普通离线文档与参考显示，不改设备操作、公共控件、视觉算法或其他分支。
