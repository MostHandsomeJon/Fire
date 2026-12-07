# INT-03 离线公共列表显示回归边界

- 集成基线 e40d0d5，CI 47766709689 的 model 作业 146453445732：265/265，0 Warning(s)，0 Error(s)。
- 原 Run-OfflineEditorChecks.ps1 默认类清单未包含 ObjectPropertiesPanelTests、BarcodePropertyBinderTests、ImagePropertyBinderTests、ObjectListCoordinatorTests、PrimitiveDetailTests；不能用默认脚本成功替代这些测试的验证。
- 本轮在集成分支独立专项测试项目中链接真实公共列表、主题及必要依赖，增加三项只读显示测试。不是新增独立应用，不修改公共生产源码或冻结工具。
- 预计 268 项，需依据实际 CI 逐项验证。真实窗口、公共属性绑定、画布以及完整程序集尚未验收。
- 不构建或启动主程序，不执行专业设备及加工测试。设备相关与完整应用验收交由具备相应环境及资质的工程人员。
