# HW-06c — 相机及内参离线资源摘要接入

## 前置验收
HW-06b 最终提交 de2f8e2 的双模式 CI 47991829623 已完成且 success。

## 实现
- ResourceContent 新增 OfflineSummary，仅供浏览态使用，不参与编辑数据收集。
- DeviceSettingsViewModelBuilder 复用 CameraConfigurationProfile 生成设备资源摘要，保留原有控件绑定对象，不推断实际硬件能力。
- 复用 OfflineIntrinsicInventory 生成内参摘要，区分缺失列表、空列表、缺失位置、空条目、额外条目和未知布局，保留原名称及原索引。左右仅为现有列表位置的展示，不表示物理身份或标定有效。
- DeviceSettingsPage 在现有内容区按需创建只读多行滚动文本控件，复用 FireflyTheme.ContentBack 与 Text；已知布局保留原有专用控件，摘要在上方；未知布局在浏览态不再进入单目控件，使用完整摘要区域。资源切换隐藏旧摘要，装配概览不显示摘要。
- 不修改 Designer、原有配置 DTO、JSON 格式及设备运行逻辑；草稿编辑继续原有路径，未知类型和额外项的编辑保存兼容性仍待 HW-06d 专项审查。

## 回归与限制
SettingsCameraOfflineSummary、SettingsIntrinsicOfflineSummary 纳入固定 15 组 ModelReportedValues 双模式检查，使用人工内存元数据，验证资源详情绑定、缺失及额外条目、未知布局和原对象保留。
现有 CI 仅编译纯数据 ViewModels 及 Model，不编译正式 Settings 页面，未取得窗体渲染、DPI、滚动布局或完整解决方案编译证据；不得将源码提交或纯数据测试等同于界面运行通过。未新增实际设备操作、标定数值、坐标计算或加工控制。
