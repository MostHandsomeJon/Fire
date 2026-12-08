# HW-06b — 统一离线设备清单接入 Settings

## 前置验收
HW-06a 最终提交 1b3175e 的双模式 CI 47991336453 已通过。

## 实现
- DeviceSettingsViewModelBuilder.BuildDeviceList 统一从 OfflineDeviceInventory 投影，不再分别遍历原始相机/振镜列表构造视图模型。保留 C/G + 原始装配索引、类别顺序、原始 Key、显示名称及品牌/类型描述。问题数仅按非空原始 Key 关联，不将全局诊断归给无身份的行。
- DeviceListItem 增加 ConfiguredEnabled、HasDeviceFile、HasDuplicateKey。DeviceSettingsPage.ShowDevices 使用 BuildDeviceCaption 显示配置启用、配置禁用、配置缺失、未知状态及重复 Key，沿用现有错误色、树节点与布局。启用意愿不表示设备连接状态。
- DeviceSettingsPresenter.Reload 在替换装配前保存旧列表选中项；ResolveReloadSelection 仅在刷新前后 Key 均唯一、类别一致时恢复选中，重排时按原 Key 恢复新索引。首次加载仍选第一项，原先概览仍保持概览；身份不明、删除、Key 改名或跨类别变化时回概览并清空资源选中项。加载失败也清理旧选中状态。此处只处理配置浏览，不修改保存、删除或设备行为。
- BuildIssues 仍保留全部原始诊断。重复 Key 的问题数是关联计数，不代表唯一行归属。未改变设备详情构造、配置文件结构或装配校验。

## 回归
SettingsInventoryListProjection 与 SettingsReloadSelectionIdentity 已加入既有双模式 ModelReportedValues，验证投影顺序、原始身份、缺失与配置状态、名称回退、只读快照、首次加载及刷新选择边界。测试只使用人工内存对象，不启动真实窗体。
独立 CI 仍只编译现有纯数据 Settings ViewModels，不编译完整 Settings 项目或执行 Presenter/Page。正式窗体渲染、长文案显示和完整解决方案构建留待 HW-06e 验收。CI 结果以实际执行证据为准。

## 后续
HW-06c 接入相机配置描述和内参清单的离线展示，保留原始诊断和现有界面风格；HW-06d 审查配置编辑兼容性。没有新增实际设备连接、采集、标定或加工控制功能。
