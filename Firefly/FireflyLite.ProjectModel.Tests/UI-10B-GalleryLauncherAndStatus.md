# UI-10B 独立展示入口编译修复及状态回归

- 基线 a2dec0e；CI 47802463565 模型 311/311，展示启动器 Program.cs 三处 CS0234，后续回归未运行。
- Program.cs 使用明确的 System.Windows.Forms.Application 类型别名，避免同根 FireflyLite.Application 命名空间遮蔽。
- UiGalleryForm 增加实际 DPI 变化事件刷新；保留六个分类及原 Designer 布局，不改正式业务入口。
- 新增一项真实离线窗口状态回归，核对切页、客户区尺寸、DeviceDpi；预计联合 506 项。
- 真实跨屏 DPI、VS Designer、实际 Windows 截图仍需人工验证。此提交不声称已完成这些验证。
- 下一步以 CI 实际结果为准，再进入 UI-11 工程编辑器统一布局。
