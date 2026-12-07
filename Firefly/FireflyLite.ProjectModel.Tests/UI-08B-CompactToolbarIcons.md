# UI-08B 共享图标与紧凑工具栏

- 基线 b780e7d，CI 47798658033：492/492。
- 原有 ButtonIconKind 保持 0~6 数值，新增 15 个普通编辑线框图标，复用 IButtonIcon、VectorButtonIcon 和 ButtonIcons.FromKind；原创 GDI+ 几何，无第三方资源。
- FireflyTextButton 新增 ToolbarIcon、ShowIconText；保留原生 Button、Text、Click、PerformClick 和辅助访问名称。
- ResponsiveToolPanel 新增 CompactIcons，默认 false；对象列表和普通画布在 Designer 启用紧凑模式。按操作组设置间距，未增加独立分隔控件。
- 对象列表九个操作和画布六个历史/视图按钮接入图标，应用/取消仍显示文字；工程编辑窗口保留原有文字按钮。
- 同步独立回归真实图标源码链接；新增 3 项测试，预计 495 项。
- 未新增快捷键、运行时模式切换按钮或第三方依赖；实际 Windows 截图、Designer、多 DPI 和短窗口验收未完成。
