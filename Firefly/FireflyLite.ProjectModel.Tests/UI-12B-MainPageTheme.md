# UI-12B 普通主页面与工程分区主题

- 基线 a2dd997；CI 47814361596 实际 513/513（311+167+29+6），独立展示启动器构建成功。
- 源码审查：ShellForm 已继承 FireflyForm，MainView 已继承无标题栏的 FireflyPage；不新增重复标题栏，不修改 Shell 启动和设备操作。
- MainView Designer 外层背景、分隔线、工程卡片边框和图标以及摘要表背景引用 FireflyTheme，保留原色值与层级。
- 新增共享 SectionTitleFont（11pt 粗体），与正文同字体族，仅供分区标题；页面不得释放共享字体。
- 新增两页面主题、父级和字体释放隔离回归，登记固定审核名单。预计联合 514 项。
- 尚未核验新 CI、Shell 实际标题栏运行效果、VS Designer、Windows 截图及跨屏 DPI。未修改其他区域、工程业务或设备接口。
