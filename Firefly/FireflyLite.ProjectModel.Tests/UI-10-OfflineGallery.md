# UI-10 公共控件离线展示中心

- 基线 29da219，CI 47801629760：502/502。
- UiGalleryForm 继承 FireflyForm，独立 Designer，六个分类包含按钮、输入、列表与搜索、滚动与标签页、紧凑工具栏、空状态与折叠分区。
- 展示使用真实公共控件及独占示例数据；按钮启用切换、图标选择、搜索、数值、紧凑、折叠及滚动状态均为本窗口局部显示。
- 新增独立 x64 .NET Framework 4.8.1 WinExe 启动项目 FireflyLite.UiGallery，加入解决方案，CI 额外构建启动器，未修改 Shell 启动入口或业务代码。
- Windows VS：选择 FireflyLite.UiGallery 作为启动项目，Debug/x64 或 Release/x64，F5。UI 项目 Forms/UiGalleryForm.cs 打开设计器。
- DPI 状态栏报告实际 DeviceDpi，PerMonitorV2 配置不等于高 DPI 验收。运行时可拖动窗口缩放、切换页签、实际悬停与点击、输入及折叠。真实桌面截图、Visual Studio Designer 及跨屏 DPI 仍待人工核验。
- 新增三项专项测试，预计联合 505。无新增第三方依赖。
